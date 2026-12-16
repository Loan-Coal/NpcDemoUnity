using System.Collections;
using System.Collections.Generic;
using System.IO;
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

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.5: the built Thornfield scene lets the player walk to Lira, press E and talk through the
    /// engine client (fake transport). The player is placed 3 m south of Lira in her room, because the
    /// greybox walls are solid and the walk between rooms is not part of this task.</summary>
    public class PlayableSceneTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string ReviewDir = "docs/review/G7.5";
        const string ReplyFragment = "Good evening to you.";
        const float StartDistance = 3f;
        const float InteractRange = 2.5f;
        const float RangeMargin = 0.3f;
        const int MaxWalkSteps = 500;
        const float SlowFrameSec = 0.1f;
        const float RevealTimeoutSec = 10f;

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
        public IEnumerator Walking_To_Lira_And_Pressing_E_Opens_Her_Dialogue()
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
            Assert.That(player.GetComponent<Interactor>(), Is.Not.Null, "the player has an Interactor");
            Assert.That(player.GetComponent<PlayerController>(), Is.Not.Null, "the player has a PlayerController");

            var panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(panel, Is.Not.Null, "the scene has a DialoguePanel");
            Assert.That(panel.IsOpen, Is.False, "the panel starts closed");

            PlaceSouthOfLira(player, lira.transform);
            yield return null;
            yield return new WaitForFixedUpdate();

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
            Assert.That(panel.TrySend("Good evening. Busy night?"), Is.Null, "the open panel accepts a message");
            float waited = 0f;
            while (!panel.RevealedText.Contains("traveling long") && waited < RevealTimeoutSec)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Assert.That(panel.RevealedText, Does.StartWith(ReplyFragment), "the panel shows the fake reply");
            Assert.That(sender.LastBody, Does.Contain(LiraId), "the request goes to Lira, not another npc");
            Assert.That(Object.FindFirstObjectByType<DialogueView>(), Is.Not.Null, "the dialogue view drives the camera");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "player_facing_lira");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Tavern_Trio_Stands_In_Their_Rooms_Each_With_A_Body()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            foreach (var (npcId, minX, maxX, minZ, maxZ) in new[]
                     {
                         ("mira_innkeeper", -5f, 5f, -4f, 4f), ("sera_barmaid", -5f, 5f, -4f, 4f),
                         (LiraId, -3f, 3f, 7f, 13f),
                     })
            {
                var marker = FindMarker(npcId);
                Assert.That(marker, Is.Not.Null, $"Thornfield has an NpcMarker for {npcId}");
                Assert.That(marker.GetComponent<NpcBody>(), Is.Not.Null, $"{npcId} has a body");
                Assert.That(marker.GetComponentInParent<Animator>() ?? marker.GetComponentInChildren<Animator>(),
                    Is.Not.Null, $"{npcId} has an animated character");
                var p = marker.transform.position;
                Assert.That(p.x, Is.InRange(minX, maxX), $"{npcId} x is inside its room");
                Assert.That(p.z, Is.InRange(minZ, maxZ), $"{npcId} z is inside its room");
            }
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static NpcMarker FindMarker(string npcId)
        {
            foreach (var m in Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
                if (m.NpcId == npcId) return m;
            return null;
        }

        /// <summary>Puts the player south of Lira on her floor, so that W (world +Z) walks towards her.</summary>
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
            public RecordingSender(string body) { _body = body; }
            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (!(method == "POST" && url.EndsWith("/v1/dialogue")))
                    return Task.FromResult((200, EmptyOk));
                LastBody = jsonBody ?? "";
                return Task.FromResult((200, _body));
            }
        }
    }
}
