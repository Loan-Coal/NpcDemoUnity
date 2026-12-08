using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.2a: Think is told apart from Idle by the head, which a mean over every bone hides. At every sample of the loop
    /// the head is bowed at least <see cref="MinBowDegrees"/> more in Think than in Idle, alone and with a player
    /// standing in front at conversation distance once the look-at has settled (the look-at must not undo the bow).
    /// </summary>
    public class ThinkHeadTests
    {
        const string ReviewDir = "docs/review/G7.2a";
        const string MannequinPath = "Assets/Art/Animation/Mannequin_F.fbx";
        const int Samples = 12;
        const float MinBowDegrees = 10f, MaxSideToSideDegrees = 5f;
        const float ConversationMetres = 1.5f, LookSettleSeconds = 1.3f, CloseUpSpan = 1.1f, ViewPitch = 5f;
        static readonly float[] ReviewMoments = { 0f, 0.5f };

        BodyAnimationRig _rig;

        void UseBody(string path)
        {
            _rig = new BodyAnimationRig();
            _rig.Spawn(path);
        }

        [TearDown] public void TearDown() => _rig.Dispose();

        [UnityTest] public IEnumerator Lira_Head_Is_Bowed_In_Think() { UseBody(BodyAnimationRig.LiraPath); return Bowed(false, null); }
        [UnityTest] public IEnumerator Mannequin_Head_Is_Bowed_In_Think() { UseBody(MannequinPath); return Bowed(false, null); }
        [UnityTest] public IEnumerator Lira_Head_Stays_Bowed_With_A_Player_In_Front() { UseBody(BodyAnimationRig.LiraPath); return Bowed(true, "think_with_player"); }
        [UnityTest] public IEnumerator Mannequin_Head_Stays_Bowed_With_A_Player_In_Front() { UseBody(MannequinPath); return Bowed(true, null); }

        [UnityTest] public IEnumerator Lira_Head_Is_Steady_In_Think_Alone() { UseBody(BodyAnimationRig.LiraPath); return Steady(); }
        [UnityTest] public IEnumerator Mannequin_Head_Is_Steady_In_Think_Alone() { UseBody(MannequinPath); return Steady(); }

        /// <summary>The Think clip shakes the head; the gaze holds it, so no "no" shows over the loop.</summary>
        IEnumerator Steady()
        {
            yield return _rig.EnterState(NpcBodyState.Idle);
            _rig.PoseAt(NpcBodyState.Idle, 0f);
            var axis = HeadMeasure.HeadForwardAxis(_rig.Body);
            yield return _rig.EnterState(NpcBodyState.Think);
            yield return new WaitForSeconds(LookSettleSeconds);
            var yaws = new List<float>();
            for (int i = 0; i < Samples; i++)
            {
                _rig.PoseAt(NpcBodyState.Think, i / (float)Samples);
                yaws.Add(HeadMeasure.HeadYaw(_rig.Body, axis));
            }
            float mean = yaws[0];
            float span = yaws.Max(y => Mathf.DeltaAngle(mean, y)) - yaws.Min(y => Mathf.DeltaAngle(mean, y));
            Debug.Log($"[G7.2a head] {_rig.Body.name} Think alone: side-to-side range {span:F1} deg");
            Assert.That(span, Is.LessThanOrEqualTo(MaxSideToSideDegrees), "side-to-side head turn over the Think loop");
        }

        IEnumerator Bowed(bool withPlayer, string saveAs)
        {
            var facing = HeadMeasure.FootForward(_rig.Body);
            if (withPlayer)
            {
                var player = new GameObject("Player") { tag = "Player" };
                player.transform.position = _rig.Body.transform.position + facing * ConversationMetres;
                _rig.Track(player);
            }
            yield return _rig.EnterState(NpcBodyState.Idle);
            yield return new WaitForSeconds(LookSettleSeconds);
            var idle = Loop(NpcBodyState.Idle);
            yield return _rig.EnterState(NpcBodyState.Think);
            yield return new WaitForSeconds(LookSettleSeconds);
            var think = Loop(NpcBodyState.Think);

            var gains = idle.Select((b, i) => think[i] - b).ToList();
            Debug.Log($"[G7.2a head] {_rig.Body.name} player={withPlayer}: bow Idle {idle.Min():F1}..{idle.Max():F1}, Think {think.Min():F1}..{think.Max():F1}, " +
                      $"Think minus Idle min {gains.Min():F1} deg, look-at weight {_rig.Na.LookAtWeight:F2} thinking {_rig.Na.Thinking:F2}");
            if (saveAs != null) SaveFromPlayer(facing, saveAs);
            Assert.That(gains.Min(), Is.GreaterThanOrEqualTo(MinBowDegrees),
                $"head bow Think minus Idle at the worst sample (player in front: {withPlayer})");
        }

        List<float> Loop(NpcBodyState state)
        {
            var bows = new List<float>();
            for (int i = 0; i < Samples; i++)
            {
                _rig.PoseAt(state, i / (float)Samples);
                bows.Add(HeadMeasure.Bow(_rig.Body));
            }
            return bows;
        }

        /// <summary>The thinking head, seen from where the player stands.</summary>
        void SaveFromPlayer(Vector3 facing, string saveAs)
        {
            var panels = new List<Texture2D>();
            float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            foreach (var t in ReviewMoments)
            {
                _rig.PoseAt(NpcBodyState.Think, t);
                var centre = _rig.Animator.GetBoneTransform(HumanBodyBones.Neck).position;
                panels.Add(_rig.RenderCloseUp(centre, CloseUpSpan, yaw, ViewPitch));
            }
            BodyAnimationRig.SaveStrip(panels, ReviewDir, saveAs);
        }
    }
}
