using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>Subtitle shows the arrival line and hides after 3 s. Live: engine clock advances against the
    /// release stack (checked in G4.3).</summary>
    public class ArrivalLiveTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig FakeConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", ClockTimeoutSeconds = 10 };

        ArrivalSubtitle _subtitle;

        [SetUp]
        public void SetUp()
        {
            _subtitle = new GameObject("ArrivalSubtitle").AddComponent<ArrivalSubtitle>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_subtitle != null) Object.DestroyImmediate(_subtitle.gameObject);
        }

        [UnityTest]
        public IEnumerator Subtitle_Shows_Arrival_Line_On_Location_Entry()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(FakeConfig(), fake));
            _subtitle.Bind(clock);

            const string line = "Afternoon at the market square.";
            var task = clock.EnterLocationAsync("loc_market_square", isBackRoom: false, arrivalLine: line);
            while (!task.IsCompleted) yield return null;

            Assert.That(_subtitle.IsVisible, Is.True, "subtitle becomes visible on arrival");
            Assert.That(_subtitle.Text, Is.EqualTo(line), "subtitle shows the location's arrival line");
        }

        [UnityTest]
        public IEnumerator Subtitle_Hides_After_Three_Seconds()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(FakeConfig(), fake));
            _subtitle.Bind(clock);

            var task = clock.EnterLocationAsync("loc_tavern", isBackRoom: false,
                arrivalLine: "Evening settles over the Broken Flagon.");
            while (!task.IsCompleted) yield return null;

            Assert.That(_subtitle.IsVisible, Is.True, "visible immediately after entry");
            yield return new WaitForSeconds(3.1f);
            Assert.That(_subtitle.IsVisible, Is.False, "subtitle hidden after 3 s");
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Arrival_Advances_The_Engine_Clock_And_Shows_The_Subtitle()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var transport = new RestTransport(config, new SystemHttpSender());
            var clock = new WorldClock(transport);
            _subtitle.Bind(clock);

            int? arrivedTick = null;
            clock.OnArrival += (t, _) => arrivedTick = t;

            const string line = "Afternoon at the market square.";
            var task = clock.EnterLocationAsync("loc_market_square", isBackRoom: false, arrivalLine: line);
            while (!task.IsCompleted) yield return null;

            Assert.That(arrivedTick, Is.Not.Null, "engine clock advanced");
            Assert.That(_subtitle.IsVisible, Is.True, "subtitle shows on arrival");
            Assert.That(_subtitle.Text, Is.EqualTo(line), "subtitle shows the right line");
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
