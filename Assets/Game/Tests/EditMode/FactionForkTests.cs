using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G5.2: the fork and Aldric's price over POST /v1/action and GET trade, with the engine-v0.2.0 fixtures.</summary>
    public class FactionForkTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string AldricQuest = "aldric_deliver_quest";
        const string TradeUrl = "http://test-host/v1/npc/aldric_merchant/trade/player_demo";
        const string ActionUrl = "http://test-host/v1/action";
        const string TimeoutMarker = "<timeout>";
        const string Amulet = "ancient_amulet";
        const string Spice = "northern_spice_bundle";
        const int AmuletBid = 120;
        const string EngineRefusal = "409:{\"error\":{\"code\":\"QUEST_NOT_AVAILABLE\",\"message\":\"no\"}}";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static string Reply(int status, string fixture) => status + ":" + ReadFixture(fixture);

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = "player_demo" };

        static FactionFork NewFork(ScriptedSender sender) =>
            new FactionFork(new RestTransport(TestConfig(), sender), "player_demo");

        static string TradeWithPrice(int price, bool withAmulet)
        {
            var root = JObject.Parse(ReadFixture("trade_aldric_ok.json"));
            root["data"]!["for_sale"]![0]!["price"] = price;
            if (withAmulet)
                ((JArray)root["data"]!["would_buy"]!).Add(new JObject
                {
                    ["item_id"] = Amulet, ["name"] = "Ancient Amulet", ["type"] = "relic",
                    ["opening_price"] = AmuletBid, ["price"] = AmuletBid, ["bargaining"] = false,
                });
            return "200:" + root.ToString();
        }

        static JObject ActionOf(SentRequest req) => (JObject)JObject.Parse(req.Body!)["action"]!;

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Choice_Is_Final_And_Sent_Once()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_choice_ok.json"));
            var fork = NewFork(sender);

            var first = await fork.ChooseAsync("aldric");
            var again = await fork.ChooseAsync("aldric");
            var other = await fork.ChooseAsync("lira");

            Assert.That(first, Is.True);
            Assert.That(again, Is.False, "a second press is refused");
            Assert.That(other, Is.False, "the other side is refused after the choice");
            Assert.That(sender.Requests, Has.Count.EqualTo(1), "only one request went out");
            Assert.That(fork.IsFinal, Is.True);
            Assert.That(fork.ChosenChoiceId, Is.EqualTo("aldric"));
        }

        // -------------------------------------------------------------------------
        // The fork
        // -------------------------------------------------------------------------

        [Test]
        public async Task Two_Presses_Without_Waiting_Send_One_Request()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_choice_ok.json"));
            var fork = NewFork(sender);

            var a = fork.ChooseAsync("aldric");
            var b = fork.ChooseAsync("aldric");
            await Task.WhenAll(a, b);

            Assert.That(sender.Requests, Has.Count.EqualTo(1));
            Assert.That(new[] { a.Result, b.Result }.Count(r => r), Is.EqualTo(1), "exactly one press is accepted");
        }

        [Test]
        public async Task Choice_Posts_Complete_Quest_With_Choice_Id()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_choice_ok.json"));

            await NewFork(sender).ChooseAsync("aldric");

            var req = sender.Requests[0];
            Assert.That(req.Method, Is.EqualTo("POST"));
            Assert.That(req.Url, Is.EqualTo(ActionUrl));
            var body = JObject.Parse(req.Body!);
            Assert.That(Guid.TryParse((string?)body["action_id"], out _), Is.True, "action_id is a uuid");
            Assert.That((string?)body["player_id"], Is.EqualTo("player_demo"));
            Assert.That((string?)ActionOf(req)["type"], Is.EqualTo("complete_quest"));
            Assert.That((string?)ActionOf(req)["quest_id"], Is.EqualTo(AldricQuest));
            Assert.That((string?)ActionOf(req)["choice_id"], Is.EqualTo("aldric"));
        }

        [Test]
        public async Task Choice_Exposes_Next_Quest_From_Engine()
        {
            var fork = NewFork(new ScriptedSender(Reply(200, "complete_quest_choice_ok.json")));

            await fork.ChooseAsync("aldric");

            Assert.That(fork.NextQuestIds, Is.EqualTo(new[] { "demo_patrol_duty" }));
        }

        [Test]
        public async Task Unknown_Choice_Sends_Nothing()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_choice_ok.json"));
            var fork = NewFork(sender);

            var ok = await fork.ChooseAsync("bandit");

            Assert.That(ok, Is.False);
            Assert.That(sender.Requests, Is.Empty);
            Assert.That(fork.IsFinal, Is.False);
        }

        [Test]
        public async Task Timeout_Keeps_Fork_Open_And_Resend_Reuses_Action_Id()
        {
            var sender = new ScriptedSender(TimeoutMarker, Reply(200, "complete_quest_choice_ok.json"));
            var fork = NewFork(sender);

            var first = await fork.ChooseAsync("aldric");
            Assert.That(first, Is.False, "the timed-out press reports failure");
            Assert.That(fork.IsFinal, Is.False, "an unanswered press is not a choice yet");

            var second = await fork.ChooseAsync("aldric");

            Assert.That(second, Is.True);
            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.EqualTo(sender.ActionIds[0]), "the retry key is reused");
            Assert.That(fork.IsFinal, Is.True);
        }

        [Test]
        public async Task Engine_Refusal_Keeps_Fork_Open()
        {
            var fork = NewFork(new ScriptedSender(EngineRefusal));

            var ok = await fork.ChooseAsync("lira");

            Assert.That(ok, Is.False);
            Assert.That(fork.IsFinal, Is.False);
            Assert.That(fork.ChosenChoiceId, Is.Null);
            Assert.That(fork.LastErrorCode, Is.EqualTo("QUEST_NOT_AVAILABLE"));
        }

        [Test]
        public async Task Lira_Branch_Is_Recorded_From_The_Engine_Answer()
        {
            var root = JObject.Parse(ReadFixture("complete_quest_choice_ok.json"));
            root["data"]!["quest"]!["chosen_choice_id"] = "lira";
            root["data"]!["next_quest_ids"] = new JArray("demo_missing_goods");
            var sender = new ScriptedSender("200:" + root);
            var fork = NewFork(sender);

            await fork.ChooseAsync("lira");

            Assert.That((string?)ActionOf(sender.Requests[0])["choice_id"], Is.EqualTo("lira"));
            Assert.That(fork.ChosenChoiceId, Is.EqualTo("lira"));
            Assert.That(fork.NextQuestIds, Is.EqualTo(new[] { "demo_missing_goods" }));
        }

        // -------------------------------------------------------------------------
        // Aldric's price
        // -------------------------------------------------------------------------

        [Test]
        public async Task Trade_Read_Gets_Prices_From_The_Engine()
        {
            var sender = new ScriptedSender(Reply(200, "trade_aldric_ok.json"));
            var fork = NewFork(sender);

            var ok = await fork.RefreshTradeAsync();

            Assert.That(ok, Is.True);
            Assert.That(sender.Requests[0].Method, Is.EqualTo("GET"));
            Assert.That(sender.Requests[0].Url, Is.EqualTo(TradeUrl));
            Assert.That(fork.ForSale.Select(o => (o.ItemId, o.Name, o.Price)),
                Is.EqualTo(new[] { (Spice, "Northern Spice Bundle", 202) }));
            Assert.That(fork.WouldBuy, Is.Empty);
        }

        [Test]
        public async Task Buy_Sends_The_Price_The_Engine_Quoted()
        {
            var sender = new ScriptedSender(Reply(200, "trade_aldric_ok.json"), Reply(200, "buy_ok.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();

            var ok = await fork.BuyAsync(Spice);

            Assert.That(ok, Is.True);
            var req = sender.Requests[1];
            Assert.That(req.Url, Is.EqualTo(ActionUrl));
            var action = ActionOf(req);
            Assert.That((string?)action["type"], Is.EqualTo("buy"));
            Assert.That((string?)action["item_id"], Is.EqualTo(Spice));
            Assert.That((string?)action["npc_id"], Is.EqualTo("aldric_merchant"));
            Assert.That((int?)action["price"], Is.EqualTo(202));
            Assert.That(Guid.TryParse((string?)JObject.Parse(req.Body!)["action_id"], out _), Is.True);
            Assert.That(fork.PlayerBalance, Is.EqualTo(298));
            Assert.That(fork.NpcBalance, Is.EqualTo(352));
        }

        [Test]
        public async Task Price_Follows_The_Quote_Of_The_Latest_Read()
        {
            var sender = new ScriptedSender(
                Reply(200, "trade_aldric_ok.json"), TradeWithPrice(262, false), Reply(200, "buy_ok.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();
            await fork.RefreshTradeAsync();

            await fork.BuyAsync(Spice);

            Assert.That((int?)ActionOf(sender.Requests[2])["price"], Is.EqualTo(262), "the new quote, not the old one");
        }

        [Test]
        public async Task Buy_Of_An_Unquoted_Item_Sends_Nothing()
        {
            var sender = new ScriptedSender(Reply(200, "trade_aldric_ok.json"), Reply(200, "buy_ok.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();

            var ok = await fork.BuyAsync("moon_dust");

            Assert.That(ok, Is.False);
            Assert.That(sender.Requests, Has.Count.EqualTo(1), "only the trade read went out");
        }

        [Test]
        public async Task Buy_Before_Any_Trade_Read_Sends_Nothing()
        {
            var sender = new ScriptedSender(Reply(200, "buy_ok.json"));

            var ok = await NewFork(sender).BuyAsync(Spice);

            Assert.That(ok, Is.False);
            Assert.That(sender.Requests, Is.Empty);
        }

        [Test]
        public async Task Refused_Buy_Reports_Code_And_Keeps_Balances()
        {
            var sender = new ScriptedSender(Reply(200, "trade_aldric_ok.json"), Reply(409, "buy_refused.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();

            var ok = await fork.BuyAsync(Spice);

            Assert.That(ok, Is.False);
            Assert.That(fork.LastErrorCode, Is.EqualTo("ITEM_NOT_OWNED"));
            Assert.That(fork.PlayerBalance, Is.Null);
            Assert.That(fork.NpcBalance, Is.Null);
        }

        [Test]
        public async Task Sell_Sends_The_Bid_The_Engine_Quoted()
        {
            var sender = new ScriptedSender(TradeWithPrice(202, true), Reply(200, "sell_ok.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();

            var ok = await fork.SellAsync(Amulet);

            Assert.That(ok, Is.True);
            var action = ActionOf(sender.Requests[1]);
            Assert.That((string?)action["type"], Is.EqualTo("sell"));
            Assert.That((string?)action["item_id"], Is.EqualTo(Amulet));
            Assert.That((string?)action["npc_id"], Is.EqualTo("aldric_merchant"));
            Assert.That((int?)action["price"], Is.EqualTo(AmuletBid));
            Assert.That(fork.PlayerBalance, Is.EqualTo(365));
            Assert.That(fork.NpcBalance, Is.EqualTo(285));
        }

        [Test]
        public async Task Sell_Of_An_Item_Aldric_Does_Not_Buy_Sends_Nothing()
        {
            var sender = new ScriptedSender(Reply(200, "trade_aldric_ok.json"), Reply(200, "sell_ok.json"));
            var fork = NewFork(sender);
            await fork.RefreshTradeAsync();

            var ok = await fork.SellAsync(Amulet);

            Assert.That(ok, Is.False);
            Assert.That(sender.Requests, Has.Count.EqualTo(1));
        }

        // -------------------------------------------------------------------------
        // Fakes
        // -------------------------------------------------------------------------

        sealed class SentRequest
        {
            public string Method { get; }
            public string Url { get; }
            public string? Body { get; }

            public SentRequest(string method, string url, string? body)
            {
                Method = method;
                Url = url;
                Body = body;
            }
        }

        sealed class ScriptedSender : IHttpSender
        {
            readonly Queue<string> _script;
            public List<SentRequest> Requests { get; } = new List<SentRequest>();

            public List<string> ActionIds => Requests
                .Where(r => r.Body != null)
                .Select(r => (string)JObject.Parse(r.Body!)["action_id"]!).ToList();

            public ScriptedSender(params string[] script) { _script = new Queue<string>(script); }

            public async Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                Requests.Add(new SentRequest(method, url, jsonBody));
                await Task.Yield();
                var next = _script.Dequeue();
                if (next == TimeoutMarker) throw new TaskCanceledException("simulated timeout");
                var split = next.IndexOf(':');
                return (int.Parse(next.Substring(0, split)), next.Substring(split + 1));
            }
        }
    }
}
