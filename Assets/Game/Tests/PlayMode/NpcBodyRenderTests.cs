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
    /// G7.2a review stills: the real lira_fence body (and the UAL mannequin, so nothing is tuned to one rig) through
    /// NpcBody/NpcAnimator and the production controller. A state must play a clip, move, leave the bind pose, stand
    /// with its soles on the floor and not look like another state; lira's moments go to docs/review/G7.2a/.
    /// </summary>
    public class NpcBodyRenderTests
    {
        const string ReviewDir = "docs/review/G7.2a";
        const string MannequinPath = "Assets/Art/Animation/Mannequin_F.fbx";
        const float MomentSpacing = 0.35f, LookAtSeconds = 1.3f;
        const int Moments = 4, WalkMoments = 5;
        const float MinMeanFromBind = 3f, MinMeanBetweenStates = 2f, MinWalkMotion = 1.5f, MinMotion = 0.3f, MinHeadTurn = 10f;
        const float SoleTolerance = 0.03f, SwingLift = 0.05f, MaxDriftMetres = 0.02f, MaxDriftDegrees = 2f;
        static readonly Vector3 PlayerAtSide = new Vector3(3f, 0f, 0.5f);

        BodyAnimationRig _rig;

        [SetUp] public void SetUp() => UseBody(BodyAnimationRig.LiraPath);
        [TearDown] public void TearDown() => _rig.Dispose();

        void UseBody(string path)
        {
            _rig?.Dispose();
            _rig = new BodyAnimationRig();
            _rig.Spawn(path);
        }

        [UnityTest] public IEnumerator Idle_Strip() => RenderState(NpcBodyState.Idle, "idle");
        [UnityTest] public IEnumerator Walk_Strip() => RenderState(NpcBodyState.Walk, "walk");
        [UnityTest] public IEnumerator Talk_Strip() => RenderState(NpcBodyState.Talk, "talk");
        [UnityTest] public IEnumerator Think_Strip() => RenderState(NpcBodyState.Think, "think");

        [UnityTest] public IEnumerator Mannequin_Idle() { UseBody(MannequinPath); return RenderState(NpcBodyState.Idle, null); }
        [UnityTest] public IEnumerator Mannequin_Walk() { UseBody(MannequinPath); return RenderState(NpcBodyState.Walk, null); }
        [UnityTest] public IEnumerator Mannequin_Talk() { UseBody(MannequinPath); return RenderState(NpcBodyState.Talk, null); }
        [UnityTest] public IEnumerator Mannequin_Think() { UseBody(MannequinPath); return RenderState(NpcBodyState.Think, null); }

        [UnityTest] public IEnumerator States_Differ_From_Each_Other() => StatesDiffer();

        [UnityTest]
        public IEnumerator Mannequin_States_Differ_From_Each_Other() { UseBody(MannequinPath); return StatesDiffer(); }

        IEnumerator StatesDiffer()
        {
            var poses = new Dictionary<NpcBodyState, PoseSnapshot>();
            foreach (NpcBodyState state in System.Enum.GetValues(typeof(NpcBodyState)))
            {
                yield return _rig.EnterState(state);
                poses[state] = PoseSnapshot.Take(_rig.Animator);
            }
            var states = new List<NpcBodyState>(poses.Keys);
            for (int i = 0; i < states.Count; i++)
                for (int j = i + 1; j < states.Count; j++)
                {
                    var d = poses[states[i]].DeltaTo(poses[states[j]]);
                    Debug.Log($"[G7.2a] {states[i]} vs {states[j]}: {d}");
                    if (states[i] == NpcBodyState.Idle && states[j] == NpcBodyState.Think) continue;   // told apart by the head: ThinkHeadTests
                    Assert.That(d.Mean, Is.GreaterThan(MinMeanBetweenStates), $"{states[i]} and {states[j]} look the same");
                }
        }

        [UnityTest] public IEnumerator Head_Turns_Toward_A_Player_At_The_Side() => LookAt(NpcBodyState.Idle, "look_at");
        [UnityTest] public IEnumerator Head_Turns_While_Walking() => LookAt(NpcBodyState.Walk, null);
        [UnityTest] public IEnumerator Head_Turns_While_Talking() => LookAt(NpcBodyState.Talk, null);
        [UnityTest] public IEnumerator Head_Turns_While_Thinking() => LookAt(NpcBodyState.Think, null);

        IEnumerator LookAt(NpcBodyState state, string saveAs)
        {
            yield return _rig.EnterState(state);
            var toPlayer = PlayerAtSide - _rig.Body.transform.position;
            toPlayer.y = 0f;
            float before = Vector3.Angle(HeadMeasure.Facing(_rig.Body), toPlayer);

            var player = new GameObject("Player") { tag = "Player" };
            player.transform.position = PlayerAtSide;
            _rig.Track(player);
            yield return new WaitForSeconds(LookAtSeconds);

            float after = Vector3.Angle(HeadMeasure.Facing(_rig.Body), toPlayer);
            Debug.Log($"[G7.2a] look-at in {state}: angle to player {before:F1} -> {after:F1} deg, weight={_rig.Na.LookAtWeight:F2}");
            Assert.That(_rig.Na.LookAtTarget, Is.Not.Null, "NpcBody found the Player by tag");
            Assert.That(before - after, Is.GreaterThan(MinHeadTurn), $"the face turned toward the player in {state}");
            if (saveAs != null) BodyAnimationRig.SaveStrip(new List<Texture2D> { _rig.RenderPanel() }, ReviewDir, saveAs);
        }

        IEnumerator RenderState(NpcBodyState state, string saveAs)
        {
            yield return _rig.EnterState(state);
            var body = _rig.Animator.transform;
            var startPos = body.position;
            var startRot = body.rotation;
            int count = state == NpcBodyState.Walk ? WalkMoments : Moments;
            float spacing = state == NpcBodyState.Walk ? CycleSeconds() / count : MomentSpacing;

            var problems = new List<string>();
            var panels = new List<Texture2D>();
            var seen = new List<PoseSnapshot>();
            var soles = new List<FootMeasure.Soles>();
            for (int i = 0; i < count; i++)
            {
                if (i > 0) yield return new WaitForSeconds(spacing);
                var pose = PoseSnapshot.Take(_rig.Animator);
                var s = FootMeasure.Measure(_rig.Body);
                var fromBind = _rig.Bind.DeltaTo(pose);
                Debug.Log($"[G7.2a] {_rig.Body.name} {state} moment {i}: from bind {fromBind}, soles {s}, ankle-to-sole L={AnkleAbove(HumanBodyBones.LeftFoot, s.Left) * 100f:F1} R={AnkleAbove(HumanBodyBones.RightFoot, s.Right) * 100f:F1} cm, avatar says L={_rig.Animator.leftFeetBottomHeight * 100f:F1} R={_rig.Animator.rightFeetBottomHeight * 100f:F1}");
                CheckPose(state, fromBind, s, problems);
                seen.Add(pose);
                soles.Add(s);
                if (saveAs != null) panels.Add(_rig.RenderPanel());
            }
            CheckMotion(state, seen, problems);
            CheckSwing(state, soles, problems);
            CheckRoot(state, startPos, startRot, problems);
            if (saveAs != null) BodyAnimationRig.SaveStrip(panels, ReviewDir, saveAs);
            if (problems.Count > 0) Assert.Fail(string.Join("; ", problems.Distinct()));
        }

        float AnkleAbove(HumanBodyBones ankle, float sole) => _rig.Animator.GetBoneTransform(ankle).position.y - sole;

        float CycleSeconds()
        {
            var clips = _rig.Animator.GetCurrentAnimatorClipInfo(0);
            return clips.Length == 0 ? MomentSpacing * WalkMoments : clips[0].clip.length / Mathf.Max(0.01f, _rig.Animator.speed);
        }

        /// <summary>The state plays a clip, is not the bind pose, and both soles are on the floor (a swinging foot is allowed in Walk).</summary>
        void CheckPose(NpcBodyState state, PoseDelta fromBind, FootMeasure.Soles soles, List<string> problems)
        {
            if (_rig.Animator.GetCurrentAnimatorClipInfo(0).Length == 0) problems.Add($"{state} plays no clip");
            if (fromBind.Mean <= MinMeanFromBind) problems.Add($"{state} shows the bind pose ({fromBind})");
            if (soles.Lowest < -SoleTolerance || soles.Lowest > SoleTolerance)
                problems.Add($"{state} lowest sole at {soles.Lowest * 100f:F1} cm, not on the floor");
            if (state != NpcBodyState.Walk && soles.Highest > SoleTolerance)
                problems.Add($"{state} has a sole floating at {soles.Highest * 100f:F1} cm");
        }

        static void CheckMotion(NpcBodyState state, List<PoseSnapshot> seen, List<string> problems)
        {
            float most = 0f;
            for (int i = 1; i < seen.Count; i++) most = Mathf.Max(most, seen[0].DeltaTo(seen[i]).Mean);
            float need = state == NpcBodyState.Walk ? MinWalkMotion : MinMotion;
            Debug.Log($"[G7.2a] {state} motion across moments: mean {most:F2}deg");
            if (most <= need) problems.Add($"{state} does not move between moments ({most:F2}deg)");
        }

        static void CheckSwing(NpcBodyState state, List<FootMeasure.Soles> soles, List<string> problems)
        {
            if (state != NpcBodyState.Walk) return;
            float lift = 0f;
            foreach (var s in soles) lift = Mathf.Max(lift, s.Highest);
            Debug.Log($"[G7.2a] Walk highest sole over the cycle: {lift * 100f:F1} cm");
            if (lift < SwingLift) problems.Add($"Walk never lifts a foot (highest sole {lift * 100f:F1} cm): the foot IK pins both feet");
        }

        void CheckRoot(NpcBodyState state, Vector3 startPos, Quaternion startRot, List<string> problems)
        {
            var body = _rig.Animator.transform;
            float drift = Vector3.Distance(body.position, startPos);
            float turn = Quaternion.Angle(body.rotation, startRot);
            Debug.Log($"[G7.2a] {state} root drift {drift * 100f:F1} cm, turn {turn:F1} deg");
            if (drift > MaxDriftMetres) problems.Add($"{state} drifted {drift:F2} m from its position");
            if (turn > MaxDriftDegrees) problems.Add($"{state} turned {turn:F1} deg away");
        }
    }
}
