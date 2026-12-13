using System.Collections.Generic;
using System.IO;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// U3: every renderer material of every modular and character asset in art_gallery.json is a URP Lit
    /// material asset under Assets/Art whose textures come from the asset's own materials.json.
    /// </summary>
    public class ArtMaterialsTests
    {
        const string ArtRoot = "Assets/Art/";
        const string LitShader = "Universal Render Pipeline/Lit";

        static IEnumerable<GalleryEntry> ArtEntries() =>
            GalleryData.Load(GalleryData.GalleryDataPath).entries.Where(e =>
                e.kind == "modular" || e.kind == "character");

        static JObject SlotsOf(GalleryEntry entry)
        {
            var json = Path.Combine(Path.GetDirectoryName(entry.path) ?? "", "materials.json");
            Assert.That(File.Exists(json), $"{entry.id}: materials.json missing at {json}");
            return (JObject)JObject.Parse(File.ReadAllText(json))["slots"];
        }

        static bool IsGlass(JObject slots, string slot) =>
            slots[slot]?["scalars"]?.Value<float?>("transmission") > 0f;

        static IEnumerable<Material> RendererMaterials(GalleryEntry entry)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(entry.path);
            Assert.That(go, Is.Not.Null, $"{entry.id}: model not found at {entry.path}");
            return go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials);
        }

        [Test]
        public void Every_Renderer_Material_Is_A_Urp_Lit_Asset_With_A_Base_Map()
        {
            foreach (var entry in ArtEntries())
            {
                var slots = SlotsOf(entry);
                foreach (var mat in RendererMaterials(entry))
                {
                    Assert.That(mat, Is.Not.Null, $"{entry.id}: renderer has an empty material slot");
                    var path = AssetDatabase.GetAssetPath(mat);
                    Assert.That(path, Does.StartWith(ArtRoot).And.EndWith(".mat"),
                        $"{entry.id}/{mat.name}: material is not an asset under {ArtRoot} ({path})");
                    Assert.That(mat.shader.name, Is.EqualTo(LitShader), $"{entry.id}/{mat.name}: shader");
                    if (IsGlass(slots, mat.name)) continue;
                    var baseMap = mat.GetTexture("_BaseMap");
                    var texPath = baseMap == null ? "" : AssetDatabase.GetAssetPath(baseMap);
                    Assert.That(texPath, Does.StartWith(ArtRoot), $"{entry.id}/{mat.name}: _BaseMap");
                    Assert.That(File.Exists(texPath), $"{entry.id}/{mat.name}: {texPath} does not exist");
                }
            }
        }

        [Test]
        public void Normal_Maps_Are_Bound_Where_Materials_Json_Lists_One()
        {
            foreach (var entry in ArtEntries())
            {
                var slots = SlotsOf(entry);
                foreach (var mat in RendererMaterials(entry).Where(m => m != null))
                {
                    if (slots[mat.name]?["maps"]?["normal"] == null) continue;
                    Assert.That(mat.GetTexture("_BumpMap"), Is.Not.Null, $"{entry.id}/{mat.name}: _BumpMap");
                    Assert.That(mat.IsKeywordEnabled("_NORMALMAP"), $"{entry.id}/{mat.name}: _NORMALMAP");
                }
            }
        }
        [Test]
        public void Mask_Maps_Are_Bound_Linear_Where_Roughness_Or_Arm_Is_Listed()
        {
            foreach (var entry in ArtEntries())
            {
                var slots = SlotsOf(entry);
                foreach (var mat in RendererMaterials(entry).Where(m => m != null))
                {
                    var maps = slots[mat.name]?["maps"];
                    bool arm = maps?["arm"] != null;
                    if (!arm && maps?["roughness"] == null) continue;
                    var mask = mat.GetTexture("_MetallicGlossMap");
                    Assert.That(mask, Is.Not.Null, $"{entry.id}/{mat.name}: _MetallicGlossMap");
                    Assert.That(mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), $"{entry.id}/{mat.name}: keyword");
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mask));
                    Assert.That(importer.sRGBTexture, Is.False, $"{entry.id}/{mat.name}: mask must be linear");
                    Assert.That(mat.GetTexture("_OcclusionMap") != null, Is.EqualTo(arm), $"{entry.id}/{mat.name}: occlusion");
                    Assert.That(mat.GetFloat("_Smoothness"), Is.EqualTo(1f), $"{entry.id}/{mat.name}: smoothness multiplier");
                }
            }
        }

        [Test]
        public void Alpha_Maps_Become_Two_Sided_Cutout_And_Skin_And_Clothes_Stay_Opaque()
        {
            var lira = ArtEntries().First(e => e.id == "lira_fence");
            var mats = RendererMaterials(lira).Where(m => m != null).Distinct().ToDictionary(m => m.name);
            foreach (var hair in new[] { "Human.bob01", "Human.eyebrow001", "Human.eyelashes01" })
            {
                Assert.That(mats[hair].GetFloat("_AlphaClip"), Is.EqualTo(1f), $"{hair}: alpha clip");
                Assert.That(mats[hair].GetFloat("_Cull"), Is.EqualTo(0f), $"{hair}: two-sided");
                Assert.That(mats[hair].GetFloat("_Cutoff"), Is.InRange(0.2f, 0.6f), $"{hair}: cutoff");
            }
            foreach (var opaque in new[] { "Human.body", "Human.elvs_hooded_sweat_jacket1", "Human.maciekg_leather_boots" })
                Assert.That(mats[opaque].GetFloat("_AlphaClip"), Is.EqualTo(0f), $"{opaque}: must stay opaque");
        }

        [Test]
        public void Transmission_Makes_A_Transparent_Material()
        {
            var mat = new Material(LitMaterialWriter.FindShader());
            LitMaterialWriter.Apply(mat, new LitMaterialInputs { Surface = SurfaceKind.Glass, BaseColor = new Color(1, 1, 1, 0.2f) });

            Assert.That(mat.GetFloat("_Surface"), Is.EqualTo(1f));
            Assert.That(mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), Is.True);
            Assert.That(mat.renderQueue, Is.EqualTo(3000));
            Object.DestroyImmediate(mat);
        }

        [Test, Explicit("slow: runs only in check.ps1 -Full"), Category("Slow")]
        public void A_Second_Build_Leaves_Every_File_Unchanged()
        {
            var dirs = RebuildSample();
            var manifests = dirs.Select(d => d + "/" + MaterialsManifest.FileName).Where(File.Exists).ToList();
            Assert.That(manifests, Is.Not.Empty);
            AssetMaterialBuilder.Build(manifests);
            var first = Snapshot(dirs);

            AssetMaterialBuilder.Build(manifests);

            var second = Snapshot(dirs);
            var changed = second.Where(kv => !first.TryGetValue(kv.Key, out var h) || h != kv.Value).Select(kv => kv.Key);
            Assert.That(changed, Is.Empty, "files changed by the second build");
        }

        [Test]
        public void A_Slot_Without_A_Match_Fails_Loudly()
        {
            var dir = "Assets/Art/Modular/mkv_wall_plaster_straight";
            var manifest = Path.Combine(dir, MaterialsManifest.FileName);
            Assert.Throws<FileNotFoundException>(() => MaterialsManifest.Load(Path.Combine(dir, "nope.json")));
            Assert.That(MaterialsManifest.Load(manifest).Find("not_a_slot"), Is.Null);
        }

        const int ModularRebuildSample = 10;

        /// <summary>Every asset folder but only the first modular pieces: the whole kit (127) takes about 4 minutes per build.</summary>
        static List<string> RebuildSample()
        {
            var entries = ArtEntries().ToList();
            return entries.Where(e => e.kind != "modular")
                .Concat(entries.Where(e => e.kind == "modular").Take(ModularRebuildSample))
                .Select(e => Path.GetDirectoryName(e.path).Replace('\\', '/')).Distinct().ToList();
        }

        static Dictionary<string, string> Snapshot(IEnumerable<string> dirs) =>
            dirs.SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories))
                .Distinct().OrderBy(f => f, System.StringComparer.Ordinal)
                .ToDictionary(f => f, f => System.Convert.ToBase64String(
                    System.Security.Cryptography.SHA1.Create().ComputeHash(File.ReadAllBytes(f))));
    }
}
