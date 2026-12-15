using System.Collections;
using System.Collections.Generic;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>Third-person follow camera and camera-relative walking (G7.8).</summary>
    public class FollowCameraTests : InputTestFixture
    {
        const int WalkFrames = 30;
        const float SlowFrameSec = 0.1f;
        const float MinWalkMetres = 0.5f;
        const float Tolerance = 0.5f;

        const float FloorTop = -1.1f;
        const float MouseStep = 50f;
        const float BigMove = 100000f;
        const float WheelNotch = 120f;
        const float DefaultDistance = 5f;
        const float MinZoom = 2f;
        const float MaxZoom = 6f;
        const float ZoomSlack = 0.5f;
        const float UpLimitDeg = 30f;
        const float DownLimitDeg = 60f;
        const float LimitSlack = 5f;
        const float Same = 0.05f;

        Keyboard _keyboard;
        Mouse _mouse;
        readonly List<GameObject> _cleanup = new();

        public override void Setup()
        {
            base.Setup();
            RemoveLeftoverWorld();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        static void RemoveLeftoverWorld()
        {
            foreach (var go in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (go.CompareTag("MainCamera")) Object.DestroyImmediate(go.gameObject);
            foreach (var go in GameObject.FindGameObjectsWithTag("Player")) Object.DestroyImmediate(go);
            foreach (var c in Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(c.gameObject);
            foreach (var v in Object.FindObjectsByType<DialogueView>(FindObjectsSortMode.None))
                Object.DestroyImmediate(v.gameObject);
        }

        public override void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
            Time.captureDeltaTime = 0f;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator W_Moves_Away_From_The_Camera()
        {
            Time.captureDeltaTime = SlowFrameSec;
            MakeFloor();
            var player = MakePlayer();
            var cam = new GameObject("Cam", typeof(Camera)) { tag = "MainCamera" };
            cam.transform.position = new Vector3(0f, 3f, 0f);
            cam.transform.rotation = Quaternion.Euler(30f, 90f, 0f);
            _cleanup.Add(cam);
            yield return null;
            yield return new WaitForFixedUpdate();
            var start = player.transform.position;

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < WalkFrames; i++)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());

            var delta = player.transform.position - start;
            Assert.That(delta.x, Is.GreaterThan(MinWalkMetres), "W must move along the camera's flattened forward (+X)");
            Assert.That(Mathf.Abs(delta.z), Is.LessThan(Tolerance), "no sideways drift on world Z");
        }

        [UnityTest]
        public IEnumerator Camera_Stays_Behind_While_Walking()
        {
            Time.captureDeltaTime = SlowFrameSec;
            MakeFloor();
            var player = MakePlayer();
            var camGo = new GameObject("Cam", typeof(Camera), typeof(CinemachineBrain)) { tag = "MainCamera" };
            _cleanup.Add(camGo);
            var rigGo = new GameObject("Follow", typeof(CinemachineCamera), typeof(FollowCamera));
            _cleanup.Add(rigGo);
            var follow = rigGo.GetComponent<FollowCamera>();
            follow.Target = player.transform;
            yield return null;
            yield return new WaitForFixedUpdate();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < WalkFrames; i++)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;

            var toPlayer = player.transform.position - camGo.transform.position;
            Assert.That(toPlayer.magnitude, Is.LessThanOrEqualTo(follow.FollowDistance + Tolerance),
                "camera stays within its follow distance of the player");
            Assert.That(Vector3.Angle(camGo.transform.forward, toPlayer), Is.LessThan(15f), "camera looks at the player");
        }

        [UnityTest]
        public IEnumerator Mouse_Y_Tilts_The_Camera_Within_Limits()
        {
            Time.captureDeltaTime = SlowFrameSec;
            var rig = MakeRig();
            yield return Settle();
            float start = Pitch();

            yield return MoveMouse(MouseStep);
            float up = Pitch();
            Assert.That(up, Is.LessThan(start - 1f), "mouse up looks up (the camera pitches less far down)");

            yield return MoveMouse(-2f * MouseStep);
            Assert.That(Pitch(), Is.GreaterThan(up + 1f), "mouse down looks down");

            yield return MoveMouse(BigMove);
            float top = Pitch();
            Assert.That(top, Is.InRange(-UpLimitDeg - LimitSlack, -UpLimitDeg + LimitSlack), "up stops at about 30 degrees");
            Assert.That(Camera.main.transform.position.y, Is.GreaterThanOrEqualTo(FloorTop), "the camera never goes below the floor");
            yield return MoveMouse(BigMove);
            Assert.That(Pitch(), Is.EqualTo(top).Within(Same), "a further move up changes nothing at the limit");
            Assert.That(Camera.main.transform.position.y, Is.GreaterThanOrEqualTo(FloorTop), "still above the floor");

            yield return MoveMouse(-BigMove);
            float bottom = Pitch();
            Assert.That(bottom, Is.InRange(DownLimitDeg - LimitSlack, DownLimitDeg + LimitSlack), "down stops at about 60 degrees");
            yield return MoveMouse(-BigMove);
            Assert.That(Pitch(), Is.EqualTo(bottom).Within(Same), "a further move down changes nothing at the limit");
            Assert.That(rig.Target, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Wheel_Zooms_Within_Limits()
        {
            Time.captureDeltaTime = SlowFrameSec;
            var rig = MakeRig();
            yield return Settle();
            Assert.That(rig.FollowDistance, Is.EqualTo(DefaultDistance).Within(Same), "zoom starts at 5 m");
            float startReal = CameraDistance();

            yield return Wheel(WheelNotch);
            float closer = rig.FollowDistance;
            Assert.That(closer, Is.LessThan(DefaultDistance - Same), "wheel up moves the camera closer");
            Assert.That(CameraDistance(), Is.LessThan(startReal - Same), "the camera really is closer");

            yield return Wheel(-2f * WheelNotch);
            Assert.That(rig.FollowDistance, Is.GreaterThan(closer + Same), "wheel down moves the camera further");

            yield return Wheel(BigMove);
            Assert.That(rig.FollowDistance, Is.EqualTo(MinZoom).Within(Same), "closest is 2 m");
            Assert.That(CameraDistance(), Is.GreaterThanOrEqualTo(MinZoom - ZoomSlack), "the camera is no closer than 2 m");

            yield return Wheel(-BigMove);
            Assert.That(rig.FollowDistance, Is.EqualTo(MaxZoom).Within(Same), "furthest is 6 m");
            Assert.That(CameraDistance(), Is.LessThanOrEqualTo(MaxZoom + ZoomSlack), "the camera is no further than 6 m");
        }

        [UnityTest]
        public IEnumerator Tilt_And_Zoom_Pause_While_The_Dialogue_Is_Open()
        {
            Time.captureDeltaTime = SlowFrameSec;
            var rig = MakeRig();
            var panelGo = new GameObject("DialoguePanel");
            _cleanup.Add(panelGo);
            var panel = panelGo.AddComponent<DialoguePanel>();
            rig.Panel = panel;
            yield return Settle();
            yield return MoveMouse(MouseStep);
            yield return Wheel(WheelNotch);
            float pitch = Pitch();
            float distance = rig.FollowDistance;

            var config = new EngineConfig();
            panel.Open(new DialogueSession("mira_innkeeper", new RestTransport(config, new SystemHttpSender()),
                FallbackLines.Load(FallbackLines.DataPath), config.PlayerId));
            yield return null;
            yield return MoveMouse(-BigMove);
            yield return Wheel(-BigMove);
            Assert.That(Pitch(), Is.EqualTo(pitch).Within(Same), "mouse Y does not tilt while the dialogue is open");
            Assert.That(rig.FollowDistance, Is.EqualTo(distance).Within(Same), "the wheel does not zoom while the dialogue is open");

            panel.Close();
            yield return Settle();
            Assert.That(Pitch(), Is.EqualTo(pitch).Within(Same), "the chosen tilt stays after the dialogue closes");
            Assert.That(rig.FollowDistance, Is.EqualTo(distance).Within(Same), "the chosen zoom stays after it closes");

            yield return MoveMouse(MouseStep);
            Assert.That(Pitch(), Is.LessThan(pitch - 1f), "tilt works again after the dialogue closes");
        }

        FollowCamera MakeRig()
        {
            MakeFloor();
            var player = MakePlayer();
            var camGo = new GameObject("Cam", typeof(Camera), typeof(CinemachineBrain)) { tag = "MainCamera" };
            _cleanup.Add(camGo);
            var rigGo = new GameObject("Follow", typeof(CinemachineCamera), typeof(FollowCamera));
            _cleanup.Add(rigGo);
            var follow = rigGo.GetComponent<FollowCamera>();
            follow.Target = player.transform;
            return follow;
        }

        static IEnumerator Settle()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
        }

        IEnumerator MoveMouse(float y)
        {
            InputSystem.QueueDeltaStateEvent(_mouse.delta, new Vector2(0f, y));
            yield return null;
            yield return Settle();
        }

        IEnumerator Wheel(float y)
        {
            InputSystem.QueueDeltaStateEvent(_mouse.scroll, new Vector2(0f, y));
            yield return null;
            yield return Settle();
        }

        static float Pitch() => Mathf.DeltaAngle(0f, Camera.main.transform.eulerAngles.x);

        float CameraDistance() =>
            Vector3.Distance(Camera.main.transform.position, GameObject.FindWithTag("Player").transform.position);

        GameObject MakePlayer()
        {
            var go = new GameObject("Player") { tag = "Player" };
            go.AddComponent<CharacterController>();
            go.AddComponent<PlayerController>();
            go.transform.position = Vector3.zero;
            _cleanup.Add(go);
            return go;
        }

        void MakeFloor()
        {
            var go = new GameObject("Floor");
            go.AddComponent<BoxCollider>().size = new Vector3(60f, 1f, 60f);
            go.transform.position = new Vector3(0f, -1.6f, 0f);
            _cleanup.Add(go);
        }
    }
}
