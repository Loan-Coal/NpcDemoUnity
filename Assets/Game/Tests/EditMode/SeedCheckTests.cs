using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;
using System.Threading;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>SeedCheck: validates npc_ids from the engine character list against npc_bodies.json at startup.</summary>
    public class SeedCheckTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" };

        static string WrapArray(string arrayJson) =>
            $"{{\"success\":true,\"data\":{arrayJson},\"meta\":{{\"limit\":50,\"offset\":0}}}}";

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Unmapped_Id_Fails_With_List()
        {
            var bodyJson = WrapArray(@"[{""id"":""mira_innkeeper"",""is_player"":false}]");
            var fake = new FakeHttpSender(200, bodyJson);
            var check = new SeedCheck(new RestTransport(TestConfig(), fake));

            var npcBodies = new Dictionary<string, string>
            {
                ["mira_innkeeper"] = "body_mira_innkeeper",
                ["ghost_npc"] = "OffScreen"
            };

            var error = await check.RunAsync(npcBodies);

            Assert.That(error, Is.Not.Null, "should fail when map has an id not in engine");
            Assert.That(error, Does.Contain("ghost_npc"), "error lists the unmapped id");
        }

        // -------------------------------------------------------------------------
        // Missing id (in engine, absent from map)
        // -------------------------------------------------------------------------

        [Test]
        public async Task Missing_Id_Fails_With_List()
        {
            var bodyJson = WrapArray(
                @"[{""id"":""mira_innkeeper"",""is_player"":false},{""id"":""lira_fence"",""is_player"":false}]");
            var fake = new FakeHttpSender(200, bodyJson);
            var check = new SeedCheck(new RestTransport(TestConfig(), fake));

            var npcBodies = new Dictionary<string, string>
            {
                ["mira_innkeeper"] = "body_mira_innkeeper"
                // lira_fence is in the engine but absent from the map
            };

            var error = await check.RunAsync(npcBodies);

            Assert.That(error, Is.Not.Null, "should fail when engine has an id not in map");
            Assert.That(error, Does.Contain("lira_fence"), "error lists the missing id");
        }

        // -------------------------------------------------------------------------
        // Shipped map passes with the full character_nodes.json fixture
        // -------------------------------------------------------------------------

        [Test]
        public async Task Ships_Map_Passes_With_Character_Nodes_Fixture()
        {
            var fake = new FakeHttpSender(200, ReadFixture("character_nodes.json"));
            var check = new SeedCheck(new RestTransport(TestConfig(), fake));

            var error = await check.RunAsync(ShippedMap());

            Assert.That(error, Is.Null, "shipped map must pass against the engine-v0.1.0 fixture");
        }

        // -------------------------------------------------------------------------
        // Same but served in several pages
        // -------------------------------------------------------------------------

        [Test]
        public async Task Ships_Map_Passes_When_Served_In_Several_Pages()
        {
            // Split the 15 characters 8 / 7 at page size 8.
            // Page 1: 8 chars (exactly page size → continue)
            // Page 2: 7 chars (less than page size → stop)
            var page1 = WrapPagedArray(BuildMinimalCharArray(
                ("aldric_merchant", false), ("bren_smith", false),
                ("captain_sorn", false), ("dorn_dockmaster", false),
                ("garrick_deserter", false), ("harwick_guard", false),
                ("lira_fence", false), ("mira_innkeeper", false)),
                limit: 8);
            var page2 = WrapPagedArray(BuildMinimalCharArray(
                ("nel_pickpocket", false), ("nessa_priestess", false),
                ("old_henryk", false), ("player_demo", true),
                ("sera_barmaid", false), ("tilda_herbalist", false),
                ("vex_spymaster", false)),
                limit: 8);

            var fake = new MultiResponseFakeHttpSender(new[] { page1, page2 });
            var check = new SeedCheck(new RestTransport(TestConfig(), fake), pageSize: 8);

            var error = await check.RunAsync(ShippedMap());

            Assert.That(error, Is.Null, "shipped map passes when the character list arrives in two pages");
            Assert.That(fake.CallCount, Is.EqualTo(2), "exactly two pages fetched");
        }

        // -------------------------------------------------------------------------
        // Renamed NPC produces a readable startup error
        // -------------------------------------------------------------------------

        [Test]
        public async Task Renamed_Npc_Produces_Readable_Startup_Error()
        {
            // Engine has mira_innkeeper renamed to mira_renamed; map still references mira_innkeeper.
            var bodyJson = WrapArray(@"[{""id"":""mira_renamed"",""is_player"":false}]");
            var fake = new FakeHttpSender(200, bodyJson);
            var check = new SeedCheck(new RestTransport(TestConfig(), fake));

            var npcBodies = new Dictionary<string, string>
            {
                ["mira_innkeeper"] = "body_mira_innkeeper"
            };

            var error = await check.RunAsync(npcBodies);

            Assert.That(error, Is.Not.Null);
            Assert.That(error, Does.Contain("mira_renamed"), "error mentions id that is in engine but not in map");
            Assert.That(error, Does.Contain("mira_innkeeper"), "error mentions id that is in map but not in engine");
        }

        // -------------------------------------------------------------------------
        // Player is excluded from NPC set
        // -------------------------------------------------------------------------

        [Test]
        public async Task Player_Id_Is_Not_Treated_As_Npc()
        {
            var bodyJson = WrapArray(
                @"[{""id"":""player_demo"",""is_player"":true},{""id"":""mira_innkeeper"",""is_player"":false}]");
            var fake = new FakeHttpSender(200, bodyJson);
            var check = new SeedCheck(new RestTransport(TestConfig(), fake));

            var npcBodies = new Dictionary<string, string>
            {
                ["mira_innkeeper"] = "body_mira_innkeeper"
                // player_demo intentionally absent; must not cause a "missing" failure
            };

            var error = await check.RunAsync(npcBodies);

            Assert.That(error, Is.Null, "player_demo must be excluded from the NPC check");
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        static IReadOnlyDictionary<string, string> ShippedMap() =>
            new Dictionary<string, string>
            {
                ["mira_innkeeper"]    = "body_mira_innkeeper",
                ["lira_fence"]        = "body_lira_fence",
                ["aldric_merchant"]   = "body_aldric_merchant",
                ["captain_sorn"]      = "body_captain_sorn",
                ["old_henryk"]        = "body_old_henryk",
                ["bren_smith"]        = "OffScreen",
                ["dorn_dockmaster"]   = "OffScreen",
                ["garrick_deserter"]  = "OffScreen",
                ["harwick_guard"]     = "OffScreen",
                ["nel_pickpocket"]    = "OffScreen",
                ["nessa_priestess"]   = "OffScreen",
                ["sera_barmaid"]      = "OffScreen",
                ["tilda_herbalist"]   = "OffScreen",
                ["vex_spymaster"]     = "OffScreen"
            };

        static string BuildMinimalCharArray(params (string id, bool isPlayer)[] chars)
        {
            var parts = new List<string>();
            foreach (var (id, isPlayer) in chars)
                parts.Add($"{{\"id\":\"{id}\",\"is_player\":{(isPlayer ? "true" : "false")}}}");
            return "[" + string.Join(",", parts) + "]";
        }

        static string WrapPagedArray(string arrayJson, int limit) =>
            $"{{\"success\":true,\"data\":{arrayJson},\"meta\":{{\"limit\":{limit},\"offset\":0}}}}";

        // -------------------------------------------------------------------------
        // Fake senders
        // -------------------------------------------------------------------------

        sealed class FakeHttpSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;

            public FakeHttpSender(int status, string body) { _status = status; _body = body; }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => Task.FromResult((_status, _body));
        }

        sealed class MultiResponseFakeHttpSender : IHttpSender
        {
            readonly string[] _responses;
            public int CallCount { get; private set; }

            public MultiResponseFakeHttpSender(string[] responses) { _responses = responses; }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                var body = CallCount < _responses.Length ? _responses[CallCount] : _responses[^1];
                CallCount++;
                return Task.FromResult((200, body));
            }
        }
    }
}
