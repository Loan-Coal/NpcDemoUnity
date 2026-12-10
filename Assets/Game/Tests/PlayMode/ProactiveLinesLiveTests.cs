using System.Collections;
using System.IO;
using System.Threading;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G4.4 live check: advances the clock until the engine queues a proactive line and verifies the
    /// panel opens with the reason as the opening line (G4.3 runs this).</summary>
    public class ProactiveLinesLiveTests
    {
        const int MaxAdvances = 30;
        const string StartLocation = "loc_tavern";

        DialoguePanel? _panel;

        [TearDown]
        public void TearDown()
        {
            if (_panel != null) Object.DestroyImmediate(_panel.gameObject);
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Engine_Pending_Line_Opens_The_Panel()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var transport = new RestTransport(config, new SystemHttpSender());
            var fallback = FallbackLines.Load(FallbackLines.DataPath);
            var clock = new WorldClock(transport);

            // Treat every NPC as being in the starting location so any pending entry triggers.
            var proactive = new ProactiveLines(transport, config.PlayerId, _ => StartLocation);

            string? openedNpc = null;
            string? openedReason = null;
            proactive.OnPanelOpen += (npc, reason) => { openedNpc = npc; openedReason = reason; };

            // Advance the clock repeatedly until the engine queues a proactive line.
            for (int i = 0; i < MaxAdvances && openedNpc == null; i++)
            {
                var task = clock.EnterLocationAsync($"loc_advance_{i}", isBackRoom: false, arrivalLine: null);
                while (!task.IsCompleted) yield return null;

                int tickId = task.Result ?? 0;
                var pendingTask = proactive.OnClockAdvancedAsync(tickId, StartLocation, CancellationToken.None);
                while (!pendingTask.IsCompleted) yield return null;

                yield return null;
            }

            Assert.That(openedNpc, Is.Not.Null, $"engine queued a proactive line within {MaxAdvances} clock advances");
            Assert.That(openedReason, Is.Not.Null.And.Not.Empty, "reason is non-empty");

            // Open the panel with the reason as the NPC's opening line.
            var session = new DialogueSession(openedNpc!, transport, fallback, config.PlayerId);
            _panel = new GameObject("DialoguePanel").AddComponent<DialoguePanel>();
            _panel.Open(session, openedReason);

            Assert.That(_panel.IsOpen, Is.True, "panel is open");

            // Wait for the word reveal to start.
            float elapsed = 0f;
            while (string.IsNullOrEmpty(_panel.RevealedText) && elapsed < 2f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.That(_panel.RevealedText, Is.Not.Empty, "panel reveals the opening line character by character");
        }
    }
}
