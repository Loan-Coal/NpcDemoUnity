using System.Collections;
using System.IO;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.2a visual review: renders one 640×480 still per NPC body state to docs/review/G7.2a/.
    /// Uses a capsule stand-in (the actual character body requires a configured avatar; this
    /// confirms camera framing and state labels).  Human reviews the PNGs in the morning.
    /// </summary>
    public class NpcBodyRenderTests
    {
        const string ReviewDir = "docs/review/G7.2a";

        [UnityTest]
        public IEnumerator Render_All_States()
        {
            Directory.CreateDirectory(ReviewDir);

            var controller = Resources.Load<RuntimeAnimatorController>("NpcAnimatorController");
            Assert.IsNotNull(controller, "NpcAnimatorController resource must exist");

            foreach (var (label, state) in new[] {
                ("idle",  NpcBodyState.Idle),
                ("walk",  NpcBodyState.Walk),
                ("talk",  NpcBodyState.Talk),
                ("think", NpcBodyState.Think),
            })
            {
                yield return RenderState(label, state, controller);
            }
        }

        IEnumerator RenderState(string label, NpcBodyState state, RuntimeAnimatorController ctrl)
        {
            var root = new GameObject($"NpcRender_{label}");
            SetupLight(root);

            var npcGo = SetupNpc(root, ctrl, state);
            SetupLabel(root, label);
            var cam   = SetupCamera(root);

            yield return new WaitForSeconds(0.3f);

            SaveRender(cam, label);
            Object.DestroyImmediate(root);
        }

        static GameObject SetupNpc(GameObject root, RuntimeAnimatorController ctrl, NpcBodyState state)
        {
            var go   = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var na = go.AddComponent<NpcAnimator>();
            na.State = state;

            var r = go.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard"));
            r.material.color = StateColor(state);
            return go;
        }

        static Color StateColor(NpcBodyState s) => s switch
        {
            NpcBodyState.Walk  => new Color(0.3f, 0.7f, 0.3f),
            NpcBodyState.Talk  => new Color(0.3f, 0.5f, 0.9f),
            NpcBodyState.Think => new Color(0.8f, 0.6f, 0.2f),
            _                  => new Color(0.7f, 0.7f, 0.7f),
        };

        static void SetupLabel(GameObject root, string label)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text      = label.ToUpperInvariant();
            tm.fontSize  = 48;
            tm.anchor    = TextAnchor.MiddleCenter;
            tm.color     = Color.white;
        }

        static Camera SetupCamera(GameObject root)
        {
            var go = new GameObject("RenderCam");
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(
                new Vector3(0f, 1.4f, -3f), Quaternion.Euler(8f, 0f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
            cam.clearFlags      = CameraClearFlags.SolidColor;
            return cam;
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
