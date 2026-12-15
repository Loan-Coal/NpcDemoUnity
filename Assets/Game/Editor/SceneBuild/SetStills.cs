using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Renders one review still per dressed set (greybox hidden) into docs/review/G8.1.</summary>
    public static class SetStills
    {
        public const string OutputDirectory = "docs/review/G8.1";
        private const int Width = 1600;
        private const int Height = 900;
        private const float Fov = 60f;
        private const int Samples = 4;
        private const string SkyShader = "Skybox/Procedural";
        private static readonly Vector3 SunEuler = new Vector3(55f, 20f, 0f);

        // Eye and look-at, relative to the room centre.
        private static readonly (string id, Vector3 eye, Vector3 look)[] Views =
        {
            ("loc_tavern", new Vector3(-4.2f, 2.2f, -3.2f), new Vector3(1f, 0.8f, 1.5f)),
            ("loc_tavern_backroom", new Vector3(-2.3f, 2.0f, -2.3f), new Vector3(1f, 0.6f, 1.5f)),
            ("loc_market_square", new Vector3(0f, 3.5f, -7.5f), new Vector3(0f, 0.5f, 2f)),
            ("loc_guard_barracks", new Vector3(-4.5f, 2.2f, -4f), new Vector3(1f, 1f, 3f)),
            ("loc_village_hub", new Vector3(-4f, 3.5f, -7.5f), new Vector3(2f, 1f, 3f)),
        };

        [MenuItem("NpcDemo/Build/Set Stills")]
        public static void Render()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldSceneBuilder.Populate(scene, WorldLayout.Load(WorldLayout.LayoutPath));
            var roots = scene.GetRootGameObjects();
            foreach (var r in roots.Where(r => r.name != WorldSceneBuilder.LightName)) r.SetActive(false);
            roots.Single(r => r.name == WorldSceneBuilder.LightName).transform.rotation = Quaternion.Euler(SunEuler);
            Directory.CreateDirectory(OutputDirectory);
            var camGo = new GameObject("SetStillCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Fov;
            cam.clearFlags = CameraClearFlags.Skybox;
            var ambientMode = RenderSettings.ambientMode;
            var skybox = RenderSettings.skybox;
            RenderSettings.skybox = new Material(Shader.Find(SkyShader));
            RenderSettings.ambientMode = AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();
            try
            {
                foreach (var (id, eye, look) in Views) RenderSet(roots.Single(r => r.name == id), camGo, cam, eye, look);
            }
            finally
            {
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.skybox = skybox;
            }
        }

        private static void RenderSet(GameObject room, GameObject camGo, Camera cam, Vector3 eye, Vector3 look)
        {
            room.SetActive(true);
            UnityEngine.Object.FindFirstObjectByType<NpcDemo.Presentation.LocationLights>().Show(room.name);
            foreach (var r in room.GetComponentsInChildren<Renderer>().Where(r => IsGreybox(r.gameObject))) r.enabled = false;
            var from = room.transform.TransformPoint(eye);
            camGo.transform.SetPositionAndRotation(from, Quaternion.LookRotation(room.transform.TransformPoint(look) - from));
            Save(cam, Path.Combine(OutputDirectory, room.name + ".png"));
            room.SetActive(false);
        }

        private static bool IsGreybox(GameObject go) =>
            go.name == WorldSceneBuilder.FloorName || go.name.StartsWith("Door", StringComparison.Ordinal)
            || go.name.StartsWith("Wall_", StringComparison.Ordinal);

        private static void Save(Camera cam, string path)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Samples };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
