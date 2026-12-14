using System.Collections;
using System.Collections.Generic;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// PlayMode tests for the interaction pipeline:
    ///   keyboard E → Interactor.TryInteract → OverlapSphere → InteractRequested,
    ///   keyboard W  → PlayerController.Move.
    /// Extends InputTestFixture so the Input System is isolated per test and its
    /// player-loop hook calls InputSystem.Update() each frame before MonoBehaviour.Update.
    /// QueueStateEvent is used instead of Press/Release to avoid DeltaStateEvent
    /// constraints present in Unity.InputSystem 1.20.
    /// </summary>
    public class InteractorTests : InputTestFixture
    {
        /// <summary>About 10 s of fixed updates: far more than the walk needs, so a stuck player fails quickly.</summary>
        const int MaxWalkSteps = 500;

        /// <summary>A slow frame (10 fps), forced so the walk does not depend on how busy the machine is.</summary>
        const float SlowFrameSec = 0.1f;

        Keyboard _keyboard;
        readonly List<GameObject> _cleanup = new();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            foreach (var leaked in Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
                Object.DestroyImmediate(leaked.gameObject); // bodies left by an earlier test's scene
        }

        public override void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
            Time.captureDeltaTime = 0f;
            base.TearDown();
        }

        // ── 1. E key in range ────────────────────────────────────────────────

        /// <summary>
        /// RED anchor for G2.2 (rewritten): keyboard E near an NPC raises InteractRequested.
        /// </summary>
        [UnityTest]
        public IEnumerator E_Near_Npc_Raises_Interact()
        {
            MakePlayer(out var interactor);
            MakeNpc(new Vector3(0f, 0f, 1.5f)); // within default 2.5 m range

            bool raised = false;
            interactor.InteractRequested += () => raised = true;

            yield return null;
            yield return new WaitForFixedUpdate(); // let physics register the NPC collider

            PressKey(Key.E);
            yield return null; // player-loop: Input processes queued state → wasPressedThisFrame → TryInteract
            ReleaseAll();

            Assert.IsTrue(raised, "InteractRequested must fire when E is pressed with an NPC in range");
        }

        // ── 2. E key out of range ────────────────────────────────────────────

        [UnityTest]
        public IEnumerator E_Far_From_Npc_Does_Not_Raise_Interact()
        {
            MakePlayer(out var interactor);
            MakeNpc(new Vector3(0f, 0f, 10f)); // 10 m — well outside 2.5 m range

            bool raised = false;
            interactor.InteractRequested += () => raised = true;

            yield return null;
            yield return new WaitForFixedUpdate();

            PressKey(Key.E);
            yield return null;
            ReleaseAll();

            Assert.IsFalse(raised, "InteractRequested must not fire when NPC is out of interaction range");
        }

        // ── 3. Walk into range, then press E ────────────────────────────────

        /// <summary>
        /// A PlayMode test that walks the capsule into an NPC trigger and raises the event.
        /// Covers G2.2 Done-when literally: PlayerController driven by W key, solid SphereCollider
        /// stops the capsule at the NPC surface (≈2.1 m), guaranteeing in-range regardless of
        /// frame rate.  100 frames at worst-case 0.001 s deltaTime covers 0.3 m — enough for the
        /// OverlapSphere (radius 2.5) to reach the NPC edge at 2.6 m.
        /// </summary>
        [UnityTest]
        public IEnumerator Walking_Into_Npc_Range_And_Pressing_E_Raises_Interact()
        {
            // NPC at 3.01 m: SphereCollider edge at 2.51 m, just outside the 2.5 m range.
            // Player needs to move > 0.01 m for the OverlapSphere to reach it.
            Time.captureDeltaTime = SlowFrameSec;
            MakeFloor(); // without it the player falls out of range while the test waits (ISSUE-006)
            var playerGo = MakePlayer(out var interactor, withController: true);
            MakeNpc(new Vector3(0f, 0f, 3.01f));

            bool raised = false;
            interactor.InteractRequested += () => raised = true;

            yield return null;
            yield return new WaitForFixedUpdate();

            // Confirm initially out of range
            PressKey(Key.E);
            yield return null;
            ReleaseAll();
            Assert.IsFalse(raised, "Pre-condition: NPC should be out of range before walking");

            // Walk forward until player has moved ≥ 0.02 m (OverlapSphere then reaches 2.52 m > 2.51 m).
            // Position-based exit, not a frame count: Time.deltaTime can be very small in batch mode.
            // Each step also waits for a fixed update, so physics has run before the position is read (ISSUE-006).
            PressKey(Key.W);
            int stepsLeft = MaxWalkSteps;
            while (playerGo.transform.position.z < 0.02f && stepsLeft-- > 0)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
            Assert.That(playerGo.transform.position.z, Is.GreaterThanOrEqualTo(0.02f), "W must move the player forward");
            ReleaseAll();
            yield return null;

            PressKey(Key.E);
            yield return null;
            ReleaseAll();

            Assert.IsTrue(raised, "InteractRequested must fire after walking into NPC range and pressing E");
        }

        // ── helpers ──────────────────────────────────────────────────────────

        /// <summary>Queues a full keyboard state with only the given key pressed.</summary>
        void PressKey(Key key) =>
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));

        /// <summary>Queues a keyboard state with no keys pressed (releases all).</summary>
        void ReleaseAll() =>
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());

        GameObject MakePlayer(out Interactor interactor, bool withController = false)
        {
            var go = new GameObject("Player");
            if (withController)
            {
                go.AddComponent<CharacterController>();
                go.AddComponent<PlayerController>();
            }
            interactor = go.AddComponent<Interactor>();
            go.transform.position = Vector3.zero;
            _cleanup.Add(go);
            return go;
        }

        /// <summary>A floor just under the default CharacterController capsule (bottom at y = -1, skin 0.08).</summary>
        void MakeFloor()
        {
            var go = new GameObject("Floor");
            go.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
            go.transform.position = new Vector3(0f, -1.6f, 0f); // top at y = -1.1
            _cleanup.Add(go);
        }

        GameObject MakeNpc(Vector3 pos)
        {
            var go = new GameObject("Npc");
            go.AddComponent<NpcMarker>();
            var sc = go.AddComponent<SphereCollider>();
            sc.radius = 0.5f;
            go.transform.position = pos;
            _cleanup.Add(go);
            return go;
        }
    }
}
