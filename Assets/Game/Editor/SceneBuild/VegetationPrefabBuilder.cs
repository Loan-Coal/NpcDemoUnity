using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Rebuilds the prefab of every vegetation entry in <see cref="GalleryData.GalleryDataPath"/> from the plant's
    /// own meshes: <c>&lt;id&gt;_lods.fbx</c> (made from the Poly Haven FBX by <c>scripts/make_vegetation_lods.py</c>)
    /// holds <c>&lt;id&gt;_LOD0..n</c>, one LODGroup child each, with one URP Lit material per FBX slot
    /// (<see cref="VegetationMaterialBuilder"/>). Settings come from <see cref="VegetationBuildConfig"/>.
    /// Prefab and material assets are overwritten in place, so GUIDs and content stay stable (D-013).
    /// </summary>
    public static class VegetationPrefabBuilder
    {
        /// <summary>Rebuilds every vegetation prefab (existing ones too) from the config and the FBX meshes.</summary>
        [MenuItem("NpcDemo/Build/Vegetation Prefabs")]
        public static void Build()
        {
            var config = VegetationBuildConfig.Load();
            var entries = GalleryData.Load(GalleryData.GalleryDataPath).entries.Where(e =>
                string.Equals(e.kind, "vegetation", StringComparison.OrdinalIgnoreCase) &&
                e.path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var entry in entries)
            {
                var plant = config.Find(entry.id)
                    ?? throw new InvalidOperationException($"no entry for '{entry.id}' in {VegetationBuildConfig.ConfigPath}");
                BuildOne(entry, plant, config);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VegetationPrefabBuilder] built {entries.Count} vegetation prefab(s).");
        }

        /// <summary>Called by the Unity CLI: <c>-executeMethod NpcDemo.Editor.SceneBuild.VegetationPrefabBuilder.BuildCli</c>.</summary>
        public static void BuildCli() => Build();

        static void BuildOne(GalleryEntry entry, VegetationPlant plant, VegetationBuildConfig config)
        {
            var folder = Path.GetDirectoryName(entry.path).Replace(Path.DirectorySeparatorChar, '/');
            var fbx = $"{folder}/{entry.id}_lods.fbx";
            if (!File.Exists(fbx))
                throw new FileNotFoundException($"'{fbx}' missing: run scripts/make_vegetation_lods.py in Blender");
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);

            var root = new GameObject(entry.id);
            try
            {
                var lods = new LOD[plant.lodTriangles.Length];
                for (var i = 0; i < lods.Length; i++)
                {
                    var renderer = AddLod(root, model, $"{entry.id}_LOD{i}", folder);
                    lods[i] = new LOD(config.lodScreenHeights[i], new Renderer[] { renderer });
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, entry.path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Adds a child using the FBX mesh <paramref name="meshName"/>; its slots follow the FBX's material names.</summary>
        static Renderer AddLod(GameObject root, GameObject model, string meshName, string folder)
        {
            var source = model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == meshName)
                ?? throw new InvalidOperationException($"mesh '{meshName}' not found in the {folder} LOD FBX");
            var child = new GameObject(meshName.Substring(meshName.LastIndexOf('_') + 1));
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.GetComponent<Renderer>().sharedMaterials
                .Select(m => VegetationMaterialBuilder.Build(folder, m.name)).ToArray();
            return renderer;
        }
    }
}
