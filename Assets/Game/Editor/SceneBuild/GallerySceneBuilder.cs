using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// One entry in <c>art_gallery.json</c>: an art asset placed in the review gallery.
    /// A plain DTO for <see cref="JsonUtility"/>; public fields are intentional.
    /// </summary>
    [Serializable]
    public sealed class GalleryEntry
    {
        public string id;
        public string kind;
        public string path;
        public string source;
        public string route;
        public string licence;

        /// <summary>Optional RGB multiplier (0..1 each) for a ground tile's albedo; absent means white.</summary>
        public float[] tint;

        /// <summary>Optional material smoothness (0..1) for a ground tile; negative means "not specified".</summary>
        public float smoothness = -1f;

        public bool HasSmoothness => smoothness >= 0f;

        /// <summary>Optional Euler angles that stand a model stored on its side upright; applied under rotationY.</summary>
        public Vector3 uprightRotation;

        public bool HasUprightRotation => uprightRotation != Vector3.zero;

        /// <summary>The albedo tint; white when none is given. Throws on a malformed tint.</summary>
        public Color TintColor()
        {
            if (tint == null)
                return Color.white;
            if (tint.Length != 3 || tint.Any(c => float.IsNaN(c) || c < 0f || c > 1f))
                throw new InvalidOperationException(
                    $"GalleryEntry '{id}': tint must be 3 numbers between 0 and 1, got [{string.Join(", ", tint)}]");
            return new Color(tint[0], tint[1], tint[2], 1f);
        }

        /// <summary>Throws <see cref="InvalidOperationException"/> naming the entry when its optional material data is invalid.</summary>
        public void ValidateMaterialData()
        {
            TintColor();
            if (smoothness > 1f || float.IsNaN(smoothness))
                throw new InvalidOperationException($"GalleryEntry '{id}': smoothness must be between 0 and 1, got {smoothness}");
        }
    }

    /// <summary>Gallery data read from <c>art_gallery.json</c>.</summary>
    [Serializable]
    public sealed class GalleryData
    {
        public const string GalleryDataPath = "Assets/Game/Data/art_gallery.json";

        public List<GalleryEntry> entries = new List<GalleryEntry>();

        /// <summary>Loads and validates the gallery JSON at <paramref name="path"/>.</summary>
        public static GalleryData Load(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"GalleryData: file not found at '{path}'");
            var data = JsonUtility.FromJson<GalleryData>(File.ReadAllText(path));
            if (data?.entries == null || data.entries.Count == 0)
                throw new InvalidOperationException($"GalleryData: '{path}' declares no entries");
            foreach (var entry in data.entries)
                entry.ValidateMaterialData();
            return data;
        }
    }

    /// <summary>
    /// Builds <c>Assets/Scenes/Gallery.unity</c> from <see cref="GalleryData"/>: every imported art
    /// asset placed on a grid under URP lighting, labelled with id, route and source (D-003).
    /// A rebuild from the same data is content-equal (D-013).
    /// </summary>
    public static class GallerySceneBuilder
    {
        public const string ScenePath  = "Assets/Scenes/Gallery.unity";
        public const string CameraName = "GalleryCamera";
        public const string LightName  = "GalleryLight";

        // Camera constants
        private const float CameraHeight = 3.5f;
        private const float CameraDepth = -6f;
        private const float CameraFov = 50f;
        private const float CameraPitchDegrees = 20f;
        private const float ReferenceAspect = 16f / 9f;
        private const float FramingPadding = 1.1f;

        /// <summary>Regenerates Gallery.unity from <see cref="GalleryData.GalleryDataPath"/>.</summary>
        [MenuItem("NpcDemo/Build/Gallery Scene")]
        public static void Build()
        {
            var dirty = new List<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isDirty)
                    dirty.Add(string.IsNullOrEmpty(s.path) ? "(untitled)" : s.path);
            }
            if (dirty.Count > 0)
                throw new InvalidOperationException(
                    $"GallerySceneBuilder: save or discard first in {string.Join(", ", dirty)}");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Populate(scene, GalleryData.Load(GalleryData.GalleryDataPath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"GallerySceneBuilder: could not save {ScenePath}");
        }

        /// <summary>Populates <paramref name="scene"/> with gallery entries from <paramref name="data"/>.</summary>
        public static void Populate(Scene scene, GalleryData data) =>
            Populate(scene, data, LoadAsset);

        /// <summary>
        /// As <see cref="Populate(Scene, GalleryData)"/>, with <paramref name="loadAsset"/> supplying each
        /// entry's asset (null gives the placeholder cube).
        /// </summary>
        public static void Populate(Scene scene, GalleryData data, Func<GalleryEntry, GameObject> loadAsset)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (loadAsset == null) throw new ArgumentNullException(nameof(loadAsset));

            var row = new GalleryRowLayout();
            foreach (var entry in data.entries)
                PlaceEntry(scene, entry, loadAsset(entry), row);
            AddCamera(scene, row.Extent);
            AddLight(scene);
        }

        // --- private helpers ---

        static GameObject LoadAsset(GalleryEntry entry) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(entry.path);

        static void AddCamera(Scene scene, float rowExtent)
        {
            var go = Root(scene, CameraName);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = CameraFov;

            // Back off until the whole row fits the horizontal field of view at the reference aspect.
            var halfHorizontal = Mathf.Atan(Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad) * ReferenceAspect);
            var fitDepth = rowExtent * 0.5f * FramingPadding / Mathf.Tan(halfHorizontal);
            var depth = Mathf.Max(-CameraDepth, fitDepth);
            var height = CameraHeight * depth / -CameraDepth;
            go.transform.SetPositionAndRotation(
                new Vector3(rowExtent * 0.5f, height, -depth),
                Quaternion.Euler(CameraPitchDegrees, 0f, 0f));
        }

        static void AddLight(Scene scene)
        {
            var go = Root(scene, LightName);
            go.AddComponent<Light>().type = LightType.Directional;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void PlaceEntry(Scene scene, GalleryEntry entry, GameObject asset, GalleryRowLayout row)
        {
            // Label encodes key facts so the reviewer sees them in the Hierarchy
            var label = $"{entry.id} | {entry.kind} | {entry.route} | {entry.source}";
            var root  = Root(scene, label);

            // Child objects inherit the scene from their parent — no MoveGameObjectToScene.
            GameObject content;
            if (asset != null)
            {
                content = (GameObject)UnityEngine.Object.Instantiate(asset);
                content.name = "Mesh";
            }
            else
            {
                content = GameObject.CreatePrimitive(PrimitiveType.Cube);
                content.name = "Placeholder";
            }
            content.transform.SetParent(root.transform, false);
            if (entry.HasUprightRotation)
            {
                content.transform.localRotation = Quaternion.Euler(entry.uprightRotation);
                RestOnFloor(content, 0f);
            }
            root.transform.position = new Vector3(row.Reserve(content), 0f, 0f);
        }

        /// <summary>Moves <paramref name="go"/> vertically so the lowest point of its renderers is at <paramref name="floorY"/>.</summary>
        public static void RestOnFloor(GameObject go, float floorY)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            go.transform.position += Vector3.up * (floorY - bounds.min.y);
        }

        static GameObject Root(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }
    }
}
