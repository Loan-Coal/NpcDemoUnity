using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NpcDemo.Editor
{
    /// <summary>Outcome of CharacterImportCheck.Check().</summary>
    public sealed class CharacterCheckResult
    {
        public bool Ok;
        public int MappedBones;
        public int BlendShapes;
        public int MaxBonesPerVertex;
        public int TotalTriangles;
        public List<string> Errors = new List<string>();
        public Dictionary<string, ClipResult> Clips = new Dictionary<string, ClipResult>();
    }

    /// <summary>Per-clip measurement via manual PlayableGraph evaluation.</summary>
    public sealed class ClipResult
    {
        public float Length;
        public float MinFootY;
        public bool IsHumanMotion;
    }

    /// <summary>
    /// Validates a character FBX: Humanoid avatar, mesh budget, URP materials, UAL clip playback.
    /// Does not mutate import settings — call SaveAndReimport before if needed.
    /// </summary>
    public static class CharacterImportCheck
    {
        public const string CharactersRoot       = "Assets/Art/Characters";
        public const string AnimationRoot        = "Assets/Art/Animation";
        public const int    TriangleBudgetMax    = 60_000;
        public const int    MaxBonesPerVertexMax = 4;

        static readonly string[] DefaultAnimLibraries =
        {
            AnimationRoot + "/UAL1_Standard.fbx",
            AnimationRoot + "/UAL2_Standard.fbx",
        };

        static readonly string[] RequiredClips = { "Idle_Loop", "Walk_Loop", "Idle_Talking_Loop" };
        const int Samples = 24;

        /// <summary>
        /// Run the full character import check on <paramref name="assetPath"/>.
        /// <paramref name="animLibraries"/> overrides the default UAL packs when provided.
        /// </summary>
        public static CharacterCheckResult Check(string assetPath, string[] animLibraries = null)
        {
            var result = new CharacterCheckResult();

            // 1. Humanoid avatar
            var avatar = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                result.Errors.Add("rig is not a valid Humanoid (avatar missing or not human)");
                return result;
            }
            result.MappedBones = avatar.humanDescription.human.Length;

            // 2. Mesh metrics
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                result.Errors.Add($"no GameObject loaded at {assetPath}");
                return result;
            }
            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
            {
                result.Errors.Add("no SkinnedMeshRenderer found");
                return result;
            }
            // prefer the mesh with the most blend shapes (garments may have more vertices than the body)
            var body = renderers
                .OrderByDescending(r => r.sharedMesh.blendShapeCount)
                .ThenByDescending(r => r.sharedMesh.vertexCount)
                .First();
            result.BlendShapes       = body.sharedMesh.blendShapeCount;
            result.MaxBonesPerVertex = renderers.Max(r => GetMaxBonesPerVertex(r.sharedMesh));
            result.TotalTriangles    = renderers.Sum(r => r.sharedMesh.triangles.Length / 3);

            if (result.MaxBonesPerVertex > MaxBonesPerVertexMax)
                result.Errors.Add(
                    $"max bones per vertex {result.MaxBonesPerVertex} exceeds {MaxBonesPerVertexMax}");
            if (result.TotalTriangles > TriangleBudgetMax)
                result.Errors.Add(
                    $"triangle count {result.TotalTriangles} exceeds budget {TriangleBudgetMax}");

            // 3. Material check (warn only — mannequin test assets may not have URP Lit materials)
            foreach (var r in renderers)
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    if (!IsUrpLitCompatible(mat.shader))
                        result.Errors.Add(
                            $"material '{mat.name}' shader '{mat.shader?.name}' is not URP Lit");
                }

            // 4. Clip playback
            var libs  = animLibraries ?? DefaultAnimLibraries;
            var clips = LoadClips(libs);
            foreach (var name in RequiredClips)
            {
                if (!clips.TryGetValue(name, out var clip))
                {
                    result.Errors.Add($"clip '{name}' not found in animation libraries");
                    continue;
                }
                result.Clips[name] = PlayClipAndMeasure(assetPath, avatar, clip);
            }

            result.Ok = result.Errors.Count == 0;
            return result;
        }

        // --- Batch execution entry point ---

        /// <summary>Entry point for -executeMethod NpcDemo.Editor.CharacterImportCheck.RunFromCommandLine.</summary>
        public static void RunFromCommandLine()
        {
            var assetPath  = Arg("-assetPath") ?? CharactersRoot;
            var reportPath = Arg("-reportPath") ?? "character_check_report.json";
            var result     = Check(assetPath);
            File.WriteAllText(reportPath, ToJson(result, assetPath), Encoding.UTF8);
            EditorApplication.Exit(result.Ok ? 0 : 1);
        }

        // --- Private helpers ---

        static int GetMaxBonesPerVertex(Mesh mesh)
        {
            var counts = mesh.GetBonesPerVertex();
            var max    = 0;
            foreach (var c in counts) if (c > max) max = c;
            return max;
        }

        static bool IsUrpLitCompatible(Shader shader)
        {
            if (shader == null) return false;
            var n = shader.name;
            return n.StartsWith("Universal Render Pipeline") || n.Contains("Lit");
        }

        static Dictionary<string, AnimationClip> LoadClips(string[] libs)
        {
            var clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var lib in libs)
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(lib).OfType<AnimationClip>())
                {
                    if (clip.name.StartsWith("__preview__")) continue;
                    // UAL clips come in as "Armature|Idle_Loop" — strip the prefix
                    var shortName = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                    if (!clips.ContainsKey(shortName)) clips[shortName] = clip;
                }
            return clips;
        }

        static ClipResult PlayClipAndMeasure(string modelPath, Avatar avatar, AnimationClip clip)
        {
            var go = (GameObject)UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            animator.avatar          = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode     = AnimatorCullingMode.AlwaysAnimate;

            var graph   = PlayableGraph.Create("cc_check");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output   = AnimationPlayableOutput.Create(graph, "out", animator);
            var playable = AnimationClipPlayable.Create(graph, clip);
            output.SetSourcePlayable(playable);

            var minFoot = float.MaxValue;
            for (var i = 0; i <= Samples; i++)
            {
                playable.SetTime(clip.length * i / Samples);
                graph.Evaluate();
                foreach (var bone in new[] {
                    HumanBodyBones.LeftToes,  HumanBodyBones.RightToes,
                    HumanBodyBones.LeftFoot,  HumanBodyBones.RightFoot })
                {
                    var t = animator.GetBoneTransform(bone);
                    if (t != null) minFoot = Mathf.Min(minFoot, t.position.y);
                }
            }
            graph.Destroy();
            UnityEngine.Object.DestroyImmediate(go);

            return new ClipResult
            {
                Length        = clip.length,
                MinFootY      = minFoot == float.MaxValue ? 0f : minFoot,
                IsHumanMotion = clip.isHumanMotion,
            };
        }

        static string ToJson(CharacterCheckResult r, string assetPath)
        {
            var sb = new StringBuilder("{\n");
            sb.Append($"  \"asset\": \"{Escape(assetPath)}\",\n");
            sb.Append($"  \"ok\": {Bool(r.Ok)},\n");
            sb.Append($"  \"mapped_bones\": {r.MappedBones},\n");
            sb.Append($"  \"blend_shapes\": {r.BlendShapes},\n");
            sb.Append($"  \"max_bones_per_vertex\": {r.MaxBonesPerVertex},\n");
            sb.Append($"  \"total_triangles\": {r.TotalTriangles},\n");
            sb.Append($"  \"errors\": [{string.Join(", ", r.Errors.Select(e => $"\"{Escape(e)}\""  ))}],\n");
            sb.Append("  \"clips\": {\n");
            var parts = r.Clips.Select(kv => string.Format(CultureInfo.InvariantCulture,
                "    \"{0}\": {{\"length_s\": {1:F2}, \"min_foot_y\": {2:F3}, \"human_motion\": {3}}}",
                kv.Key, kv.Value.Length, kv.Value.MinFootY, Bool(kv.Value.IsHumanMotion)));
            sb.Append(string.Join(",\n", parts)).Append("\n  }\n}");
            return sb.ToString();
        }

        static string Bool(bool b) => b ? "true" : "false";

        static string Escape(string s) => s
            .Replace("\\", "\\\\").Replace("\"", "\\\"")
            .Replace("\n", "\\n").Replace("\r", "");

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var i    = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }

    /// <summary>Logs import check results for new FBXes arriving in Assets/Art/Characters/.</summary>
    public sealed class CharacterAssetPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(
            string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.StartsWith(CharacterImportCheck.CharactersRoot)) continue;
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

                var result = CharacterImportCheck.Check(path);
                if (!result.Ok)
                {
                    foreach (var err in result.Errors)
                        Debug.LogWarning($"[CharacterImportCheck] {path}: {err}");
                }
                else
                {
                    Debug.Log(
                        $"[CharacterImportCheck] {path}: OK " +
                        $"({result.MappedBones} bones, {result.BlendShapes} blendshapes, " +
                        $"{result.TotalTriangles} tris)");
                }
            }
        }
    }
}
