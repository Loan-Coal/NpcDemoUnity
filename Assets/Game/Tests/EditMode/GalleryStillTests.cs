using System.Collections.Generic;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>U5: each review still frames its own row from renderer bounds, fills the frame and keeps labels readable.</summary>
    public class GalleryStillTests
    {
        const float MinShare = 0.85f;        // larger projected dimension of the bounds, as a share of the frame
        const float MinLabelBlock = 0.03f;   // projected height of one label block, as a share of the frame height
        const float Fov = GalleryStillFraming.VerticalFov;

        [TestCase(30f, 3f, 0.3f, 10f, 2560, 720)]
        [TestCase(9f, 3f, 0.3f, 10f, 1920, 1080)]
        [TestCase(20f, 0.05f, 5f, 45f, 2560, 720)]
        [TestCase(0.5f, 0.4f, 0.5f, 10f, 1920, 1080)]
        public void Fit_Fills_The_Frame_Without_Cropping(float x, float y, float z, float pitch, int w, int h)
        {
            var bounds = new Bounds(new Vector3(7f, 1f, 2f), new Vector3(x, y, z));
            var aspect = (float)w / h;
            var pose = GalleryStillFraming.Fit(bounds, 0f, pitch, Fov, aspect);

            Assert.That(GalleryStillFraming.TryProject(bounds, pose, Fov, aspect, out var rect), Is.True);
            AssertFills(rect);
        }

        [Test] public void Modular_Stills_Fill_The_Frame() => AssertStills("modular", GalleryStillPlanner.Modular, 4);
        [Test] public void Ground_Stills_Fill_The_Frame() => AssertStills("ground", GalleryStillPlanner.Ground, 1 + 4);
        [Test] public void Vegetation_Stills_Fill_The_Frame() => AssertStills("vegetation", GalleryStillPlanner.Vegetation, 1 + 2 + 4);

        [Test]
        public void Main_Stills_Keep_Their_File_Names()
        {
            Assert.That(Plan("modular", GalleryStillPlanner.Modular).First().FileName, Is.EqualTo("modular_gallery"));
            Assert.That(Plan("ground", GalleryStillPlanner.Ground).First().FileName, Is.EqualTo("ground_gallery"));
            Assert.That(Plan("vegetation", GalleryStillPlanner.Vegetation).First().FileName, Is.EqualTo("vegetation_gallery"));
        }

        [Test]
        public void Wrap_Splits_Long_Ids_At_Underscores()
        {
            Assert.That(GalleryStillLabels.Wrap("mkv_wall_plaster_window_wide_flat"),
                Is.EqualTo("mkv_wall_plaster\nwindow_wide_flat"));
            Assert.That(GalleryStillLabels.Wrap("shrub_01"), Is.EqualTo("shrub_01"));
        }

        [Test]
        public void Modular_Stills_Are_Shot_From_The_Exterior_Side()
        {
            var stills = Plan("modular", GalleryStillPlanner.Modular);
            var judged = 0;
            foreach (var still in stills.Where(s => s.FileName != InteriorStill))
            {
                still.Show();
                judged += AssertCameraSide(still, +1);
            }
            Assert.That(judged, Is.GreaterThanOrEqualTo(5), "walls and gable with a known exterior face were judged");
        }

        [Test]
        public void Modular_Interior_Still_Is_Shot_From_The_Back()
        {
            var interior = Plan("modular", GalleryStillPlanner.Modular).SingleOrDefault(s => s.FileName == InteriorStill);
            Assert.That(interior, Is.Not.Null, "a still named " + InteriorStill);
            interior.Show();
            Assert.That(AssertCameraSide(interior, -1), Is.GreaterThanOrEqualTo(3), "the walls have an interior face");
            AssertFills(interior.ProjectedBounds(), interior.FileName);
        }

        [Test]
        public void Flat_Pieces_Get_Their_Own_Raised_Still()
        {
            var stills = Plan("modular", GalleryStillPlanner.Modular);
            var floor = stills.SingleOrDefault(s => s.FileName.EndsWith("mkv_floor_brick"));
            Assert.That(floor, Is.Not.Null, "the floor has its own still");
            Assert.That(floor.Pose.rotation.eulerAngles.x, Is.GreaterThanOrEqualTo(30f), "looked down on, not edge-on");
            Assert.That(floor.Visible.Count, Is.EqualTo(1));
        }

        [Test]
        public void Exterior_Stills_Read_Left_To_Right_In_Data_Order()
        {
            var data = OfKind("modular");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, data);
            var overview = GalleryStillPlanner.Modular(scene, data).First();
            overview.Show();
            var screenX = data.entries.Select(e => ScreenX(overview, scene, e.id)).ToList();
            Assert.That(screenX, Is.Ordered.Ascending, "the overview lists the pieces in data order from the left");
        }

        // --- exterior evidence ---

        const string InteriorStill = "modular_interior";

        /// <summary>
        /// The exterior side of a piece along Z (+1 or -1), judged from its mesh, or 0 when it has no evidence:
        /// a flat stone/brick base quad faces the exterior, and a gable's trim beams stand proud on it.
        /// </summary>
        static int ExteriorSide(GameObject piece)
        {
            foreach (var mf in piece.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                var normals = mesh.normals;
                for (var s = 0; s < mesh.subMeshCount; s++)
                {
                    var idx = mesh.GetIndices(s).Distinct().ToArray();
                    var points = idx.Select(i => mf.transform.TransformPoint(mesh.vertices[i])).ToArray();
                    var size = points.Max(p => p.z) - points.Min(p => p.z);
                    var width = points.Max(p => p.x) - points.Min(p => p.x);
                    if (size < 0.01f && width > 0.5f)
                        return (int)Mathf.Sign(idx.Average(i => mf.transform.TransformDirection(normals[i]).z));
                }
            }
            var plaster = MaterialCentreZ(piece, "Plaster");
            var trim = MaterialCentreZ(piece, "WoodTrim");
            return plaster.HasValue && trim.HasValue && Mathf.Abs(trim.Value - plaster.Value) > 0.05f
                ? (int)Mathf.Sign(trim.Value - plaster.Value) : 0;
        }

        static float? MaterialCentreZ(GameObject piece, string materialPart)
        {
            foreach (var mf in piece.GetComponentsInChildren<MeshFilter>())
            {
                var materials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                for (var s = 0; s < mf.sharedMesh.subMeshCount; s++)
                {
                    if (!materials[s].name.Contains(materialPart)) continue;
                    var zs = mf.sharedMesh.GetIndices(s).Distinct()
                        .Select(i => mf.transform.TransformPoint(mf.sharedMesh.vertices[i]).z).ToArray();
                    return (zs.Min() + zs.Max()) * 0.5f;
                }
            }
            return null;
        }

        /// <summary>Asserts the camera is on the exterior side (<paramref name="side"/> +1) or the back (-1) of every judged piece; returns how many were judged.</summary>
        static int AssertCameraSide(GalleryStill still, int side)
        {
            var judged = 0;
            foreach (var piece in still.Visible)
            {
                var exterior = ExteriorSide(piece);
                if (exterior == 0) continue;
                GalleryRowLayout.TryGetBounds(piece, out var b);
                var towardCamera = Mathf.Sign(still.Pose.position.z - b.center.z);
                Assert.That(towardCamera * exterior, Is.EqualTo(side),
                    $"{still.FileName}: camera must be on the {(side > 0 ? "exterior" : "interior")} side of {piece.name}");
                judged++;
            }
            return judged;
        }

        static float ScreenX(GalleryStill still, Scene scene, string id)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name.StartsWith(id + " | "));
            GalleryRowLayout.TryGetBounds(root, out var b);
            var local = Quaternion.Inverse(still.Pose.rotation) * (b.center - still.Pose.position);
            return local.x;
        }

        // --- helpers ---

        delegate List<GalleryStill> Planner(Scene scene, GalleryData data);

        static GalleryData OfKind(string kind)
        {
            var all = GalleryData.Load(GalleryData.GalleryDataPath);
            var data = new GalleryData();
            data.entries.AddRange(all.entries.Where(e => e.kind == kind));
            return data;
        }

        static List<GalleryStill> Plan(string kind, Planner planner)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data = OfKind(kind);
            GallerySceneBuilder.Populate(scene, data);
            return planner(scene, data);
        }

        static void AssertStills(string kind, Planner planner, int minStills)
        {
            var stills = Plan(kind, planner);
            Assert.That(stills.Count, Is.GreaterThanOrEqualTo(minStills), "overview plus detail stills");
            foreach (var still in stills)
            {
                still.Show();
                AssertFills(still.ProjectedBounds(), still.FileName);
                AssertRenderersInside(still);
                if (still.LabelRoot != null) AssertLabelsReadable(still);
            }
        }

        static void AssertFills(Rect rect, string what = "bounds")
        {
            Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f), $"{what} left edge");
            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0f), $"{what} bottom edge");
            Assert.That(rect.xMax, Is.LessThanOrEqualTo(1f), $"{what} right edge");
            Assert.That(rect.yMax, Is.LessThanOrEqualTo(1f), $"{what} top edge");
            Assert.That(Mathf.Max(rect.width, rect.height), Is.GreaterThanOrEqualTo(MinShare), $"{what} share of frame");
        }

        static void AssertRenderersInside(GalleryStill still)
        {
            var isPatch = still.FileName.Contains("_close_");   // a close-up deliberately crops into a larger tile
            if (isPatch) return;
            foreach (var go in still.Visible.Concat(still.LabelRoot != null ? new[] { still.LabelRoot } : new GameObject[0]))
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    Assert.That(GalleryStillFraming.TryProject(r.bounds, still.Pose, Fov, still.Aspect, out var rect), Is.True);
                    Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f), $"{still.FileName}: {r.name} cropped left");
                    Assert.That(rect.xMax, Is.LessThanOrEqualTo(1f), $"{still.FileName}: {r.name} cropped right");
                    Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0f), $"{still.FileName}: {r.name} cropped bottom");
                    Assert.That(rect.yMax, Is.LessThanOrEqualTo(1f), $"{still.FileName}: {r.name} cropped top");
                }
        }

        static void AssertLabelsReadable(GalleryStill still)
        {
            var labels = still.LabelRoot.GetComponentsInChildren<TextMesh>();
            Assert.That(labels.Length, Is.EqualTo(still.Visible.Count), $"{still.FileName}: one label per entry");
            foreach (var label in labels)
            {
                var renderer = label.GetComponent<Renderer>();
                GalleryStillFraming.TryProject(renderer.bounds, still.Pose, Fov, still.Aspect, out var rect);
                var lines = label.text.Split('\n').Length;
                Assert.That(rect.height / lines, Is.GreaterThanOrEqualTo(MinLabelBlock * 0.5f),
                    $"{still.FileName}: label '{label.text}' too small to read");
            }
        }
    }
}
