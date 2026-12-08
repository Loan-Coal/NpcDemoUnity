using System.Collections;
using System.Collections.Generic;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.2a: a hand must rest on the hoodie, not sink into it. Every state is sampled over its whole loop; the hand
    /// bone, the finger bones and the hand's skin are tested against the baked hoodie (torso and the opposite sleeve).
    /// Controls prove the measure sees a hand in the chest and does not flag a bare pose.
    /// </summary>
    public class HandClippingTests
    {
        const string ReviewDir = "docs/review/G7.2a";
        const int LoopSamples = 24;
        const float TransitionSeconds = 0.6f;   // the controller's blend is 0.2 s; this covers it and the settling after
        /// <summary>Cloth has a little give and a hand pressed on it dents it: up to this much is "resting on". The measure
        /// itself resolves about a centimetre (nearest-vertex normals); the clip it guards sinks 6 cm.</summary>
        const float MaxSinkMetres = 0.015f;
        const float ControlSinkMetres = 0.05f, CloseUpSpan = 0.8f, ChestLift = 0.08f;
        static readonly float[] ReviewMoments = { 0.15f, 0.6f };
        static readonly float[] ReviewYaws = { BodyAnimationRig.FrontYaw, BodyAnimationRig.FrontYaw - 70f };

        BodyAnimationRig _rig;

        [SetUp] public void SetUp() { _rig = new BodyAnimationRig(); _rig.Spawn(BodyAnimationRig.LiraPath); }
        [TearDown] public void TearDown() => _rig.Dispose();

        [UnityTest] public IEnumerator Idle_Hands_Rest_On_The_Hoodie() => NoSink(NpcBodyState.Idle);
        [UnityTest] public IEnumerator Walk_Hands_Rest_On_The_Hoodie() => NoSink(NpcBodyState.Walk);
        [UnityTest] public IEnumerator Talk_Hands_Rest_On_The_Hoodie() => NoSink(NpcBodyState.Talk);
        [UnityTest] public IEnumerator Think_Hands_Rest_On_The_Hoodie() => NoSink(NpcBodyState.Think);

        IEnumerator NoSink(NpcBodyState state)
        {
            yield return _rig.EnterState(state);
            float worst = 0f;
            string where = "";
            for (int i = 0; i < LoopSamples; i++)
            {
                float t = i / (float)LoopSamples;
                _rig.PoseAt(state, t);
                var r = HandMeasure.Measure(_rig.Body);
                Debug.Log($"[G7.2a hands] {state} t={t:F2} {r}");
                if (r.Worst > worst) { worst = r.Worst; where = $"t={t:F2} {r}"; }
            }
            Debug.Log($"[G7.2a hands] {state} deepest over the loop {worst * 100f:F1} cm ({where})");
            Assert.That(worst, Is.LessThanOrEqualTo(MaxSinkMetres),
                $"{state}: a hand sinks {worst * 100f:F1} cm into the hoodie at {where}");
        }

        [Test]
        public void Control_Bare_Pose_Reads_Clear()
        {
            var r = HandMeasure.Measure(_rig.Body);   // the avatar's own pose, no clip
            Debug.Log($"[G7.2a hands] control bind pose {r}");
            Assert.That(r.Worst, Is.LessThanOrEqualTo(MaxSinkMetres), "a hand held out at the side is not in the cloth");
        }

        [UnityTest]
        public IEnumerator Control_A_Hand_Pushed_Into_The_Chest_Is_Caught()
        {
            yield return _rig.EnterState(NpcBodyState.Idle);
            _rig.PoseAt(NpcBodyState.Idle, 0f);
            var chest = _rig.Animator.GetBoneTransform(HumanBodyBones.Chest);
            var hand = _rig.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            hand.position = chest.position;
            var r = HandMeasure.Measure(_rig.Body);
            Debug.Log($"[G7.2a hands] control hand in chest {r}");
            Assert.That(r.Left.Torso, Is.GreaterThan(ControlSinkMetres), "a hand put in the chest reads as deep inside the torso");
        }

        [UnityTest] public IEnumerator Idle_To_Think_Hands_Stay_Out_Of_The_Hoodie() => Transition(NpcBodyState.Idle, NpcBodyState.Think);
        [UnityTest] public IEnumerator Talk_To_Think_Hands_Stay_Out_Of_The_Hoodie() => Transition(NpcBodyState.Talk, NpcBodyState.Think);
        [UnityTest] public IEnumerator Think_To_Idle_Hands_Stay_Out_Of_The_Hoodie() => Transition(NpcBodyState.Think, NpcBodyState.Idle);
        [UnityTest] public IEnumerator Think_To_Talk_Hands_Stay_Out_Of_The_Hoodie() => Transition(NpcBodyState.Think, NpcBodyState.Talk);

        /// <summary>Plays the blend from one state into another in real time and measures the hands every frame.</summary>
        IEnumerator Transition(NpcBodyState from, NpcBodyState to)
        {
            yield return _rig.EnterState(from);
            _rig.Npc.State = to;
            float worst = 0f;
            float until = Time.realtimeSinceStartup + TransitionSeconds;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                worst = Mathf.Max(worst, HandMeasure.Measure(_rig.Body).Worst);
            }
            Debug.Log($"[G7.2a hands] {from} -> {to}: deepest {worst * 100f:F1} cm");
            Assert.That(worst, Is.LessThanOrEqualTo(MaxSinkMetres), $"{from} -> {to}: a hand sinks {worst * 100f:F1} cm into the hoodie");
        }

        [UnityTest] public IEnumerator Talk_Hands_Close_Up() => CloseUps(NpcBodyState.Talk, "talk_hands");
        [UnityTest] public IEnumerator Think_Hands_Close_Up() => CloseUps(NpcBodyState.Think, "think_hands");

        /// <summary>Two moments of the loop, each from the front and from the side, framed on the arms and chest.</summary>
        IEnumerator CloseUps(NpcBodyState state, string saveAs)
        {
            yield return _rig.EnterState(state);
            var panels = new List<Texture2D>();
            foreach (var t in ReviewMoments)
            {
                _rig.PoseAt(state, t);
                var centre = _rig.Animator.GetBoneTransform(HumanBodyBones.Chest).position + Vector3.up * ChestLift;
                foreach (var yaw in ReviewYaws) panels.Add(_rig.RenderCloseUp(centre, CloseUpSpan, yaw));
            }
            BodyAnimationRig.SaveStrip(panels, ReviewDir, saveAs);
        }
    }
}
