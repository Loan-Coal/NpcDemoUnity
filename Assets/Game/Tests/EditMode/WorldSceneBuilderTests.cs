using System.Globalization;
using System.Linq;
using System.Text;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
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
