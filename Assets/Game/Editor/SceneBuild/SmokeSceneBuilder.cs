using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Builds <c>Assets/Scenes/Smoke.unity</c>: camera, light, one capsule and a UI text. Agents use it to prove
    /// CLI-only verification (docs/AGENT_PLAYBOOK.md). The scene is generated, never hand-edited (D-003).
    /// </summary>
    public static class SmokeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Smoke.unity";
        public const string CameraName = "SmokeCamera";
        public const string LightName = "SmokeLight";
        public const string CapsuleName = "SmokeCapsule";
        public const string CanvasName = "SmokeCanvas";
        public const string TextName = "SmokeText";
        public const string TextContent = "Smoke OK";

        private const string BuiltinFont = "LegacyRuntime.ttf";
        private const int FontSize = 48;
        private static readonly Vector3 CameraPosition = new Vector3(0f, 1f, -5f);
        private static readonly Vector3 LightEuler = new Vector3(50f, -30f, 0f);
        private static readonly Vector3 CapsulePosition = new Vector3(0f, 1f, 0f);
        private static readonly Vector2 TextSize = new Vector2(600f, 100f);
        private static readonly Vector2 TextOffset = new Vector2(0f, -80f);

        /// <summary>
        /// Regenerates the Smoke scene at <see cref="ScenePath"/> and leaves it open. Refuses when an open scene has
        /// unsaved changes, so it never discards work and never shows a dialog.
        /// </summary>
        [MenuItem("NpcDemo/Build/Smoke Scene")]
        public static void Build()
        {
            var dirty = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(s => s.isDirty)
                .Select(s => string.IsNullOrEmpty(s.path) ? "(untitled)" : s.path)
                .ToArray();
            if (dirty.Length > 0)
            {
                throw new InvalidOperationException(
                    $"SmokeSceneBuilder: save or discard changes first in {string.Join(", ", dirty)}");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Populate(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"SmokeSceneBuilder: could not save {ScenePath}");
            }
        }

        /// <summary>Adds the smoke objects to <paramref name="scene"/>.</summary>
        public static void Populate(Scene scene)
        {
            AddCamera(scene);
            AddLight(scene);
            AddCapsule(scene);
            AddText(scene);
        }

        private static GameObject Root(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static void AddCamera(Scene scene)
        {
            var go = Root(scene, CameraName);
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.transform.position = CameraPosition;
        }

        private static void AddLight(Scene scene)
        {
            var go = Root(scene, LightName);
            go.AddComponent<Light>().type = LightType.Directional;
            go.transform.rotation = Quaternion.Euler(LightEuler);
        }

        private static void AddCapsule(Scene scene)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = CapsuleName;
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = CapsulePosition;
        }

        private static void AddText(Scene scene)
        {
            var canvasGo = Root(scene, CanvasName);
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();

            var textGo = new GameObject(TextName, typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = TextSize;
            rect.anchoredPosition = TextOffset;

            var text = textGo.AddComponent<Text>();
            text.text = TextContent;
            text.font = Resources.GetBuiltinResource<Font>(BuiltinFont);
            text.fontSize = FontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
        }
    }
}
