using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>M4 showcase: accept and finish a quest, and pay or refuse Aldric's price, from the 0.2.0 fixtures.
    /// The quest log and the confirm prompt are drawn and saved as an image at each step.</summary>
    public class ShowcaseM4Tests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string ImageDir = "docs/milestones/M4";
        const string DocPath = "docs/milestones/M4.md";
        const string PlayerId = "player_demo";
        const string AmuletTitle = "Return the Ancient Amulet";
        const string PatrolId = "demo_patrol_duty";
        const string PatrolTitle = "Patrol Duty";
        const string SpiceId = "northern_spice_bundle";
        const string SpiceName = "Northern Spice Bundle";
        const int QuotedPrice = 202;
        const string BalanceAfterBuy = "298";
        const int MinImages = 3;
        static readonly string[] Images =
        {
            "quest_accepted", "aldric_side_price_quoted", "aldric_price_paid", "patrol_completed",
            "lira_side_price_refused",
        };
        static readonly string[] MergedTasks = { "G0.4", "G5.1", "G5.2" };

        readonly ShowcaseM4Panel _panel = new ShowcaseM4Panel();
        readonly List<GameObject> _cleanup = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            _panel.Clear();
            foreach (var go in _cleanup) if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Accept_And_Finish_A_Quest_Then_Pay_Aldric_Or_Refuse_Him_For_Lira()
        {
            Directory.CreateDirectory(ImageDir);
            foreach (var name in Images) File.Delete(Path.Combine(ImageDir, name + ".png"));

            var aldric = new World(_cleanup, "aldric");
            var accept = aldric.Log.AcceptAsync(FactionFork.QuestId);
            yield return Await(accept);
            aldric.Redraw();
            Assert.That(accept.Result, Is.True, "the quest is accepted through the fixture");
            Assert.That(ActivePart(aldric.LogView.Text), Does.Contain(AmuletTitle), "the quest log lists it as active");
            Assert.That(aldric.ForkView.Text, Does.Contain("Choose: aldric or lira"), "the prompt offers both sides");
            Save(aldric, "1. Quest accepted", Images[0]);

            var chose = aldric.ForkView.ChooseAsync("aldric");
            yield return Await(chose);
            var finish = aldric.Log.CompleteAsync(FactionFork.QuestId, "aldric");
            yield return Await(finish);
            yield return Await(aldric.Fork.RefreshTradeAsync());
            aldric.Redraw();
            Assert.That(chose.Result && finish.Result, Is.True, "the fork is taken and the quest is completed");
            Assert.That(aldric.ForkView.IsLocked, Is.True, "the choice is final");
            Assert.That(ActivePart(aldric.LogView.Text), Does.Not.Contain(AmuletTitle), "no longer active");
            Assert.That(CompletedPart(aldric.LogView.Text), Does.Contain(AmuletTitle), "now completed");
            Assert.That(aldric.ForkView.Text, Does.Contain("Chosen: aldric"));
            Assert.That(aldric.ForkView.Text, Does.Contain(SpiceName + " " + QuotedPrice), "Aldric's quoted price");
            Save(aldric, "2. Aldric's side: his price is quoted", Images[1]);

            var buy = aldric.Fork.BuyAsync(SpiceId);
            yield return Await(buy);
            aldric.Redraw();
            Assert.That(buy.Result, Is.True, "the price is paid");
            Assert.That(aldric.Sender.Bodies.Last(), Does.Contain("\"price\":" + QuotedPrice), "the quoted price is sent");
            Assert.That(aldric.ForkView.Text, Does.Contain("Your coin " + BalanceAfterBuy), "the new balance is shown");
            Save(aldric, "3. Aldric's price paid", Images[2]);

            var patrol = aldric.Log.CompleteAsync(PatrolId);
            yield return Await(patrol);
            aldric.Redraw();
            Assert.That(patrol.Result, Is.True, "the next quest is completed from its fixture");
            Assert.That(CompletedPart(aldric.LogView.Text), Does.Contain(PatrolTitle));
            Assert.That(aldric.Fork.NextQuestIds, Is.EqualTo(new[] { PatrolId }), "the fork unlocked the patrol");
            Save(aldric, "4. A second quest completed", Images[3]);

            var lira = new World(_cleanup, "lira");
            yield return Await(lira.Log.AcceptAsync(FactionFork.QuestId));
            var liraChose = lira.ForkView.ChooseAsync("lira");
            yield return Await(liraChose);
            var liraFinish = lira.Log.CompleteAsync(FactionFork.QuestId, "lira");
            yield return Await(liraFinish);
            yield return Await(lira.Fork.RefreshTradeAsync());
            lira.Redraw();
            Assert.That(liraChose.Result && liraFinish.Result, Is.True, "the other side is taken");
            Assert.That(lira.ForkView.Text, Does.Contain("Chosen: lira"));
            Assert.That(lira.ForkView.Text, Does.Contain(SpiceName + " " + QuotedPrice), "the price is still on offer");
            Assert.That(lira.ForkView.Text, Does.Not.Contain("Your coin"), "nothing was paid");
            Assert.That(lira.Sender.Bodies.Any(b => b.Contains("\"type\":\"buy\"")), Is.False, "Aldric's price is refused");
            Assert.That(lira.Fork.NextQuestIds, Is.EqualTo(new[] { "demo_missing_goods" }));
            Save(lira, "5. Lira's side: Aldric's price refused", Images[4]);

            foreach (var name in Images)
                Assert.That(File.Exists(Path.Combine(ImageDir, name + ".png")), Is.True, name + ".png is saved");
        }

        [Test]
        public void M4_Doc_Opens_With_The_One_Line_And_Links_At_Least_Three_Captioned_Existing_Images()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var lines = File.ReadAllLines(DocPath);
            var first = lines.Where(l => l.Trim().Length > 0).First(l => !l.TrimStart().StartsWith("#"));
            Assert.That(first.ToLowerInvariant(),
                Does.Contain("quest").And.Contain("aldric").And.Contain("price"),
                "the opening line says what the owner can do: accept and finish a quest, pay or refuse Aldric's price");

            var link = new Regex(@"!\[[^\]]*\]\((M4/[^)\s]+\.png)\)");
            var linked = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                var m = link.Match(lines[i]);
                if (!m.Success) continue;
                linked.Add(m.Groups[1].Value);
                var next = lines.Skip(i + 1).FirstOrDefault(l => l.Trim().Length > 0) ?? "";
                Assert.That(next.TrimStart().StartsWith("!") || next.TrimStart().StartsWith("#"), Is.False,
                    m.Groups[1].Value + " has a caption line after it");
            }
            linked = linked.Distinct().ToList();
            Assert.That(linked.Count, Is.GreaterThanOrEqualTo(MinImages), "M4.md links at least 3 images under M4/");
            foreach (var rel in linked)
                Assert.That(File.Exists(Path.Combine("docs/milestones", rel)), Is.True, rel + " exists");
            var onDisk = Directory.Exists(ImageDir) ? Directory.GetFiles(ImageDir, "*.png") : new string[0];
            Assert.That(onDisk.Length, Is.GreaterThanOrEqualTo(MinImages), "docs/milestones/M4/ holds at least 3 images");
            foreach (var path in onDisk)
                Assert.That(linked, Does.Contain("M4/" + Path.GetFileName(path)), Path.GetFileName(path) + " is linked from M4.md");
        }

        [Test]
        public void M4_Doc_Lists_Every_Merged_Task_Known_Defects_And_How_To_Try_It()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var text = File.ReadAllText(DocPath);
            foreach (var id in MergedTasks)
                Assert.That(text, Does.Contain(id), $"the merged task {id} is listed");
            Assert.That(text, Does.Match("(?i)known defects"), "a known-defects section");
            Assert.That(text, Does.Match("(?i)how to try"), "a how-to-try-by-hand section");
        }

        void Save(World w, string heading, string image) =>
            _panel.Save(heading, w.LogView.Text, w.ForkView.Text, ImageDir, image);

        static string ActivePart(string logText) => logText.Split(new[] { "Completed" }, 2, System.StringSplitOptions.None)[0];

        static string CompletedPart(string logText) => logText.Split(new[] { "Completed" }, 2, System.StringSplitOptions.None)[1];

        static IEnumerator Await(Task task)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) throw task.Exception;
        }

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        sealed class World
        {
            public readonly RouteSender Sender;
            public readonly QuestLog Log;
            public readonly FactionFork Fork;
            public readonly QuestLogView LogView;
            public readonly FactionForkView ForkView;

            public World(List<GameObject> cleanup, string side)
            {
                Sender = new RouteSender(side);
                var transport = new RestTransport(
                    new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = PlayerId }, Sender);
                Log = new QuestLog(transport, PlayerId);
                Fork = new FactionFork(transport, PlayerId);
                var go = new GameObject("ShowcaseM4Views");
                cleanup.Add(go);
                LogView = go.AddComponent<QuestLogView>();
                ForkView = go.AddComponent<FactionForkView>();
                LogView.Bind(Log);
                ForkView.Bind(Fork);
            }

            public void Redraw()
            {
                LogView.Redraw();
                ForkView.Redraw();
            }
        }

        sealed class RouteSender : IHttpSender
        {
            const string NotFound = "{\"error\":{\"code\":\"NOT_FOUND\",\"message\":\"no\"}}";
            readonly string _side;
            public List<string> Bodies { get; } = new List<string>();

            public RouteSender(string side) { _side = side; }

            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (jsonBody == null)
                    return Task.FromResult(url.Contains("/trade/") ? (200, ReadFixture("trade_aldric_ok.json")) : (404, NotFound));
                Bodies.Add(jsonBody);
                if (jsonBody.Contains("\"type\":\"accept_quest\"")) return Ok("accept_quest_ok.json");
                if (jsonBody.Contains("\"type\":\"buy\"")) return Ok("buy_ok.json");
                if (jsonBody.Contains("\"type\":\"complete_quest\""))
                {
                    if (jsonBody.Contains("\"quest_id\":\"" + PatrolId + "\"")) return Ok("complete_quest_ok.json");
                    return _side == "lira"
                        ? Task.FromResult((200, LiraAnswer()))
                        : Ok("complete_quest_choice_ok.json");
                }
                return Task.FromResult((404, NotFound));
            }

            static Task<(int, string)> Ok(string fixture) => Task.FromResult((200, ReadFixture(fixture)));

            static string LiraAnswer() => ReadFixture("complete_quest_choice_ok.json")
                .Replace("\"chosen_choice_id\":\"aldric\"", "\"chosen_choice_id\":\"lira\"")
                .Replace("\"demo_patrol_duty\"", "\"demo_missing_goods\"");
        }
    }
}
