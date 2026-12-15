using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Renders one review still per location into docs/review/G8.2a.</summary>
    public static class LightingStills
    {
        public const string OutputDirectory = "docs/review/G8.2a";
        private const int Width = 1280;
        private const int Height = 720;
        private const float Fov = 60f;
        private const float EyeHeight = 1.7f;
        private const float BackOffset = 0.4f;
        private static readonly string[] Locations =
            { "loc_tavern", "loc_tavern_backroom", "loc_market_square", "loc_guard_barracks" };

        [MenuItem("NpcDemo/Build/Lighting Stills")]
        public static void Render()
        {
            var scene = EditorSceneManager.OpenScene(WorldSceneBuilder.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutputDirectory);
            var camGo = new GameObject("LightingStillCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var ambient = RenderSettings.ambientMode;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.14f);
            try
            {
                foreach (var id in Locations) RenderRoom(scene, camGo, cam, id);
            }
            finally
            {
                Object.FindFirstObjectByType<NpcDemo.Presentation.LocationLights>().Show(Locations[0]);
                RenderSettings.ambientMode = ambient;
                Object.DestroyImmediate(camGo);
            }
        }

        private static void RenderRoom(Scene scene, GameObject camGo, Camera cam, string id)
        {
            var room = scene.GetRootGameObjects().Single(g => g.name == id).transform;
            var layout = WorldLayout.Load(WorldLayout.LayoutPath).locations.Single(l => l.id == id);
            Object.FindFirstObjectByType<NpcDemo.Presentation.LocationLights>().Show(id);
            var half = new Vector3(layout.size.x, 0f, layout.size.z) * 0.5f;
            var eye = room.TransformPoint(new Vector3(-half.x * BackOffset, EyeHeight, -half.z * 0.8f));
            var target = room.TransformPoint(new Vector3(half.x * BackOffset, 1.2f, half.z * 0.6f));
            camGo.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(OutputDirectory, id + ".png"), tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
