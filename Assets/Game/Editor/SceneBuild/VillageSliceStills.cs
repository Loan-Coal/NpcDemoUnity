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
    /// <summary>Renders the street-level review stills of the village_slice room into docs/review/A6.9.</summary>
    public static class VillageSliceStills
    {
        public const string RoomId = "village_slice";
        public const string OutputDirectory = "docs/review/A6.9";
        public const float EyeHeight = 1.7f;
        private const int Width = 1600;
        private const int Height = 900;
        private const float Fov = 55f;
        private const int Samples = 4;
        private const float ReflectionIntensity = 1f;
        private const string SkyShader = "Skybox/Procedural";
        private static readonly Vector3 SunEuler = new Vector3(62f, 12f, 0f);
        private static readonly Vector3 LookAtLocal = new Vector3(-1f, 1.6f, 2f);

        private static readonly (string name, Vector3 eye)[] Views =
        {
            ("street_from_west", new Vector3(-5.5f, EyeHeight, -5f)),
            ("street_from_east", new Vector3(5.5f, EyeHeight, -5f)),
            ("house_from_east_verge", new Vector3(6.5f, EyeHeight, 6f)),
            ("house_from_west_verge", new Vector3(-6.5f, EyeHeight, 8f)),
        };

        [MenuItem("NpcDemo/Build/Village Slice Stills")]
        public static void Render()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = BuildRoom(scene);
            Directory.CreateDirectory(OutputDirectory);
            var camGo = new GameObject("SliceStillCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Fov;
            cam.clearFlags = CameraClearFlags.Skybox;
            var ambientMode = RenderSettings.ambientMode;
            var skybox = RenderSettings.skybox;
            var reflection = RenderSettings.reflectionIntensity;
            ApplyRenderSettings();
            try
            {
                RenderViews(room, camGo, cam);
            }
            finally
            {
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.skybox = skybox;
                RenderSettings.reflectionIntensity = reflection;
            }
        }

        private static GameObject BuildRoom(Scene scene)
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            WorldSceneBuilder.Populate(scene, layout);
            var room = scene.GetRootGameObjects().Single(g => g.name == RoomId);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root != room && root.name != WorldSceneBuilder.LightName) root.SetActive(false);
            }
            foreach (var greybox in room.GetComponentsInChildren<Renderer>().Where(r => IsGreybox(r.gameObject)))
            {
                greybox.enabled = false;
            }
            UnityEngine.Object.FindFirstObjectByType<NpcDemo.Presentation.LocationLights>().Show(RoomId);
            scene.GetRootGameObjects().Single(g => g.name == WorldSceneBuilder.LightName)
                .transform.rotation = Quaternion.Euler(SunEuler);
            return room;
        }

        private static void ApplyRenderSettings()
        {
            RenderSettings.skybox = new Material(Shader.Find(SkyShader));
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.reflectionIntensity = ReflectionIntensity;
            DynamicGI.UpdateEnvironment();
        }

        private static void RenderViews(GameObject room, GameObject camGo, Camera cam)
        {
            foreach (var (name, eye) in Views)
            {
                var from = room.transform.TransformPoint(eye);
                var to = room.transform.TransformPoint(LookAtLocal);
                camGo.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                Save(cam, Path.Combine(OutputDirectory, name + ".png"));
            }
        }

        private static bool IsGreybox(GameObject go) =>
            go.name == WorldSceneBuilder.FloorName || go.name.StartsWith("Door", StringComparison.Ordinal) || go.name.StartsWith("Wall_", StringComparison.Ordinal);

        private static void Save(Camera cam, string path)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = Samples,
            };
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
