using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>Pins RestTransport: envelope unwrapping, auth header, timeouts, and error parsing.</summary>
    public class RestTransportTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig(int dialogueTimeout = 30, int healthTimeout = 3) =>
            new EngineConfig
            {
                BaseUrl = "http://test-host",
                ApiKey = "test-key-abc",
                PlayerId = "player_demo",
                DialogueTimeoutSeconds = dialogueTimeout,
                HealthTimeoutSeconds = healthTimeout
            };

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Unwraps_OkEnvelope_On_Every_Route_Including_Dialogue()
        {
            var config = TestConfig();

            // dialogue route: data field should be extracted, success field absent
            var dlgSender = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            var dlgData = JObject.Parse(await new RestTransport(config, dlgSender)
                .SendAsync("POST", "/v1/dialogue", "{}", 30));

            Assert.That((string?)dlgData["session_id"],
                Is.EqualTo("player_demo:mira_innkeeper"), "dialogue data unwrapped");
            Assert.That(dlgData["success"], Is.Null, "success key absent after unwrap");

            // clock/advance route: different envelope, dict-typed data
            var clkSender = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clkData = JObject.Parse(await new RestTransport(config, clkSender)
                .SendAsync("POST", "/v1/clock/advance", "{}", 30));

            Assert.That(clkData["clock"], Is.Not.Null, "clock data unwrapped");
            Assert.That(clkData["success"], Is.Null, "success key absent after unwrap");
        }

        // -------------------------------------------------------------------------
        // Auth header
        // -------------------------------------------------------------------------

        [Test]
        public async Task Adds_Bearer_Auth_Header()
        {
            const string key = "my-secret";
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            await new RestTransport(new EngineConfig { ApiKey = key }, fake)
                .SendAsync("POST", "/v1/dialogue", "{}", 30);

            Assert.That(fake.LastHeaders!["Authorization"], Is.EqualTo($"Bearer {key}"));
        }

        // -------------------------------------------------------------------------
        // Timeouts
        // -------------------------------------------------------------------------

        [Test]
        public async Task Health_Uses_3s_Timeout()
        {
            const string healthJson = "{\"success\":true,\"data\":{\"status\":\"ok\",\"version\":\"7d8940f1\",\"contract_version\":1}}";
            var fake = new FakeHttpSender(200, healthJson);
            await new RestTransport(TestConfig(healthTimeout: 3), fake).SendHealthAsync();

            Assert.That(fake.LastTimeoutSeconds, Is.EqualTo(3));
        }

        [Test]
        public async Task Dialogue_Uses_30s_Timeout()
        {
            var fake = new FakeHttpSender(200, ReadFixture("dialogue_ok.json"));
            await new RestTransport(TestConfig(dialogueTimeout: 30), fake).SendDialogueAsync("{}");

            Assert.That(fake.LastTimeoutSeconds, Is.EqualTo(30));
        }

        // -------------------------------------------------------------------------
        // Error parsing
        // -------------------------------------------------------------------------

        [Test]
        public void Error_404_Fixture_Parses_Into_EngineError()
        {
            var fake = new FakeHttpSender(404, ReadFixture("error_404.json"));
            var ex = Assert.ThrowsAsync<EngineError>(() =>
                new RestTransport(TestConfig(), fake)
                    .SendAsync("GET", "/v1/graph/nodes/character/no_such_npc", null, 30));

            Assert.That(ex!.Status, Is.EqualTo(404));
            Assert.That(ex.Code, Is.EqualTo("http_404"));
        }

        [Test]
        public void Http_503_Preserves_Llm_Code()
        {
            const string llmJson = "{\"error\":{\"code\":\"llm_unavailable\",\"message\":\"LLM offline\",\"details\":[]}}";
            var fake = new FakeHttpSender(503, llmJson);
            var ex = Assert.ThrowsAsync<EngineError>(() =>
                new RestTransport(TestConfig(), fake)
                    .SendAsync("POST", "/v1/dialogue", "{}", 30));

            Assert.That(ex!.Status, Is.EqualTo(503));
            Assert.That(ex.Code, Is.EqualTo("llm_unavailable"));
        }

        // -------------------------------------------------------------------------
        // Fake sender
        // -------------------------------------------------------------------------

        sealed class FakeHttpSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;

            public int LastTimeoutSeconds { get; private set; }
            public IReadOnlyDictionary<string, string>? LastHeaders { get; private set; }

            public FakeHttpSender(int status, string body)
            {
                _status = status;
                _body = body;
            }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                LastTimeoutSeconds = timeoutSeconds;
                LastHeaders = headers;
                return Task.FromResult((_status, _body));
            }
        }
    }
}
