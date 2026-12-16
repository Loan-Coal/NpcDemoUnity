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
    /// <summary>M1 showcase: walk to Lira, open the dialogue, play three turns from the recorded fixture, and
    /// capture an image per step. The fixture holds one reply, so all three turns get that reply.</summary>
    public class ShowcaseM1Tests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string ImageDir = "docs/milestones/M1";
        const string DocPath = "docs/milestones/M1.md";
        const string ReplyFragment = "Good evening to you.";
        const string FullReplyMarker = "traveling long";
        const float StartDistance = 3f;
        const float InteractRange = 2.5f;
        const float RangeMargin = 0.3f;
        const int MaxWalkSteps = 500;
        const int Turns = 3;
        const int MinImages = 3;
        const float SlowFrameSec = 0.1f;
        const float RevealTimeoutSec = 10f;
        static readonly string[] Messages =
            { "Good evening. Busy night?", "What happened in the square?", "Thank you, Lira." };
        static readonly string[] ImageNames = { "walk_to_lira", "dialogue_open", "turn_1", "turn_2", "turn_3" };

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
        public IEnumerator Player_Walks_To_Lira_And_Plays_Three_Turns_With_A_Capture_Per_Step()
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

            var lira = FindMarker(LiraId);
            Assert.That(lira, Is.Not.Null, "Thornfield has an NpcMarker with npcId lira_fence");
            var player = GameObject.FindWithTag("Player");
            Assert.That(player, Is.Not.Null, "Thornfield has a player tagged Player");
            var panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(panel, Is.Not.Null, "the scene has a DialoguePanel");

            PlaceSouthOfLira(player, lira.transform);
            yield return null;
            yield return new WaitForFixedUpdate();
            DialogueCameraRig.SaveRender(Camera.main, ImageDir, ImageNames[0]);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            int stepsLeft = MaxWalkSteps;
            while (Vector3.Distance(Flat(player.transform.position), Flat(lira.transform.position))
                   > InteractRange - RangeMargin && stepsLeft-- > 0)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(stepsLeft, Is.GreaterThan(0), "W walks the player into Lira's range");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(panel.IsOpen, Is.True, "E in range opens the dialogue panel");
            DialogueCameraRig.SaveRender(Camera.main, ImageDir, ImageNames[1]);

            for (int turn = 0; turn < Turns; turn++)
            {
                Assert.That(panel.TrySend(Messages[turn]), Is.Null, $"turn {turn + 1}: the panel accepts a message");
                float waited = 0f;
                while ((!panel.RevealedText.Contains(FullReplyMarker) || panel.IsRevealing)
                       && waited < RevealTimeoutSec)
                {
                    yield return null;
                    waited += Time.deltaTime;
                }
                Assert.That(panel.RevealedText, Does.StartWith(ReplyFragment), $"turn {turn + 1}: the reply is shown");
                Assert.That(sender.LastBody, Does.Contain(LiraId), $"turn {turn + 1}: the request goes to Lira");
                DialogueCameraRig.SaveRender(Camera.main, ImageDir, ImageNames[2 + turn]);
            }

            Assert.That(sender.Calls, Is.EqualTo(Turns), "one engine call per turn, from the recorded fixture");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [Test]
        public void M1_Doc_Opens_With_The_One_Line_And_Links_At_Least_Three_Existing_Images()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var lines = File.ReadAllLines(DocPath).Where(l => l.Trim().Length > 0).ToList();
            var first = lines.First(l => !l.TrimStart().StartsWith("#"));
            Assert.That(first.ToLowerInvariant(), Does.Contain("lira").And.Contain("talk"),
                "the opening line says the owner can walk up to Lira and talk to her");

            var linked = Regex.Matches(File.ReadAllText(DocPath), @"!\[[^\]]*\]\((M1/[^)\s]+\.png)\)")
                .Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.That(linked.Count, Is.GreaterThanOrEqualTo(MinImages), "M1.md links at least 3 images under M1/");
            foreach (var rel in linked)
                Assert.That(File.Exists(Path.Combine("docs/milestones", rel)), Is.True, rel + " exists");
            var onDisk = Directory.Exists(ImageDir) ? Directory.GetFiles(ImageDir, "*.png").Length : 0;
            Assert.That(onDisk, Is.GreaterThanOrEqualTo(MinImages), "docs/milestones/M1/ holds at least 3 images");
        }

        [Test]
        public void M1_Doc_Lists_The_Merged_Tasks_Known_Defects_And_How_To_Try_It()
        {
            Assert.That(File.Exists(DocPath), Is.True, DocPath + " exists");
            var text = File.ReadAllText(DocPath);
            Assert.That(text, Does.Contain("G7.5"), "the merged task G7.5 is listed");
            Assert.That(text, Does.Match("(?i)known defects"), "a known-defects section");
            Assert.That(text, Does.Match("(?i)how to try"), "a how-to-try-by-hand section");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static NpcMarker FindMarker(string npcId)
        {
            foreach (var m in Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
                if (m.NpcId == npcId) return m;
            return null;
        }

        static void PlaceSouthOfLira(GameObject player, Transform lira)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = lira.position + new Vector3(0f, 0.1f, -StartDistance);
            player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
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
