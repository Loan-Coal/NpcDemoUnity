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
    /// <summary>G7.10: the dialogue box on screen. Runs in the built Thornfield scene with a fake transport that
    /// answers by URL, the player 1.5 m south of Lira. The Send button is driven with a NavigationSubmitEvent
    /// (the button's <c>clicked</c> callback); Enter with a KeyDownEvent on the text field.</summary>
    public class DialogueBoxTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";
        const string PlayerMessage = "Good evening. Busy night?";
        const string SecondMessage = "Tell me more.";
        const string ExpectedSessionId = "player_demo:mira_innkeeper";
        const float StartDistance = 1.5f;
        const float SlowFrameSec = 0.1f;
        const int SettleFrames = 5;
        const int MaxWaitFrames = 400;
        const float LowerShare = 0.6f;
        const float LayoutTolerance = 2f;

        Keyboard _keyboard;
        FakeSender _sender;
        NpcMarker _lira;
        GameObject _player;
        DialoguePanel _panel;
        readonly List<string> _warnings = new List<string>();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _warnings.Clear();
            Application.logMessageReceived += OnLog;
        }

        public override void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Time.captureDeltaTime = 0f;
            PlayableSceneWiring.TransportOverride = null;
            base.TearDown();
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning) _warnings.Add(condition);
        }

        [UnityTest]
        public IEnumerator Typing_And_Enter_Sends_And_Shows_The_Reply()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen(new FakeSender(Fixture("dialogue_ok.json")));
            var reply = LabelNamed(DialogueBox.ReplyName);
            var field = Field();
            Assert.That(IsShown(Box(), Root()), Is.True, "the box is visible while the panel is open");
            Assert.That(HasFocus(field), Is.True, "the text field has focus when the box opens");

            field.value = PlayerMessage;
            PressEnter(field);
            yield return WaitFor(() => _sender.Dialogues.Count > 0);
            Assert.That(_sender.Dialogues, Has.Count.EqualTo(1), "Enter sends one dialogue request");
            Assert.That(_sender.Dialogues[0], Does.Contain(PlayerMessage), "the request carries the typed text");
            Assert.That(_sender.Dialogues[0], Does.Contain(LiraId), "the request goes to Lira");

            string expected = JsonString(Fixture("dialogue_ok.json"), "npc_response");
            yield return WaitFor(() => !_panel.IsRevealing && !_panel.IsThinking && reply.text == expected);
            Assert.That(reply.text, Is.EqualTo(expected), "the reply label ends up equal to the fixture reply");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Send_Button_Sends_And_Input_Is_Locked_While_Waiting()
        {
#if UNITY_EDITOR
            var sender = new FakeSender(Fixture("dialogue_ok.json")) { HoldDialogue = true };
            yield return LoadAndOpen(sender);
            var reply = LabelNamed(DialogueBox.ReplyName);
            var field = Field();
            var send = Root().Q<Button>(DialogueBox.SendName);
            Assert.That(send, Is.Not.Null, "the box has a Send button named " + DialogueBox.SendName);

            field.value = PlayerMessage;
            using (var submit = new NavigationSubmitEvent { target = send }) send.SendEvent(submit);
            yield return WaitFor(() => sender.Dialogues.Count > 0 && reply.text == DialogueBox.ThinkingText);
            Assert.That(sender.Dialogues, Has.Count.EqualTo(1), "the Send button sends the typed text");
            Assert.That(reply.text, Is.EqualTo(DialogueBox.ThinkingText), "the thinking text is shown while waiting");
            Assert.That(IsShown(reply, Root()), Is.True, "the thinking text is visible");
            yield return Frames(SettleFrames);
            Assert.That(field.enabledSelf, Is.False, "the text field is disabled while waiting for the reply");

            sender.ReleaseDialogue();
            yield return WaitFor(() => !_panel.IsWaiting && !_panel.IsThinking && field.enabledSelf);
            Assert.That(field.value, Is.Empty, "the text field is empty after the reply");
            Assert.That(field.enabledSelf, Is.True, "the text field is enabled after the reply");
            Assert.That(HasFocus(field), Is.True, "the text field has focus after the reply");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Pressing_E_Or_Tab_While_Open_Does_Not_Restart_The_Conversation()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen(new FakeSender(Fixture("dialogue_ok.json")));
            var field = Field();
            var interactor = _player.GetComponent<Interactor>();
            int interacts = 0, journals = 0;
            interactor.InteractRequested += () => interacts++;
            interactor.JournalRequested += () => journals++;

            field.value = PlayerMessage;
            PressEnter(field);
            yield return WaitFor(() => _sender.Dialogues.Count == 1 && !_panel.IsWaiting && !_panel.IsThinking
                                       && field.enabledSelf);

            yield return Tap(Key.E);
            yield return Tap(Key.Tab);
            Assert.That(interacts, Is.EqualTo(0), "E while the box is open raises no InteractRequested");
            Assert.That(journals, Is.EqualTo(0), "Tab while the box is open raises no JournalRequested");
            Assert.That(_panel.IsOpen, Is.True, "the panel is still open");

            field.value = SecondMessage;
            PressEnter(field);
            yield return WaitFor(() => _sender.Dialogues.Count == 2);
            Assert.That(_sender.Dialogues, Has.Count.EqualTo(2), "the second message is sent");
            Assert.That(JsonString(_sender.Dialogues[1], "session_id"), Is.EqualTo(ExpectedSessionId),
                "the second message continues the same DialogueSession (its session id)");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Emotion_And_Relationship_Show_Engine_Values()
        {
#if UNITY_EDITOR
            var sender = new FakeSender(Fixture("dialogue_ok.json"))
            {
                Emotion = Fixture("emotion_ok.json"),
                Relationship = Fixture("relationship_nonzero.json")
            };
            yield return LoadAndOpen(sender);
            var emotion = LabelNamed(DialogueBox.EmotionName);
            var standing = LabelNamed(DialogueBox.StandingName);
            var trust = LabelNamed(DialogueBox.TrustName);
            var fear = LabelNamed(DialogueBox.FearName);
            var affection = LabelNamed(DialogueBox.AffectionName);

            yield return WaitFor(() => emotion.text.IndexOf("agitated", StringComparison.OrdinalIgnoreCase) >= 0
                                       && standing.text.Contains("Friendly"));
            Assert.That(emotion.text, Does.Contain("agitated").IgnoreCase, "the emotion label shows the engine emotion");
            Assert.That(standing.text, Does.Contain("Friendly"), "the standing label shows Friendly");
            Assert.That(trust.text, Does.Contain("25"), "trust 25");
            Assert.That(fear.text, Does.Contain("5"), "fear 5");
            Assert.That(affection.text, Does.Contain("10"), "affection 10");
            Assert.That(sender.EmotionCalls, Is.EqualTo(1), "the emotion is fetched once on open");
            Assert.That(sender.RelationshipCalls, Is.EqualTo(1), "the relationship is fetched once on open");
            Assert.That(sender.LastEmotionUrl, Does.Contain("/v1/npc/" + LiraId + "/emotion"));
            Assert.That(sender.LastRelationshipUrl, Does.Contain("/v1/npc/" + LiraId + "/relationship/"));

            var field = Field();
            field.value = PlayerMessage;
            PressEnter(field);
            yield return WaitFor(() => sender.RelationshipCalls == 2);
            Assert.That(sender.RelationshipCalls, Is.EqualTo(2), "the relationship is fetched again after a reply");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Box_Still_Works_When_Emotion_And_Relationship_Fail()
        {
#if UNITY_EDITOR
            var sender = new FakeSender(Fixture("dialogue_ok.json")) { FailSideRequests = true };
            yield return LoadAndOpen(sender);
            yield return WaitFor(() => sender.EmotionCalls >= 1 && sender.RelationshipCalls >= 1);
            yield return Frames(SettleFrames);
            foreach (var name in new[] { DialogueBox.EmotionName, DialogueBox.StandingName, DialogueBox.TrustName,
                                         DialogueBox.FearName, DialogueBox.AffectionName })
                Assert.That(LabelNamed(name).text, Does.Match("[-–—]"), name + " shows a dash");
            Assert.That(_warnings, Is.Not.Empty, "a warning is logged for the failed requests");

            var field = Field();
            Assert.That(field.enabledSelf, Is.True, "the text field is enabled despite the failures");
            field.value = PlayerMessage;
            PressEnter(field);
            string expected = JsonString(Fixture("dialogue_ok.json"), "npc_response");
            var reply = LabelNamed(DialogueBox.ReplyName);
            yield return WaitFor(() => !_panel.IsRevealing && !_panel.IsThinking && reply.text == expected);
            Assert.That(sender.Dialogues, Has.Count.EqualTo(1), "a message can still be sent");
            Assert.That(reply.text, Is.EqualTo(expected), "the reply is shown");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Escape_Hides_The_Box()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen(new FakeSender(Fixture("dialogue_ok.json")));
            Assert.That(IsShown(Box(), Root()), Is.True, "the box is visible while open");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Frames(SettleFrames);

            Assert.That(_panel.IsOpen, Is.False, "Escape closes the panel");
            Assert.That(IsShown(Box(), Root()), Is.False, "Escape hides the box");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Box_Sits_In_The_Lower_40_Percent_Of_The_Screen()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen(new FakeSender(Fixture("dialogue_ok.json")));
            yield return Frames(SettleFrames);
            var root = Root();
            var box = root.Q(DialogueBox.RootName);
            Assert.That(box, Is.Not.Null, "the box has a root element named " + DialogueBox.RootName);
            float height = root.worldBound.height;
            Assert.That(height, Is.GreaterThan(0f), "the UI has a layout");
            Assert.That(box.worldBound.yMin, Is.GreaterThanOrEqualTo(height * LowerShare - LayoutTolerance),
                "the box starts in the lower 40% of the screen, so that Lira's face stays clear");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        IEnumerator LoadAndOpen(FakeSender sender)
        {
            _sender = sender;
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, sender);
            Time.captureDeltaTime = SlowFrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            _lira = UnityEngine.Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None)
                .First(m => m.NpcId == LiraId);
            _player = GameObject.FindWithTag("Player");
            _panel = UnityEngine.Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(_player, Is.Not.Null, "Thornfield has a player tagged Player");
            Assert.That(_panel, Is.Not.Null, "the scene has a DialoguePanel");

            var cc = _player.GetComponent<CharacterController>();
            cc.enabled = false;
            _player.transform.position = _lira.transform.position + new Vector3(0f, 0.1f, -StartDistance);
            _player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            yield return Tap(Key.E);
            Assert.That(_panel.IsOpen, Is.True, "E next to Lira opens the panel");
            yield return WaitFor(() => Box() != null && Root()?.Q(DialogueBox.InputName) != null);
            Assert.That(Box(), Is.Not.Null, "the scene has a DialogueBox");
            Assert.That(Root()?.Q(DialogueBox.InputName), Is.Not.Null,
                "the box has a text field named " + DialogueBox.InputName);
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Frames(SettleFrames);
        }

        static IEnumerator WaitFor(Func<bool> condition)
        {
            for (int i = 0; i < MaxWaitFrames && !condition(); i++) yield return null;
        }

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static DialogueBox Box() =>
            UnityEngine.Object.FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);

        static VisualElement Root()
        {
            var box = Box();
            if (box == null || !box.gameObject.activeInHierarchy) return null;
            var doc = box.GetComponent<UIDocument>();
            return doc != null && doc.enabled ? doc.rootVisualElement : null;
        }

        static TextField Field()
        {
            var field = Root().Q<TextField>(DialogueBox.InputName);
            Assert.That(field, Is.Not.Null, "the box has a TextField named " + DialogueBox.InputName);
            return field;
        }

        static Label LabelNamed(string name)
        {
            var label = Root().Q<Label>(name);
            Assert.That(label, Is.Not.Null, "the box has a Label named " + name);
            return label;
        }

        static bool IsShown(object box, VisualElement root) => box switch
        {
            DialogueBox b => b != null && root != null && IsShown(root.Q(DialogueBox.RootName), root),
            VisualElement e => e != null && e.resolvedStyle.display != DisplayStyle.None
                               && e.resolvedStyle.visibility == Visibility.Visible && e.resolvedStyle.opacity > 0f,
            _ => false
        };

        static bool HasFocus(VisualElement field)
        {
            var focused = field.panel?.focusController?.focusedElement as VisualElement;
            return focused != null && (focused == field || field.Contains(focused));
        }

        static void PressEnter(VisualElement field)
        {
            using (var down = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None))
            {
                down.target = field;
                field.SendEvent(down);
            }
        }

        static string JsonString(string json, string key)
        {
            var m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
            Assert.That(m.Success, Is.True, key + " is in " + json);
            return m.Groups[1].Value;
        }

        static string Fixture(string name) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, name));

        sealed class FakeSender : IHttpSender
        {
            const string OkEmpty = "{\"success\":true,\"data\":{}}";
            const string ServerError = "{\"error\":{\"code\":\"http_500\",\"message\":\"boom\",\"details\":[]}}";
            readonly string _dialogue;
            readonly TaskCompletionSource<bool> _gate = new TaskCompletionSource<bool>();

            public string Emotion = OkEmpty;
            public string Relationship = OkEmpty;
            public bool FailSideRequests;
            public bool HoldDialogue;
            public readonly List<string> Dialogues = new List<string>();
            public int EmotionCalls;
            public int RelationshipCalls;
            public string LastEmotionUrl = "";
            public string LastRelationshipUrl = "";

            public FakeSender(string dialogue) { _dialogue = dialogue; }

            public void ReleaseDialogue() => _gate.TrySetResult(true);

            public async Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (method == "POST" && url.EndsWith("/v1/dialogue"))
                {
                    Dialogues.Add(jsonBody ?? "");
                    if (HoldDialogue) await _gate.Task;
                    return (200, _dialogue);
                }
                if (url.Contains("/emotion"))
                {
                    EmotionCalls++;
                    LastEmotionUrl = url;
                    return FailSideRequests ? (500, ServerError) : (200, Emotion);
                }
                if (url.Contains("/relationship/"))
                {
                    RelationshipCalls++;
                    LastRelationshipUrl = url;
                    return FailSideRequests ? (500, ServerError) : (200, Relationship);
                }
                return (200, OkEmpty);
            }
        }
#endif
    }
}
