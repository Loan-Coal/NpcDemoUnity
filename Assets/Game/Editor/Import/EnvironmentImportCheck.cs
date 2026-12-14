using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NpcDemo.Editor
{
    /// <summary>Asset kind for triangle-budget enforcement; maps to art-bible budgets.</summary>
    public enum AssetKind { Modular, Prop, Ground, Vegetation }

    /// <summary>Outcome of EnvironmentImportCheck.Check().</summary>
    public sealed class EnvironmentCheckResult
    {
        public bool Ok;
        public int Triangles;
        public List<string> Errors = new List<string>();
    }

    /// <summary>
    /// Validates an environment FBX in Assets/Art/{Modular,Props,Ground,Vegetation}/: metres,
    /// applied transforms, UV0, triangle budget (ART_BIBLE), named material slots, manifest row.
    /// Does not mutate import settings.
    /// </summary>
    public static class EnvironmentImportCheck
    {
        public const string ModularRoot    = "Assets/Art/Modular";
        public const string PropsRoot      = "Assets/Art/Props";
        public const string GroundRoot     = "Assets/Art/Ground";
        public const string VegetationRoot = "Assets/Art/Vegetation";
        public const string ManifestPath   = "docs/ASSET_MANIFEST.md";

        /// <summary>Triangle budgets per kind (from ART_BIBLE §budgets).</summary>
        public static readonly Dictionary<AssetKind, int> TriangleBudgets =
            new Dictionary<AssetKind, int>
            {
                { AssetKind.Modular,   22_000  },   // "as lean as possible"; the largest tiled roof is 20,928
                { AssetKind.Prop,      10_000  },   // ≤ 10k hero prop (small props ≤ 2k advisory)
                { AssetKind.Ground,     5_000  },
                { AssetKind.Vegetation, 5_000  },
            };

        /// <summary>
        /// Runs the full environment import check on <paramref name="assetPath"/>.
        /// Fails immediately if the manifest row is missing; otherwise checks all mesh properties.
        /// </summary>
        public static EnvironmentCheckResult Check(string assetPath, AssetKind kind)
        {
            var result = new EnvironmentCheckResult();

            // 1. Manifest row — must exist before anything else is validated
            if (!ManifestContains(assetPath))
            {
                result.Errors.Add(
                    $"no manifest row for '{assetPath}' in {ManifestPath}");
                result.Ok = false;
                return result;
            }

            // 2. Load the prefab/model root
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null)
            {
                result.Errors.Add($"no GameObject loaded from '{assetPath}'");
                result.Ok = false;
                return result;
            }

            // 3. Applied transforms — root scale must be (1, 1, 1) ± 1 % (metres)
            var s = go.transform.localScale;
            if (Math.Abs(s.x - 1f) > 0.01f || Math.Abs(s.y - 1f) > 0.01f || Math.Abs(s.z - 1f) > 0.01f)
                result.Errors.Add(
                    $"root scale {s} is not (1,1,1); apply transform before export (metres expected)");

            // 4. UV0 and triangle count
            var meshFilters = go.GetComponentsInChildren<MeshFilter>(true);
            if (meshFilters.Length == 0)
                result.Errors.Add("no MeshFilter found; asset may be an empty container");

            foreach (var mf in meshFilters)
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                    result.Errors.Add($"mesh '{mesh.name}' has no UV0 channel");
            }
            result.Triangles = CountTriangles(go, kind);

            // 5. Triangle budget
            var budget = TriangleBudgets[kind];
            if (result.Triangles > budget)
                result.Errors.Add(
                    $"triangle count {result.Triangles} exceeds {kind} budget {budget}");

            // 6. Named material slots
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var mat in r.sharedMaterials)
                    if (mat == null || string.IsNullOrWhiteSpace(mat.name))
                        result.Errors.Add($"renderer '{r.name}' has an unnamed or null material slot");

            result.Ok = result.Errors.Count == 0;
            return result;
        }

        /// <summary>Triangles counted against the budget; for Vegetation with LODs, only the *_LOD0 meshes.</summary>
        public static int CountTriangles(GameObject go, AssetKind kind)
        {
            var meshes = go.GetComponentsInChildren<MeshFilter>(true).Where(mf => mf.sharedMesh != null).ToList();
            if (kind == AssetKind.Vegetation)
            {
                var lod0 = meshes.Where(mf => mf.name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase)
                                           || mf.sharedMesh.name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase)).ToList();
                if (lod0.Count > 0) meshes = lod0;
            }
            return meshes.Sum(mf => mf.sharedMesh.triangles.Length / 3);
        }

        // --- helpers ---

        static bool ManifestContains(string assetPath)
        {
            if (!File.Exists(ManifestPath)) return false;
            return File.ReadAllText(ManifestPath).Contains(assetPath);
        }
    }

    /// <summary>
    /// Logs import-check results for every FBX arriving under Assets/Art/{Modular,Props,Ground,Vegetation}/.
    /// </summary>
    public sealed class EnvironmentAssetPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(
            string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                if (!TryGetKind(path, out var kind)) continue;

                var result = EnvironmentImportCheck.Check(path, kind);
                if (!result.Ok)
                    foreach (var err in result.Errors)
                        Debug.LogWarning($"[EnvironmentImportCheck] {path}: {err}");
                else
                    Debug.Log($"[EnvironmentImportCheck] {path}: OK ({result.Triangles} tris)");
            }
        }

        static bool TryGetKind(string path, out AssetKind kind)
        {
            if (path.StartsWith(EnvironmentImportCheck.ModularRoot))
                { kind = AssetKind.Modular;    return true; }
            if (path.StartsWith(EnvironmentImportCheck.PropsRoot))
                { kind = AssetKind.Prop;       return true; }
            if (path.StartsWith(EnvironmentImportCheck.GroundRoot))
                { kind = AssetKind.Ground;     return true; }
            if (path.StartsWith(EnvironmentImportCheck.VegetationRoot))
                { kind = AssetKind.Vegetation; return true; }
            kind = default;
            return false;
        }
    }
}
