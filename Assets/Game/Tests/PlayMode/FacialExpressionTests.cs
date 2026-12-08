using System.Collections;
using System.Linq;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.3a: the authored smile applied to a real body, and proof that the squint shapes move the eye corners.
    /// Stills go to docs/review/G7.3a/.</summary>
    public class FacialExpressionTests
    {
        const string ReviewDir = "docs/review/G7.3a";
        const string LiraPath  = "Assets/Art/Characters/lira_fence/character.fbx";
        const float UnityScale = 100f;
        const float EyeRadius  = 0.045f;   // metres around the eye bone that count as "the eye corner region"
        const float MinMoveM   = 0.0005f;  // half a millimetre
        const float FaceCloseHead = 0.7f; // head height as a share of the tight face frame
        const float FaceYawDegrees = -25f;  // camera swing round the head, towards the side whose eye the fringe leaves visible
        const float FaceAimDrop = 0.1f;    // share of head height the aim point sits below the head centre (eyes and mouth in frame)
        const float KeyPitch = 20f, KeyYaw = -25f;

        DialogueCameraRig _rig;
        FacialExpressions.Expression _smile;

        [SetUp]
        public void SetUp()
        {
            _rig = new DialogueCameraRig(); _rig.Begin();
            _smile = FacialExpressions.Load(FacialExpressions.DataPath).Get(FacialExpressions.Smile);
        }

        [TearDown] public void TearDown() => _rig.End();

        [Test]
        public void Apply_Sets_Weights_On_Every_Renderer_That_Has_The_Shape_And_Skips_Others()
        {
            var body = Synthetic("mouthSmileLeft", "eyeSquintLeft");
            var other = Synthetic("unrelated");
            var holder = new GameObject("H");
            body.transform.SetParent(holder.transform); other.transform.SetParent(holder.transform);
            var touched = FacialExpressionApplier.Apply(holder.transform, _smile);
            Assert.That(touched, Is.EqualTo(1), "only the renderer that has shapes is touched");
            var smr = body.GetComponent<SkinnedMeshRenderer>();
            float expected = _smile.shapes.Find(s => s.shape == "mouthSmileLeft").weight * UnityScale;
            Assert.That(smr.GetBlendShapeWeight(smr.sharedMesh.GetBlendShapeIndex("mouthSmileLeft")), Is.EqualTo(expected).Within(0.01f));
            Object.DestroyImmediate(holder);
        }

        [Test]
        public void Apply_Fails_Loudly_When_No_Renderer_Has_Any_Shape()
        {
            var body = Synthetic("unrelated");
            var ex = Assert.Throws<System.InvalidOperationException>(() => FacialExpressionApplier.Apply(body.transform, _smile));
            StringAssert.Contains("smile", ex.Message);
            Object.DestroyImmediate(body);
        }

        [Test]
        public void Lira_Smile_Reaches_Face_Eyelashes_And_Eyebrows()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            int touched = FacialExpressionApplier.Apply(shot.Body.transform, _smile);
            Debug.Log("[G7.3a] smile touched " + touched + " renderers: " + string.Join(", ", ShapeReport(shot.Body)));
            Assert.That(touched, Is.GreaterThanOrEqualTo(2), "face skin plus at least one more face mesh");
            foreach (var shape in _smile.shapes)
                Assert.That(HeadMeasure.Skin(shot.Body).sharedMesh.GetBlendShapeIndex(shape.shape), Is.GreaterThanOrEqualTo(0),
                    $"{shape.shape} exists on the face skin");
        }

        [Test]
        public void EyeSquint_And_CheekSquint_Move_Vertices_Around_The_Eye()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var skin = FaceSkin(shot.Body);
            foreach (var r in shot.Body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh.GetBlendShapeIndex("eyeSquintLeft") >= 0))
                Debug.Log($"[G7.3a] {r.name}: {r.sharedMesh.vertexCount} verts, eyeSquintLeft moves {MovedVertices(r.sharedMesh, "eyeSquintLeft")}, " +
                          $"eyeBlinkLeft moves {MovedVertices(r.sharedMesh, "eyeBlinkLeft")}, cheekSquintLeft moves {MovedVertices(r.sharedMesh, "cheekSquintLeft")}");
            foreach (var side in new[] { "Left", "Right" })
            {
                // The Humanoid avatar has no eye bones, so the eye is where the blink shape closes the lid.
                var eye = ShapeCentre(skin, DialogueCamera.EyeBlinkLeft.Replace("Left", side));
                foreach (var shape in new[] { "eyeSquint" + side, "cheekSquint" + side })
                {
                    float moved = MaxMoveNear(skin, shape, eye);
                    Debug.Log($"[G7.3a] {shape}: max vertex move within {EyeRadius * 100f:F1} cm of the eye = {moved * 1000f:F2} mm");
                    Assert.That(moved, Is.GreaterThan(MinMoveM), $"{shape} moves the skin around the eye");
                }
            }
        }

        [UnityTest]
        public IEnumerator Smile_Still_Eyes_Open()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            FacialExpressionApplier.Apply(shot.Body.transform, _smile);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_smile");
        }

        [UnityTest]
        public IEnumerator Tight_Face_Smile_And_Neutral_Stills()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            TightFace(shot);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_neutral_face");
            FacialExpressionApplier.Apply(shot.Body.transform, _smile);
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_smile_face");
            foreach (var smr in shot.Body.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var blink in new[] { DialogueCamera.EyeBlinkLeft, DialogueCamera.EyeBlinkRight })
                {
                    int i = smr.sharedMesh.GetBlendShapeIndex(blink);
                    if (i >= 0) smr.SetBlendShapeWeight(i, UnityScale);
                }
            yield return null;
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "closeup_blink_smile_face");
        }

        // --- helpers ---

        /// <summary>Moves the render camera round the head (towards Lira's visible eye) and in until the head fills the frame.</summary>
        static void TightFace(Shot shot)
        {
            var head = HeadMeasure.Measure(shot.Body);
            var dir = Quaternion.AngleAxis(FaceYawDegrees, Vector3.up) * HeadMeasure.Facing(shot.Body);
            float distance = head.Height / FaceCloseHead / (2f * Mathf.Tan(shot.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            var cam = shot.Cam.transform;
            var aim = head.Centre - Vector3.up * (head.Height * FaceAimDrop);
            cam.position = aim + dir * distance;
            cam.rotation = Quaternion.LookRotation(aim - cam.position);
            shot.Key.transform.rotation = cam.rotation * Quaternion.Euler(KeyPitch, KeyYaw, 0f);
        }

        /// <summary>The face skin: of the renderers that carry the smile shapes, the one with the most vertices.</summary>
        static SkinnedMeshRenderer FaceSkin(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(r => r.sharedMesh.GetBlendShapeIndex("eyeSquintLeft") >= 0)
                .OrderByDescending(r => r.sharedMesh.vertexCount).First();

        /// <summary>Vertex positions in the renderer's local space at rest. The FBX is not Read/Write, so Mesh.vertices is off
        /// limits; BakeMesh keeps the vertex order and is how HeadMeasure reads the skin too.</summary>
        static Vector3[] RestVertices(SkinnedMeshRenderer skin)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var verts = baked.vertices;
            Object.DestroyImmediate(baked);
            return verts;
        }

        static int MovedVertices(Mesh mesh, string shape)
        {
            int index = mesh.GetBlendShapeIndex(shape);
            var deltas = new Vector3[mesh.vertexCount];
            mesh.GetBlendShapeFrameVertices(index, mesh.GetBlendShapeFrameCount(index) - 1, deltas, null, null);
            return deltas.Count(d => d.sqrMagnitude > 0f);
        }

        /// <summary>World-space centre of the vertices a blendshape moves.</summary>
        static Vector3 ShapeCentre(SkinnedMeshRenderer skin, string shape)
        {
            var mesh = skin.sharedMesh;
            int index = mesh.GetBlendShapeIndex(shape);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), shape);
            var deltas = new Vector3[mesh.vertexCount];
            mesh.GetBlendShapeFrameVertices(index, mesh.GetBlendShapeFrameCount(index) - 1, deltas, null, null);
            var verts = RestVertices(skin);
            var sum = Vector3.zero; int n = 0;
            for (int v = 0; v < verts.Length; v++)
                if (deltas[v].sqrMagnitude > 0f) { sum += skin.transform.TransformPoint(verts[v]); n++; }
            Assert.That(n, Is.GreaterThan(0), $"{shape} has non-zero deltas");
            return sum / n;
        }

        static float MaxMoveNear(SkinnedMeshRenderer skin, string shape, Vector3 eyeWorld)
        {
            var mesh = skin.sharedMesh;
            int index = mesh.GetBlendShapeIndex(shape);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), shape);
            int frame = mesh.GetBlendShapeFrameCount(index) - 1;
            var deltas = new Vector3[mesh.vertexCount];
            mesh.GetBlendShapeFrameVertices(index, frame, deltas, null, null);
            var verts = RestVertices(skin);
            float max = 0f;
            for (int v = 0; v < verts.Length; v++)
            {
                if ((skin.transform.TransformPoint(verts[v]) - eyeWorld).magnitude > EyeRadius) continue;
                max = Mathf.Max(max, skin.transform.TransformVector(deltas[v]).magnitude);
            }
            return max;
        }

        static string[] ShapeReport(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>().Select(s => s.name + "[" +
                string.Join(",", Enumerable.Range(0, s.sharedMesh.blendShapeCount).Select(s.sharedMesh.GetBlendShapeName)
                    .Where(n => n.Contains("Squint") || n.Contains("Smile") || n.Contains("Blink"))) + "]").ToArray();

        static GameObject Synthetic(params string[] shapes)
        {
            var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
            foreach (var s in shapes) mesh.AddBlendShapeFrame(s, UnityScale, new Vector3[3], null, null);
            var go = new GameObject("Part");
            go.AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            return go;
        }
    }
}
