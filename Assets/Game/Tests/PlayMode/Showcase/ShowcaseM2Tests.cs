using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>M2 showcase: the tavern with Mira, Sera and Lira. One eye-level shot of each room, then one
    /// dialogue turn with each from the recorded fixture, with an image captured per step.</summary>
    public class ShowcaseM2Tests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string ImageDir = "docs/milestones/M2";
        const string DocPath = "docs/milestones/M2.md";
        const string FullReplyMarker = "traveling long";
        const float PlayerLift = 0.1f;
        const float ApproachDistance = 1.5f;
        const float SlowFrameSec = 0.1f;
        const float RevealTimeoutSec = 10f;
        const int MinImages = 3;
        static readonly string[] NpcIds = { "mira_innkeeper", "sera_barmaid", "lira_fence" };
        static readonly string[] TurnImages = { "mira_turn", "sera_turn", "lira_turn" };
        // Inside each room at eye level, looking north: the NPCs face south. The hall's frame ends below the door
        // signs, because a sign in the back room draws through the wall, mirrored.
        static readonly RoomShot[] RoomShots =
        {
            new RoomShot
            {
                Image = "tavern_hall", Npcs = new[] { "mira_innkeeper", "sera_barmaid" },
                Eye = new Vector3(2.2f, 1.6f, -1.6f), Target = new Vector3(-1.75f, 0.32f, 1.6f), Fov = 40f,
            },
            new RoomShot
            {
                Image = "tavern_back_room", Npcs = new[] { "lira_fence" },
                Eye = new Vector3(1.4f, 1.6f, 8f), Target = new Vector3(0.6f, 1f, 12f), Fov = 42f,
            },
        };
        static readonly string[] MergedTasks = { "G7.2d", "G7.8", "G7.9", "G7.10", "G7.11", "G2.5" };

        Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            Time.captureDeltaTime = 0f;
            PlayableSceneWiring.TransportOverride = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Tavern_Wide_Shot_Then_One_Turn_With_Each_Of_Mira_Sera_And_Lira()
        {
#if UNITY_EDITOR
            var sender = new RecordingSender(File.ReadAllText(
                Path.Combine(Application.dataPath, FixturesFolder, "dialogue_ok.json")));
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, sender);
            Time.captureDeltaTime = SlowFrameSec;

            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            var player = GameObject.FindWithTag("Player");
            Assert.That(player, Is.Not.Null, "Thornfield has a player tagged Player");
            var panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(panel, Is.Not.Null, "the scene has a DialoguePanel");
            var markers = NpcIds.Select(FindMarker).ToList();
            for (int i = 0; i < NpcIds.Length; i++)
                Assert.That(markers[i], Is.Not.Null, $"Thornfield has an NpcMarker for {NpcIds[i]}");

            foreach (var shot in RoomShots) CaptureRoom(shot);

            for (int i = 0; i < NpcIds.Length; i++)
            {
                Place(player, markers[i].transform.position + new Vector3(0f, PlayerLift, -ApproachDistance));
                yield return null;
                yield return new WaitForFixedUpdate();
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                yield return null;
                Assert.That(panel.IsOpen, Is.True, $"E next to {NpcIds[i]} opens the dialogue panel");

                Assert.That(panel.TrySend("Good evening. Busy night?"), Is.Null,
                    $"{NpcIds[i]}: the panel accepts a message");
                float waited = 0f;
                while ((!panel.RevealedText.Contains(FullReplyMarker) || panel.IsRevealing)
                       && waited < RevealTimeoutSec)
                {
                    yield return null;
                    waited += Time.deltaTime;
                }
                Assert.That(panel.RevealedText, Does.Contain(FullReplyMarker),
                    $"{NpcIds[i]}: the recorded reply is shown");
                Assert.That(sender.LastBody, Does.Contain(NpcIds[i]), $"the request goes to {NpcIds[i]}");
                DialogueCameraRig.SaveRender(Camera.main, ImageDir, TurnImages[i]);
                panel.Close();
                yield return null;
            }

            Assert.That(sender.Calls, Is.EqualTo(NpcIds.Length), "one engine call per NPC, from the recorded fixture");
            foreach (var name in TurnImages.Concat(RoomShots.Select(r => r.Image)))
                Assert.That(File.Exists(Path.Combine(ImageDir, name + ".png")), Is.True, name + ".png is saved");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [Test]
        public void M2_Doc_Opens_With_The_One_Line_And_Links_At_Least_Three_Captioned_Existing_Images()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var lines = File.ReadAllLines(DocPath);
            var first = lines.Where(l => l.Trim().Length > 0).First(l => !l.TrimStart().StartsWith("#"));
            Assert.That(first.ToLowerInvariant(),
                Does.Contain("tavern").And.Contain("mira").And.Contain("sera").And.Contain("lira"),
                "the opening line says what the owner can do: the tavern with Mira, Sera and Lira");

            var link = new Regex(@"!\[[^\]]*\]\((M2/[^)\s]+\.png)\)");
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
            Assert.That(linked.Count, Is.GreaterThanOrEqualTo(MinImages), "M2.md links at least 3 images under M2/");
            foreach (var rel in linked)
                Assert.That(File.Exists(Path.Combine("docs/milestones", rel)), Is.True, rel + " exists");
            var onDisk = Directory.Exists(ImageDir) ? Directory.GetFiles(ImageDir, "*.png").Length : 0;
            Assert.That(onDisk, Is.GreaterThanOrEqualTo(MinImages), "docs/milestones/M2/ holds at least 3 images");
        }

        [Test]
        public void M2_Doc_Lists_Every_Merged_Task_Known_Defects_And_How_To_Try_It()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var text = File.ReadAllText(DocPath);
            foreach (var id in MergedTasks)
                Assert.That(text, Does.Contain(id), $"the merged task {id} is listed");
            Assert.That(text, Does.Match("(?i)known defects"), "a known-defects section");
            Assert.That(text, Does.Match("(?i)how to try"), "a how-to-try-by-hand section");
        }

        static void CaptureRoom(RoomShot shot)
        {
            var cam = ShowcaseM2Framing.Create(shot);
            DialogueCameraRig.SaveRender(cam, ImageDir, shot.Image);
            foreach (var id in shot.Npcs) ShowcaseM2Framing.AssertSeen(cam, FindMarker(id).gameObject, id);
            ShowcaseM2Framing.AssertNoMirroredSign(cam);
            Object.Destroy(cam.gameObject);
        }

        static void Place(GameObject player, Vector3 position)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = position;
            player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
        }

        static NpcMarker FindMarker(string npcId)
        {
            foreach (var m in Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
                if (m.NpcId == npcId) return m;
            return null;
        }

        sealed class RecordingSender : IHttpSender
        {
            const string EmptyOk = "{\"success\":true,\"data\":{}}";
            readonly string _body;
            public string LastBody = "";
            public int Calls;
            public RecordingSender(string body) { _body = body; }
            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (!(method == "POST" && url.EndsWith("/v1/dialogue")))
                    return Task.FromResult((200, EmptyOk));
                LastBody = jsonBody ?? "";
                Calls++;
                return Task.FromResult((200, _body));
            }
        }
    }
}
