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
    /// <summary>M5 showcase: the Sorn, Mira, Henryk rumour chain from the 0.2.0 fixture, one edge per teller,
    /// with the rumor journal drawn and saved as an image after each hop.</summary>
    public class ShowcaseM5Tests
    {
        const string Fixture = "Game/Tests/EditMode/Fixtures/heard_account_ok.json";
        const string ImageDir = "docs/milestones/M5";
        const string DocPath = "docs/milestones/M5.md";
        const string PlayerId = "player_demo";
        const int MinImages = 3;
        static readonly string[] Tellers = { "captain_sorn", "mira_innkeeper", "old_henryk" };
        static readonly string[] Images = { "hop1_sorn_told", "hop2_mira_retold", "hop3_henryk_retold" };
        static readonly string[] MergedTasks = { "G6.1", "G6.2a" };

        readonly ShowcaseM5Panel _panel = new ShowcaseM5Panel();
        readonly List<GameObject> _cleanup = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            _panel.Clear();
            foreach (var go in _cleanup) if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Rumour_Spreads_Sorn_To_Mira_To_Henryk_And_The_Journal_Shows_Each_Hop()
        {
            Directory.CreateDirectory(ImageDir);
            foreach (var name in Images) File.Delete(Path.Combine(ImageDir, name + ".png"));

            var edges = ReadEdges();
            var sender = new EdgeSender();
            var transport = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test", PlayerId = PlayerId }, sender);
            var journal = new RumorJournal(transport, PlayerId);
            var go = new GameObject("ShowcaseM5View");
            _cleanup.Add(go);
            var view = go.AddComponent<RumorJournalView>();
            view.Bind(journal);

            for (int hop = 0; hop < Tellers.Length; hop++)
            {
                sender.Edges.Add(edges[Tellers[hop]]);
                var refresh = journal.RefreshAsync();
                while (!refresh.IsCompleted) yield return null;
                if (refresh.IsFaulted) throw refresh.Exception;
                view.Redraw();

                Assert.That(journal.Cards.Select(c => c.SourceCharacterId), Is.EqualTo(Tellers.Take(hop + 1)),
                    $"hop {hop + 1}: the journal holds one card per teller so far");
                foreach (var teller in Tellers.Take(hop + 1))
                    Assert.That(view.Text, Does.Contain(teller), $"hop {hop + 1}: the journal text shows {teller}");
                foreach (var teller in Tellers.Skip(hop + 1))
                    Assert.That(view.Text, Does.Not.Contain(teller), $"hop {hop + 1}: {teller} has not told it yet");
                foreach (var card in journal.Cards)
                    Assert.That(card.LinkedCards, Has.Count.EqualTo(hop), $"hop {hop + 1}: each card links the other tellers");
                if (hop > 0)
                {
                    var newest = journal.Cards[hop];
                    Assert.That(newest.DistortionLevel, Is.GreaterThan(journal.Cards[hop - 1].DistortionLevel),
                        $"hop {hop + 1}: the newest retelling is more distorted than the one before");
                    Assert.That(newest.LinkedCards, Does.Contain(journal.Cards[0]),
                        $"hop {hop + 1}: the retelling links to the original");
                }
                _panel.Save($"{hop + 1}. {Tellers[hop]} tells it", view.Text, ImageDir, Images[hop]);
            }

            foreach (var name in Images)
                Assert.That(File.Exists(Path.Combine(ImageDir, name + ".png")), Is.True, name + ".png is saved");
        }

        [Test]
        public void M5_Doc_Opens_With_The_One_Line_And_Links_At_Least_Three_Captioned_Existing_Images()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var lines = File.ReadAllLines(DocPath);
            var first = lines.Where(l => l.Trim().Length > 0).First(l => !l.TrimStart().StartsWith("#")).ToLowerInvariant();
            Assert.That(first, Does.Contain("rumour").Or.Contain("rumor"), "the opening line says a rumour spreads");
            Assert.That(first, Does.Contain("journal"), "the opening line says the journal shows it");

            var link = new Regex(@"!\[[^\]]*\]\((M5/[^)\s]+\.png)\)");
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
            Assert.That(linked.Count, Is.GreaterThanOrEqualTo(MinImages), "M5.md links at least 3 images under M5/");
            foreach (var rel in linked)
                Assert.That(File.Exists(Path.Combine("docs/milestones", rel)), Is.True, rel + " exists");
            var onDisk = Directory.Exists(ImageDir) ? Directory.GetFiles(ImageDir, "*.png") : new string[0];
            Assert.That(onDisk.Length, Is.GreaterThanOrEqualTo(MinImages), "docs/milestones/M5/ holds at least 3 images");
            foreach (var path in onDisk)
                Assert.That(linked, Does.Contain("M5/" + Path.GetFileName(path)), Path.GetFileName(path) + " is linked from M5.md");
        }

        [Test]
        public void M5_Doc_Lists_Every_Merged_Task_Known_Defects_And_How_To_Try_It()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var text = File.ReadAllText(DocPath);
            foreach (var id in MergedTasks)
                Assert.That(text, Does.Contain(id), $"the merged task {id} is listed");
            Assert.That(text, Does.Match("(?i)known defects"), "a known-defects section");
            Assert.That(text, Does.Match("(?i)how to try"), "a how-to-try-by-hand section");
        }

        static Dictionary<string, string> ReadEdges()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath, Fixture));
            var edges = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(json, @"\{""src_id""[^{}]*\}"))
                edges[Regex.Match(m.Value, @"""source_character_id"":""([^""]+)""").Groups[1].Value] = m.Value;
            return edges;
        }

        sealed class EdgeSender : IHttpSender
        {
            public List<string> Edges { get; } = new List<string>();

            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                var body = "{\"success\":true,\"data\":[" + string.Join(",", Edges) + "]}";
                return Task.FromResult((200, body));
            }
        }
    }
}
