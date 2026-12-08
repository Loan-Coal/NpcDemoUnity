using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.EngineApi.Generated.Model;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G4.2: RelationshipMeter shows trust/fear/affection/standing from the fake transport.</summary>
    public class RelationshipMeterTests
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

        /// <summary>G4.2 RED anchor: meter shows trust/fear/affection/standing from relationship_ok.json.</summary>
        [UnityTest]
        public IEnumerator Meter_Shows_Relationship_Value()
        {
            var meter = MakeMeter();
            var fake = new FakeHttpSender(200, ReadFixture("relationship_ok.json"));
            var transport = new RestTransport(FakeConfig(), fake);

            var task = meter.RefreshAsync(transport, "mira_innkeeper", "player_demo");
            while (!task.IsCompleted) yield return null;

            Assert.That(meter.HasData, Is.True, "HasData set after refresh");
            Assert.That(meter.Trust, Is.EqualTo(0), "trust from fixture");
            Assert.That(meter.Fear, Is.EqualTo(0), "fear from fixture");
            Assert.That(meter.Affection, Is.EqualTo(0), "affection from fixture");
            Assert.That(meter.Standing, Is.EqualTo(Standing.NEUTRAL), "standing from fixture");
        }

        // ── Non-zero fixture ─────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Meter_Shows_NonZero_Values()
        {
            var meter = MakeMeter();
            var fake = new FakeHttpSender(200, ReadFixture("relationship_nonzero.json"));
            var transport = new RestTransport(FakeConfig(), fake);

            var task = meter.RefreshAsync(transport, "mira_innkeeper", "player_demo");
            while (!task.IsCompleted) yield return null;

            Assert.That(meter.HasData, Is.True, "HasData set after refresh");
            Assert.That(meter.Trust, Is.EqualTo(25), "trust from non-zero fixture");
            Assert.That(meter.Fear, Is.EqualTo(5), "fear from non-zero fixture");
            Assert.That(meter.Affection, Is.EqualTo(10), "affection from non-zero fixture");
            Assert.That(meter.Standing, Is.EqualTo(Standing.FRIENDLY), "standing from non-zero fixture");
        }

        // ── Meter moves on second read ────────────────────────────────────────

        [UnityTest]
        public IEnumerator Meter_Moves_When_Second_Read_Differs()
        {
            var meter = MakeMeter();
            var config = FakeConfig();

            var task1 = meter.RefreshAsync(
                new RestTransport(config, new FakeHttpSender(200, ReadFixture("relationship_ok.json"))),
                "mira_innkeeper", "player_demo");
            while (!task1.IsCompleted) yield return null;

            Assert.That(meter.Standing, Is.EqualTo(Standing.NEUTRAL), "first read is NEUTRAL");

            var task2 = meter.RefreshAsync(
                new RestTransport(config, new FakeHttpSender(200, ReadFixture("relationship_nonzero.json"))),
                "mira_innkeeper", "player_demo");
            while (!task2.IsCompleted) yield return null;

            Assert.That(meter.Standing, Is.EqualTo(Standing.FRIENDLY), "meter moved to FRIENDLY on second read");
            Assert.That(meter.Trust, Is.EqualTo(25), "trust updated on second read");
        }

        // ── helpers ──────────────────────────────────────────────────────────

        RelationshipMeter MakeMeter()
        {
            var go = new GameObject("RelationshipMeter");
            _cleanup.Add(go);
            return go.AddComponent<RelationshipMeter>();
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
