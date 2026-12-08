using System.Linq;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Lays gallery entries out in one row along X. Each cell is as wide as the entry's combined renderer
    /// bounds plus <see cref="CellMargin"/>, so neighbours never overlap whatever the asset's size or pivot.
    /// Pure arithmetic over bounds: the same inputs always give the same positions (D-013).
    /// </summary>
    public sealed class GalleryRowLayout
    {
        /// <summary>Empty space between the bounds of two neighbouring entries, in metres.</summary>
        public const float CellMargin = 1f;

        /// <summary>Smallest content width of a cell: entries without a renderer and small props use it.</summary>
        public const float MinContentWidth = 2f;

        private float _cursor;

        /// <summary>Right edge of the last cell; the row spans X = 0 to this value.</summary>
        public float Extent => _cursor;

        /// <summary>
        /// Reserves the next cell for <paramref name="instance"/> and returns the X for the entry root so that
        /// the middle of the instance's renderer bounds lands on the cell centre. <paramref name="instance"/>
        /// must be measured while its root sits at the origin.
        /// </summary>
        public float Reserve(GameObject instance)
        {
            var hasBounds = TryGetBounds(instance, out var bounds);
            var width = CellWidth(hasBounds ? bounds.size.x : 0f);
            var centre = _cursor + width * 0.5f;
            _cursor += width;
            return hasBounds ? centre - bounds.center.x : centre;
        }

        /// <summary>Cell width for content of <paramref name="contentWidth"/> metres (margin included).</summary>
        public static float CellWidth(float contentWidth) =>
            Mathf.Max(contentWidth, MinContentWidth) + CellMargin;

        /// <summary>Combined world bounds of every renderer under <paramref name="go"/>, if it has any.</summary>
        public static bool TryGetBounds(GameObject go, out Bounds bounds)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }
            bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1))
                bounds.Encapsulate(r.bounds);
            return true;
        }
    }
}
