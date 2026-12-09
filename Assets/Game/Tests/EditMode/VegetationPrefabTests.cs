using System.Collections.Generic;
using System.IO;
using System.Linq;
using NpcDemo.Editor;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// A6.8b fix: every vegetation prefab is built from its own FBX meshes (no primitives), with a LODGroup,
    /// URP Lit materials bound per slot, working alpha cutout where an alpha map exists, and a rebuild that
    /// keeps GUIDs and content.
    /// </summary>
    public class VegetationPrefabTests
    {
        const float GroundTolerance = 0.05f;
        const float MinHeight = 0.1f, MaxHeight = 4f, UprightFactor = 0.5f;
        const float AlphaLow = 0.1f, AlphaHigh = 0.9f, MinVaryingShare = 0.02f;
        const int CullBack = 2, CullOff = 0, MaskSamples = 64, PixelTolerance = 1;
        static readonly string[] Ids = { "quiver_tree_01", "quiver_tree_02", "shrub_01", "shrub_02" };

        static GalleryEntry Entry(string id) =>
            GalleryData.Load(GalleryData.GalleryDataPath).entries.First(e => e.id == id);
        static string Folder(string id) => Path.GetDirectoryName(Entry(id).path).Replace('\\', '/');
        static GameObject Prefab(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(Entry(id).path);
        static bool IsTrunk(Material m) => m.name.Contains("trunk");
        static bool HasAlphaSource(string id) => Directory.GetFiles(Folder(id), "*_alpha_2k.jpg").Length > 0;

        static IEnumerable<Material> Materials(string id) =>
            Prefab(id).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                .Where(m => m != null).Distinct();

        static Texture2D Tex(Material m, string prop) => m.GetTexture(prop) as Texture2D;

        /// <summary>Triangles of each LOD level, summed over that level's renderers.</summary>
        static int[] LodTriangles(string id)
        {
            var lods = Prefab(id).GetComponent<LODGroup>().GetLODs();
            return lods.Select(l => l.renderers.Sum(r =>
                r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3)).ToArray();
        }

        static Color32[] Decode(string assetPath)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(assetPath));
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            return px;
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Has_At_Least_Two_Lods(string id)
        {
            var group = Prefab(id).GetComponent<LODGroup>();
            Assert.That(group, Is.Not.Null, $"{id} needs a LODGroup");
            Assert.That(group.lodCount, Is.GreaterThanOrEqualTo(2));
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Meshes_Come_From_The_Assets_Own_Folder_And_Are_Not_Primitives(string id)
        {
            var renderers = Prefab(id).GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (var r in renderers)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh, Is.Not.Null, $"{id}/{r.name} has no mesh");
                var path = AssetDatabase.GetAssetPath(mesh);
                Assert.That(path, Does.StartWith(Folder(id) + "/"), $"{id}/{r.name} mesh from '{path}'");
                Assert.That(mesh.vertexCount, Is.GreaterThan(24), $"{id}/{r.name} looks like a primitive");
            }
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Triangles_Fall_From_Lod_To_Lod(string id)
        {
            var tris = LodTriangles(id);
            for (var i = 1; i < tris.Length; i++)
                Assert.That(tris[i], Is.LessThan(tris[i - 1]), $"{id} LOD{i} must have fewer triangles: {string.Join(",", tris)}");
            Assert.That(tris[0], Is.LessThanOrEqualTo(EnvironmentImportCheck.TriangleBudgets[AssetKind.Vegetation]));
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Last_Lod_Is_Culled_Below_A_Screen_Height(string id)
        {
            var lods = Prefab(id).GetComponent<LODGroup>().GetLODs();
            Assert.That(lods[lods.Length - 1].screenRelativeTransitionHeight, Is.GreaterThan(0f), "cull height must be set");
            for (var i = 1; i < lods.Length; i++)
                Assert.That(lods[i].screenRelativeTransitionHeight, Is.LessThan(lods[i - 1].screenRelativeTransitionHeight));
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Stands_On_The_Ground_At_Real_World_Size(string id)
        {
            var go = Prefab(id);
            Assert.That(GalleryRowLayout.TryGetBounds(go, out var b), Is.True);
            var lod0 = go.GetComponent<LODGroup>().GetLODs()[0].renderers[0].bounds;
            Assert.That(lod0.min.y, Is.InRange(-GroundTolerance, GroundTolerance), $"{id} must stand on y=0");
            Assert.That(lod0.size.y, Is.InRange(MinHeight, MaxHeight), $"{id} height {lod0.size.y} m");
            Assert.That(lod0.size.y, Is.GreaterThan(UprightFactor * Mathf.Max(lod0.size.x, lod0.size.z)),
                $"{id} looks like it lies on its side");
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Every_Material_Has_A_Base_Map(string id)
        {
            foreach (var m in Materials(id))
                Assert.That(Tex(m, "_BaseMap"), Is.Not.Null, $"{id}/{m.name} has no base map");
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Materials_With_An_Alpha_Source_Are_Clipped_With_Varying_Alpha(string id)
        {
            if (!HasAlphaSource(id)) Assert.Pass($"{id} ships no alpha map");
            foreach (var m in Materials(id).Where(m => !IsTrunk(m)))
            {
                Assert.That(m.GetFloat("_AlphaClip"), Is.EqualTo(1f), $"{m.name} must use alpha clip");
                Assert.That(m.IsKeywordEnabled("_ALPHATEST_ON"), Is.True, $"{m.name} needs _ALPHATEST_ON");
                AssertAlphaVaries(m);
            }
        }

        static void AssertAlphaVaries(Material m)
        {
            var px = Decode(AssetDatabase.GetAssetPath(Tex(m, "_BaseMap")));
            var low = px.Count(p => p.a / 255f < AlphaLow);
            var high = px.Count(p => p.a / 255f > AlphaHigh);
            Assert.That(low / (float)px.Length, Is.GreaterThan(MinVaryingShare), $"{m.name} base map has no transparent area");
            Assert.That(high / (float)px.Length, Is.GreaterThan(MinVaryingShare), $"{m.name} base map has no opaque area");
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Clip_Is_Only_On_Where_The_Base_Map_Alpha_Can_Cut(string id)
        {
            foreach (var m in Materials(id))
            {
                if (IsTrunk(m)) Assert.That(m.GetFloat("_AlphaClip"), Is.EqualTo(0f), $"{m.name} must be opaque");
                if (m.GetFloat("_AlphaClip") > 0f) AssertAlphaVaries(m);
            }
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Leaves_Are_Two_Sided_And_Trunks_Are_Not(string id)
        {
            foreach (var m in Materials(id))
                Assert.That(m.GetFloat("_Cull"), Is.EqualTo(IsTrunk(m) ? CullBack : CullOff), $"{id}/{m.name} cull mode");
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Normal_Maps_Are_Imported_As_Normal_Maps(string id)
        {
            foreach (var m in Materials(id).Where(m => Tex(m, "_BumpMap") != null))
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(Tex(m, "_BumpMap")));
                Assert.That(imp.textureType, Is.EqualTo(TextureImporterType.NormalMap), $"{m.name} normal map import");
                Assert.That(m.IsKeywordEnabled("_NORMALMAP"), Is.True);
            }
        }

        [Test]
        public void Quiver_Tree_01_Leaf_Does_Not_Borrow_The_Trunks_Normal_Map()
        {
            var leaf = Materials("quiver_tree_01").First(m => !IsTrunk(m));
            Assert.That(Tex(leaf, "_BumpMap"), Is.Null, "no leaf normal map ships locally; the trunk's must not be reused");
        }

        [Test, TestCaseSource(nameof(Ids))]
        public void Arm_Maps_Are_Repacked_To_URP_Mask_Layout(string id)
        {
            var any = false;
            foreach (var m in Materials(id).Where(m => File.Exists($"{Folder(id)}/{m.name}_arm_2k.jpg")))
            {
                any = true;
                var mask = Tex(m, "_MetallicGlossMap");
                Assert.That(mask, Is.Not.Null, $"{m.name} must bind the repacked mask as metallic/smoothness map");
                Assert.That(Tex(m, "_OcclusionMap"), Is.SameAs(mask), $"{m.name} occlusion reads G of the same mask");
                AssertMaskMatchesArm(AssetDatabase.GetAssetPath(mask), $"{Folder(id)}/{m.name}_arm_2k.jpg");
            }
            Assert.That(any, Is.True, $"{id} has an arm map to bind");
        }

        static void AssertMaskMatchesArm(string maskPath, string armPath)
        {
            var mask = Decode(maskPath);
            var arm = Decode(armPath);
            Assert.That(mask.Length, Is.EqualTo(arm.Length));
            for (var i = 0; i < MaskSamples; i++)
            {
                var k = (int)((long)i * (mask.Length - 1) / (MaskSamples - 1));
                Assert.That(mask[k].r, Is.EqualTo(arm[k].b).Within(PixelTolerance), "R = metallic (arm B)");
                Assert.That(mask[k].g, Is.EqualTo(arm[k].r).Within(PixelTolerance), "G = occlusion (arm R)");
                Assert.That(mask[k].a, Is.EqualTo(255 - arm[k].g).Within(PixelTolerance), "A = smoothness (1 - arm G)");
            }
        }

        [Test, Explicit("slow: runs only in check.ps1 -Full"), Category("Slow")]
        public void Rebuild_Overwrites_Existing_Assets()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder("shrub_01")}/shrub_01.mat");
            Assert.That(mat, Is.Not.Null, "per-slot material asset");
            var cutoff = mat.GetFloat("_Cutoff");
            mat.SetFloat("_Cutoff", 0.95f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            VegetationPrefabBuilder.Build();
            Assert.That(AssetDatabase.LoadAssetAtPath<Material>($"{Folder("shrub_01")}/shrub_01.mat").GetFloat("_Cutoff"),
                Is.EqualTo(cutoff), "Build() must rebuild existing assets, not skip them");
        }

        [Test, Explicit("slow: runs only in check.ps1 -Full"), Category("Slow")]
        public void Rebuild_Keeps_Guids_And_Content()
        {
            var before = Snapshot();
            VegetationPrefabBuilder.Build();
            var after = Snapshot();
            Assert.That(after.Keys, Is.EquivalentTo(before.Keys), "a rebuild must not add or drop assets");
            foreach (var kv in before)
            {
                Assert.That(after[kv.Key].guid, Is.EqualTo(kv.Value.guid), $"{kv.Key} GUID changed");
                Assert.That(after[kv.Key].bytes, Is.EqualTo(kv.Value.bytes), $"{kv.Key} content changed");
            }
        }

        static Dictionary<string, (string guid, byte[] bytes)> Snapshot()
        {
            var snap = new Dictionary<string, (string, byte[])>();
            foreach (var id in Ids)
                foreach (var path in Directory.GetFiles(Folder(id))
                             .Where(p => p.EndsWith(".prefab") || p.EndsWith(".mat") || p.EndsWith(".png"))
                             .Select(p => p.Replace('\\', '/')))
                    snap[path] = (AssetDatabase.AssetPathToGUID(path), File.ReadAllBytes(path));
            return snap;
        }
    }
}
