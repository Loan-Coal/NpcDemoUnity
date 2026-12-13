using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NpcDemo.Presentation.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G2.5: doors in the built Thornfield scene take the player to the destination's spawn, advance
    /// the clock once on a real arrival, draw the arrival subtitle, and never wait for the engine.</summary>
    public class WorldTravelTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LayoutFile = "Game/Data/layout.json";
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string ReviewDir = "docs/review/G2.5";
        const string ReviewIndex = "planning/REVIEW.md";
        const string LiraId = "lira_fence";
        const string TavernId = "loc_tavern";
        const string BackRoomId = "loc_tavern_backroom";
        const string MarketId = "loc_market_square";
        const string BackRoomDoorId = "door_tavern_backroom";
        const string TavernMarketDoorId = "door_tavern_market";
        const string ClockUrlEnd = "/v1/clock/advance";
        const string DialogueUrlEnd = "/v1/dialogue";
        const string EmptyOk = "{\"success\":true,\"data\":{}}";
        const float InteractRange = 2.5f;
        const float RangeMargin = 0.3f;
        const float PlayerLift = 0.1f;
        const int MaxWalkSteps = 500;
        const float SlowFrameSec = 0.1f;
        const float SettleSec = 1f;
        const float ClockWaitSec = 5f;
        const float SubtitleSec = 3f;
        const float SubtitleMarginSec = 0.5f;
        const float ReplyTimeoutSec = 10f;

        Keyboard _keyboard;
        FakeSender _sender;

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
        public IEnumerator Player_Walks_From_The_Start_To_Lira()
        {
#if UNITY_EDITOR
            yield return LoadScene(clockFails: false);
            Time.captureDeltaTime = SlowFrameSec;
            var layout = ReadLayout();
            var lira = FindMarker(LiraId);
            var player = GameObject.FindWithTag("Player");
            var panel = UnityEngine.Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(lira, Is.Not.Null, "Thornfield has Lira");
            Assert.That(player, Is.Not.Null, "Thornfield has a player");
            Assert.That(panel, Is.Not.Null, "the scene has a DialoguePanel");
            var door = layout.Door(BackRoomDoorId);
            Assert.That(layout.InFootprint(layout.Location(TavernId), player.transform.position), Is.True,
                "the game starts in the tavern");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "tavern_doors");

            bool crossedDoor = false;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            int stepsLeft = MaxWalkSteps;
            while (Vector3.Distance(Flat(player.transform.position), Flat(lira.transform.position))
                   > InteractRange - RangeMargin && stepsLeft-- > 0)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
                crossedDoor |= layout.InDoor(door, player.transform.position);
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;

            Assert.That(stepsLeft, Is.GreaterThan(0), "holding W alone brings the player into Lira's range");
            Assert.That(crossedDoor, Is.True, "the player went through door_tavern_backroom");
            Assert.That(layout.InFootprint(layout.Location(BackRoomId), player.transform.position), Is.True,
                "the player is in the back room");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(panel.IsOpen, Is.True, "E in range opens Lira's dialogue");
            Assert.That(panel.TrySend("Good evening."), Is.Null, "the open panel accepts a message");
            float waited = 0f;
            while (_sender.DialogueCalls == 0 && waited < ReplyTimeoutSec)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.That(_sender.LastDialogueBody, Does.Contain(LiraId), "the request goes to Lira");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Every_Door_Leads_To_Its_Location()
        {
#if UNITY_EDITOR
            yield return LoadScene(clockFails: false);
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            Assert.That(player, Is.Not.Null, "Thornfield has a player");

            foreach (var loc in layout.locations)
            {
                foreach (var door in loc.doors)
                {
                    Teleport(player, door.position);
                    yield return new WaitForSeconds(SettleSec);
                    AssertArrived(layout, door, player.transform.position, "after the crossing");
                    yield return new WaitForSeconds(SettleSec);
                    AssertArrived(layout, door, player.transform.position, "1 s later");
                }
            }
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Arriving_At_The_Market_Advances_The_Clock_Once_And_Draws_The_Subtitle()
        {
#if UNITY_EDITOR
            yield return LoadScene(clockFails: false);
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            var line = layout.Location(MarketId).arrivalLine;
            Assert.That(line, Is.Not.Empty, "the market has an arrival line");

            Teleport(player, layout.Door(TavernMarketDoorId).position);
            float waited = 0f;
            while (_sender.ClockCalls == 0 && waited < ClockWaitSec)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            yield return null;

            var label = FindSubtitleLabel();
            Assert.That(label, Is.Not.Null, "a UI Toolkit label carries the npc-subtitle class");
            Assert.That(label.text, Is.EqualTo(line), "the label shows the arrival line");
            Assert.That(label.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "the label is visible");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "market_arrival");

            yield return new WaitForSeconds(SubtitleSec + SubtitleMarginSec);
            Assert.That(label.text == string.Empty || label.resolvedStyle.display == DisplayStyle.None, Is.True,
                "the label is hidden after 3 s");
            Assert.That(_sender.ClockCalls, Is.EqualTo(1), "one /v1/clock/advance call for the whole arrival");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Back_Room_Round_Trip_Advances_Nothing()
        {
#if UNITY_EDITOR
            yield return LoadScene(clockFails: false);
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");

            Teleport(player, layout.Door(BackRoomDoorId).position);
            yield return new WaitForSeconds(SettleSec);
            Assert.That(layout.InFootprint(layout.Location(BackRoomId), player.transform.position), Is.True,
                "the player is in the back room");
            Teleport(player, layout.Door("door_backroom_tavern").position);
            yield return new WaitForSeconds(SettleSec);

            Assert.That(layout.InFootprint(layout.Location(TavernId), player.transform.position), Is.True,
                "the player is back in the tavern");
            Assert.That(_sender.ClockCalls, Is.EqualTo(0), "tavern, back room and tavern again post no clock tick");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Travel_Works_When_The_Engine_Is_Down()
        {
#if UNITY_EDITOR
            yield return LoadScene(clockFails: true);
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            LogAssert.Expect(LogType.Warning, new Regex(".*"));

            Teleport(player, layout.Door(TavernMarketDoorId).position);
            yield return new WaitForSeconds(SettleSec);

            Assert.That(_sender.ClockCalls, Is.GreaterThan(0), "the clock call was attempted");
            Assert.That(layout.InFootprint(layout.Location(MarketId), player.transform.position), Is.True,
                "the player still arrives in the market");
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [Test]
        public void Review_Stills_Exist_And_Are_Listed()
        {
            Assert.That(File.Exists(Path.Combine(ReviewDir, "tavern_doors.png")), Is.True, "tavern_doors.png");
            Assert.That(File.Exists(Path.Combine(ReviewDir, "market_arrival.png")), Is.True, "market_arrival.png");
            Assert.That(File.ReadAllText(ReviewIndex), Does.Contain("docs/review/G2.5/"),
                "planning/REVIEW.md lists G2.5");
        }

        IEnumerator LoadScene(bool clockFails)
        {
#if UNITY_EDITOR
            var fixtures = Path.Combine(Application.dataPath, FixturesFolder);
            _sender = new FakeSender(File.ReadAllText(Path.Combine(fixtures, "dialogue_ok.json")),
                File.ReadAllText(Path.Combine(fixtures, "clock_advance.json")), clockFails);
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, _sender);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForSeconds(SettleSec);
#else
            yield break;
#endif
        }

        static void AssertArrived(Layout layout, LayoutDoor door, Vector3 at, string when)
        {
            var dest = layout.Location(door.to);
            Assert.That(layout.InFootprint(dest, at), Is.True, $"{door.id}: inside {door.to} {when} (at {at})");
            foreach (var other in layout.locations.SelectMany(l => l.doors))
                Assert.That(layout.InDoor(other, at), Is.False, $"{door.id}: not inside trigger {other.id} {when}");
        }

        static void Teleport(GameObject player, Vector3 doorCentre)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(doorCentre.x, PlayerLift, doorCentre.z);
            cc.enabled = true;
        }

        static Label FindSubtitleLabel()
        {
            foreach (var doc in UnityEngine.Object.FindObjectsByType<UIDocument>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (doc.rootVisualElement == null) continue;
                var label = doc.rootVisualElement.Query<Label>(className: UiKit.Subtitle).First();
                if (label != null) return label;
            }
            return null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static NpcMarker FindMarker(string npcId)
        {
            foreach (var m in UnityEngine.Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
                if (m.NpcId == npcId) return m;
            return null;
        }

        static Layout ReadLayout() =>
            JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Application.dataPath, LayoutFile)));

        [Serializable]
        sealed class Layout
        {
            public List<LayoutLocation> locations = new();

            public LayoutLocation Location(string id) => locations.Single(l => l.id == id);
            public LayoutDoor Door(string id) => locations.SelectMany(l => l.doors).Single(d => d.id == id);

            public bool InFootprint(LayoutLocation l, Vector3 p) =>
                Mathf.Abs(p.x - l.position.x) <= l.size.x / 2f && Mathf.Abs(p.z - l.position.z) <= l.size.z / 2f;

            public bool InDoor(LayoutDoor d, Vector3 p) =>
                Mathf.Abs(p.x - d.position.x) <= d.size.x / 2f && Mathf.Abs(p.z - d.position.z) <= d.size.z / 2f;
        }

        [Serializable]
        sealed class LayoutLocation
        {
            public string id;
            public string arrivalLine;
            public Vector3 position;
            public Vector3 size;
            public List<LayoutDoor> doors = new();
        }

        [Serializable]
        sealed class LayoutDoor
        {
            public string id;
            public string to;
            public Vector3 position;
            public Vector3 size;
        }

        sealed class FakeSender : IHttpSender
        {
            readonly string _dialogue;
            readonly string _clock;
            readonly bool _clockFails;
            public int ClockCalls;
            public int DialogueCalls;
            public string LastDialogueBody = "";

            public FakeSender(string dialogue, string clock, bool clockFails)
            {
                _dialogue = dialogue;
                _clock = clock;
                _clockFails = clockFails;
            }

            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (method == "POST" && url.EndsWith(ClockUrlEnd))
                {
                    ClockCalls++;
                    if (_clockFails)
                        return Task.FromException<(int, string)>(new InvalidOperationException("engine down"));
                    return Task.FromResult((200, _clock));
                }
                if (method == "POST" && url.EndsWith(DialogueUrlEnd))
                {
                    DialogueCalls++;
                    LastDialogueBody = jsonBody ?? "";
                    return Task.FromResult((200, _dialogue));
                }
                return Task.FromResult((200, EmptyOk));
            }
        }
    }
}
