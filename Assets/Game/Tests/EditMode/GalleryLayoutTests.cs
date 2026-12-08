using System.Collections.Generic;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>U1: gallery cells are sized from the real renderer bounds, so neighbours never overlap.</summary>
    public class GalleryLayoutTests
    {
        [Test]
        public void Real_Gallery_Entries_Do_Not_Overlap()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, GalleryData.Load(GalleryData.GalleryDataPath));

            AssertNoOverlap(EntryBounds(scene));
        }

        [Test]
        public void Off_Centre_Pivot_Stays_Inside_Its_Own_Cell()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var template = OffCentreAsset(pivotOffset: 25f, width: 4f);
            try
            {
                GallerySceneBuilder.Populate(scene, Entries(3), _ => template);

                var bounds = EntryBounds(scene);
                Assert.That(bounds.Count, Is.EqualTo(3));
                AssertNoOverlap(bounds);
                Assert.That(bounds[0].Value.min.x, Is.GreaterThanOrEqualTo(0f),
                    "an off-centre pivot must not push the asset out of the row's start");
                Assert.That(bounds[1].Value.center.x - bounds[0].Value.center.x,
                    Is.EqualTo(GalleryRowLayout.CellWidth(4f)).Within(0.01f), "cell pitch follows bounds width");
            }
            finally { Object.DestroyImmediate(template); }
        }

        [Test]
        public void Entries_Without_Renderer_Get_A_Minimum_Cell()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var blank = new GameObject("blank");
            GallerySceneBuilder.Populate(scene, Entries(2), _ => blank);
            Object.DestroyImmediate(blank);

            var roots = scene.GetRootGameObjects().Where(IsEntryRoot).OrderBy(g => g.transform.position.x).ToArray();
            Assert.That(roots[1].transform.position.x - roots[0].transform.position.x,
                Is.EqualTo(GalleryRowLayout.CellWidth(0f)).Within(0.01f));
        }

        [Test]
        public void Camera_Is_Centred_On_The_Row_And_Backs_Off_For_Wide_Rows()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var template = OffCentreAsset(pivotOffset: 0f, width: 10f);
            try
            {
                GallerySceneBuilder.Populate(scene, Entries(10), _ => template);

                var cam = scene.GetRootGameObjects().Single(g => g.name == GallerySceneBuilder.CameraName).transform;
                var rowExtent = 10 * GalleryRowLayout.CellWidth(10f);
                Assert.That(cam.position.x, Is.EqualTo(rowExtent * 0.5f).Within(0.01f));
                Assert.That(-cam.position.z, Is.GreaterThan(rowExtent * 0.5f),
                    "a wide row needs the camera pulled back");
            }
            finally { Object.DestroyImmediate(template); }
        }

        static GalleryData Entries(int count)
        {
            var data = new GalleryData();
            for (var i = 0; i < count; i++)
                data.entries.Add(new GalleryEntry { id = "e" + i, kind = "prop", route = "r", source = "s" });
            return data;
        }

        /// <summary>A parent at the origin whose only mesh is a cube <paramref name="pivotOffset"/> metres away.</summary>
        static GameObject OffCentreAsset(float pivotOffset, float width)
        {
            var parent = new GameObject("OffCentreAsset");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(parent.transform, false);
            cube.transform.localPosition = new Vector3(pivotOffset, 0f, 0f);
            cube.transform.localScale = new Vector3(width, 1f, 1f);
            return parent;
        }

        /// <summary>Entry roots carry a "id | kind | route | source" label; the camera, light and test templates do not.</summary>
        static bool IsEntryRoot(GameObject go) => go.name.Contains(" | ");

        static List<KeyValuePair<string, Bounds>> EntryBounds(Scene scene)
        {
            var result = new List<KeyValuePair<string, Bounds>>();
            foreach (var root in scene.GetRootGameObjects().Where(IsEntryRoot))
            {
                var renderers = root.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var b = renderers[0].bounds;
                foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
                result.Add(new KeyValuePair<string, Bounds>(root.name, b));
            }
            return result;
        }

        static void AssertNoOverlap(List<KeyValuePair<string, Bounds>> entries)
        {
            for (var i = 0; i < entries.Count; i++)
                for (var j = i + 1; j < entries.Count; j++)
                    Assert.That(entries[i].Value.Intersects(entries[j].Value), Is.False,
                        $"'{entries[i].Key}' {entries[i].Value} overlaps '{entries[j].Key}' {entries[j].Value}");
        }
    }
}
