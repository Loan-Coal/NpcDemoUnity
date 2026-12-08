using System.Collections;
using System.IO;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G4.1 live check: Mira replies in the panel against the release stack (G4.3 runs this).</summary>
    public class DialogueLiveTests
    {
        DialoguePanel? _panel;

        [TearDown]
        public void TearDown()
        {
            if (_panel != null) Object.DestroyImmediate(_panel.gameObject);
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Mira_Replies_In_The_Panel()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var transport = new RestTransport(config, new SystemHttpSender());
            var fallback = FallbackLines.Load(FallbackLines.DataPath);
            var session = new DialogueSession("mira_innkeeper", transport, fallback, config.PlayerId);

            _panel = new GameObject("DialoguePanel").AddComponent<DialoguePanel>();
            _panel.Open(session);

            _panel.TrySend("Good evening. Busy night?");

            while (_panel.IsThinking || session.IsWaiting) yield return null;

            Assert.That(session.LastReplyWasFallback, Is.False, "engine replied, not fallback");
            Assert.That(session.SessionId, Is.Not.Null.And.Not.Empty, "session_id was set");

            var fullReply = string.Join(" ", session.LastReplyWords);
            Assert.That(fullReply, Is.Not.Empty, "engine produced a non-empty reply");

            // Wait for the word reveal to complete (20 ms/word, generous 10 s cap).
            float elapsed = 0f;
            while (_panel.RevealedText != fullReply && elapsed < 10f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.That(_panel.RevealedText, Is.EqualTo(fullReply),
                "panel reveals the full reply word by word");
        }
    }
}
