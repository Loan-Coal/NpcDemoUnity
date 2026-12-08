using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G4.4: ProactiveLines fetches pending intents after each tick, opens the panel for NPCs in the
    /// current location, buffers others and delivers them on arrival.</summary>
    public class ProactiveLinesTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", ClockTimeoutSeconds = 10 };

        // Wraps the pending data array in an OkEnvelope so RestTransport.Unwrap handles it.
        static string PendingEnvelope(string dataJson) =>
            $"{{\"success\":true,\"data\":{dataJson},\"meta\":null}}";

        static string OneIntentJson(string npcId, string reason, float score = 0.8f, int tick = 45) =>
            $"[{{\"intent_id\":\"i1\",\"npc_id\":\"{npcId}\",\"reason\":\"{reason}\"," +
            $"\"score\":{score.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}," +
            $"\"tick\":{tick},\"trigger_ref\":\"node_1\",\"trigger_type\":\"need\"}}]";

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Pending_Line_In_Location_Opens_Panel()
        {
            var body = PendingEnvelope(OneIntentJson("mira_innkeeper", "I need to speak with you."));
            var fake = new SingleResponseSender(body);
            var proactive = new ProactiveLines(TestConfig().WithTransport(fake), "player_demo",
                npcId => npcId == "mira_innkeeper" ? "loc_tavern" : null);

            string? openedNpc = null;
            string? openedReason = null;
            proactive.OnPanelOpen += (npc, reason) => { openedNpc = npc; openedReason = reason; };

            await proactive.OnClockAdvancedAsync(45, "loc_tavern");

            Assert.That(openedNpc, Is.EqualTo("mira_innkeeper"), "panel opens for the NPC in the current location");
            Assert.That(openedReason, Is.EqualTo("I need to speak with you."), "reason is the opening line");
        }

        // -------------------------------------------------------------------------
        // Empty queue opens nothing
        // -------------------------------------------------------------------------

        [Test]
        public async Task Empty_Pending_Opens_Nothing()
        {
            var fake = new SingleResponseSender(ReadFixture("pending_ok.json"));
            var proactive = new ProactiveLines(TestConfig().WithTransport(fake), "player_demo",
                _ => "loc_tavern");

            bool fired = false;
            proactive.OnPanelOpen += (_, _) => fired = true;

            await proactive.OnClockAdvancedAsync(45, "loc_tavern");

            Assert.That(fired, Is.False, "empty pending queue fires no event");
        }

        // -------------------------------------------------------------------------
        // Entry from elsewhere is buffered and delivers on arrival
        // -------------------------------------------------------------------------

        [Test]
        public async Task Entry_From_Elsewhere_Queued_Opens_On_Arrival()
        {
            var farBody = PendingEnvelope(OneIntentJson("mira_innkeeper", "Come find me.", 0.9f, 45));
            var emptyBody = PendingEnvelope("[]");
            var sender = new QueuedResponseSender(farBody, emptyBody);

            // mira_innkeeper is in loc_tavern; player starts in loc_market_square
            var proactive = new ProactiveLines(TestConfig().WithTransport(sender), "player_demo",
                npcId => npcId == "mira_innkeeper" ? "loc_tavern" : null);

            string? openedNpc = null;
            proactive.OnPanelOpen += (npc, _) => openedNpc = npc;

            // First advance: player in market, mira is at tavern → buffered
            await proactive.OnClockAdvancedAsync(45, "loc_market_square");
            Assert.That(openedNpc, Is.Null, "entry buffered while player is elsewhere");

            // Second advance: player arrives at tavern → fires
            await proactive.OnClockAdvancedAsync(46, "loc_tavern");
            Assert.That(openedNpc, Is.EqualTo("mira_innkeeper"), "buffered entry opens on arrival");
        }

        // -------------------------------------------------------------------------
        // Old entries (> 20 ticks) are dropped
        // -------------------------------------------------------------------------

        [Test]
        public async Task Old_Entry_Is_Dropped_After_Max_Age()
        {
            var body = PendingEnvelope(OneIntentJson("mira_innkeeper", "Old news.", 0.9f, 10));
            var emptyBody = PendingEnvelope("[]");
            var sender = new QueuedResponseSender(body, emptyBody);

            var proactive = new ProactiveLines(TestConfig().WithTransport(sender), "player_demo",
                npcId => npcId == "mira_innkeeper" ? "loc_tavern" : null);

            bool fired = false;
            proactive.OnPanelOpen += (_, _) => fired = true;

            // Buffer the entry at tick 10 while player is away
            await proactive.OnClockAdvancedAsync(10, "loc_market_square");
            // Arrive at tavern 21 ticks later → entry should be pruned
            await proactive.OnClockAdvancedAsync(31, "loc_tavern");

            Assert.That(fired, Is.False, "entry older than MaxQueueAgeTicks is dropped");
        }

        // -------------------------------------------------------------------------
        // Fake transports
        // -------------------------------------------------------------------------

        sealed class SingleResponseSender : IHttpSender
        {
            readonly string _body;
            public SingleResponseSender(string body) => _body = body;

            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => Task.FromResult((200, _body));
        }

        sealed class QueuedResponseSender : IHttpSender
        {
            readonly Queue<string> _queue = new();
            public QueuedResponseSender(params string[] responses)
            { foreach (var r in responses) _queue.Enqueue(r); }

            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => Task.FromResult((200, _queue.Dequeue()));
        }
    }

    // -------------------------------------------------------------------------
    // Helper extension – avoids duplicating RestTransport construction
    // -------------------------------------------------------------------------

    static class EngineConfigTestExtensions
    {
        internal static RestTransport WithTransport(this EngineConfig cfg, IHttpSender sender)
            => new RestTransport(cfg, sender);
    }
}
