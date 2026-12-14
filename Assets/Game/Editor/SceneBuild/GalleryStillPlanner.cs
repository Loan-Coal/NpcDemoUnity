using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Plans the review stills of a gallery scene that holds one kind of entry: an overview of the whole row plus
    /// detail stills, each framed from the renderer bounds of what it shows (see <see cref="GalleryStillFraming"/>).
    /// </summary>
    public static class GalleryStillPlanner
    {
        public const int OverviewWidth = 2560, OverviewHeight = 720;
        public const int DetailWidth = 1920, DetailHeight = 1080;

        /// <summary>Modular pieces per overview page: more in one frame and their labels are too small to read.</summary>
        public const int ModularPageSize = 8;

        /// <summary>Three-quarter close-ups per overview page.</summary>
        const int ModularGroups = 3;
        const float FlatShare = 0.25f;
        const float PatchWidth = 2.5f, PatchDepth = 1.4f, PatchPitch = 50f;

        /// <summary>Modular pieces face +Z (the exterior, with the stone base and trim); that is where the camera stands.</summary>
        const float ExteriorYaw = 180f, ThreeQuarterYaw = 20f;

        /// <summary>Wall and corner pieces that have a finished inner face, shown from behind in <c>modular_interior</c>.</summary>
        static readonly string[] InteriorIds =
        {
            "mkv_wall_plaster_straight", "mkv_wall_plaster_straight_base", "mkv_wall_plaster_door_flat",
            "mkv_wall_plaster_window_wide_flat", "mkv_wall_plaster_window_thin_round", "mkv_corner_interior_small",
        };

        /// <summary>Corner pieces modelled with their two outer walls towards -X and -Z, unlike the rest of the kit (+Z).</summary>
        static readonly string[] BackFacingCornerIds =
        {
            "mkv_overhang_plaster_corner", "mkv_overhang_plaster_corner_front",
            "mkv_overhang_unevenbrick_corner", "mkv_overhang_unevenbrick_corner_front",
        };

        /// <summary>The turn about Y that brings those two walls to +Z and -X, the sides the three-quarter camera sees.</summary>
        const float CornerTurn = 90f;

        /// <summary>
        /// Modular pieces from the exterior, in pages of <see cref="ModularPageSize"/> so every label stays readable
        /// however many pieces there are. Each page is a straight-on overview (<c>modular_gallery</c>,
        /// <c>modular_gallery_2</c>, ...; the row is mirrored so it reads in data order from the left) plus three
        /// three-quarter groups of its upright pieces. Then one raised still per flat piece (the floors), and
        /// <c>modular_interior</c> from behind.
        /// </summary>
        public static List<GalleryStill> Modular(Scene scene, GalleryData data)
        {
            var plan = new Plan(scene, data);
            plan.Turn(BackFacingCornerIds, CornerTurn);
            plan.MirrorRow();
            plan.AlignFronts();
            var yaw = ExteriorYaw - ThreeQuarterYaw;
            // Measure every page before the first still: adding a still hides the other pieces, and a hidden piece has no bounds.
            var flats = plan.Roots.Where(plan.IsFlat).ToList();
            var pages = Pages(plan.Roots, ModularPageSize);
            var groups = pages.Select(p => Partition(p.Where(r => !flats.Contains(r)).ToList(), ModularGroups)).ToList();
            var groupNumber = 1;
            for (var i = 0; i < pages.Count; i++)
            {
                var name = i == 0 ? "modular_gallery" : "modular_gallery_" + (i + 1);
                plan.Add(name, OverviewWidth, OverviewHeight, pages[i], labels: true, yaw: ExteriorYaw);
                foreach (var group in groups[i])
                    plan.Add("modular_group_" + groupNumber++, DetailWidth, DetailHeight, group, labels: true, yaw: yaw);
            }
            foreach (var flat in flats)
                plan.Add("modular_close_" + plan.IdOf(flat), DetailWidth, DetailHeight, new[] { flat }, labels: true, yaw: yaw);
            var interior = plan.Roots.Where(r => InteriorIds.Contains(plan.IdOf(r))).ToList();
            plan.Add("modular_interior", DetailWidth, DetailHeight, interior, labels: true, yaw: ThreeQuarterYaw);
            return plan.Stills;
        }

        /// <summary>
        /// Vegetation: the row, trees and shrubs apart (grouped by the id without its number), then one still per
        /// plant, because a 0.4 m shrub is lost next to a 5 m tree.
        /// </summary>
        public static List<GalleryStill> Vegetation(Scene scene, GalleryData data)
        {
            var plan = new Plan(scene, data);
            plan.Add("vegetation_gallery", DetailWidth, DetailHeight, plan.Roots, labels: true);
            var n = 1;
            var species = Enumerable.Range(0, plan.Roots.Count).GroupBy(i => Species(data.entries[i].id));
            foreach (var group in species)
                plan.Add("vegetation_group_" + n++, DetailWidth, DetailHeight,
                         group.Select(i => plan.Roots[i]).ToList(), labels: true);
            for (var i = 0; i < plan.Roots.Count; i++)
                plan.Add("vegetation_close_" + data.entries[i].id, DetailWidth, DetailHeight,
                         new[] { plan.Roots[i] }, labels: true);
            return plan.Stills;
        }

        static string Species(string id)
        {
            var cut = id.LastIndexOf('_');
            return cut > 0 ? id.Substring(0, cut) : id;
        }

        /// <summary>Ground surfaces: the row, then one close patch per surface to show tiling and detail.</summary>
        public static List<GalleryStill> Ground(Scene scene, GalleryData data)
        {
            var plan = new Plan(scene, data);
            plan.Add("ground_gallery", OverviewWidth, OverviewHeight, plan.Roots, labels: true);
            for (var i = 0; i < plan.Roots.Count; i++)
                plan.AddPatch("ground_close_" + data.entries[i].id, plan.Roots[i]);
            return plan.Stills;
        }

        static List<GalleryStill> Grouped(Scene scene, GalleryData data, string mainName, string prefix, int groups)
        {
            var plan = new Plan(scene, data);
            plan.Add(mainName, OverviewWidth, OverviewHeight, plan.Roots, labels: true);
            var n = 1;
            foreach (var group in Partition(plan.Roots, groups))
                plan.Add(prefix + n++, DetailWidth, DetailHeight, group, labels: true);
            return plan.Stills;
        }

        /// <summary>Splits the row into contiguous pages of <paramref name="size"/> entries; the last holds the rest.</summary>
        public static List<List<GameObject>> Pages(IReadOnlyList<GameObject> row, int size) =>
            Enumerable.Range(0, (row.Count + size - 1) / size)
                .Select(p => row.Skip(p * size).Take(size).ToList()).ToList();

        /// <summary>Splits the row into contiguous groups of about equal width.</summary>
        public static List<List<GameObject>> Partition(IReadOnlyList<GameObject> row, int groups)
        {
            var widths = row.Select(Width).ToList();
            var total = widths.Sum();
            var result = Enumerable.Range(0, groups).Select(_ => new List<GameObject>()).ToList();
            var cursor = 0f;
            for (var i = 0; i < row.Count; i++)
            {
                var middle = cursor + widths[i] * 0.5f;
                result[Mathf.Min(groups - 1, (int)(middle / total * groups))].Add(row[i]);
                cursor += widths[i];
            }
            return result.Where(g => g.Count > 0).ToList();
        }

        static float Width(GameObject go) =>
            GalleryRowLayout.TryGetBounds(go, out var b) ? b.size.x : GalleryRowLayout.MinContentWidth;

        sealed class Plan
        {
            public readonly List<GameObject> Roots;
            public readonly List<GalleryStill> Stills = new List<GalleryStill>();
            readonly Scene _scene;
            readonly List<GameObject> _everything = new List<GameObject>();
            readonly List<string> _ids;

            public Plan(Scene scene, GalleryData data)
            {
                _scene = scene;
                var roots = scene.GetRootGameObjects();
                _ids = data.entries.Select(e => e.id).ToList();
                Roots = _ids.Select(id => roots.Single(g => g.name.StartsWith(id + " | ", StringComparison.Ordinal))).ToList();
                _everything.AddRange(Roots);
            }

            public void Add(string name, int w, int h, IReadOnlyList<GameObject> group, bool labels, float yaw = 0f)
            {
                ShowOnly(group);
                var content = Union(group);
                var pitch = GalleryStillFraming.PitchFor(content);
                var rotation = Quaternion.Euler(pitch, yaw, 0f);
                var first = GalleryStillFraming.Fit(content, yaw, pitch, GalleryStillFraming.VerticalFov, (float)w / h);
                var framed = content;
                GameObject labelRoot = null;
                if (labels)
                {
                    var visibleHeight = 2f * Vector3.Distance(first.position, content.center)
                                        * Mathf.Tan(GalleryStillFraming.VerticalFov * 0.5f * Mathf.Deg2Rad);
                    labelRoot = GalleryStillLabels.Create(_scene, group, Ids(group), rotation, visibleHeight);
                    framed = Encapsulated(content, labelRoot);
                    labelRoot.SetActive(false);
                    _everything.Add(labelRoot);
                }
                Finish(name, w, h, yaw, pitch, framed, group, labelRoot);
            }

            public void AddPatch(string name, GameObject root)
            {
                ShowOnly(new[] { root });
                var b = Union(new[] { root });
                var patch = new Bounds(b.center, new Vector3(
                    Mathf.Min(b.size.x, PatchWidth), b.size.y, Mathf.Min(b.size.z, PatchDepth)));
                Finish(name, DetailWidth, DetailHeight, 0f, PatchPitch, patch, new[] { root }, null);
            }

            void Finish(string name, int w, int h, float yaw, float pitch, Bounds framed,
                        IReadOnlyList<GameObject> group, GameObject labelRoot)
            {
                var pose = GalleryStillFraming.Fit(framed, yaw, pitch, GalleryStillFraming.VerticalFov, (float)w / h);
                Stills.Add(new GalleryStill(name, w, h, pose, framed, group.ToList(), labelRoot, _everything));
            }

            public string IdOf(GameObject root) => _ids[Roots.IndexOf(root)];

            /// <summary>True for a piece much wider than it is tall (a floor tile), which a low camera sees edge-on.</summary>
            public bool IsFlat(GameObject root) =>
                GalleryRowLayout.TryGetBounds(root, out var b) && b.size.y < FlatShare * Mathf.Max(b.size.x, b.size.z);

            /// <summary>Mirrors the pieces' X positions about the row's middle, so a camera on the +Z side reads the row left to right.</summary>
            public void MirrorRow()
            {
                var spans = Roots.Select(r => GalleryRowLayout.TryGetBounds(r, out var b) ? b : default).ToList();
                var centre = (spans.Min(b => b.min.x) + spans.Max(b => b.max.x)) * 0.5f;
                for (var i = 0; i < Roots.Count; i++)
                {
                    var shift = 2f * (centre - spans[i].center.x);
                    Roots[i].transform.position += Vector3.right * shift;
                }
            }

            /// <summary>Turns the pieces with these ids about the vertical axis through their own middle.</summary>
            public void Turn(IReadOnlyCollection<string> ids, float degrees)
            {
                foreach (var root in Roots.Where(r => ids.Contains(IdOf(r))))
                    if (GalleryRowLayout.TryGetBounds(root, out var b))
                        root.transform.RotateAround(b.center, Vector3.up, degrees);
            }

            /// <summary>Puts every piece's +Z face on one line, so the labels in front of it sit under their own piece.</summary>
            public void AlignFronts()
            {
                foreach (var root in Roots)
                    if (GalleryRowLayout.TryGetBounds(root, out var b))
                        root.transform.position += Vector3.back * b.max.z;
            }

            void ShowOnly(IReadOnlyList<GameObject> group)
            {
                foreach (var go in _everything) go.SetActive(group.Contains(go));
            }

            IReadOnlyList<string> Ids(IReadOnlyList<GameObject> group) =>
                group.Select(g => _ids[Roots.IndexOf(g)]).ToList();

            static Bounds Union(IReadOnlyList<GameObject> group)
            {
                var found = false;
                var bounds = new Bounds();
                foreach (var go in group)
                {
                    if (!GalleryRowLayout.TryGetBounds(go, out var b)) continue;
                    if (found) bounds.Encapsulate(b); else bounds = b;
                    found = true;
                }
                return bounds;
            }

            static Bounds Encapsulated(Bounds content, GameObject labelRoot)
            {
                foreach (var r in labelRoot.GetComponentsInChildren<Renderer>())
                    content.Encapsulate(r.bounds);
                return content;
            }
        }
    }
}
