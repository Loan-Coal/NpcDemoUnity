using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>The Smoke scene builder produces the objects the agent playbook reads back.</summary>
    public class SmokeSceneBuilderTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void Populate_Creates_Camera_Light_Capsule_And_Text()
        {
            SmokeSceneBuilder.Populate(_scene);

            var all = _scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .ToArray();
            GameObject Find(string name) => all.SingleOrDefault(go => go.name == name);

            Assert.That(Find(SmokeSceneBuilder.CameraName)?.GetComponent<Camera>(), Is.Not.Null);
            Assert.That(Find(SmokeSceneBuilder.CameraName)?.tag, Is.EqualTo("MainCamera"));
            Assert.That(Find(SmokeSceneBuilder.LightName)?.GetComponent<Light>()?.type, Is.EqualTo(LightType.Directional));
            Assert.That(Find(SmokeSceneBuilder.CapsuleName)?.GetComponent<MeshFilter>()?.sharedMesh, Is.Not.Null);
            Assert.That(Find(SmokeSceneBuilder.TextName)?.GetComponent<Text>()?.text, Is.EqualTo(SmokeSceneBuilder.TextContent));
        }
    }
}
