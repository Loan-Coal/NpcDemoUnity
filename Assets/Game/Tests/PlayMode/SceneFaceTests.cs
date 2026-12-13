using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.11: in the built Thornfield scene only the NPC in the open dialogue moves her mouth and face.</summary>
    public class SceneFaceTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const string ReviewDir = "docs/review/G7.11";
        const string Sil = "viseme_sil";
        const string Happy = "happy";
        const string Reply = "Welcome, friend. Sit down and have a drink with me tonight.";
        const float SecondBodyOffset = 6f;
        const float StartDistance = 3f;
        const float InteractRange = 2.5f;
        const float RangeMargin = 0.3f;
        const int MaxWalkSteps = 500;
        const float SlowFrameSec = 0.1f;
        const float TimeoutSec = 15f;
        const int MidRevealChars = 12;
        const int SettleFrames = 5;

        static readonly string[] Visemes =
        {
            "viseme_sil", "viseme_PP", "viseme_FF", "viseme_TH", "viseme_DD", "viseme_kk", "viseme_CH", "viseme_SS",
            "viseme_nn", "viseme_RR", "viseme_aa", "viseme_E", "viseme_I", "viseme_O", "viseme_U"
        };

        Keyboard _keyboard;
        GameObject _second;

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
        public IEnumerator Lira_Mouth_Moves_While_Her_Reply_Reveals()
        {
#if UNITY_EDITOR
            yield return OpenDialogueWithLira("neutral");
            var lira = Body(LiraId);
            var panel = Panel();
            Assert.That(panel.TrySend("Good evening."), Is.Null);
            yield return WaitUntil(() => panel.IsRevealing && panel.RevealedText.Length >= MidRevealChars);
            yield return null;
            Assert.That(panel.IsRevealing, Is.True, "still revealing mid-reply");
            Assert.That(Weights(lira, Visemes).Any(w => w.name != Sil && w.weight > 0f), Is.True,
                "a viseme other than viseme_sil is above 0 on Lira mid-reveal");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "mid_reply");
            yield return WaitUntil(() => !panel.IsRevealing && panel.RevealedText.Length == panel.FullReply.Length);
            for (int i = 0; i < SettleFrames; i++) yield return null;
            Assert.That(Weights(lira, Visemes).All(w => w.weight == 0f), Is.True, "all visemes are 0 after the reveal");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Face_Follows_The_Emotion_Label()
        {
#if UNITY_EDITOR
            yield return OpenDialogueWithLira(Happy);
            var lira = Body(LiraId);
            var panel = Panel();
            var shapes = FacialExpressions.Load(FacialExpressions.DataPath).Get(Happy).shapes
                .Select(s => s.shape).ToArray();
            Assert.That(Weights(lira, shapes).All(w => w.weight == 0f), Is.True, "no happy shape before the reply");
            Assert.That(panel.TrySend("Good evening."), Is.Null);
            yield return WaitUntil(() => panel.IsRevealing || panel.RevealedText.Length > 0);
            for (int i = 0; i < SettleFrames; i++) yield return null;
            var weights = Weights(lira, shapes);
            Assert.That(weights, Is.Not.Empty, "Lira's mesh has the happy shapes");
            Assert.That(weights.All(w => w.weight > 0f), Is.True, "every happy shape is above 0 after a happy reply");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "happy");
            panel.Close();
            for (int i = 0; i < SettleFrames; i++) yield return null;
            Assert.That(Weights(lira, shapes).All(w => w.weight == 0f), Is.True, "closing the panel resets the happy shapes");
            Assert.That(Weights(lira, Visemes).All(w => w.weight == 0f), Is.True, "closing the panel resets the visemes");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Only_The_Npc_In_The_Dialogue_Moves_Her_Face()
        {
#if UNITY_EDITOR
            yield return OpenDialogueWithLira(Happy);
            var other = _second;
            Assert.That(other.GetComponentInChildren<FaceDriver>(true), Is.Not.Null, "the second body has a FaceDriver");
            var panel = Panel();
            Assert.That(panel.TrySend("Good evening."), Is.Null);
            float waited = 0f;
            while ((panel.IsRevealing || panel.RevealedText.Length == 0) && waited < TimeoutSec)
            {
                Assert.That(Weights(other, Visemes).All(w => w.weight == 0f), Is.True,
                    "another NPC's visemes stay 0 during Lira's reply");
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.That(panel.RevealedText, Is.Not.Empty, "the reply arrived");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        IEnumerator OpenDialogueWithLira(string emotion)
        {
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, new FakeSender(emotion));
            Time.captureDeltaTime = SlowFrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            var lira = Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).First(m => m.NpcId == LiraId);
            AddSecondBody(lira);
            var player = GameObject.FindWithTag("Player");
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = lira.transform.position + new Vector3(0f, 0.1f, -StartDistance);
            player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            int stepsLeft = MaxWalkSteps;
            while (Flat(player.transform.position - lira.transform.position).magnitude > InteractRange - RangeMargin
                   && stepsLeft-- > 0)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(Panel().IsOpen, Is.True, "E in range opens Lira's dialogue");
        }

        // Only Lira is placed in Thornfield; a clone of her body (without marker) is the second body with a FaceDriver.
        void AddSecondBody(NpcMarker lira)
        {
            _second = Object.Instantiate(lira.transform.root.gameObject);
            _second.name = "SecondBody";
            _second.transform.position = lira.transform.root.position + new Vector3(SecondBodyOffset, 0f, 0f);
            foreach (var marker in _second.GetComponentsInChildren<NpcMarker>(true)) Object.Destroy(marker);
            if (_second.GetComponentInChildren<FaceDriver>(true) == null) _second.AddComponent<FaceDriver>();
        }

        static IEnumerator WaitUntil(System.Func<bool> condition)
        {
            float waited = 0f;
            while (!condition() && waited < TimeoutSec)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.That(condition(), Is.True, "condition reached before the timeout");
        }

        static DialoguePanel Panel() => Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);

        static GameObject Body(string npcId) =>
            Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).First(m => m.NpcId == npcId)
                .transform.root.gameObject;

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static List<(string name, float weight)> Weights(GameObject body, IEnumerable<string> names)
        {
            var result = new List<(string, float)>();
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                foreach (var n in names)
                {
                    int i = smr.sharedMesh.GetBlendShapeIndex(n);
                    if (i >= 0) result.Add((n, smr.GetBlendShapeWeight(i)));
                }
            }
            return result;
        }

        sealed class FakeSender : IHttpSender
        {
            const string EmptyOk = "{\"success\":true,\"data\":{}}";
            readonly string _dialogue;

            public FakeSender(string emotion)
            {
                _dialogue = "{\"success\":true,\"data\":{\"npc_response\":\"" + Reply + "\",\"emotion\":\"" + emotion
                    + "\",\"relation_deltas\":{\"trust\":0,\"fear\":0,\"affection\":0},\"mood_update\":null,"
                    + "\"action\":{\"type\":\"speak\",\"target_id\":\"\",\"parameters\":{}},"
                    + "\"facial_expression\":{\"type\":\"neutral\",\"intensity\":0},\"learned_facts\":[],"
                    + "\"memories_recalled\":[],\"session_id\":\"player_demo:lira_fence\",\"cached\":false,"
                    + "\"audio_bytes\":null,\"context_receipt\":null},\"meta\":null}";
            }

            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct) =>
                Task.FromResult((200, method == "POST" && url.EndsWith("/v1/dialogue") ? _dialogue : EmptyOk));
        }
#endif
    }
}
