using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G6.1: RumorJournal over GET /v1/graph/edges/HEARD_ACCOUNT with the engine-v0.2.0 fixture.</summary>
    public class RumorJournalTests
    {
        const string Fixture = "Game/Tests/EditMode/Fixtures/heard_account_ok.json";
        const string EventId = "northern_war_begins";
        const string TimeoutMarker = "<timeout>";
        const string EmptyList = "{\"success\":true,\"data\":[],\"meta\":{\"limit\":50,\"offset\":0}}";
        const string MillEdge =
            "{\"src_id\":\"player_demo\",\"dst_id\":\"fire_at_mill\",\"told_at_tick\":3," +
            "\"source_character_id\":\"mira_innkeeper\",\"distortion_level\":10,\"account\":\"The mill burned.\"}";
        const string SornEdge =
            "{\"src_id\":\"player_demo\",\"dst_id\":\"northern_war_begins\",\"told_at_tick\":0," +
            "\"source_character_id\":\"captain_sorn\",\"distortion_level\":0,\"account\":\"We are at war.\"}";

        static string ReadFixture() => File.ReadAllText(Path.Combine(Application.dataPath, Fixture));

        static string Envelope(params string[] edges) =>
            "{\"success\":true,\"data\":[" + string.Join(",", edges) + "]}";

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = "player_demo" };

        static RumorJournal NewJournal(ScriptedSender sender) =>
            new RumorJournal(new RestTransport(TestConfig(), sender), "player_demo");

        [Test]
        public async Task Distorted_Version_Is_Linked_To_Original()
        {
            var journal = NewJournal(new ScriptedSender("200:" + ReadFixture()));

            await journal.RefreshAsync();

            var original = journal.Cards.Single(c => c.SourceCharacterId == "captain_sorn");
            var distorted = journal.Cards.Single(c => c.SourceCharacterId == "old_henryk");
            Assert.That(original.LinkedCards, Does.Contain(distorted));
            Assert.That(distorted.LinkedCards, Does.Contain(original));
        }

        [Test]
        public async Task Card_Carries_Account_Distortion_And_Teller()
        {
            var journal = NewJournal(new ScriptedSender("200:" + ReadFixture()));

            await journal.RefreshAsync();

            Assert.That(journal.Cards, Has.Count.EqualTo(3));
            var henryk = journal.Cards.Single(c => c.SourceCharacterId == "old_henryk");
            Assert.That(henryk.EventId, Is.EqualTo(EventId));
            Assert.That(henryk.DistortionLevel, Is.EqualTo(70));
            Assert.That(henryk.Account, Does.StartWith("Word reached me the northmen"));
            Assert.That(journal.Cards.Single(c => c.SourceCharacterId == "captain_sorn").DistortionLevel, Is.EqualTo(0));
        }

        [Test]
        public async Task Every_Card_Of_An_Event_Links_To_The_Others_And_Not_To_Itself()
        {
            var journal = NewJournal(new ScriptedSender("200:" + ReadFixture()));

            await journal.RefreshAsync();

            foreach (var card in journal.Cards)
            {
                Assert.That(card.LinkedCards, Has.Count.EqualTo(2));
                Assert.That(card.LinkedCards, Has.None.SameAs(card));
                Assert.That(card.LinkedCards.Select(c => c.EventId), Is.All.EqualTo(EventId));
            }
        }

        [Test]
        public async Task Cards_Of_Different_Events_Are_Not_Linked()
        {
            var journal = NewJournal(new ScriptedSender("200:" + Envelope(SornEdge, MillEdge)));

            await journal.RefreshAsync();

            Assert.That(journal.Cards, Has.Count.EqualTo(2));
            Assert.That(journal.Cards.SelectMany(c => c.LinkedCards), Is.Empty);
        }

        [Test]
        public async Task Requests_Heard_Account_Edges_Of_The_Player()
        {
            var sender = new ScriptedSender("200:" + EmptyList);

            await NewJournal(sender).RefreshAsync();

            Assert.That(sender.Urls.Single(), Does.Contain("/v1/graph/edges/HEARD_ACCOUNT"));
            Assert.That(sender.Urls.Single(), Does.Contain("src_id=player_demo"));
            Assert.That(sender.Methods.Single(), Is.EqualTo("GET"));
        }

        [Test]
        public async Task Empty_Answer_Gives_No_Cards()
        {
            var journal = NewJournal(new ScriptedSender("200:" + EmptyList));

            await journal.RefreshAsync();

            Assert.That(journal.Cards, Is.Empty);
        }

        [Test]
        public async Task Timeout_Keeps_Existing_Cards()
        {
            var journal = NewJournal(new ScriptedSender("200:" + ReadFixture(), TimeoutMarker));
            await journal.RefreshAsync();

            await journal.RefreshAsync();

            Assert.That(journal.Cards, Has.Count.EqualTo(3));
        }

        [Test]
        public async Task Refresh_Twice_Does_Not_Duplicate_Cards()
        {
            var journal = NewJournal(new ScriptedSender("200:" + ReadFixture(), "200:" + ReadFixture()));

            await journal.RefreshAsync();
            await journal.RefreshAsync();

            Assert.That(journal.Cards, Has.Count.EqualTo(3));
        }

        sealed class ScriptedSender : IHttpSender
        {
            readonly Queue<string> _script;
            public List<string> Urls { get; } = new List<string>();
            public List<string> Methods { get; } = new List<string>();

            public ScriptedSender(params string[] script) { _script = new Queue<string>(script); }

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                Methods.Add(method);
                Urls.Add(url);
                var next = _script.Dequeue();
                if (next == TimeoutMarker) throw new TaskCanceledException("simulated timeout");
                var split = next.IndexOf(':');
                return Task.FromResult((int.Parse(next.Substring(0, split)), next.Substring(split + 1)));
            }
        }
    }
}
