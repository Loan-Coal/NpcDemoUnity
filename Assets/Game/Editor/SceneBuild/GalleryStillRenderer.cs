using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Renders planned review stills from a gallery scene to PNGs. Lighting is set for judging materials:
    /// a mid-grey backdrop, flat ambient light and one key light over the camera's shoulder.
    /// </summary>
    public static class GalleryStillRenderer
    {
        public static readonly Color Backdrop = new Color(0.30f, 0.32f, 0.35f);
        const float AmbientGrey = 0.42f, KeyIntensity = 0.9f, KeyPitch = 35f, KeyYaw = -30f;
        const float NearClip = 0.05f, FarClip = 300f;
        const int Samples = 4;

        /// <summary>Renders every still into <paramref name="directory"/> as <c>FileName.png</c>; returns the paths.</summary>
        public static string[] Render(Scene scene, System.Collections.Generic.IReadOnlyList<GalleryStill> stills,
                                      string directory)
        {
            var cam = Find(scene, GallerySceneBuilder.CameraName).GetComponent<Camera>();
            var light = Find(scene, GallerySceneBuilder.LightName).GetComponent<Light>();
            var ambientMode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * AmbientGrey;
            Directory.CreateDirectory(directory);
            var paths = new string[stills.Count];
            try
            {
                for (var i = 0; i < stills.Count; i++)
                    paths[i] = RenderOne(cam, light, stills[i], directory);
            }
            finally
            {
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientLight = ambient;
            }
            return paths;
        }

        static string RenderOne(Camera cam, Light light, GalleryStill still, string directory)
        {
            still.Show();
            cam.transform.SetPositionAndRotation(still.Pose.position, still.Pose.rotation);
            cam.fieldOfView = GalleryStillFraming.VerticalFov;
            cam.nearClipPlane = NearClip;
            cam.farClipPlane = FarClip;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            light.intensity = KeyIntensity;
            light.shadows = LightShadows.None;
            light.transform.rotation = still.Pose.rotation * Quaternion.Euler(KeyPitch, KeyYaw, 0f);

            var rt = new RenderTexture(still.Width, still.Height, 24, RenderTextureFormat.ARGB32,
                                       RenderTextureReadWrite.sRGB) { antiAliasing = Samples };
            var tex = new Texture2D(still.Width, still.Height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, still.Width, still.Height), 0, 0);
                tex.Apply();
                var path = Path.Combine(directory, still.FileName + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                return path;
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        static GameObject Find(Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == name) return go;
            throw new System.InvalidOperationException($"GalleryStillRenderer: scene has no '{name}'");
        }
    }
}
