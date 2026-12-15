using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G8.1: each dressed set of the built Thornfield scene holds at least 60 fps averaged over 10 s.</summary>
    public class WorldSetsFrameRateTests
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const float MeasureSec = 10f;
        const float MinAverageFps = 60f;
        const float PlayerLift = 0.1f;
        const float SettleSec = 1f;
        static readonly Regex PlacedName = new(@"_\d{3}$");

        static readonly string[] SetIds =
        {
            "loc_tavern", "loc_tavern_backroom", "loc_market_square", "loc_guard_barracks", "loc_village_hub",
        };

        [UnityTest, Timeout(60000)]
        public IEnumerator Set_Averages_At_Least_60_Fps_Over_10_Seconds([ValueSource(nameof(SetIds))] string locationId)
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return new WaitForFixedUpdate();
            var room = SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == locationId);
            var placed = Enumerable.Range(0, room.transform.childCount)
                .Select(room.transform.GetChild).Count(c => PlacedName.IsMatch(c.name));
            Assert.That(placed, Is.GreaterThan(0), $"{locationId} holds placed kit pieces and props to measure");

            MovePlayerTo(room.transform.Find("Spawn").position);
            yield return new WaitForSecondsRealtime(SettleSec);

            var frames = 0;
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < MeasureSec)
            {
                frames++;
                yield return null;
            }

            var fps = frames / (Time.realtimeSinceStartup - start);
            Assert.That(fps, Is.GreaterThanOrEqualTo(MinAverageFps), $"{locationId} averaged {fps:F1} fps");
        }

        static void MovePlayerTo(Vector3 position)
        {
            var player = GameObject.FindWithTag("Player");
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position + Vector3.up * PlayerLift;
            controller.enabled = true;
        }
    }
}
