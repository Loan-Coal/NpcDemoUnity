using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.3a: DialogueCamera films the real face from the front. Close-up for a body that has the dialogue
    /// blendshapes, medium shot otherwise. Stills go to docs/review/G7.3a/. Head extents are measured from the
    /// skinned mesh, not from the production code's bone proportions.
    /// </summary>
    public class DialogueCameraTests
    {
        const string ReviewDir     = "docs/review/G7.3a";
        const string LiraPath      = "Assets/Art/Characters/lira_fence/character.fbx";
        const string MannequinPath = "Assets/Art/Animation/Mannequin_F.fbx";
        const string EyeMesh       = "Human.high-poly";
        const float UpperThird     = 2f / 3f;
        const float MinCloseUpHead = 0.25f;
        const float MaxCentreDrift = 0.15f;
        const float FullWeight     = 100f;
        static readonly string[] BlinkSmile =
            { DialogueCamera.EyeBlinkLeft, DialogueCamera.EyeBlinkRight,
              DialogueCamera.MouthSmileLeft, DialogueCamera.MouthSmileRight };

        DialogueCameraRig _rig;

        [SetUp] public void SetUp() { _rig = new DialogueCameraRig(); _rig.Begin(); }
        [TearDown] public void TearDown() => _rig.End();

        [UnityTest]
        public IEnumerator CloseUp_Frames_Lira_Face_From_The_Front()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            Assert.That(shot.Dc.IsCloseUp, Is.True, "Lira has the dialogue blendshapes");
            Assert.That(HeadMeasure.EyeForward(shot.Body, EyeMesh).z, Is.GreaterThan(0.9f),
                "Lira's face points along her root's +Z");
            AssertFraming(shot, MinCloseUpHead);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_with_blendshapes");
        }

        [UnityTest]
        public IEnumerator Medium_Shot_Frames_Blendshapeless_Body_From_The_Front()
        {
            var shot = _rig.Frame(MannequinPath, Vector3.zero, 0f);
            Assert.That(shot.Dc.IsCloseUp, Is.False, "the mannequin has no blendshapes");
            AssertFraming(shot, 0f);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "medium_no_blendshapes");
        }

        [Test]
        public void CloseUp_Works_For_A_Rotated_And_Translated_Body()
        {
            var shot = _rig.Frame(LiraPath, new Vector3(4f, 0.3f, -7f), 135f);
            AssertFraming(shot, MinCloseUpHead);
        }

        [Test]
        public void Medium_Works_For_A_Rotated_And_Translated_Body()
        {
            var shot = _rig.Frame(MannequinPath, new Vector3(-3f, 0f, 5f), -70f);
            AssertFraming(shot, 0f);
        }

        [UnityTest]
        public IEnumerator CloseUp_Blink_And_Smile_Still()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var touched = ApplyOnEveryFaceMesh(shot.Body, BlinkSmile, FullWeight);
            foreach (var name in BlinkSmile)
                Assert.That(touched.ContainsKey(name) && touched[name] >= 1, Is.True, $"{name} applied somewhere");
            Assert.That(touched[DialogueCamera.EyeBlinkLeft], Is.GreaterThanOrEqualTo(2),
                "eyeBlinkLeft is on the face and at least one more face mesh (eyelashes, eyebrows, eyes)");
            AssertWeights(shot.Body, BlinkSmile, FullWeight);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_blink_smile");
        }

        [Test]
        public void Render_Scene_Has_No_Text()
        {
            _rig.Frame(LiraPath, Vector3.zero, 0f);
            Assert.That(Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None), Is.Empty);
        }

        [Test]
        public void Usable_Blendshapes_Need_All_Dialogue_Shapes_On_One_Renderer()
        {
            var all = DialogueShapes();
            Assert.That(Usable(Body(all)), Is.True, "all shapes on one renderer");
            Assert.That(Usable(Body(new[] { "bs0" })), Is.False, "one unrelated shape");
            Assert.That(Usable(Body(all.Take(all.Length - 1).ToArray())), Is.False, "one shape short");
            Assert.That(Usable(Body(all.Take(2).ToArray(), all.Skip(2).ToArray())),
                Is.False, "shapes spread over two renderers");
        }

        // --- helpers ---

        static void AssertFraming(Shot shot, float minHeadFraction)
        {
            var head = HeadMeasure.Measure(shot.Body);
            var vpCentre = shot.Cam.WorldToViewportPoint(head.Centre);
            var vpCrown = shot.Cam.WorldToViewportPoint(head.Crown);
            var vpChin = shot.Cam.WorldToViewportPoint(head.Chin);
            float fraction = vpCrown.y - vpChin.y;
            var toCamera = shot.Cam.transform.position - head.Centre;
            toCamera.y = 0f;
            float front = Vector3.Dot(toCamera.normalized, HeadMeasure.FootForward(shot.Body));
            Debug.Log($"[G7.3a] {shot.Body.name} closeUp={shot.Dc.IsCloseUp} head={head.Height:F3}m " +
                      $"height={fraction * 100f:F1}% centre=({vpCentre.x:F3},{vpCentre.y:F3}) " +
                      $"crown={vpCrown.y:F3} chin={vpChin.y:F3} front={front:F3} fov={shot.Cam.fieldOfView}");
            Assert.That(front, Is.GreaterThan(0.9f), "camera in front of the face, not behind");
            Assert.That(vpCentre.y, Is.GreaterThan(UpperThird), "head centre in the upper third");
            Assert.That(vpCrown.y, Is.LessThan(1f), "crown inside the frame");
            Assert.That(vpChin.y, Is.GreaterThan(0f), "chin inside the frame");
            Assert.That(Mathf.Abs(vpCentre.x - 0.5f), Is.LessThan(MaxCentreDrift), "head horizontally centred");
            Assert.That(fraction, Is.GreaterThanOrEqualTo(minHeadFraction), "chin-to-crown share of frame height");
        }

        static Dictionary<string, int> ApplyOnEveryFaceMesh(GameObject body, string[] names, float weight)
        {
            var touched = new Dictionary<string, int>();
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var name in names)
                {
                    int i = smr.sharedMesh.GetBlendShapeIndex(name);
                    if (i < 0) continue;
                    smr.SetBlendShapeWeight(i, weight);
                    touched[name] = touched.TryGetValue(name, out var n) ? n + 1 : 1;
                }
            return touched;
        }

        static void AssertWeights(GameObject body, string[] names, float weight)
        {
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var name in names)
                {
                    int i = smr.sharedMesh.GetBlendShapeIndex(name);
                    if (i >= 0) Assert.That(smr.GetBlendShapeWeight(i), Is.EqualTo(weight), $"{smr.name}.{name}");
                }
        }

        static string[] DialogueShapes() => new[]
        {
            DialogueCamera.JawOpen, DialogueCamera.EyeBlinkLeft, DialogueCamera.EyeBlinkRight,
            DialogueCamera.MouthSmileLeft, DialogueCamera.MouthSmileRight,
        };

        static bool Usable(GameObject body) => DialogueCamera.HasUsableBlendshapes(body.transform);

        /// <summary>A body with one renderer per shape list.</summary>
        static GameObject Body(params string[][] shapesPerRenderer)
        {
            var root = new GameObject("SyntheticBody");
            foreach (var shapes in shapesPerRenderer)
            {
                var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
                foreach (var s in shapes)
                    mesh.AddBlendShapeFrame(s, FullWeight, new Vector3[3], null, null);
                var go = new GameObject("Part");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            }
            return root;
        }
    }
}
