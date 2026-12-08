using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>Pins FallbackLines: per-NPC canned lines returned on timeout, engine-down, and any 503 llm_* code,
    /// after exactly one request (docs/GAME_DESIGN.md §4, task G1.2b).</summary>
    public class FallbackLinesTests
    {
        const string MiraId = "mira_innkeeper";
        const string MiraLine = "Busy right now.";

        static FallbackLines MinimalFallback() => FallbackLines.Parse(
            "{\"lines\":[{\"npc_id\":\"mira_innkeeper\",\"line\":\"Busy right now.\"}]}",
            "test");

        static RestTransport TransportWith(IHttpSender sender) =>
            new RestTransport(new EngineConfig { BaseUrl = "http://test", ApiKey = "k" }, sender);

        static string LlmErrorJson(string code) =>
            $"{{\"error\":{{\"code\":\"{code}\",\"message\":\"LLM offline\",\"details\":[]}}}}";

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Engine_Down_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new ThrowingSender(new HttpRequestException("engine down"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        // -------------------------------------------------------------------------
        // Timeout
        // -------------------------------------------------------------------------

        [Test]
        public async Task Timeout_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new ThrowingSender(new TimeoutException("timed out"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        // -------------------------------------------------------------------------
        // 503 llm_* codes
        // -------------------------------------------------------------------------

        [Test]
        public async Task Llm_Unavailable_503_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new FixedSender(503, LlmErrorJson("llm_unavailable"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        [Test]
        public async Task Llm_Timeout_503_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new FixedSender(503, LlmErrorJson("llm_timeout"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        [Test]
        public async Task Llm_Invalid_Output_503_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new FixedSender(503, LlmErrorJson("llm_invalid_output"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        [Test]
        public async Task Llm_Output_Blocked_503_Yields_Npc_Line()
        {
            var fb = MinimalFallback();
            var sender = new FixedSender(503, LlmErrorJson("llm_output_blocked"));

            var result = await fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None);

            Assert.That(result, Is.EqualTo(MiraLine));
            Assert.That(sender.CallCount, Is.EqualTo(1), "exactly one attempt");
        }

        // -------------------------------------------------------------------------
        // Non-llm errors must propagate
        // -------------------------------------------------------------------------

        [Test]
        public void Non_Llm_Engine_Error_Rethrows()
        {
            var fb = MinimalFallback();
            var sender = new FixedSender(404,
                "{\"error\":{\"code\":\"http_404\",\"message\":\"not found\",\"details\":[]}}");

            Assert.ThrowsAsync<EngineError>(() =>
                fb.SendDialogueWithFallbackAsync(TransportWith(sender), MiraId, "{}", CancellationToken.None));
        }

        // -------------------------------------------------------------------------
        // Data coverage
        // -------------------------------------------------------------------------

        [Test]
        public void All_Five_Npcs_Have_A_Line()
        {
            var fb = FallbackLines.Load(FallbackLines.DataPath);

            foreach (var npcId in new[] { "mira_innkeeper", "lira_fence", "aldric_merchant", "captain_sorn", "old_henryk" })
            {
                var line = fb.GetLine(npcId);
                Assert.That(line, Is.Not.Null.And.Not.Empty, $"{npcId} has a fallback line");
            }
        }

        // -------------------------------------------------------------------------
        // Fake senders
        // -------------------------------------------------------------------------

        sealed class ThrowingSender : IHttpSender
        {
            readonly Exception _ex;
            public int CallCount { get; private set; }

            public ThrowingSender(Exception ex) { _ex = ex; }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                CallCount++;
                throw _ex;
            }
        }

        sealed class FixedSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;
            public int CallCount { get; private set; }

            public FixedSender(int status, string body) { _status = status; _body = body; }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                CallCount++;
                return Task.FromResult((_status, _body));
            }
        }
    }
}
