using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Camera maths for the review stills: where a camera with a given look direction and lens must stand so a
    /// bounding box fills the frame without cropping. Pure arithmetic over bounds (D-013).
    /// </summary>
    public static class GalleryStillFraming
    {
        /// <summary>Share of the frame (per side, from the centre) the limiting dimension of the bounds may take.</summary>
        public const float FillTarget = 0.92f;

        /// <summary>Vertical field of view of every review still.</summary>
        public const float VerticalFov = 35f;

        const float UprightPitch = 10f, FlatPitch = 45f;
        const int MaxIterations = 40;
        const float Converged = 1e-4f;

        /// <summary>Pitch for a still: low for upright content (walls, trees), high for flat content (floors, ground).</summary>
        public static float PitchFor(Bounds bounds)
        {
            var depth = Mathf.Max(bounds.size.z, 0.01f);
            var flatness = Mathf.Clamp01((depth - bounds.size.y) / depth);
            return Mathf.Lerp(UprightPitch, FlatPitch, flatness);
        }

        /// <summary>
        /// The camera pose that looks along (<paramref name="yawDegrees"/>, <paramref name="pitchDegrees"/>) and
        /// centres <paramref name="bounds"/> with its larger projected dimension at <paramref name="fill"/> of the frame.
        /// </summary>
        public static Pose Fit(Bounds bounds, float yawDegrees, float pitchDegrees, float verticalFov,
                               float aspect, float fill = FillTarget)
        {
            var rotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            var tanV = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * aspect;
            var dist = bounds.extents.magnitude / Mathf.Sin(Mathf.Atan(Mathf.Min(tanV, tanH)));
            float offX = 0f, offY = 0f;
            var pose = PoseAt(bounds, rotation, dist, offX, offY);

            for (var i = 0; i < MaxIterations; i++)
            {
                pose = PoseAt(bounds, rotation, dist, offX, offY);
                if (!TryProject(bounds, pose, verticalFov, aspect, out var rect))
                {
                    dist *= 1.5f;
                    continue;
                }
                var cx = (rect.center.x - 0.5f) * 2f;
                var cy = (rect.center.y - 0.5f) * 2f;
                var scale = Mathf.Max(rect.width, rect.height) / fill;
                offX += cx * dist * tanH;
                offY += cy * dist * tanV;
                dist *= scale;
                if (Mathf.Abs(scale - 1f) < Converged && Mathf.Abs(cx) < Converged && Mathf.Abs(cy) < Converged)
                    break;
            }
            return PoseAt(bounds, rotation, dist, offX, offY);
        }

        /// <summary>Viewport rectangle (0..1) of the eight corners of <paramref name="bounds"/>; false when a corner is behind the lens.</summary>
        public static bool TryProject(Bounds bounds, Pose pose, float verticalFov, float aspect, out Rect rect)
        {
            var tanV = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * aspect;
            var inverse = Quaternion.Inverse(pose.rotation);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < 8; i++)
            {
                var corner = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var local = inverse * (corner - pose.position);
                if (local.z <= 0.01f)
                {
                    rect = default;
                    return false;
                }
                var p = new Vector2(local.x / (local.z * tanH), local.y / (local.z * tanV)) * 0.5f + Vector2.one * 0.5f;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        static Pose PoseAt(Bounds bounds, Quaternion rotation, float dist, float offX, float offY) =>
            new Pose(bounds.center - rotation * Vector3.forward * dist
                     + rotation * Vector3.right * offX + rotation * Vector3.up * offY, rotation);
    }
}
