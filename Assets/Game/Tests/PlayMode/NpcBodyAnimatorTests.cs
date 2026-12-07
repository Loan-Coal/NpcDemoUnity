using System.Collections;
using System.Collections.Generic;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.2a anchor: verifies that NpcAnimator drives the state machine to Idle/Walk/Talk,
    /// that Foot IK is active in Walk state, and that the head look-at weight reaches > 0.5
    /// within 1 s of a target being assigned.
    /// </summary>
    public class NpcBodyAnimatorTests
    {
        readonly List<GameObject> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
        }

        // ── 1. Idle on start ─────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Animator_Starts_In_Idle_State()
        {
            var na = MakeNpcAnimator();
            yield return new WaitForSeconds(0.2f);
            var info = na.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            Assert.That(info.IsName("Idle"), Is.True, "Animator must start in Idle state");
        }

        // ── 2. Walk state ─────────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Animator_Reaches_Walk_State()
        {
            var na = MakeNpcAnimator();
            yield return null;
            na.State = NpcBodyState.Walk;
            yield return new WaitForSeconds(0.2f);
            var info = na.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            Assert.That(info.IsName("Walk"), Is.True, "Animator must reach Walk state");
        }

        // ── 3. Talk state ─────────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Animator_Reaches_Talk_State()
        {
            var na = MakeNpcAnimator();
            yield return null;
            na.State = NpcBodyState.Talk;
            yield return new WaitForSeconds(0.2f);
            var info = na.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            Assert.That(info.IsName("Talk"), Is.True, "Animator must reach Talk state");
        }

        // ── 4. Foot IK active in Walk ─────────────────────────────────────────

        [UnityTest]
        public IEnumerator FootIk_Is_Active_During_Walk()
        {
            var na = MakeNpcAnimator();
            yield return null;
            na.State = NpcBodyState.Walk;
            yield return new WaitForSeconds(0.2f);
            Assert.That(na.IsFootIkActive, Is.True, "Foot IK must be active in Walk state");
        }

        // ── 5. Head look-at within 1 s ───────────────────────────────────────

        [UnityTest]
        public IEnumerator Head_Turns_Toward_Player_Within_1s()
        {
            var na = MakeNpcAnimator();
            var player = new GameObject("Player");
            player.transform.position = new Vector3(2f, 0f, 0f);
            _cleanup.Add(player);

            yield return null;
            na.LookAtTarget = player.transform;
            yield return new WaitForSeconds(1.1f);

            Assert.That(na.LookAtWeight, Is.GreaterThan(0.5f),
                "Look-at weight must exceed 0.5 within 1 s of target being assigned");
        }

        // ── helpers ──────────────────────────────────────────────────────────

        NpcAnimator MakeNpcAnimator()
        {
            var controller = Resources.Load<RuntimeAnimatorController>("NpcAnimatorController");
            Assert.IsNotNull(controller,
                "NpcAnimatorController must exist at Assets/Game/Presentation/Resources/");

            var go = new GameObject("NpcAnimatorTestSubject");
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            var na = go.AddComponent<NpcAnimator>();
            _cleanup.Add(go);
            return na;
        }
    }
}
