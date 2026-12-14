using System.Collections;
using System.Collections.Generic;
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

        Keyboard _keyboard;
        readonly List<GameObject> _cleanup = new();

        public override void Setup()
        {
            base.Setup();
            RemoveLeftoverWorld();
            _keyboard = InputSystem.AddDevice<Keyboard>();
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
