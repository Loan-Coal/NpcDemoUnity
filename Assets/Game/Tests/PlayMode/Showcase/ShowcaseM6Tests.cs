using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>M6 showcase: a fixed camera path down the village street, a render every few metres, and the
    /// triangle count and frame time of each shot written to docs/milestones/M6/shots.json.</summary>
    public class ShowcaseM6Tests
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string HubId = "loc_village_hub";
        const string ImageDir = "docs/milestones/M6";
        const string MetricsPath = "docs/milestones/M6/shots.json";
        const string DocPath = "docs/milestones/M6.md";
        const float StartOffsetX = -20f, EndOffsetX = 22f, StepM = 4f, MaxStepM = 6f, MinPathM = 20f;
        const float EyeHeight = 1.7f, Fov = 60f, NearClip = 0.1f, FarClip = 200f;
        const int FrameSamples = 10;
        const int MinImages = 3;
        static readonly Regex PlacedName = new(@"_\d{3}$");

        [UnityTest, Timeout(120000)]
        public IEnumerator Camera_Walks_The_Village_Street_And_Captures_A_Shot_Every_Few_Metres()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return new WaitForFixedUpdate();
            var hub = SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == HubId);
            var placed = Enumerable.Range(0, hub.transform.childCount).Select(hub.transform.GetChild)
                .Count(c => PlacedName.IsMatch(c.name));
            Assert.That(placed, Is.GreaterThan(0), "the village hub holds placed props and trees");

            Object.FindFirstObjectByType<NpcDemo.Presentation.LocationLights>().Show(HubId);
            var origin = hub.transform.Find("Spawn").position;
            var camGo = new GameObject("ShowcaseM6Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Fov;
            cam.nearClipPlane = NearClip;
            cam.farClipPlane = FarClip;
            var entries = new List<string>();
            var index = 0;
            for (var dx = StartOffsetX; dx <= EndOffsetX; dx += StepM, index++)
            {
                var pos = new Vector3(origin.x + dx, EyeHeight, origin.z);
                camGo.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.right));
                yield return null;
                var frameMs = 0f;
                for (var i = 0; i < FrameSamples; i++)
                {
                    yield return null;
                    frameMs += Time.unscaledDeltaTime * 1000f;
                }
                var name = $"street_{index:00}";
                DialogueCameraRig.SaveRender(cam, ImageDir, name);
                entries.Add(Entry(name, pos, CountVisibleTriangles(cam), frameMs / FrameSamples));
            }
            Object.Destroy(camGo);
            File.WriteAllText(MetricsPath, "[\n" + string.Join(",\n", entries) + "\n]\n");
            Assert.That(entries.Count, Is.GreaterThanOrEqualTo(MinImages), "the path yields at least 3 shots");
        }

        [Test]
        public void M6_Doc_Opens_With_The_One_Line_And_Links_At_Least_Three_Captioned_Existing_Images()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var lines = File.ReadAllLines(DocPath);
            var first = lines.First(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith("#"));
            Assert.That(first.ToLowerInvariant(), Does.Contain("walk").And.Contain("village").And.Contain("props")
                .And.Contain("trees"), "the opening line says the owner can walk a village street with props and trees");

            var linked = Regex.Matches(string.Join("\n", lines), @"!\[[^\]]*\]\((M6/[^)\s]+\.png)\)")
                .Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.That(linked.Count, Is.GreaterThanOrEqualTo(MinImages), "M6.md links at least 3 images under M6/");
            foreach (var rel in linked)
                Assert.That(File.Exists(Path.Combine("docs/milestones", rel)), Is.True, rel + " exists");
            for (var i = 0; i < lines.Length; i++)
            {
                if (!Regex.IsMatch(lines[i], @"!\[[^\]]*\]\(M6/[^)\s]+\.png\)")) continue;
                var caption = lines.Skip(i + 1).FirstOrDefault(l => l.Trim().Length > 0) ?? "";
                Assert.That(caption.TrimStart().StartsWith("!") || caption.TrimStart().StartsWith("#"), Is.False,
                    $"the image on line {i + 1} has a caption");
            }
        }

        [Test]
        public void M6_Metrics_Cover_The_Street_Every_Few_Metres_With_Triangles_And_Frame_Time()
        {
            Assert.That(File.Exists(MetricsPath), Is.True, MetricsPath + " exists");
            var text = File.ReadAllText(MetricsPath);
            var shots = Regex.Matches(text,
                    @"""image"":\s*""([^""]+)"",\s*""x"":\s*(-?[\d.]+),\s*""z"":\s*(-?[\d.]+),\s*""triangles"":\s*(\d+),\s*""frameMs"":\s*([\d.]+)")
                .Select(m => (Image: m.Groups[1].Value, X: Parse(m.Groups[2].Value),
                    Triangles: long.Parse(m.Groups[4].Value), FrameMs: Parse(m.Groups[5].Value))).ToList();
            Assert.That(shots.Count, Is.GreaterThanOrEqualTo(MinImages), "at least 3 shots are recorded");
            Assert.That(shots.Max(s => s.X) - shots.Min(s => s.X), Is.GreaterThanOrEqualTo(MinPathM),
                "the path covers a stretch of street");
            for (var i = 0; i < shots.Count; i++)
            {
                Assert.That(File.Exists(Path.Combine(ImageDir, shots[i].Image)), Is.True, shots[i].Image + " exists");
                Assert.That(shots[i].Triangles, Is.GreaterThan(0), shots[i].Image + " has visible triangles");
                Assert.That(shots[i].FrameMs, Is.GreaterThan(0f), shots[i].Image + " has a frame time");
                if (i > 0)
                    Assert.That(Mathf.Abs(shots[i].X - shots[i - 1].X), Is.LessThanOrEqualTo(MaxStepM),
                        "a shot every few metres");
            }
            var doc = File.Exists(DocPath) ? File.ReadAllText(DocPath) : "";
            foreach (var shot in shots)
                Assert.That(doc, Does.Contain("M6/" + shot.Image), "M6.md shows " + shot.Image);
        }

        [Test]
        public void M6_Doc_Lists_The_Merged_Tasks_Known_Defects_And_How_To_Try_It()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var text = File.ReadAllText(DocPath);
            Assert.That(text, Does.Contain("G8.1"), "the merged task G8.1 is listed");
            Assert.That(text, Does.Contain("G8.2a"), "the merged task G8.2a is listed");
            Assert.That(text, Does.Match("(?i)known defects"), "a known-defects section");
            Assert.That(text, Does.Match("(?i)how to try"), "a how-to-try-by-hand section");
            Assert.That(text, Does.Match("(?i)triangles"), "the doc reports the triangle counts");
            Assert.That(text, Does.Match("(?i)frame time|ms"), "the doc reports the frame times");
        }

        static float Parse(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static string Entry(string image, Vector3 pos, long triangles, float frameMs) =>
            string.Format(CultureInfo.InvariantCulture,
                "  {{ \"image\": \"{0}.png\", \"x\": {1:F1}, \"z\": {2:F1}, \"triangles\": {3}, \"frameMs\": {4:F2} }}",
                image, pos.x, pos.z, triangles, frameMs);

        static long CountVisibleTriangles(Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            long total = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds))
                    continue;
                if (!r.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh;
                for (var s = 0; s < mesh.subMeshCount; s++) total += mesh.GetIndexCount(s) / 3;
            }
            return total;
        }
    }
}
