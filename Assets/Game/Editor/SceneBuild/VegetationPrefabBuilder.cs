using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Creates a billboard-quad prefab (LODGroup + wind-ready URP Lit material) for every vegetation entry
    /// in <see cref="GalleryData.GalleryDataPath"/> that does not already have a prefab on disk.
    /// Uses diff and alpha 2k textures from the same directory as the prefab.
    /// Run once after adding vegetation entries; the prefab is then tracked by git.
    /// </summary>
    public static class VegetationPrefabBuilder
    {
        /// <summary>Creates billboard prefabs for each vegetation gallery entry that lacks one on disk.</summary>
        [MenuItem("NpcDemo/Build/Vegetation Prefabs")]
        public static void Build()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            int built = 0;
            foreach (var entry in data.entries)
            {
                if (!string.Equals(entry.kind, "vegetation", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!entry.path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (File.Exists(entry.path))
                    continue;

                BuildOne(entry);
                built++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VegetationPrefabBuilder] built {built} vegetation prefab(s).");
        }

        /// <summary>Called by the Unity CLI: <c>-executeMethod NpcDemo.Editor.SceneBuild.VegetationPrefabBuilder.BuildCli</c>.</summary>
        public static void BuildCli()
        {
            Build();
        }

        // --- private ---

        static void BuildOne(GalleryEntry entry)
        {
            var prefabPath = entry.path;
            var dir = Path.GetDirectoryName(prefabPath).Replace('\\', '/');
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var mat = CreateWindMaterial(entry);
            var matPath = $"{dir}/{entry.id}_wind_mat.asset";
            AssetDatabase.CreateAsset(mat, matPath);

            // Root with LODGroup
            var root = new GameObject(entry.id);
            var lodGroup = root.AddComponent<LODGroup>();

            // Billboard quad child (LOD0)
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "LOD0";
            quad.transform.SetParent(root.transform, false);

            var loadedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            quad.GetComponent<MeshRenderer>().sharedMaterial = loadedMat;

            // Configure LODGroup with one level using the quad's renderer
            var renderer = quad.GetComponent<Renderer>();
            lodGroup.SetLODs(new[] { new LOD(0.1f, new[] { renderer }) });
            lodGroup.RecalculateBounds();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        static Material CreateWindMaterial(GalleryEntry entry)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = $"{entry.id}_wind" };

            var dir = Path.GetDirectoryName(entry.path).Replace('\\', '/');

            var albedo = FindTexture(dir, entry.id, "_diff_2k")
                      ?? FindTexture(dir, entry.id, "_leaf_diff_2k");
            if (albedo != null)
                mat.SetTexture("_BaseMap", albedo);

            var normal = FindTexture(dir, entry.id, "_nor_gl_2k")
                      ?? FindTexture(dir, entry.id, "_trunk_nor_gl_2k");
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            // Alpha clip for foliage cards (wind-ready setup)
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.3f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;

            return mat;
        }

        static Texture2D FindTexture(string dir, string id, string suffix)
        {
            var path = $"{dir}/{id}{suffix}.jpg";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;

            path = $"{dir}/{id}{suffix}.png";
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;

            var candidates = Directory.GetFiles(dir, $"*{suffix}.jpg");
            if (candidates.Length > 0)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[0].Replace('\\', '/'));

            candidates = Directory.GetFiles(dir, $"*{suffix}.png");
            if (candidates.Length > 0)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[0].Replace('\\', '/'));

            return null;
        }
    }
}
