using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>One eye-level picture of a room: where the camera stands, what it looks at, who must be seen.</summary>
    public sealed class RoomShot
    {
        public string Image;
        public Vector3 Eye;
        public Vector3 Target;
        public float Fov;
        public string[] Npcs;
    }

    /// <summary>Checks on a showcase camera by rendering: an NPC is whole, large enough and not hidden, and no sign is mirrored.</summary>
    public static class ShowcaseM2Framing
    {
        const int SoloLayer = 31;
        const int Edge = 2;
        const float MinHeightShare = 0.25f;
        const float MinVisibleShare = 0.85f;
        static readonly Color32 Key = new Color32(255, 0, 255, 255);

        public static Camera Create(RoomShot shot)
        {
            var go = new GameObject("ShowcaseCamera_" + shot.Image);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = shot.Fov;
            cam.aspect = (float)DialogueCameraRig.Width / DialogueCameraRig.Height;
            go.transform.position = shot.Eye;
            go.transform.LookAt(shot.Target);
            return cam;
        }

        /// <summary>The NPC's outline, drawn alone, lies inside the frame and is tall enough; most of it shows in the full picture.</summary>
        public static void AssertSeen(Camera cam, GameObject npc, string name)
        {
            var renderers = npc.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            Assert.That(renderers, Is.Not.Empty, name + " has a visible body");
            var outline = RenderAlone(cam, renderers).Select(p => !p.Equals(Key)).ToArray();
            var with = Render(cam);
            foreach (var r in renderers) r.enabled = false;
            var without = Render(cam);
            foreach (var r in renderers) r.enabled = true;

            int w = DialogueCameraRig.Width, h = DialogueCameraRig.Height;
            var body = Enumerable.Range(0, outline.Length).Where(i => outline[i]).ToArray();
            Assert.That(body, Is.Not.Empty, name + " is in front of the camera");
            int left = body.Min(i => i % w), right = body.Max(i => i % w), bottom = body[0] / w, top = body[body.Length - 1] / w;
            float height = (top - bottom + 1) / (float)h;
            float visible = body.Count(i => !with[i].Equals(without[i])) / (float)body.Length;
            Debug.Log($"[M2] {cam.name} {name}: x {left}-{right} y {bottom}-{top}, height {height:F2}, visible {visible:F2}");
            Assert.That(left >= Edge && right < w - Edge && bottom >= Edge && top < h - Edge, Is.True, name + " is whole inside the frame");
            Assert.That(height, Is.GreaterThanOrEqualTo(MinHeightShare), name + " is large enough to read");
            Assert.That(visible, Is.GreaterThanOrEqualTo(MinVisibleShare), name + " is not hidden");
        }

        /// <summary>Sign text draws through walls, so a sign of the next room can show up mirrored.</summary>
        public static void AssertNoMirroredSign(Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            foreach (var sign in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
            {
                bool mirrored = Vector3.Dot(sign.transform.forward, sign.transform.position - cam.transform.position) < 0f;
                bool inFrame = GeometryUtility.TestPlanesAABB(planes, sign.GetComponent<Renderer>().bounds);
                Assert.That(mirrored && inFrame, Is.False, $"{cam.name}: the sign '{sign.text}' is mirrored in the frame");
            }
        }

        static Color32[] RenderAlone(Camera cam, Renderer[] renderers)
        {
            var layers = renderers.Select(r => r.gameObject.layer).ToArray();
            var (mask, flags, background) = (cam.cullingMask, cam.clearFlags, cam.backgroundColor);
            foreach (var r in renderers) r.gameObject.layer = SoloLayer;
            cam.cullingMask = 1 << SoloLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Key;
            var pixels = Render(cam);
            (cam.cullingMask, cam.clearFlags, cam.backgroundColor) = (mask, flags, background);
            for (int i = 0; i < renderers.Length; i++) renderers[i].gameObject.layer = layers[i];
            return pixels;
        }

        static Color32[] Render(Camera cam)
        {
            var rt = new RenderTexture(DialogueCameraRig.Width, DialogueCameraRig.Height, 24,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            var pixels = tex.GetPixels32();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            return pixels;
        }
    }
}
