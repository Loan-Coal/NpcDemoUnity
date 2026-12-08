using System;
using System.IO;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// A6.8a follow-up: a ground tile's tint and smoothness come from art_gallery.json and reach its material;
    /// leafy_grass is matte so its normal map does not draw thin white specular lines around the leaves.
    /// </summary>
    public class GroundTileMaterialTests
    {
        const string GrassId = "leafy_grass";
        const string SiblingMaterialPath = "Assets/Art/Ground/dirt_floor/dirt_floor_mat.asset";

        /// <summary>Evidence: renders at smoothness 0.5 show the lines, at 0.2 and below they are gone.</summary>
        const float MaxLeafLitterSmoothness = 0.2f;

        const float ColourTolerance = 0.002f;

        static GalleryEntry Grass() =>
            GalleryData.Load(GalleryData.GalleryDataPath).entries.Single(e => e.id == GrassId);

        // ── tint data ─────────────────────────────────────────────────────────

        [Test]
        public void Entry_Without_Tint_Is_White_And_Without_Smoothness_Is_Unspecified()
        {
            var plain = GalleryData.Load(GalleryData.GalleryDataPath).entries.First(e => e.id == "dirt_floor");

            Assert.That(plain.TintColor(), Is.EqualTo(Color.white));
            Assert.That(plain.HasSmoothness, Is.False);
        }

        [Test]
        public void Grass_Entry_Declares_A_Green_Biased_Tint()
        {
            var tint = Grass().TintColor();

            Assert.That(tint.g, Is.GreaterThan(tint.r), "the tint must pull the leaf litter towards green");
            Assert.That(tint.g, Is.GreaterThan(tint.b));
        }

        [TestCase("[1.2,0.9,0.8]")]
        [TestCase("[0.8,-0.1,0.8]")]
        [TestCase("[0.8,0.9]")]
        [TestCase("[]")]
        public void Bad_Tint_Fails_With_A_Clear_Message(string tintJson)
        {
            var path = WriteGallery($"\"tint\": {tintJson},");
            try
            {
                var ex = Assert.Throws<InvalidOperationException>(() => GalleryData.Load(path));
                Assert.That(ex.Message, Does.Contain("bad_tile").And.Contain("tint"));
            }
            finally { File.Delete(path); }
        }

        [Test]
        public void Bad_Smoothness_Fails_With_A_Clear_Message()
        {
            var path = WriteGallery("\"smoothness\": 1.5,");
            try
            {
                var ex = Assert.Throws<InvalidOperationException>(() => GalleryData.Load(path));
                Assert.That(ex.Message, Does.Contain("bad_tile").And.Contain("smoothness"));
            }
            finally { File.Delete(path); }
        }

        static string WriteGallery(string extraFields)
        {
            var path = Path.Combine(Path.GetTempPath(), $"gallery_{Guid.NewGuid():N}.json");
            File.WriteAllText(path, "{\"entries\":[{\"id\":\"bad_tile\",\"kind\":\"ground\"," + extraFields +
                                    "\"path\":\"Assets/x.prefab\",\"source\":\"s\",\"route\":\"cc0\",\"licence\":\"CC0\"}]}");
            return path;
        }

        // ── data reaches the material ─────────────────────────────────────────

        [Test]
        public void ApplyMaterialSettings_Sets_Tint_And_Smoothness_From_The_Entry()
        {
            var entry = new GalleryEntry { id = "t", tint = new[] { 0.5f, 0.6f, 0.7f }, smoothness = 0.1f };
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                GroundSurfacePrefabBuilder.ApplyMaterialSettings(mat, entry);

                Assert.That(mat.GetColor("_BaseColor").r, Is.EqualTo(0.5f).Within(ColourTolerance));
                Assert.That(mat.GetColor("_BaseColor").g, Is.EqualTo(0.6f).Within(ColourTolerance));
                Assert.That(mat.GetColor("_BaseColor").b, Is.EqualTo(0.7f).Within(ColourTolerance));
                Assert.That(mat.GetFloat("_Smoothness"), Is.EqualTo(0.1f).Within(ColourTolerance));
            }
            finally { UnityEngine.Object.DestroyImmediate(mat); }
        }

        [Test]
        public void ApplyMaterialSettings_Without_Data_Leaves_The_Material_Alone()
        {
            var entry = new GalleryEntry { id = "t" };
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var smoothness = mat.GetFloat("_Smoothness");
            try
            {
                GroundSurfacePrefabBuilder.ApplyMaterialSettings(mat, entry);

                Assert.That(mat.GetColor("_BaseColor"), Is.EqualTo(Color.white));
                Assert.That(mat.GetFloat("_Smoothness"), Is.EqualTo(smoothness));
            }
            finally { UnityEngine.Object.DestroyImmediate(mat); }
        }

        [Test]
        public void Grass_Material_On_Disk_Carries_The_Tint_From_Data_And_Is_Matte()
        {
            var entry = Grass();
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Ground/{GrassId}/{GrassId}_mat.asset");
            Assert.That(mat, Is.Not.Null);

            var colour = mat.GetColor("_BaseColor");
            Assert.That(colour.r, Is.EqualTo(entry.TintColor().r).Within(ColourTolerance));
            Assert.That(colour.g, Is.EqualTo(entry.TintColor().g).Within(ColourTolerance));
            Assert.That(colour.b, Is.EqualTo(entry.TintColor().b).Within(ColourTolerance));
            Assert.That(entry.smoothness, Is.LessThanOrEqualTo(MaxLeafLitterSmoothness));
            Assert.That(mat.GetFloat("_Smoothness"), Is.LessThanOrEqualTo(MaxLeafLitterSmoothness),
                "a glossy leaf-litter tile draws white specular lines on its normal-map edges");
        }

        // ── supported rebuild ─────────────────────────────────────────────────

        [Test]
        public void RebuildMaterial_Keeps_The_Guid_And_Does_Not_Touch_A_Sibling()
        {
            var entry = Grass();
            var matPath = $"Assets/Art/Ground/{GrassId}/{GrassId}_mat.asset";
            var guid = AssetDatabase.AssetPathToGUID(matPath);
            var siblingBefore = File.ReadAllBytes(SiblingMaterialPath);

            GroundSurfacePrefabBuilder.RebuildMaterial(entry);

            Assert.That(AssetDatabase.AssetPathToGUID(matPath), Is.EqualTo(guid));
            Assert.That(File.ReadAllBytes(SiblingMaterialPath), Is.EqualTo(siblingBefore));
        }

        [Test]
        public void RebuildMaterial_Of_A_Missing_Material_Fails_Clearly()
        {
            var entry = new GalleryEntry { id = "no_such_tile", path = "Assets/Art/Ground/no_such_tile/no_such_tile.prefab" };

            var ex = Assert.Throws<FileNotFoundException>(() => GroundSurfacePrefabBuilder.RebuildMaterial(entry));
            Assert.That(ex.Message, Does.Contain("no_such_tile"));
        }
    }
}
