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
    /// <summary>WorldClock: one advance per new location, none on re-entry or back room; tick from response.</summary>
    public class WorldClockTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", ClockTimeoutSeconds = 10 };

        [Test]
        public async Task Arrival_Advances_Once_Per_Location_Entry()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));

            var tick = await clock.EnterLocationAsync("loc_tavern", isBackRoom: false,
                arrivalLine: "Evening settles over the Broken Flagon.");

            Assert.That(tick, Is.EqualTo(45), "tick comes from clock_advance.json (tick_id 45), not assumed");
            Assert.That(fake.CallCount, Is.EqualTo(1), "one POST to /v1/clock/advance");

            var tick2 = await clock.EnterLocationAsync("loc_tavern", isBackRoom: false,
                arrivalLine: "Evening settles over the Broken Flagon.");

            Assert.That(tick2, Is.Null, "re-entering the current location returns null");
            Assert.That(fake.CallCount, Is.EqualTo(1), "no second POST on re-entry");
        }

        [Test]
        public async Task Back_Room_Does_Not_Advance_The_Clock()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));

            var tick = await clock.EnterLocationAsync("loc_tavern_backroom", isBackRoom: true, arrivalLine: null);

            Assert.That(tick, Is.Null);
            Assert.That(fake.CallCount, Is.EqualTo(0));
        }

        [Test]
        public async Task Arrival_Tick_Is_From_Response_Not_Assumed()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));

            var tick = await clock.EnterLocationAsync("loc_market_square", isBackRoom: false,
                arrivalLine: "Afternoon at the market square.");

            Assert.That(tick, Is.EqualTo(45), "tick 45 is from clock_advance.json, not assumed to be 1");
        }

        [Test]
        public async Task OnArrival_Event_Fires_With_Tick_And_Line()
        {
            int? firedTick = null;
            string? firedLine = null;
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));
            clock.OnArrival += (t, l) => { firedTick = t; firedLine = l; };

            await clock.EnterLocationAsync("loc_tavern", isBackRoom: false,
                arrivalLine: "Evening settles over the Broken Flagon.");

            Assert.That(firedTick, Is.EqualTo(45));
            Assert.That(firedLine, Is.EqualTo("Evening settles over the Broken Flagon."));
        }

        [Test]
        public async Task Entering_The_Start_Location_Posts_No_Tick()
        {
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake), "loc_tavern");

            var back = await clock.EnterLocationAsync("loc_tavern_backroom", isBackRoom: true, arrivalLine: null);
            var home = await clock.EnterLocationAsync("loc_tavern", isBackRoom: false,
                arrivalLine: "Evening settles over the Broken Flagon.");

            Assert.That(back, Is.Null);
            Assert.That(home, Is.Null, "returning to the start location posts no tick");
            Assert.That(fake.CallCount, Is.EqualTo(0));
        }

        [Test]
        public async Task OnLocationEntered_Fires_For_The_Back_Room_Without_A_Tick()
        {
            var entered = new List<string>();
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));
            clock.OnLocationEntered += entered.Add;

            var tick = await clock.EnterLocationAsync("loc_tavern_backroom", isBackRoom: true, arrivalLine: null);

            Assert.That(entered, Is.EqualTo(new[] { "loc_tavern_backroom" }));
            Assert.That(tick, Is.Null, "the back room posts no tick");
            Assert.That(fake.CallCount, Is.EqualTo(0));
        }

        [Test]
        public async Task OnLocationEntered_Fires_Once_Per_Change_Of_Location()
        {
            var entered = new List<string>();
            var fake = new FakeHttpSender(200, ReadFixture("clock_advance.json"));
            var clock = new WorldClock(new RestTransport(TestConfig(), fake));
            clock.OnLocationEntered += entered.Add;

            await clock.EnterLocationAsync("loc_tavern", isBackRoom: false, arrivalLine: null);
            await clock.EnterLocationAsync("loc_tavern", isBackRoom: false, arrivalLine: null);
            await clock.EnterLocationAsync("loc_tavern_backroom", isBackRoom: true, arrivalLine: null);
            await clock.EnterLocationAsync("loc_tavern", isBackRoom: false, arrivalLine: null);

            Assert.That(entered, Is.EqualTo(new[] { "loc_tavern", "loc_tavern_backroom", "loc_tavern" }));
        }

        sealed class FakeHttpSender : IHttpSender
        {
            readonly int _status;
            readonly string _body;

            public int CallCount { get; private set; }

            public FakeHttpSender(int status, string body) { _status = status; _body = body; }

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
