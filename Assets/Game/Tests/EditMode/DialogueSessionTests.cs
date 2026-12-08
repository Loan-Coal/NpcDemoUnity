using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G4.1: DialogueSession request/reply, session id continuity, word reveal, badge and timeout fallback.</summary>
    public class DialogueSessionTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        const string FallbackJson =
            "{\"lines\":[{\"npc_id\":\"mira_innkeeper\",\"line\":\"The inn's a bit busy right now.\"}]}";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = "player_demo",
                DialogueTimeoutSeconds = 30 };

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Timeout_Yields_Fallback_Line()
        {
            var fake = new TimeoutHttpSender();
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hello");

            Assert.That(session.LastReplyWasFallback, Is.True, "timeout yields fallback flag");
            Assert.That(session.LastReplyWords, Is.Not.Empty, "fallback line is set as words");
            Assert.That(string.Join(" ", session.LastReplyWords),
                Is.EqualTo("The inn's a bit busy right now."), "fallback text matches authored line");
        }

        // -------------------------------------------------------------------------
        // OK response
        // -------------------------------------------------------------------------

        [Test]
        public async Task Ok_Response_Sets_Last_Reply_Words()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Good evening. Busy night?");

            Assert.That(session.LastReplyWasFallback, Is.False, "not a fallback");
            Assert.That(session.LastReplyWords, Is.Not.Empty, "reply split into words");
            Assert.That(string.Join(" ", session.LastReplyWords),
                Does.Contain("Good evening"), "first words come from the fixture response");
        }

        [Test]
        public async Task Ok_Response_Sets_Session_Id()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hello");

            Assert.That(session.SessionId, Is.EqualTo("player_demo:mira_innkeeper"),
                "session_id from fixture");
        }

        [Test]
        public async Task Second_Turn_Sends_Session_Id()
        {
            var recording = new RecordingHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), recording), fallback, "player_demo");

            await session.SendAsync("First message");
            await session.SendAsync("Second message");

            var lastBody = JObject.Parse(recording.LastRequestBody!);
            Assert.That((string?)lastBody["session_id"],
                Is.EqualTo("player_demo:mira_innkeeper"), "session_id sent back on second turn");
        }

        // -------------------------------------------------------------------------
        // memories_recalled badge
        // -------------------------------------------------------------------------

        [Test]
        public async Task Memories_Empty_In_Fixture_Badge_Hidden()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hello");

            Assert.That(session.MemoriesRecalled.Count, Is.EqualTo(0),
                "dialogue_ok.json has empty memories_recalled; badge should be hidden");
        }

        [Test]
        public async Task Memories_NonEmpty_Badge_Shown()
        {
            var body = BuildDialogueJson("She says this.", new[] { "node_001", "node_002" }, "sess1");
            var fake = new FakeHttpSender(200, body);
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hello");

            Assert.That(session.MemoriesRecalled.Count, Is.EqualTo(2), "two memories recalled");
        }

        // -------------------------------------------------------------------------
        // Word reveal
        // -------------------------------------------------------------------------

        [Test]
        public async Task Reply_Split_Into_Individual_Words()
        {
            var body = BuildDialogueJson("One two three.", new string[0], "s1");
            var fake = new FakeHttpSender(200, body);
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hi");

            Assert.That(session.LastReplyWords, Is.EqualTo(new[] { "One", "two", "three." }),
                "each space-separated token is one word entry");
        }

        // -------------------------------------------------------------------------
        // Input validation
        // -------------------------------------------------------------------------

        [Test]
        public void ValidateInput_Rejects_Empty()
        {
            Assert.That(DialogueSession.ValidateInput(""), Is.Not.Null);
            Assert.That(DialogueSession.ValidateInput(null!), Is.Not.Null);
        }

        [Test]
        public void ValidateInput_Rejects_Over_1000_Chars()
        {
            var msg = new string('a', 1001);
            Assert.That(DialogueSession.ValidateInput(msg), Is.Not.Null);
        }

        [Test]
        public void ValidateInput_Accepts_1_Char()
        {
            Assert.That(DialogueSession.ValidateInput("x"), Is.Null);
        }

        [Test]
        public void ValidateInput_Accepts_1000_Chars()
        {
            Assert.That(DialogueSession.ValidateInput(new string('a', 1000)), Is.Null);
        }

        // -------------------------------------------------------------------------
        // History
        // -------------------------------------------------------------------------

        [Test]
        public async Task History_Trims_To_Four_Exchanges()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            for (int i = 0; i < 5; i++)
                await session.SendAsync($"Message {i}");

            Assert.That(session.History.Count, Is.EqualTo(4), "history capped at 4 exchanges");
            Assert.That(session.History[0].PlayerMessage, Is.EqualTo("Message 1"),
                "oldest kept is the second message");
        }

        // -------------------------------------------------------------------------
        // IsWaiting
        // -------------------------------------------------------------------------

        [Test]
        public async Task IsWaiting_False_After_Send()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var fallback = FallbackLines.Parse(FallbackJson, "test");
            var session = new DialogueSession("mira_innkeeper",
                new RestTransport(TestConfig(), fake), fallback, "player_demo");

            await session.SendAsync("Hello");

            Assert.That(session.IsWaiting, Is.False, "IsWaiting resets after the round-trip");
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        static string BuildDialogueJson(string npcResponse, string[] memories, string sessionId)
        {
            var arr = new JArray();
            foreach (var m in memories) arr.Add(m);
            var data = new JObject
            {
                ["npc_response"] = npcResponse,
                ["session_id"] = sessionId,
                ["memories_recalled"] = arr
            };
            return new JObject { ["success"] = true, ["data"] = data }.ToString(Newtonsoft.Json.Formatting.None);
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

        sealed class TimeoutHttpSender : IHttpSender
        {
            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => throw new TaskCanceledException("simulated timeout");
        }

        sealed class RecordingHttpSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;
            public string? LastRequestBody { get; private set; }
            public RecordingHttpSender(int status, string body) { _status = status; _body = body; }
            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                LastRequestBody = jsonBody;
                return Task.FromResult((_status, _body));
            }
        }
    }
}
