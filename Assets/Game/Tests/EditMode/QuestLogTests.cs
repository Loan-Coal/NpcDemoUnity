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
    /// <summary>G5.1: QuestLog over POST /v1/action with the engine-v0.2.0 fixtures and a fake transport.</summary>
    public class QuestLogTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string AldricQuest = "aldric_deliver_quest";
        const string PatrolQuest = "demo_patrol_duty";
        const string TimeoutMarker = "<timeout>";
        const string ActionUrl = "http://test-host/v1/action";
        const string EngineRefusal = "{\"error\":{\"code\":\"QUEST_NOT_AVAILABLE\",\"message\":\"no\"}}";

        static string ReadFixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        static EngineConfig TestConfig() =>
            new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = "player_demo" };

        static QuestLog NewLog(ScriptedSender sender) =>
            new QuestLog(new RestTransport(TestConfig(), sender), "player_demo");

        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        [Test]
        public async Task Accepting_Offer_Adds_Active_Quest()
        {
            var sender = new ScriptedSender(Reply(200, "accept_quest_ok.json"));
            var log = NewLog(sender);

            var ok = await log.AcceptAsync(AldricQuest);

            Assert.That(ok, Is.True);
            Assert.That(log.Active.Select(q => q.QuestId), Is.EqualTo(new[] { AldricQuest }));
            Assert.That(log.Active[0].Title, Is.EqualTo("Return the Ancient Amulet"), "title is the engine's definition");
            Assert.That(log.Active[0].Status, Is.EqualTo("accepted"));
            Assert.That(log.Active[0].ChoiceIds, Is.EqualTo(new[] { "aldric", "lira" }));
            Assert.That(log.Completed, Is.Empty);
        }

        // -------------------------------------------------------------------------
        // Request shape
        // -------------------------------------------------------------------------

        [Test]
        public async Task Accept_Posts_Action_With_Uuid_And_Player()
        {
            var sender = new ScriptedSender(Reply(200, "accept_quest_ok.json"));

            await NewLog(sender).AcceptAsync(AldricQuest);

            Assert.That(sender.Requests, Has.Count.EqualTo(1));
            var req = sender.Requests[0];
            Assert.That(req.Method, Is.EqualTo("POST"));
            Assert.That(req.Url, Is.EqualTo(ActionUrl));
            var body = JObject.Parse(req.Body!);
            Assert.That(Guid.TryParse((string?)body["action_id"], out _), Is.True, "action_id is a uuid");
            Assert.That((string?)body["player_id"], Is.EqualTo("player_demo"));
            Assert.That((string?)body["action"]!["type"], Is.EqualTo("accept_quest"));
            Assert.That((string?)body["action"]!["quest_id"], Is.EqualTo(AldricQuest));
        }

        [Test]
        public async Task Complete_With_Choice_Sends_Choice_Id()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_choice_ok.json"));

            await NewLog(sender).CompleteAsync(AldricQuest, "aldric");

            var action = JObject.Parse(sender.Requests[0].Body!)["action"]!;
            Assert.That((string?)action["type"], Is.EqualTo("complete_quest"));
            Assert.That((string?)action["quest_id"], Is.EqualTo(AldricQuest));
            Assert.That((string?)action["choice_id"], Is.EqualTo("aldric"));
        }

        [Test]
        public async Task Complete_Without_Choice_Sends_No_Choice_Id()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_ok.json"));

            await NewLog(sender).CompleteAsync(PatrolQuest);

            var action = JObject.Parse(sender.Requests[0].Body!)["action"]!;
            Assert.That((string?)action["type"], Is.EqualTo("complete_quest"));
            Assert.That(action["choice_id"] == null || action["choice_id"]!.Type == JTokenType.Null, Is.True);
        }

        [Test]
        public async Task Only_The_Action_Endpoint_Is_Used()
        {
            var sender = new ScriptedSender(Reply(200, "accept_quest_ok.json"), Reply(200, "complete_quest_choice_ok.json"));
            var log = NewLog(sender);

            await log.AcceptAsync(AldricQuest);
            await log.CompleteAsync(AldricQuest, "aldric");

            Assert.That(sender.Requests, Has.Count.EqualTo(2));
            Assert.That(sender.Requests.Select(r => r.Url), Is.All.EqualTo(ActionUrl),
                "no /v1/quest/offer, no /v1/quest/{id}/choose");
        }

        // -------------------------------------------------------------------------
        // Chain A
        // -------------------------------------------------------------------------

        [Test]
        public async Task Chain_A_Is_Accepted_And_Completed()
        {
            var sender = new ScriptedSender(Reply(200, "accept_quest_ok.json"), Reply(200, "complete_quest_choice_ok.json"));
            var log = NewLog(sender);

            await log.AcceptAsync(AldricQuest);
            var ok = await log.CompleteAsync(AldricQuest, "aldric");

            Assert.That(ok, Is.True);
            Assert.That(log.Active, Is.Empty);
            Assert.That(log.Completed.Select(q => q.QuestId), Is.EqualTo(new[] { AldricQuest }));
            Assert.That(log.Completed[0].Status, Is.EqualTo("completed"));
            Assert.That(log.Completed[0].ChosenChoiceId, Is.EqualTo("aldric"));
            Assert.That(log.NextQuestIds, Is.EqualTo(new[] { PatrolQuest }), "the choice unlocks Sorn's patrol");
        }

        [Test]
        public async Task Complete_Reports_Currency_Reward_And_Next_Quests()
        {
            var sender = new ScriptedSender(Reply(200, "complete_quest_ok.json"));
            var log = NewLog(sender);

            await log.CompleteAsync(PatrolQuest);

            Assert.That(log.Completed.Select(q => q.QuestId), Is.EqualTo(new[] { PatrolQuest }));
            Assert.That(log.Completed[0].CurrencyReward, Is.EqualTo(20));
            Assert.That(log.NextQuestIds, Is.EqualTo(new[] { "demo_captain_report" }));
        }

        [Test]
        public async Task Refresh_Reads_Player_Quests()
        {
            var sender = new ScriptedSender(Reply(200, "player_quests_ok.json"));
            var log = NewLog(sender);

            await log.RefreshAsync();

            Assert.That(sender.Requests[0].Method, Is.EqualTo("GET"));
            Assert.That(sender.Requests[0].Url, Is.EqualTo("http://test-host/v1/player/player_demo/quests"));
            Assert.That(log.Active.Select(q => q.QuestId), Is.EqualTo(new[] { AldricQuest }));
            Assert.That(log.Active[0].Title, Is.EqualTo("Return the Ancient Amulet"));
        }

        // -------------------------------------------------------------------------
        // action_id as the retry key
        // -------------------------------------------------------------------------

        [Test]
        public async Task Resend_After_Timeout_Reuses_Action_Id()
        {
            var sender = new ScriptedSender(TimeoutMarker, Reply(200, "accept_quest_ok.json"));
            var log = NewLog(sender);

            var first = await log.AcceptAsync(AldricQuest);
            var second = await log.AcceptAsync(AldricQuest);

            Assert.That(first, Is.False, "a timeout is reported, not thrown");
            Assert.That(second, Is.True);
            Assert.That(log.Active.Select(q => q.QuestId), Is.EqualTo(new[] { AldricQuest }));
            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.EqualTo(sender.ActionIds[0]));
        }

        [Test]
        public async Task Resend_After_Engine_Error_Reuses_Action_Id()
        {
            var sender = new ScriptedSender("503:" + EngineRefusal, Reply(200, "complete_quest_choice_ok.json"));
            var log = NewLog(sender);

            var first = await log.CompleteAsync(AldricQuest, "lira");
            var second = await log.CompleteAsync(AldricQuest, "lira");

            Assert.That(first, Is.False);
            Assert.That(second, Is.True);
            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.EqualTo(sender.ActionIds[0]));
        }

        [Test]
        public async Task Failed_Send_Leaves_Log_Unchanged()
        {
            var sender = new ScriptedSender(TimeoutMarker);
            var log = NewLog(sender);

            var ok = await log.AcceptAsync(AldricQuest);

            Assert.That(ok, Is.False);
            Assert.That(log.Active, Is.Empty);
            Assert.That(log.Completed, Is.Empty);
        }

        [Test]
        public async Task Different_Intents_Get_Different_Action_Ids()
        {
            var sender = new ScriptedSender(Reply(200, "accept_quest_ok.json"), Reply(200, "accept_quest_ok.json"));
            var log = NewLog(sender);

            await log.AcceptAsync(AldricQuest);
            await log.AcceptAsync(PatrolQuest);

            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.Not.EqualTo(sender.ActionIds[0]));
        }

        [Test]
        public async Task A_Failed_Intent_Does_Not_Lend_Its_Id_To_A_Different_One()
        {
            var sender = new ScriptedSender(TimeoutMarker, Reply(200, "accept_quest_ok.json"));
            var log = NewLog(sender);

            await log.AcceptAsync(AldricQuest);
            await log.AcceptAsync(PatrolQuest);

            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.Not.EqualTo(sender.ActionIds[0]));
        }

        [Test]
        public async Task Completing_With_Another_Choice_Is_A_New_Intent()
        {
            var sender = new ScriptedSender(TimeoutMarker, Reply(200, "complete_quest_choice_ok.json"));
            var log = NewLog(sender);

            await log.CompleteAsync(AldricQuest, "aldric");
            await log.CompleteAsync(AldricQuest, "lira");

            Assert.That(sender.ActionIds, Has.Count.EqualTo(2));
            Assert.That(sender.ActionIds[1], Is.Not.EqualTo(sender.ActionIds[0]));
        }

        // -------------------------------------------------------------------------
        // Fakes
        // -------------------------------------------------------------------------

        static string Reply(int status, string fixture) => status + ":" + ReadFixture(fixture);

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

            public Task<(int status, string body)> SendAsync(
                string method, string url, string? jsonBody,
                IReadOnlyDictionary<string, string> headers,
                int timeoutSeconds, CancellationToken ct)
            {
                Requests.Add(new SentRequest(method, url, jsonBody));
                var next = _script.Dequeue();
                if (next == TimeoutMarker) throw new TaskCanceledException("simulated timeout");
                var split = next.IndexOf(':');
                return Task.FromResult((int.Parse(next.Substring(0, split)), next.Substring(split + 1)));
            }
        }
    }
}
