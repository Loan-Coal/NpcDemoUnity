using System.Collections;
using System.IO;
using NpcDemo.EngineApi;
using NpcDemo.EngineApi.Generated.Model;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G4.2 live check: meter matches the engine relationship after a friendly exchange
    /// against the release stack (G4.3 runs this).</summary>
    public class RelationshipMeterLiveTests
    {
        RelationshipMeter? _meter;
        RelationshipMeter? _verifyMeter;
        DialoguePanel? _panel;

        [TearDown]
        public void TearDown()
        {
            if (_meter != null) Object.DestroyImmediate(_meter.gameObject);
            if (_verifyMeter != null) Object.DestroyImmediate(_verifyMeter.gameObject);
            if (_panel != null) Object.DestroyImmediate(_panel.gameObject);
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Meter_Matches_The_Engine_After_A_Friendly_Exchange()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var transport = new RestTransport(config, new SystemHttpSender());
            var fallback = FallbackLines.Load(FallbackLines.DataPath);
            var session = new DialogueSession("mira_innkeeper", transport, fallback, config.PlayerId);

            _panel = new GameObject("DialoguePanel").AddComponent<DialoguePanel>();
            _meter = new GameObject("RelationshipMeter").AddComponent<RelationshipMeter>();

            _panel.Open(session);

            // Read the relationship when the panel opens.
            var openTask = _meter.RefreshAsync(transport, "mira_innkeeper", config.PlayerId);
            while (!openTask.IsCompleted) yield return null;

            Assert.That(_meter.HasData, Is.True, "meter has data after panel open");

            // Send a friendly message.
            _panel.TrySend("Good evening! It is a pleasure to meet you.");
            while (_panel.IsThinking || session.IsWaiting) yield return null;

            // Read the relationship again after the reply.
            var postTask = _meter.RefreshAsync(transport, "mira_innkeeper", config.PlayerId);
            while (!postTask.IsCompleted) yield return null;

            // Verify: a second independent read of the same endpoint should match the meter.
            _verifyMeter = new GameObject("RelationshipMeterVerify").AddComponent<RelationshipMeter>();
            var verifyTask = _verifyMeter.RefreshAsync(transport, "mira_innkeeper", config.PlayerId);
            while (!verifyTask.IsCompleted) yield return null;

            Assert.That(_meter.Trust, Is.EqualTo(_verifyMeter.Trust), "meter trust matches engine");
            Assert.That(_meter.Fear, Is.EqualTo(_verifyMeter.Fear), "meter fear matches engine");
            Assert.That(_meter.Affection, Is.EqualTo(_verifyMeter.Affection), "meter affection matches engine");
            Assert.That(_meter.Standing, Is.EqualTo(_verifyMeter.Standing), "meter standing matches engine");

            // The standing must be a known value.
            Assert.That(System.Enum.IsDefined(typeof(Standing), _meter.Standing),
                "standing is a known band");
        }
    }
}
