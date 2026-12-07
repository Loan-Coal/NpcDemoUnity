using System.Collections;
using System.IO;
using NpcDemo.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.3a: DialogueCamera frames each body's head in the upper third of the view.
    /// A medium shot is used for bodies without blendshapes; a close-up for bodies that have them.
    /// Renders stills to docs/review/G7.3a/ for morning review.
    /// </summary>
    public class DialogueCameraTests
    {
        const string ReviewDir = "docs/review/G7.3a";

        [UnityTest]
        public IEnumerator Frames_Head_In_Upper_Third()
        {
            Directory.CreateDirectory(ReviewDir);

            yield return FrameBody("medium_no_blendshapes", withBlendshapes: false,  expectCloseUp: false);
            yield return FrameBody("closeup_with_blendshapes", withBlendshapes: true, expectCloseUp: true);
        }

        IEnumerator FrameBody(string label, bool withBlendshapes, bool expectCloseUp)
        {
            var root = new GameObject($"Test_{label}");
            SetupLight(root);

            var bodyGo = SetupBody(root, withBlendshapes);
            SetupLabel(root, label);

            var dcGo = new GameObject("DialogueCam");
            dcGo.AddComponent<CinemachineCamera>();
            var dc = dcGo.AddComponent<DialogueCamera>();
            dc.ActivateFor(bodyGo.transform);

            Assert.That(dc.IsCloseUp, Is.EqualTo(expectCloseUp),
                $"{label}: IsCloseUp should be {expectCloseUp}");

            var renderCam = SetupCamera(root, dcGo.transform.position, dcGo.transform.rotation);

            var headPos = bodyGo.transform.position + Vector3.up * 1.6f;
            var vp = renderCam.WorldToViewportPoint(headPos);
            Assert.That(vp.y, Is.GreaterThan(2f / 3f),
                $"{label}: head viewport y {vp.y:F3} must be > 0.667 (upper third)");

            yield return null;

            SaveRender(renderCam, label);

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(dcGo);
        }

        static GameObject SetupBody(GameObject root, bool withBlendshapes)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;

            var r = go.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard"));
            r.material.color = withBlendshapes ? new Color(0.3f, 0.5f, 0.9f) : new Color(0.6f, 0.6f, 0.6f);

            if (withBlendshapes)
                AddBlendshapeMesh(go);

            return go;
        }

        static void AddBlendshapeMesh(GameObject go)
        {
            var mesh = new Mesh();
            mesh.vertices  = new[] { Vector3.zero, Vector3.up, Vector3.right };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateNormals();
            mesh.AddBlendShapeFrame("bs0", 100f,
                new[] { new Vector3(0.1f, 0f, 0f), Vector3.zero, Vector3.zero }, null, null);

            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
        }

        static void SetupLight(GameObject root)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(root.transform, false);
            go.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            var l = go.AddComponent<Light>();
            l.type      = LightType.Directional;
            l.intensity = 1.3f;
        }

        static void SetupLabel(GameObject root, string label)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text     = label.ToUpperInvariant();
            tm.fontSize = 36;
            tm.anchor   = TextAnchor.MiddleCenter;
            tm.color    = Color.white;
        }

        static Camera SetupCamera(GameObject root, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("RenderCam");
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var cam = go.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.fieldOfView     = 60f;
            return cam;
        }

        static void SaveRender(Camera cam, string label)
        {
            var rt = new RenderTexture(640, 480, 24);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(640, 480, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
            tex.Apply();

            cam.targetTexture    = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(Path.Combine(ReviewDir, $"{label}.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
