using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// One review still: which gallery entries are visible, the camera pose that frames them, and the file it
    /// is saved as. Built by <see cref="GalleryStillPlanner"/>, drawn by <see cref="GalleryStillRenderer"/>.
    /// </summary>
    public sealed class GalleryStill
    {
        public string FileName { get; }
        public int Width { get; }
        public int Height { get; }
        public Pose Pose { get; }
        public Bounds Bounds { get; }
        public float Aspect => (float)Width / Height;
        public IReadOnlyList<GameObject> Visible { get; }
        /// <summary>The camera-facing labels of this still, or null for a close-up without labels.</summary>
        public GameObject LabelRoot { get; }

        readonly IReadOnlyList<GameObject> _everything;

        internal GalleryStill(string fileName, int width, int height, Pose pose, Bounds bounds,
                              IReadOnlyList<GameObject> visible, GameObject labelRoot,
                              IReadOnlyList<GameObject> everything)
        {
            FileName = fileName;
            Width = width;
            Height = height;
            Pose = pose;
            Bounds = bounds;
            Visible = visible;
            LabelRoot = labelRoot;
            _everything = everything;
        }

        /// <summary>Shows exactly this still's entries and labels, hides every other entry and label.</summary>
        public void Show()
        {
            foreach (var go in _everything)
                go.SetActive(Visible.Contains(go) || go == LabelRoot);
        }

        /// <summary>Viewport rectangle (0..1) the framed bounds take in this still.</summary>
        public Rect ProjectedBounds()
        {
            GalleryStillFraming.TryProject(Bounds, Pose, GalleryStillFraming.VerticalFov, Aspect, out var rect);
            return rect;
        }
    }
}
