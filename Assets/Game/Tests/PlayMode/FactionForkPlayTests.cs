using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// <summary>G5.2: both branches of the fork are played through FactionForkView with a fake transport.</summary>
    public class FactionForkPlayTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string PlayerId = "player_demo";

        readonly List<GameObject> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
        }

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig FakeConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = PlayerId };

        static string LiraAnswer() => ReadFixture("complete_quest_choice_ok.json")
            .Replace("\"chosen_choice_id\":\"aldric\"", "\"chosen_choice_id\":\"lira\"")
            .Replace("\"demo_patrol_duty\"", "\"demo_missing_goods\"");

        (FactionForkView view, FactionFork fork, FakeSender sender) MakeView(params string[] script)
        {
            var sender = new FakeSender(script);
            var fork = new FactionFork(new RestTransport(FakeConfig(), sender), PlayerId);
            var go = new GameObject("FactionForkView");
            _cleanup.Add(go);
            var view = go.AddComponent<FactionForkView>();
            view.Bind(fork);
            return (view, fork, sender);
        }

        static IEnumerator Await(Task task)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception!;
        }

        [UnityTest]
        public IEnumerator Aldric_Branch_Locks_The_Fork_And_Offers_The_Patrol()
        {
            var (view, fork, sender) = MakeView(ReadFixture("complete_quest_choice_ok.json"));
            Assert.That(view.IsLocked, Is.False, "the fork is open before the choice");

            var press = view.ChooseAsync("aldric");
            yield return Await(press);
            var again = view.ChooseAsync("lira");
            yield return Await(again);

            Assert.That(press.Result, Is.True);
            Assert.That(again.Result, Is.False);
            Assert.That(view.IsLocked, Is.True, "the buttons are locked once chosen");
            Assert.That(fork.ChosenChoiceId, Is.EqualTo("aldric"));
            Assert.That(fork.NextQuestIds, Is.EqualTo(new[] { "demo_patrol_duty" }));
            Assert.That(sender.Bodies, Has.Count.EqualTo(1));
            Assert.That(sender.Bodies[0], Does.Contain("\"choice_id\":\"aldric\""));
        }

        [UnityTest]
        public IEnumerator Lira_Branch_Locks_The_Fork_And_Offers_The_Missing_Goods()
        {
            var (view, fork, sender) = MakeView(LiraAnswer());

            var press = view.ChooseAsync("lira");
            yield return Await(press);
            var again = view.ChooseAsync("aldric");
            yield return Await(again);

            Assert.That(press.Result, Is.True);
            Assert.That(again.Result, Is.False);
            Assert.That(view.IsLocked, Is.True);
            Assert.That(fork.ChosenChoiceId, Is.EqualTo("lira"));
            Assert.That(fork.NextQuestIds, Is.EqualTo(new[] { "demo_missing_goods" }));
            Assert.That(sender.Bodies, Has.Count.EqualTo(1));
            Assert.That(sender.Bodies[0], Does.Contain("\"choice_id\":\"lira\""));
        }

        [UnityTest]
        public IEnumerator Failed_Press_Leaves_The_View_Unlocked()
        {
            var (view, _, _) = MakeView("<refused>");

            var press = view.ChooseAsync("aldric");
            yield return Await(press);

            Assert.That(press.Result, Is.False);
            Assert.That(view.IsLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator View_Shows_Aldrics_Quoted_Price()
        {
            var (view, fork, _) = MakeView(ReadFixture("trade_aldric_ok.json"));

            var read = fork.RefreshTradeAsync();
            yield return Await(read);
            view.Redraw();

            Assert.That(view.Text, Does.Contain("Northern Spice Bundle"));
            Assert.That(view.Text, Does.Contain("202"), "the engine's price, shown as quoted");
        }

        [UnityTest]
        public IEnumerator Buy_Through_The_Fake_Transport_Updates_The_View()
        {
            var (view, fork, sender) = MakeView(ReadFixture("trade_aldric_ok.json"), ReadFixture("buy_ok.json"));
            yield return Await(fork.RefreshTradeAsync());

            var buy = fork.BuyAsync("northern_spice_bundle");
            yield return Await(buy);
            view.Redraw();

            Assert.That(buy.Result, Is.True);
            Assert.That(sender.Bodies.Last(), Does.Contain("\"price\":202"));
            Assert.That(view.Text, Does.Contain("298"), "the player's new balance");
        }

        sealed class FakeSender : IHttpSender
        {
            readonly Queue<string> _bodies;
            public List<string> Bodies { get; } = new List<string>();

            public FakeSender(string[] bodies) { _bodies = new Queue<string>(bodies); }

            public Task<(int, string)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                if (jsonBody != null) Bodies.Add(jsonBody);
                var next = _bodies.Dequeue();
                return Task.FromResult(next == "<refused>"
                    ? (409, "{\"error\":{\"code\":\"QUEST_NOT_AVAILABLE\",\"message\":\"no\"}}")
                    : (200, next));
            }
        }
    }
}
