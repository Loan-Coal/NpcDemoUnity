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
        const float KeyIntensity = 1.3f, AmbientGrey = 0.45f, KeyPitch = 20f, KeyYaw = -25f;
        static readonly Color Backdrop = new Color(0.08f, 0.08f, 0.1f);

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

        public Shot Frame(string assetPath, Vector3 position, float yaw)
        {
            var body = Object.Instantiate(LoadPrefab(assetPath), position, Quaternion.Euler(0f, yaw, 0f));
            _spawned.Add(body);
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
            Directory.CreateDirectory(dir);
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
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
