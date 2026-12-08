using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Camera-facing text labels (entry ids) placed under each entry of a review still.</summary>
    public static class GalleryStillLabels
    {
        public const string RootName = "StillLabels";
        const float LineHeightShare = 0.035f;   // of the visible frame height, per text line
        const float WidthShare = 0.7f;          // of the entry's cell width
        const float GapShare = 0.5f;            // of one line height, between the entry and its label
        const int MaxLineChars = 16;
        const int FontSize = 64;
        static readonly Color TextColour = new Color(0.96f, 0.96f, 0.9f);

        /// <summary>Creates one label per entry under a new root; <paramref name="visibleHeight"/> is the metres the frame shows.</summary>
        public static GameObject Create(Scene scene, IReadOnlyList<GameObject> entries, IReadOnlyList<string> ids,
                                        Quaternion facing, float visibleHeight)
        {
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            // Labels sit at the lowest y and at the z closest to the camera, so they stay in front of every piece.
            var towardsPlusZ = (facing * Vector3.forward).z < 0f;
            var baseline = new Vector2(float.MaxValue, towardsPlusZ ? float.MinValue : float.MaxValue);
            foreach (var entry in entries)
                if (GalleryRowLayout.TryGetBounds(entry, out var b))
                    baseline = new Vector2(Mathf.Min(baseline.x, b.min.y),
                        towardsPlusZ ? Mathf.Max(baseline.y, b.max.z) : Mathf.Min(baseline.y, b.min.z));
            for (var i = 0; i < entries.Count; i++)
                if (GalleryRowLayout.TryGetBounds(entries[i], out var b))
                    AddLabel(root.transform, Wrap(ids[i]), b, baseline, facing, visibleHeight);
            return root;
        }

        /// <summary>Breaks an id at underscores into lines of at most <see cref="MaxLineChars"/> characters when it can.</summary>
        public static string Wrap(string id)
        {
            var sb = new StringBuilder();
            var line = 0;
            foreach (var part in id.Split('_'))
            {
                if (line > 0 && line + 1 + part.Length > MaxLineChars)
                {
                    sb.Append('\n');
                    line = 0;
                }
                if (line > 0) { sb.Append('_'); line++; }
                sb.Append(part);
                line += part.Length;
            }
            return sb.ToString();
        }

        static void AddLabel(Transform parent, string text, Bounds entry, Vector2 baseline,
                              Quaternion facing, float visibleHeight)
        {
            var go = new GameObject("Label " + text.Replace('\n', ' '));
            go.transform.SetParent(parent, false);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = FontSize;
            mesh.characterSize = 0.1f;
            mesh.anchor = TextAnchor.UpperCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = TextColour;
            mesh.text = text;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mesh.font.material;

            var size = renderer.bounds.size;     // unrotated, scale 1
            if (size.x <= 0f || size.y <= 0f)
                throw new InvalidOperationException($"GalleryStillLabels: label '{text}' has no measurable size");
            var lines = text.Split('\n').Length;
            var scale = Mathf.Min(LineHeightShare * visibleHeight * lines / size.y,
                                  GalleryRowLayout.CellWidth(entry.size.x) * WidthShare / size.x);
            go.transform.localScale = Vector3.one * scale;
            var gap = LineHeightShare * visibleHeight * GapShare;
            go.transform.SetPositionAndRotation(
                new Vector3(entry.center.x, baseline.x - gap, baseline.y), facing);
        }
    }
}
