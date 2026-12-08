using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Creates a Plane prefab (with URP Lit material using the albedo texture) for every ground entry in
    /// <see cref="GalleryData.GalleryDataPath"/> that does not already have a prefab on disk.
    /// Run once after adding ground entries; the prefab is then tracked by git.
    /// </summary>
    public static class GroundSurfacePrefabBuilder
    {
        /// <summary>Creates a Plane prefab for each ground gallery entry that lacks one on disk.</summary>
        [MenuItem("NpcDemo/Build/Ground Surface Prefabs")]
        public static void Build()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            int built = 0;
            foreach (var entry in data.entries)
            {
                if (!string.Equals(entry.kind, "ground", StringComparison.OrdinalIgnoreCase))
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
            Debug.Log($"[GroundSurfacePrefabBuilder] built {built} ground prefab(s).");
        }

        /// <summary>Called by the Unity CLI: <c>-executeMethod NpcDemo.Editor.SceneBuild.GroundSurfacePrefabBuilder.BuildCli</c>.</summary>
        public static void BuildCli()
        {
            Build();
        }

        /// <summary>Applies the entry's tint and smoothness to <paramref name="mat"/>.</summary>
        public static void ApplyMaterialSettings(Material mat, GalleryEntry entry)
        {
            var tint = entry.TintColor();
            mat.SetColor("_BaseColor", tint);
            mat.SetColor("_Color", tint);
            if (entry.HasSmoothness)
                mat.SetFloat("_Smoothness", entry.smoothness);
        }

        /// <summary>Re-applies the entry's data to its existing material asset, keeping the asset and its GUID.</summary>
        public static void RebuildMaterial(GalleryEntry entry)
        {
            var matPath = MaterialPath(entry);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath)
                      ?? throw new FileNotFoundException($"GroundSurfacePrefabBuilder: no material for '{entry.id}' at '{matPath}'");
            ApplyMaterialSettings(mat, entry);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Called by the Unity CLI: <c>-executeMethod NpcDemo.Editor.SceneBuild.GroundSurfacePrefabBuilder.RebuildMaterialCli -groundId leafy_grass</c>.
        /// Rebuilds only that tile's material from the gallery data.
        /// </summary>
        public static void RebuildMaterialCli()
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-groundId");
            if (at < 0 || at + 1 >= args.Length)
                throw new ArgumentException("RebuildMaterialCli: pass -groundId <id>");
            var id = args[at + 1];
            var entry = GalleryData.Load(GalleryData.GalleryDataPath).entries
                .FirstOrDefault(e => e.id == id && string.Equals(e.kind, "ground", StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"RebuildMaterialCli: no ground entry '{id}' in the gallery data");
            RebuildMaterial(entry);
            Debug.Log($"[GroundSurfacePrefabBuilder] rebuilt the material of '{id}'.");
        }

        // --- private ---

        static void BuildOne(GalleryEntry entry)
        {
            var prefabPath = entry.path;
            var dir = Path.GetDirectoryName(prefabPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var mat = CreateMaterial(entry);
            var matPath = Path.Combine(dir, $"{entry.id}_mat.asset");
            AssetDatabase.CreateAsset(mat, matPath.Replace('\\', '/'));

            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = entry.id;
            plane.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(matPath.Replace('\\', '/'));

            PrefabUtility.SaveAsPrefabAsset(plane, prefabPath);
            UnityEngine.Object.DestroyImmediate(plane);
        }

        static string MaterialPath(GalleryEntry entry) =>
            Path.Combine(Path.GetDirectoryName(entry.path), $"{entry.id}_mat.asset").Replace('\\', '/');

        static Material CreateMaterial(GalleryEntry entry)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = entry.id };

            var dir = Path.GetDirectoryName(entry.path).Replace('\\', '/');
            var albedo = FindTexture(dir, entry.id, "_diff_2k", MapKind.Color);
            if (albedo != null)
                mat.SetTexture("_BaseMap", albedo);

            var normal = FindTexture(dir, entry.id, "_nor_gl_2k", MapKind.Normal);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            ApplyMaterialSettings(mat, entry);
            return mat;
        }

        /// <summary>Finds the map and imports it with the settings its kind needs (sRGB colour, linear normal map).</summary>
        static Texture2D FindTexture(string dir, string id, string suffix, MapKind kind)
        {
            var path = $"{dir}/{id}{suffix}.jpg";
            if (!File.Exists(path))
            {
                var candidates = Directory.GetFiles(dir, $"*{suffix}.jpg");
                if (candidates.Length == 0)
                    return null;
                path = candidates[0].Replace('\\', '/');
            }
            return MaterialTextureImport.Configure(path, kind);
        }
    }
}
