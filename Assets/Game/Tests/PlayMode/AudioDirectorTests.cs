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
    /// <summary>G9.2: the AudioDirector switches ambience by location and plays one UI sound per UI event.</summary>
    public class AudioDirectorTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string PlayerId = "player_demo";

        readonly List<Object> _cleanup = new();
        AudioDirector _director = null!;
        AudioClip _tavern = null!, _market = null!, _barracks = null!;
        AudioClip _quest = null!, _journalClip = null!, _trust = null!, _fork = null!;

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig FakeConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = PlayerId, ClockTimeoutSeconds = 10 };

        static RestTransport Transport(params string[] script) => new RestTransport(FakeConfig(), new FakeSender(script));

        AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 64, 1, 8000, false);
            _cleanup.Add(clip);
            return clip;
        }

        GameObject NewObject(string name)
        {
            var go = new GameObject(name);
            _cleanup.Add(go);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            _tavern = Clip("amb_tavern");
            _market = Clip("amb_market");
            _barracks = Clip("amb_barracks");
            _quest = Clip("ui_quest_accepted");
            _journalClip = Clip("ui_journal");
            _trust = Clip("ui_trust_gained");
            _fork = Clip("ui_fork_confirmed");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _cleanup)
                if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        WorldClock Bind(
            QuestLog? quests = null, RumorJournalView? journal = null,
            RelationshipMeter? meter = null, FactionFork? fork = null)
        {
            var tick = ReadFixture("clock_advance.json");
            var clock = new WorldClock(Transport(tick, tick, tick, tick));
            _director = NewObject("AudioDirector").AddComponent<AudioDirector>();
            _director.AmbTavern = _tavern;
            _director.AmbMarket = _market;
            _director.AmbBarracks = _barracks;
            _director.UiQuestAccepted = _quest;
            _director.UiJournal = _journalClip;
            _director.UiTrustGained = _trust;
            _director.UiForkConfirmed = _fork;
            quests ??= new QuestLog(Transport(), PlayerId);
            journal ??= NewObject("Journal").AddComponent<RumorJournalView>();
            meter ??= NewObject("Meter").AddComponent<RelationshipMeter>();
            fork ??= new FactionFork(Transport(), PlayerId);
            _director.Bind(clock, quests, journal, meter, fork);
            return clock;
        }

        static IEnumerator Await(Task task)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception!;
        }

        static IEnumerator Enter(WorldClock clock, string id, bool backRoom = false)
            => Await(clock.EnterLocationAsync(id, backRoom, null));

        [UnityTest]
        public IEnumerator Entering_Market_Switches_To_Market_Ambience()
        {
            var clock = Bind();

            yield return Enter(clock, "loc_market_square");

            Assert.That(_director.CurrentAmbience, Is.SameAs(_market));
        }

        [UnityTest]
        public IEnumerator Tavern_And_Back_Room_Play_Tavern_Ambience()
        {
            var clock = Bind();

            yield return Enter(clock, "loc_tavern");
            Assert.That(_director.CurrentAmbience, Is.SameAs(_tavern), "tavern");

            yield return Enter(clock, "loc_market_square");
            yield return Enter(clock, "loc_tavern_backroom", backRoom: true);
            Assert.That(_director.CurrentAmbience, Is.SameAs(_tavern), "back room");
        }

        [UnityTest]
        public IEnumerator Barracks_Plays_Barracks_Ambience()
        {
            var clock = Bind();

            yield return Enter(clock, "loc_guard_barracks");

            Assert.That(_director.CurrentAmbience, Is.SameAs(_barracks));
        }

        [UnityTest]
        public IEnumerator Any_Other_Location_Stops_The_Ambience()
        {
            var clock = Bind();
            yield return Enter(clock, "loc_market_square");
            Assert.That(_director.CurrentAmbience, Is.Not.Null, "precondition: ambience playing");

            yield return Enter(clock, "loc_docks");

            Assert.That(_director.CurrentAmbience, Is.Null);
        }

        [UnityTest]
        public IEnumerator Accepting_A_Quest_Plays_The_Quest_Sound_Once()
        {
            var quests = new QuestLog(Transport(ReadFixture("accept_quest_ok.json")), PlayerId);
            Bind(quests: quests);

            yield return Await(quests.AcceptAsync("aldric_deliver_quest"));

            Assert.That(_director.LastUiClip, Is.SameAs(_quest));
            Assert.That(_director.UiPlayCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Toggling_The_Journal_Plays_The_Journal_Sound_Once_Per_Toggle()
        {
            var journal = NewObject("Journal").AddComponent<RumorJournalView>();
            Bind(journal: journal);

            journal.Toggle();
            Assert.That(_director.LastUiClip, Is.SameAs(_journalClip), "open");
            Assert.That(_director.UiPlayCount, Is.EqualTo(1));

            journal.Toggle();
            Assert.That(_director.UiPlayCount, Is.EqualTo(2), "close plays again");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Rising_Trust_Plays_The_Trust_Sound_Once()
        {
            var meter = NewObject("Meter").AddComponent<RelationshipMeter>();
            Bind(meter: meter);
            var transport = Transport(ReadFixture("relationship_ok.json"), ReadFixture("relationship_nonzero.json"));

            yield return Await(meter.RefreshAsync(transport, "mira_innkeeper", PlayerId));
            Assert.That(_director.UiPlayCount, Is.EqualTo(0), "no sound while trust is unchanged at 0");

            yield return Await(meter.RefreshAsync(transport, "mira_innkeeper", PlayerId));

            Assert.That(_director.LastUiClip, Is.SameAs(_trust));
            Assert.That(_director.UiPlayCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Confirming_The_Fork_Plays_The_Fork_Sound_Once()
        {
            var fork = new FactionFork(Transport(ReadFixture("complete_quest_choice_ok.json")), PlayerId);
            Bind(fork: fork);

            yield return Await(fork.ChooseAsync("aldric"));

            Assert.That(_director.LastUiClip, Is.SameAs(_fork));
            Assert.That(_director.UiPlayCount, Is.EqualTo(1));
        }

        sealed class FakeSender : IHttpSender
        {
            readonly Queue<string> _bodies;

            public FakeSender(string[] bodies) { _bodies = new Queue<string>(bodies); }

            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
                => Task.FromResult((200, _bodies.Dequeue()));
        }
    }
}
