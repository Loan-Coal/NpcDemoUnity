using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G8.2a: each location has a key light under its room root, named KeyLight, whose colour temperature
    /// (K) and pitch (Light euler x, degrees) match that location's entry in lighting.json.</summary>
    public class LightingTests
    {
        const string ReviewDir = "docs/review/G8.2a";
        const float AngleTolerance = 0.5f;
        const float KelvinTolerance = 1f;

        static readonly string[] LocationIds =
        {
            "loc_tavern", "loc_tavern_backroom", "loc_market_square", "loc_guard_barracks",
        };

        static JObject Entry(string id)
        {
            var root = JObject.Parse(File.ReadAllText(LightingBuilder.LightingPath));
            return (JObject)root["locations"].Single(l => (string)l["id"] == id)["keyLight"];
        }

        static Light KeyLightOf(Scene scene, string id)
        {
            var room = scene.GetRootGameObjects().Single(g => g.name == id);
            return room.GetComponentsInChildren<Light>(true).Single(l => l.name == LightingBuilder.KeyLightName);
        }

        static Scene BuiltScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldSceneBuilder.Populate(scene, WorldLayout.Load(WorldLayout.LayoutPath));
            LightingBuilder.Apply(scene);
            return scene;
        }

        [Test]
        public void Lighting_Data_Has_Kelvin_And_Pitch_For_Every_Location()
        {
            foreach (var id in LocationIds)
            {
                var key = Entry(id);
                Assert.That((float)key["kelvin"], Is.GreaterThan(1000f), $"{id} kelvin");
                Assert.That(key["pitch"], Is.Not.Null, $"{id} pitch");
            }
        }

        [Test]
        public void Tavern_Hearth_Is_Warm_And_Market_Sun_Is_Low()
        {
            Assert.That((float)Entry("loc_tavern")["kelvin"], Is.InRange(2700f, 3200f), "hearth 2700-3200 K");
            Assert.That((float)Entry("loc_market_square")["pitch"], Is.InRange(15f, 25f), "market sun 15-25 deg");
            Assert.That((float)Entry("loc_guard_barracks")["kelvin"],
                Is.GreaterThan((float)Entry("loc_market_square")["kelvin"]), "barracks colder than market");
        }

        [TestCaseSource(nameof(LocationIds))]
        public void Built_Key_Light_Matches_Lighting_Json(string id)
        {
            var scene = BuiltScene();
            var key = Entry(id);

            var light = KeyLightOf(scene, id);

            Assert.That(light.useColorTemperature, Is.True, $"{id} uses colour temperature");
            Assert.That(light.colorTemperature, Is.EqualTo((float)key["kelvin"]).Within(KelvinTolerance), $"{id} kelvin");
            Assert.That(Mathf.DeltaAngle(light.transform.eulerAngles.x, (float)key["pitch"]), Is.EqualTo(0f).Within(AngleTolerance),
                $"{id} pitch");
        }

        [TestCaseSource(nameof(LocationIds))]
        public void Saved_Thornfield_Scene_Key_Light_Matches_Lighting_Json(string id)
        {
            var scene = EditorSceneManager.OpenScene(WorldSceneBuilder.ScenePath, OpenSceneMode.Single);
            var key = Entry(id);

            var light = KeyLightOf(scene, id);

            Assert.That(light.colorTemperature, Is.EqualTo((float)key["kelvin"]).Within(KelvinTolerance), $"{id} kelvin");
            Assert.That(Mathf.DeltaAngle(light.transform.eulerAngles.x, (float)key["pitch"]), Is.EqualTo(0f).Within(AngleTolerance),
                $"{id} pitch");
        }

        [TestCaseSource(nameof(LocationIds))]
        public void Review_Render_Exists_Per_Location(string id)
        {
            var path = Path.Combine(ReviewDir, id + ".png");

            Assert.That(File.Exists(path), Is.True, $"render {path}");
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000), $"{path} is a real image");
        }
    }
}
