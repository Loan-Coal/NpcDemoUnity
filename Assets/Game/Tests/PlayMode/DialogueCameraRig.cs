using System.Collections.Generic;
using System.IO;
using NpcDemo.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>One framed body: the instance, its DialogueCamera, a render camera with the same lens.</summary>
    public sealed class Shot
    {
        public GameObject Body;
        public DialogueCamera Dc;
        public Camera Cam;
        public Light Key;
    }

    /// <summary>Scene plumbing for DialogueCameraTests: load a body, aim the DialogueCamera, render a still.</summary>
    public sealed class DialogueCameraRig
    {
        public const int Width = 1280, Height = 720;
        const float UpperThird = 2f / 3f, MaxCentreDrift = 0.15f;
        public const float MinCloseUpHead = 0.25f;
        const float KeyIntensity = 1.3f, AmbientGrey = 0.45f, KeyPitch = 20f, KeyYaw = -25f;
        public const int ChangeThreshold = 10;
        const float FaceCloseHead = 0.7f;   // head height as a share of the tight face frame
        const float FaceYawDegrees = -25f;  // camera swing round the head, towards the side whose eye the fringe leaves visible
        const float FaceAimDrop = 0.1f;     // share of head height the aim point sits below the head centre
        const int SheetRows = 2;
        const float SheetLabelH = 0.12f;
        static readonly Color Backdrop = new Color(0.30f, 0.32f, 0.35f);

        readonly List<Object> _spawned = new List<Object>();
        Color _ambientBefore;
        UnityEngine.Rendering.AmbientMode _modeBefore;

        public void Begin()
        {
            _ambientBefore = RenderSettings.ambientLight;
            _modeBefore = RenderSettings.ambientMode;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * AmbientGrey;
        }

        public void End()
        {
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            RenderSettings.ambientMode = _modeBefore;
            RenderSettings.ambientLight = _ambientBefore;
        }

        public static GameObject LoadPrefab(string assetPath)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Assert.IsNotNull(prefab, $"{assetPath} must exist");
            return prefab;
#else
            Assert.Ignore("needs the Editor's AssetDatabase");
            return null;
#endif
        }

        public Shot Frame(string assetPath, Vector3 position, float yaw) => FramePosed(assetPath, Pose.Standing, position, yaw, 1f);

        public Shot FramePosed(string assetPath, Pose pose, Vector3 position, float yaw, float scale)
        {
            var body = Object.Instantiate(LoadPrefab(assetPath), position, Quaternion.Euler(0f, yaw, 0f));
            body.transform.localScale = Vector3.one * scale;
            _spawned.Add(body);
            BodyPoser.Apply(body, pose);
            var dcGo = new GameObject("DialogueCam");
            _spawned.Add(dcGo);
            dcGo.AddComponent<CinemachineCamera>();
            var dc = dcGo.AddComponent<DialogueCamera>();
            dc.ActivateFor(body.transform);
            var cam = MakeRenderCamera(dcGo.GetComponent<CinemachineCamera>().Lens, dcGo.transform);
            return new Shot { Body = body, Dc = dc, Cam = cam, Key = MakeKey(cam.transform) };
        }

        Camera MakeRenderCamera(LensSettings lens, Transform pose)
        {
            var go = new GameObject("RenderCam");
            _spawned.Add(go);
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.fieldOfView = lens.FieldOfView;
            cam.nearClipPlane = lens.NearClipPlane;
            cam.farClipPlane = lens.FarClipPlane;
            cam.aspect = (float)Width / Height;
            return cam;
        }

        Light MakeKey(Transform camera)
        {
            var go = new GameObject("Key");
            _spawned.Add(go);
            go.transform.rotation = camera.rotation * Quaternion.Euler(KeyPitch, KeyYaw, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = KeyIntensity;
            return l;
        }

        public static void SaveRender(Camera cam, string dir, string name)
        {
            var tex = Capture(cam);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        public static Texture2D Capture(Camera cam)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }

        /// <summary>Pixels whose colour differs by more than ChangeThreshold (of 255) in any channel.</summary>
        public static int ChangedPixels(Texture2D a, Texture2D b)
        {
            var pa = a.GetPixels32();
            var pb = b.GetPixels32();
            Assert.That(pb.Length, Is.EqualTo(pa.Length), "stills have the same size");
            int changed = 0;
            for (int i = 0; i < pa.Length; i++)
                if (Mathf.Abs(pa[i].r - pb[i].r) > ChangeThreshold || Mathf.Abs(pa[i].g - pb[i].g) > ChangeThreshold ||
                    Mathf.Abs(pa[i].b - pb[i].b) > ChangeThreshold) changed++;
            return changed;
        }

        /// <summary>Moves the render camera round the head (towards Lira's visible eye) and in until the head fills the frame.</summary>
        public static void TightFace(Shot shot)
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

        /// <summary>All stills side by side in rows, each with its name under it, saved as one PNG.</summary>
        public static void SaveSheet(string dir, string name, IReadOnlyList<KeyValuePair<string, Texture2D>> stills)
        {
            var root = new GameObject("Sheet");
            var cam = new GameObject("SheetCam").AddComponent<Camera>();
            cam.transform.SetParent(root.transform);
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            int cols = Mathf.CeilToInt(stills.Count / (float)SheetRows);
            float tileH = (float)Height / Width, rowH = tileH + SheetLabelH;
            cam.orthographicSize = SheetRows * rowH * 0.5f;
            cam.aspect = cols / (SheetRows * rowH);
            cam.transform.position = new Vector3(cols * 0.5f, -SheetRows * rowH * 0.5f, -10f);
            var shader = Shader.Find("Unlit/Texture");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < stills.Count; i++)
                AddSheetTile(root.transform, stills[i], i % cols, -(i / cols) * rowH, tileH, shader, font);
            RenderAndSave(cam, cols, rowH, dir, name);
            Object.DestroyImmediate(root);
        }

        static void AddSheetTile(Transform root, KeyValuePair<string, Texture2D> still, float x, float y, float tileH,
            Shader shader, Font font)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.SetParent(root);
            quad.transform.position = new Vector3(x + 0.5f, y - tileH * 0.5f, 0f);
            quad.transform.localScale = new Vector3(1f, tileH, 1f);
            quad.GetComponent<Renderer>().material = new Material(shader) { mainTexture = still.Value };
            var label = new GameObject("Label").AddComponent<TextMesh>();
            label.transform.SetParent(root);
            label.transform.position = new Vector3(x + 0.5f, y - tileH - SheetLabelH * 0.5f, 0f);
            label.text = still.Key;
            label.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 100;
            label.characterSize = SheetLabelH * 0.08f;
            label.color = Color.white;
        }

        static void RenderAndSave(Camera cam, int cols, float rowH, string dir, string name)
        {
            int w = Mathf.RoundToInt(Width * cols * 0.5f), h = Mathf.RoundToInt(w * SheetRows * rowH / cols);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        public static void AssertFraming(Shot shot, float minHeadFraction)
        {
            var head = HeadMeasure.Measure(shot.Body);
            var vpCentre = shot.Cam.WorldToViewportPoint(head.Centre);
            var vpCrown = shot.Cam.WorldToViewportPoint(head.Crown);
            var vpChin = shot.Cam.WorldToViewportPoint(head.Chin);
            float fraction = vpCrown.y - vpChin.y;
            var toCamera = shot.Cam.transform.position - head.Centre;
            toCamera.y = 0f;
            float front = Vector3.Dot(toCamera.normalized, HeadMeasure.Facing(shot.Body));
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
    }
}
