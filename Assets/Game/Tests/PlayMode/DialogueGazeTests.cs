using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>G7.14: when the dialogue opens the NPC turns to the player without a snap and looks into the dialogue
    /// camera from any side; after Escape it turns back and looks at the player again; thinking still bows the head.
    /// Runs in the built Thornfield scene at 30 frames per second.</summary>
    public class DialogueGazeTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string ReviewDir = "docs/review/G7.14";
        const float StandDistance = 1.5f;
        const float FeetLift = 0.1f;
        const float MinStandDistance = 0.55f;
        const float StandStep = 0.1f;
        const float TriggerMargin = 0.1f;
        const float FrameSec = 1f / 30f;
        const int LookFrames = 45;
        const int BackFrames = 60;
        const int ThinkFrames = 45;
        const int SettleFrames = 5;
        const float MaxFaceToCamera = 10f;
        const float MaxFrameTurn = 15f;
        const float MaxBodyToPlayer = 15f;
        const float MaxBodyBackError = 2f;
        const float MaxHeadToPlayer = 15f;
        const float SideOffset = 30f;
        const float PlayerEyeHeight = 1.6f;
        const float MinBowGain = 8f;
        const float HeadSide = 0.08f;

        static readonly string[] Npcs = { "mira_innkeeper", "sera_barmaid", "lira_fence" };
        static readonly (string Name, float Yaw)[] Sides = { ("front", 0f), ("left", -90f), ("right", 90f), ("behind", 180f) };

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
        public IEnumerator Npc_Looks_Into_The_Camera_From_Any_Side()
        {
#if UNITY_EDITOR
            foreach (var id in Npcs)
                foreach (var (name, yaw) in Sides)
                {
                    yield return Load();
                    var npc = Body(id);
                    var axis = HeadMeasure.HeadForwardAxis(npc);
                    var first = HeadMeasure.FootForward(npc);
                    yield return PlaceAndOpen(npc, Quaternion.Euler(0f, yaw, 0f) * first);
                    yield return Frames(LookFrames);
                    AssertLooksIntoCamera(npc, axis, id + " from the " + name);
                    if (name == "right") DialogueCameraRig.SaveRender(Camera.main, ReviewDir, id.Split('_')[0]);
                }
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Npc_Turns_Without_A_Snap()
        {
#if UNITY_EDITOR
            foreach (var id in Npcs)
            {
                yield return Load();
                var npc = Body(id);
                var first = HeadMeasure.FootForward(npc);
                yield return PlaceAndOpen(npc, -first, 0);
                var previous = first;
                float worst = 0f;
                for (int i = 0; i < LookFrames; i++)
                {
                    yield return null;
                    var now = HeadMeasure.FootForward(npc);
                    worst = Mathf.Max(worst, Vector3.Angle(previous, now));
                    previous = now;
                }
                Assert.That(worst, Is.LessThanOrEqualTo(MaxFrameTurn), id + ": largest turn in one 1/30 s frame, degrees");
                var toPlayer = Flat(_player.transform.position - npc.transform.position);
                Assert.That(Vector3.Angle(previous, toPlayer), Is.LessThanOrEqualTo(MaxBodyToPlayer),
                    id + ": the body ends facing the player");
            }
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Npc_Turns_Back_After_The_Dialogue()
        {
#if UNITY_EDITOR
            foreach (var id in Npcs)
            {
                yield return Load();
                var npc = Body(id);
                var axis = HeadMeasure.HeadForwardAxis(npc);
                var first = HeadMeasure.FootForward(npc);
                yield return PlaceAndOpen(npc, Quaternion.Euler(0f, SideOffset, 0f) * first);
                yield return Frames(LookFrames);
                Assert.That(Vector3.Angle(HeadMeasure.FootForward(npc), first), Is.GreaterThan(MaxBodyBackError),
                    id + ": the body has turned during the dialogue");

                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                yield return Frames(BackFrames);

                Assert.That(_panel.IsOpen, Is.False, id + ": Escape closes the panel");
                Assert.That(Vector3.Angle(HeadMeasure.FootForward(npc), first), Is.LessThanOrEqualTo(MaxBodyBackError),
                    id + ": the body is back in its first direction");
                var head = HeadMeasure.Measure(npc).Centre;
                var toPlayer = _player.transform.position + Vector3.up * PlayerEyeHeight - head;
                var face = npc.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).TransformDirection(axis);
                Assert.That(Vector3.Angle(face, toPlayer), Is.LessThanOrEqualTo(MaxHeadToPlayer),
                    id + ": the head looks at the player again");
            }
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Thinking_Still_Lowers_The_Gaze()
        {
#if UNITY_EDITOR
            yield return Load();
            var npc = Body("mira_innkeeper");
            var body = npc.GetComponentInChildren<NpcBody>();
            Assert.That(body, Is.Not.Null, "Mira has an NpcBody");
            yield return PlaceAndOpen(npc, HeadMeasure.FootForward(npc));

            body.State = NpcBodyState.Talk;
            yield return Frames(ThinkFrames);
            float talkBow = HeadMeasure.Bow(npc);
            body.State = NpcBodyState.Think;
            yield return Frames(ThinkFrames);
            float thinkBow = HeadMeasure.Bow(npc);

            Assert.That(thinkBow, Is.GreaterThan(talkBow + MinBowGain), "the head is bowed in Think compared with Talk, degrees");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        GameObject _player;
        DialoguePanel _panel;

        static IEnumerator Load()
        {
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, new EmptySender());
            Time.captureDeltaTime = FrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        static GameObject Body(string npcId)
        {
            var marker = Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).FirstOrDefault(m => m.NpcId == npcId);
            Assert.That(marker, Is.Not.Null, npcId + " is placed in Thornfield");
            return marker.transform.root.gameObject;
        }

        IEnumerator PlaceAndOpen(GameObject npc, Vector3 direction, int settle = SettleFrames)
        {
            _player = GameObject.FindWithTag("Player");
            _panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(_player, Is.Not.Null, "Thornfield has a player tagged Player");
            Assert.That(_panel, Is.Not.Null, "the scene has a DialoguePanel");

            var cc = _player.GetComponent<CharacterController>();
            var spot = FreeSpot(npc, Flat(direction), cc);
            cc.enabled = false;
            _player.transform.position = spot;
            _player.transform.rotation = Quaternion.LookRotation(Flat(npc.transform.position - spot));
            cc.enabled = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            if (settle > 0) yield return Frames(settle);
            Assert.That(_panel.IsOpen, Is.True, "E next to the NPC opens the panel");
        }

        static Vector3 FreeSpot(GameObject npc, Vector3 direction, CharacterController cc)
        {
            var triggers = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.isTrigger && c.GetComponentInParent<CharacterController>() == null
                    && !c.transform.IsChildOf(npc.transform)).ToArray();
            for (float d = StandDistance; d >= MinStandDistance; d -= StandStep)
            {
                var spot = npc.transform.position + direction * d + Vector3.up * FeetLift;
                float w = cc.radius * 2f + TriggerMargin;
                var capsule = new Bounds(spot + Vector3.up * cc.height * 0.5f, new Vector3(w, cc.height, w));
                if (!triggers.Any(t => t.bounds.Intersects(capsule))) return spot;
            }
            throw new AssertionException($"no free spot for the player {MinStandDistance}-{StandDistance} m from {npc.name} in direction {direction}: every spot is inside a trigger");
        }

        [UnityTearDown]
        public IEnumerator ReplaceSceneWithEmpty()
        {
            var empty = SceneManager.CreateScene("DialogueGazeTestsEmpty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene == empty || !scene.isLoaded) continue;
                if (scene.name.StartsWith("InitTestScene")) continue;
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }

        static void AssertLooksIntoCamera(GameObject npc, Vector3 axis, string label)
        {
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "there is a main camera");
            var head = HeadMeasure.Measure(npc);
            var headBone = npc.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var face = headBone.TransformDirection(axis);
            Assert.That(Vector3.Angle(face, cam.transform.position - head.Centre), Is.LessThanOrEqualTo(MaxFaceToCamera),
                label + ": angle between the face and the camera, degrees");

            var side = cam.transform.right * HeadSide;
            foreach (var p in new[] { head.Chin, head.Crown, head.Centre, head.Centre + side, head.Centre - side })
            {
                var vp = cam.WorldToViewportPoint(p);
                Assert.That(vp.z, Is.GreaterThan(0f), label + ": the head is in front of the camera");
                Assert.That(vp.x, Is.InRange(0f, 1f), label + ": the whole head is inside the frame horizontally");
                Assert.That(vp.y, Is.InRange(0f, 1f), label + ": the whole head is inside the frame vertically");
            }
        }

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        sealed class EmptySender : IHttpSender
        {
            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct) =>
                Task.FromResult((200, "{}"));
        }
#endif
    }
}
