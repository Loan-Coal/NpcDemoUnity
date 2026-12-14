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
    /// <summary>G7.9: opening the dialogue cuts to Lira's face and hides the player; Escape restores the follow
    /// camera; the player does not walk while the panel is open. Runs in the built Thornfield scene, the player
    /// placed 1.5 m south of Lira (in range).</summary>
    public class DialogueViewTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const float StartDistance = 1.5f;
        const float SlowFrameSec = 0.1f;
        const int SettleFrames = 5;
        const int WalkFrames = 30;
        const float MaxWalkDrift = 0.05f;
        const float DistanceMargin = 0.05f;
        const float SameSpot = 0.1f;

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
        public IEnumerator Opening_Shows_The_Npc_And_Hides_The_Player()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen();
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "there is a main camera");
            var head = HeadLocator.Locate(_lira.transform).Centre;
            var vp = cam.WorldToViewportPoint(head);
            Assert.That(vp.z, Is.GreaterThan(0f), "Lira's head is in front of the camera");
            Assert.That(vp.x, Is.InRange(0f, 1f), "Lira's head is inside the frame horizontally");
            Assert.That(vp.y, Is.InRange(0f, 1f), "Lira's head is inside the frame vertically");
            var renderers = _player.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers, Is.Not.Empty, "the player has renderers to hide");
            Assert.That(renderers.Count(r => r.enabled), Is.EqualTo(0), "no player renderer is enabled");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Escape_Closes_And_Restores_The_Follow_Camera()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen();
            Assert.That(_panel.IsOpen, Is.True, "the panel is open before Escape");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Frames(SettleFrames);

            Assert.That(_panel.IsOpen, Is.False, "Escape closes the panel");
            var renderers = _player.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Count(r => !r.enabled), Is.EqualTo(0), "the player renderers are enabled again");
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            Assert.That(follow, Is.Not.Null, "the scene has a FollowCamera");
            var main = Camera.main.transform.position;
            Assert.That(Flat(main - _player.transform.position).magnitude,
                Is.LessThanOrEqualTo(follow.FollowDistance + DistanceMargin),
                "the main camera is back within FollowDistance of the player");
            Assert.That(Vector3.Distance(main, follow.transform.position), Is.LessThan(SameSpot),
                "the main camera sits on the follow camera, not the dialogue camera");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Player_Does_Not_Walk_While_The_Panel_Is_Open()
        {
#if UNITY_EDITOR
            yield return LoadAndOpen();
            Assert.That(_panel.IsOpen, Is.True, "the panel is open");
            var before = _player.transform.position;

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < WalkFrames; i++) yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;

            Assert.That(Flat(_player.transform.position - before).magnitude, Is.LessThan(MaxWalkDrift),
                "W moves the player less than 0.05 m on the ground");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        NpcMarker _lira;
        GameObject _player;
        DialoguePanel _panel;

        IEnumerator LoadAndOpen()
        {
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, new EmptySender());
            Time.captureDeltaTime = SlowFrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            _lira = Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).First(m => m.NpcId == LiraId);
            _player = GameObject.FindWithTag("Player");
            _panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            Assert.That(_player, Is.Not.Null, "Thornfield has a player tagged Player");
            Assert.That(_panel, Is.Not.Null, "the scene has a DialoguePanel");

            var cc = _player.GetComponent<CharacterController>();
            cc.enabled = false;
            _player.transform.position = _lira.transform.position + new Vector3(0f, 0.1f, -StartDistance);
            _player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Frames(SettleFrames);
            Assert.That(_panel.IsOpen, Is.True, "E next to Lira opens the panel");
        }

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        sealed class EmptySender : IHttpSender
        {
            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct) =>
                Task.FromResult((200, "{}"));
        }
#endif
    }
}
