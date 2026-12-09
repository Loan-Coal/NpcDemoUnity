using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.3b: EmotionBadge sets and updates the emotion label via the fake transport.</summary>
    public class EmotionBadgeTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig FakeConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" };

        readonly List<GameObject> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
        }

        // ── RED anchor ───────────────────────────────────────────────────────

        /// <summary>G7.3b RED anchor: opening the panel fetches emotion and sets the badge label.</summary>
        [UnityTest]
        public IEnumerator Opening_The_Panel_Shows_The_Engine_Emotion()
        {
            var badge = MakeBadge();
            var fake = new FakeHttpSender(200, ReadFixture("emotion_ok.json"));
            var transport = new RestTransport(FakeConfig(), fake);

            var task = badge.OpenAsync(transport, "mira_innkeeper");
            while (!task.IsCompleted) yield return null;

            Assert.That(badge.HasData, Is.True, "HasData set after open");
            Assert.That(badge.Label, Is.EqualTo("agitated"), "label from emotion_ok.json");
        }

        // ── Reply with emotion changes badge ─────────────────────────────────

        [UnityTest]
        public IEnumerator Reply_With_Emotion_Changes_The_Badge()
        {
            var badge = MakeBadge();
            var openTask = badge.OpenAsync(
                new RestTransport(FakeConfig(), new FakeHttpSender(200, ReadFixture("emotion_ok.json"))),
                "mira_innkeeper");
            while (!openTask.IsCompleted) yield return null;

            Assert.That(badge.Label, Is.EqualTo("agitated"), "pre-condition: label from emotion_ok.json");

            badge.ApplyDialogueEmotion("happy");

            Assert.That(badge.Label, Is.EqualTo("happy"), "label updated from dialogue emotion");
        }

        // ── Null emotion leaves badge unchanged ───────────────────────────────

        [UnityTest]
        public IEnumerator Dialogue_Ok_Null_Emotion_Does_Not_Change_Badge()
        {
            var badge = MakeBadge();
            var openTask = badge.OpenAsync(
                new RestTransport(FakeConfig(), new FakeHttpSender(200, ReadFixture("emotion_ok.json"))),
                "mira_innkeeper");
            while (!openTask.IsCompleted) yield return null;

            Assert.That(badge.Label, Is.EqualTo("agitated"), "pre-condition");

            // dialogue_ok.json has "emotion": null; passing null must not change the label
            badge.ApplyDialogueEmotion(null);

            Assert.That(badge.Label, Is.EqualTo("agitated"), "null emotion in dialogue_ok.json must not change badge");
        }

        // ── Unknown label falls back to neutral ───────────────────────────────

        [UnityTest]
        public IEnumerator Unknown_Emotion_Label_Shows_As_Neutral()
        {
            var badge = MakeBadge();
            badge.ApplyDialogueEmotion("xyzzy_unknown_label");
            Assert.That(badge.Label, Is.EqualTo("neutral"), "unknown label falls back to neutral");
            yield return null;
        }

        // ── helpers ──────────────────────────────────────────────────────────

        EmotionBadge MakeBadge()
        {
            var go = new GameObject("EmotionBadge");
            _cleanup.Add(go);
            return go.AddComponent<EmotionBadge>();
        }

        sealed class FakeHttpSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;

            public FakeHttpSender(int status, string body) { _status = status; _body = body; }

            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => Task.FromResult((_status, _body));
        }
    }
}
