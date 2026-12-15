using System.Globalization;
using System.Linq;
using System.Text;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>The world scene builder turns the layout into a greybox room per location, idempotently.</summary>
    public class WorldSceneBuilderTests
    {
        private static Scene FreshScene() =>
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        private static GameObject[] AllObjects(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .ToArray();

        [Test]
        public void Populate_Builds_A_Room_Per_Location()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);

            var roots = SceneManager.GetActiveScene().GetRootGameObjects().Select(g => g.name).ToArray();
            foreach (var loc in layout.locations)
            {
                Assert.That(roots, Contains.Item(loc.id), $"room root for {loc.id}");
            }
            Assert.That(roots, Contains.Item(WorldSceneBuilder.CameraName));
            Assert.That(roots, Contains.Item(WorldSceneBuilder.LightName));
        }

        [Test]
        public void World_Camera_Has_A_Brain_And_A_Follow_Camera_Targets_The_Player()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var all = AllObjects(SceneManager.GetActiveScene());

            var cam = all.Single(go => go.name == WorldSceneBuilder.CameraName);
            Assert.That(cam.CompareTag("MainCamera"), Is.True);
            Assert.That(cam.GetComponent("CinemachineBrain"), Is.Not.Null, "WorldCamera has a CinemachineBrain");
            var follow = all.Select(go => go.GetComponent<NpcDemo.Presentation.FollowCamera>())
                .SingleOrDefault(f => f != null);
            Assert.That(follow, Is.Not.Null, "the builder adds a FollowCamera");
            var player = all.Single(go => go.name == WorldSceneBuilder.PlayerName);
            var cm = follow.GetComponent("CinemachineCamera");
            Assert.That(cm, Is.Not.Null, "FollowCamera sits on a CinemachineCamera");
            var target = (Transform)cm.GetType().GetProperty("Follow").GetValue(cm);
            Assert.That(target, Is.EqualTo(player.transform), "the follow camera targets the player");
        }

        [Test]
        public void Built_Scene_Has_One_DialogueView_With_Panel_And_Dialogue_Camera()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var views = AllObjects(SceneManager.GetActiveScene())
                .Select(go => go.GetComponent<NpcDemo.Presentation.DialogueView>())
                .Where(v => v != null).ToArray();

            Assert.That(views, Has.Length.EqualTo(1), "one DialogueView");
            Assert.That(views[0].Panel != null, Is.True, "its panel is set");
            Assert.That(views[0].DialogueCamera != null, Is.True, "its dialogue camera is set");
        }

        [Test]
        public void Every_Placed_Body_With_Dialogue_Blendshapes_Has_A_FaceDriver()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var bodies = AllObjects(SceneManager.GetActiveScene())
                .Select(go => go.GetComponent<NpcDemo.Presentation.NpcMarker>())
                .Where(m => m != null)
                .Select(m => m.transform.root)
                .Distinct().ToArray();

            var faced = bodies.Where(NpcDemo.Presentation.DialogueCamera.HasUsableBlendshapes).ToArray();
            Assert.That(faced, Is.Not.Empty, "at least one placed body (Lira) has the dialogue blendshapes");
            foreach (var body in faced)
            {
                Assert.That(body.GetComponentInChildren<NpcDemo.Presentation.FaceDriver>(true) != null, Is.True,
                    $"{body.name} has the dialogue blendshapes and a FaceDriver");
            }
        }

        [Test]
        public void Each_Room_Has_A_Spawn_And_Door_Triggers()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var all = AllObjects(SceneManager.GetActiveScene());

            foreach (var loc in layout.locations)
            {
                Assert.That(all.Count(go => go.name == WorldSceneBuilder.SpawnName
                        && go.transform.parent != null && go.transform.parent.name == loc.id),
                    Is.EqualTo(1), $"{loc.id} has one spawn marker");
                foreach (var door in loc.doors)
                {
                    var trigger = all.SingleOrDefault(go => go.name == door.id)?.GetComponent<BoxCollider>();
                    Assert.That(trigger, Is.Not.Null, $"door {door.id} exists");
                    Assert.That(trigger.isTrigger, Is.True, $"door {door.id} is a trigger");
                }
            }
        }

        [Test]
        public void Every_Door_Has_A_TravelDoor_A_Panel_Without_Collider_And_A_Sign()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var all = AllObjects(SceneManager.GetActiveScene());

            foreach (var loc in layout.locations)
            {
                foreach (var door in loc.doors)
                {
                    var go = all.Single(g => g.name == door.id);
                    var travel = go.GetComponent<NpcDemo.Presentation.TravelDoor>();
                    Assert.That(travel, Is.Not.Null, $"{door.id} has a TravelDoor");
                    Assert.That(travel.DestinationId, Is.EqualTo(door.to), $"{door.id} leads to {door.to}");

                    var children = go.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.gameObject != go).Select(t => t.gameObject).ToArray();
                    Assert.That(children.Any(c => c.GetComponent<MeshRenderer>() is { enabled: true }),
                        Is.True, $"{door.id} has a visible panel");
                    Assert.That(go.GetComponentsInChildren<Collider>(true).Count(c => c.gameObject != go),
                        Is.EqualTo(0), $"{door.id}: the panel and sign have no collider");

                    var displayName = layout.locations.Single(l => l.id == door.to).displayName;
                    Assert.That(go.GetComponentsInChildren<Component>(true).Any(c => TextOf(c) == displayName),
                        Is.True, $"{door.id} has a sign reading '{displayName}'");
                }
            }
        }

        private static string TextOf(Component c)
        {
            if (c == null) return null;
            var prop = c.GetType().GetProperty("text");
            return prop != null && prop.PropertyType == typeof(string) ? (string)prop.GetValue(c) : null;
        }

        private static readonly string[] SliceIds =
        {
            "mkv_corner_exterior_brick", "mkv_corner_exterior_wood", "mkv_corner_interior_small", "mkv_floor_brick",
            "mkv_roof_2x4_roundtile", "mkv_roof_front_brick4", "mkv_wall_plaster_door_flat",
            "mkv_wall_plaster_straight", "mkv_wall_plaster_straight_base", "mkv_wall_plaster_window_thin_round",
            "mkv_wall_plaster_window_wide_flat",
            "wine_barrel_01", "wooden_crate_01", "wooden_bucket_01", "wooden_lantern_01", "wooden_broom",
            "cobblestone_floor_05", "leafy_grass", "dirt_floor",
            "quiver_tree_01", "quiver_tree_02", "shrub_01", "shrub_02",
            "lira_fence", "mira_innkeeper",
        };

        [Test]
        public void Village_Slice_Places_Every_Slice_Asset()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            var gallery = GalleryData.Load(GalleryData.GalleryDataPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var room = SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "village_slice");
            var sourcePaths = room.GetComponentsInChildren<Transform>(true)
                .Select(t => PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject))
                .Where(src => src != null)
                .Select(AssetDatabase.GetAssetPath)
                .ToArray();

            Assert.That(SliceIds, Has.Length.EqualTo(25));
            foreach (var id in SliceIds)
            {
                var entry = gallery.entries.SingleOrDefault(e => e.id == id);
                Assert.That(entry, Is.Not.Null, $"art_gallery.json has an entry for slice id {id}");
                Assert.That(sourcePaths, Contains.Item(entry.path),
                    $"village_slice holds an instance of {id} loaded from {entry.path}");
            }
        }

        [Test]
        public void Fire_Pits_Lie_Flat_On_The_Floor()
        {
            const string PitPrefix = "stone_fire_pit_";
            const float MaxHeight = 0.5f, MinWidth = 1.3f, FloorTolerance = 0.02f;
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var pits = AllObjects(SceneManager.GetActiveScene())
                .Where(go => go.name.StartsWith(PitPrefix) && go.transform.parent != null
                    && layout.locations.Any(l => l.id == go.transform.parent.name))
                .ToArray();

            Assert.That(pits, Is.Not.Empty, "the layout places stone_fire_pit");
            foreach (var pit in pits)
            {
                var loc = layout.locations.Single(l => l.id == pit.transform.parent.name);
                var index = int.Parse(pit.name.Substring(PitPrefix.Length), CultureInfo.InvariantCulture);
                var floorY = loc.position.y + loc.placements[index].position.y;
                var renderers = pit.GetComponentsInChildren<Renderer>();
                Assert.That(renderers, Is.Not.Empty, $"{pit.name} has a mesh");
                var bounds = renderers[0].bounds;
                foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);

                Assert.That(bounds.size.y, Is.LessThan(MaxHeight), $"{loc.id}/{pit.name} is flat, not on its edge");
                Assert.That(bounds.size.x, Is.GreaterThan(MinWidth), $"{loc.id}/{pit.name} is wide along x");
                Assert.That(bounds.size.z, Is.GreaterThan(MinWidth), $"{loc.id}/{pit.name} is wide along z");
                Assert.That(bounds.min.y, Is.EqualTo(floorY).Within(FloorTolerance),
                    $"{loc.id}/{pit.name} rests on the floor");
            }
        }

        [Test]
        public void Rebuild_Produces_Identical_Content()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var first = Signature(SceneManager.GetActiveScene());

            WorldSceneBuilder.Populate(FreshScene(), layout);
            var second = Signature(SceneManager.GetActiveScene());

            Assert.That(second, Is.EqualTo(first),
                "two builds from the same layout produce the same hierarchy, components and serialized values");
        }

        /// <summary>
        /// A canonical, order-independent string of the scene's hierarchy, component types and the serialized
        /// values the greybox cares about. Two content-identical scenes hash to the same signature even though
        /// Unity assigns each build fresh random local fileIDs (ISSUE-002).
        /// </summary>
        private static string Signature(Scene scene)
        {
            var sb = new StringBuilder();
            foreach (var root in scene.GetRootGameObjects().OrderBy(g => g.name, System.StringComparer.Ordinal))
            {
                AppendObject(sb, root, 0);
            }
            return sb.ToString();
        }

        private static void AppendObject(StringBuilder sb, GameObject go, int depth)
        {
            var t = go.transform;
            sb.Append(new string(' ', depth * 2)).Append(go.name)
                .Append("|c:").Append(ComponentTypes(go))
                .Append("|p:").Append(Fmt(t.localPosition))
                .Append("|r:").Append(Fmt(t.localEulerAngles))
                .Append("|s:").Append(Fmt(t.localScale));
            if (go.TryGetComponent<BoxCollider>(out var box))
            {
                sb.Append("|box:").Append(box.isTrigger).Append(',').Append(Fmt(box.size)).Append(',').Append(Fmt(box.center));
            }
            sb.Append('\n');
            foreach (Transform child in ChildrenInOrder(t))
            {
                AppendObject(sb, child.gameObject, depth + 1);
            }
        }

        private static string ComponentTypes(GameObject go) =>
            string.Join(",", go.GetComponents<Component>()
                .Where(c => c != null)
                .Select(c => c.GetType().FullName)
                .OrderBy(n => n, System.StringComparer.Ordinal));

        private static System.Collections.Generic.IEnumerable<Transform> ChildrenInOrder(Transform parent) =>
            Enumerable.Range(0, parent.childCount).Select(parent.GetChild)
                .OrderBy(c => c.name, System.StringComparer.Ordinal);

        private static string Fmt(Vector3 v) => string.Format(CultureInfo.InvariantCulture,
            "({0:F4},{1:F4},{2:F4})", v.x, v.y, v.z);
    }
}
