using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G6.2a live check: the northern_war_begins rumor goes Sorn → Mira → Henryk and Henryk's
    /// account is more distorted than Sorn's (GAME_DESIGN §6). G6.2 runs this against a freshly seeded stack.</summary>
    public class GossipChainLiveTests
    {
        const int Runs = 5;
        const string EventId = "northern_war_begins";
        const string SornQuestion = "Captain, what is really happening at the northern pass? Tell me about the war.";
        const string MiraQuestion = "Mira, I heard talk of fighting up north. What do you know about the war?";
        const string HenrykQuestion = "Henryk, have you heard anything about the northern war?";

        static async Task TalkAsync(RestTransport transport, FallbackLines fallback, string npcId, string playerId, string message)
        {
            var session = new DialogueSession(npcId, transport, fallback, playerId);
            await session.SendAsync(message);
            Assert.That(session.LastReplyWasFallback, Is.False, $"{npcId} answered from the engine");
        }

        static async Task PlayChainAsync(EngineConfig config, string playerId)
        {
            var transport = new RestTransport(config, new SystemHttpSender());
            var fallback = FallbackLines.Load(FallbackLines.DataPath);
            var clock = new WorldClock(transport);

            await clock.EnterLocationAsync("loc_guard_barracks", false, null);
            await TalkAsync(transport, fallback, "captain_sorn", playerId, SornQuestion);
            await clock.EnterLocationAsync("loc_tavern", false, null);
            await TalkAsync(transport, fallback, "mira_innkeeper", playerId, MiraQuestion);
            await clock.EnterLocationAsync("loc_market_square", false, null);
            await TalkAsync(transport, fallback, "old_henryk", playerId, HenrykQuestion);

            var journal = new RumorJournal(transport, playerId);
            await journal.RefreshAsync();

            var cards = journal.Cards.Where(c => c.EventId == EventId).ToList();
            var sorn = cards.SingleOrDefault(c => c.SourceCharacterId == "captain_sorn");
            var henryk = cards.SingleOrDefault(c => c.SourceCharacterId == "old_henryk");
            Assert.That(sorn, Is.Not.Null, $"{playerId}: the journal holds Sorn's account");
            Assert.That(henryk, Is.Not.Null, $"{playerId}: the journal holds Henryk's account");
            Assert.That(henryk!.DistortionLevel, Is.GreaterThan(sorn!.DistortionLevel),
                $"{playerId}: Henryk's version is more distorted than Sorn's");
            Assert.That(henryk.Account, Is.Not.EqualTo(sorn.Account), $"{playerId}: Henryk retells it differently");
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Rumor_Reaches_Henryk_Distorted()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var basePlayer = config.PlayerId;
            for (int run = 1; run <= Runs; run++)
            {
                var playerId = $"{basePlayer}_gossip{run}";
                var task = PlayChainAsync(config, playerId);
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted) throw task.Exception!.GetBaseException();
            }
        }
    }
}
