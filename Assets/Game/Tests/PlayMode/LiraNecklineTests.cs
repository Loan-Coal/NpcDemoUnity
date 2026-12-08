using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.3a: no cut in Lira's skin shows at the neckline. A cut under the hoodie is fine; one the hoodie does not
    /// cover is a hole you look through into the dark inside of the garment. Every open edge of the skin mesh in
    /// the neck-and-chest window is viewed from the front, slightly above and slightly below; an edge with
    /// nothing in front of it is exposed. The neckline still for the owner's review is rendered here too.
    /// </summary>
    public class LiraNecklineTests
    {
        const string LiraPath = "Assets/Art/Characters/lira_fence/character.fbx";
        const float WindowLow = 0.80f, WindowHigh = 0.90f, WindowHalfWidth = 0.10f;   // fractions of the head-top height
        const float ViewPitchDegrees = 20f, Standoff = 2f, Slack = 0.004f, WeldGrid = 10000f;
        const int MaxListed = 8;
        const string ReviewDir = "docs/review/G7.3a";
        const float StillDistance = 0.9f, StillAim = 0.85f;   // metres; fraction of the head-top height

        DialogueCameraRig _rig;
        readonly List<Object> _temp = new List<Object>();

        [SetUp] public void SetUp() { _rig = new DialogueCameraRig(); _rig.Begin(); }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _temp) if (o != null) Object.DestroyImmediate(o);
            _temp.Clear();
            _rig.End();
        }

        [UnityTest]
        public IEnumerator No_Skin_Cut_Is_Exposed_At_The_Neckline()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            yield return null;
            var skin = HeadMeasure.Skin(shot.Body);
            AddColliders(shot.Body);
            Physics.SyncTransforms();
            var top = skin.bounds.max.y;
            var edges = OpenEdgeMidpoints(skin).Where(p => InWindow(p, top)).ToList();
            var exposed = edges.Where(IsExposed).ToList();
            Assert.That(exposed, Is.Empty, $"{exposed.Count} of {edges.Count} open skin edges in the window are visible at the neckline, e.g. " +
                string.Join(" ", exposed.Take(MaxListed).Select(p => p.ToString("F3"))));
        }

        [UnityTest]
        public IEnumerator Neckline_Still_For_Review()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            yield return null;
            var aim = new Vector3(0f, StillAim * HeadMeasure.Skin(shot.Body).bounds.max.y, 0f);
            var view = Quaternion.Euler(ViewPitchDegrees, 180f, 0f);   // from the front, slightly above
            shot.Cam.transform.SetPositionAndRotation(aim - view * Vector3.forward * StillDistance, view);
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_neckline");
            FileAssert.Exists($"{ReviewDir}/closeup_neckline.png");
        }

        static bool InWindow(Vector3 p, float top) =>
            p.y >= WindowLow * top && p.y <= WindowHigh * top && Mathf.Abs(p.x) <= WindowHalfWidth * top;

        static bool IsExposed(Vector3 mid)
        {
            foreach (var pitch in new[] { 0f, ViewPitchDegrees, -ViewPitchDegrees })
            {
                var toBody = Quaternion.Euler(pitch, 0f, 0f) * Vector3.back;   // Lira faces +Z; the camera is in front
                var origin = mid - toBody * Standoff;
                if (!Physics.Raycast(origin, toBody, out var hit, Standoff * 2f) || Vector3.Distance(hit.point, mid) < Slack) return true;
            }
            return false;
        }

        void AddColliders(GameObject body)
        {
            foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                r.BakeMesh(baked, false);
                _temp.Add(baked);
                var go = new GameObject("collider_" + r.name);
                _temp.Add(go);
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = baked;
            }
        }

        static IEnumerable<Vector3> OpenEdgeMidpoints(SkinnedMeshRenderer skin)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, false);
            var verts = baked.vertices;
            var tris = baked.triangles;
            var weld = new Dictionary<Vector3Int, int>();
            var id = verts.Select(v => { var k = Vector3Int.RoundToInt(v * WeldGrid); if (!weld.TryGetValue(k, out var i)) weld[k] = i = weld.Count; return i; }).ToArray();
            var uses = new Dictionary<(int, int), int>();
            for (int t = 0; t < tris.Length; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = id[tris[t + e]], b = id[tris[t + (e + 1) % 3]];
                    var key = a < b ? (a, b) : (b, a);
                    uses[key] = uses.TryGetValue(key, out var n) ? n + 1 : 1;
                }
            var reps = new Dictionary<int, Vector3>();
            for (int i = 0; i < verts.Length; i++) reps[id[i]] = verts[i];
            var l2w = skin.transform.localToWorldMatrix;
            var result = uses.Where(kv => kv.Value == 1).Select(kv => l2w.MultiplyPoint3x4((reps[kv.Key.Item1] + reps[kv.Key.Item2]) * 0.5f)).ToList();
            Object.DestroyImmediate(baked);
            return result;
        }
    }
}
