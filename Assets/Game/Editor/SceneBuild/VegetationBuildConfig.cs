using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>One plant in <c>vegetation_build.json</c>: which FBX variant it uses and its LOD triangle targets.</summary>
    [Serializable]
    public sealed class VegetationPlant
    {
        public string id;
        public string sourceObject;
        public int[] lodTriangles;
    }

    /// <summary>
    /// <c>vegetation_build.json</c>: the data behind the vegetation prefabs. Shared by
    /// <c>scripts/make_vegetation_lods.py</c> (Blender, derives the LOD meshes) and
    /// <see cref="VegetationPrefabBuilder"/> (Unity, builds the prefabs).
    /// </summary>
    [Serializable]
    public sealed class VegetationBuildConfig
    {
        public const string ConfigPath = "Assets/Game/Data/vegetation_build.json";

        /// <summary>Per LOD, the screen-relative height below which the next level takes over; the last one culls.</summary>
        public float[] lodScreenHeights;
        public VegetationPlant[] plants;

        /// <summary>Loads and validates the config at <paramref name="path"/>.</summary>
        public static VegetationBuildConfig Load(string path = ConfigPath)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"vegetation build config not found at '{path}'");
            var cfg = JsonUtility.FromJson<VegetationBuildConfig>(File.ReadAllText(path));
            if (cfg?.plants == null || cfg.plants.Length == 0)
                throw new InvalidOperationException($"'{path}' declares no plants");
            foreach (var p in cfg.plants)
                if (p.lodTriangles == null || p.lodTriangles.Length != cfg.lodScreenHeights?.Length)
                    throw new InvalidOperationException($"plant '{p.id}': lodTriangles must match lodScreenHeights in length");
            return cfg;
        }

        /// <summary>The plant with <paramref name="id"/>, or null.</summary>
        public VegetationPlant Find(string id) => plants.FirstOrDefault(p => p.id == id);
    }
}
