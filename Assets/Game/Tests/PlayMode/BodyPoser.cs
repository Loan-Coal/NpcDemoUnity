using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NpcDemo.Tests.PlayMode
{
    public enum Pose { Standing, SeatedIdle, SeatedTalking, LeaningForward }

    /// <summary>Puts a Humanoid body in a non-standing pose: a real UAL clip sampled through the body's own avatar, or a spine bend.</summary>
    public static class BodyPoser
    {
        const string ClipLibrary = "Assets/Art/Animation/UAL1_Standard.fbx";
        const string SeatedIdle = "Armature|Sitting_Idle_Loop";
        const string SeatedTalking = "Armature|Sitting_Talking_Loop";
        const float ClipSamplePoint = 0.5f;
        const float LeanDegrees = 40f;

        public static void Apply(GameObject body, Pose pose)
        {
            switch (pose)
            {
                case Pose.SeatedIdle: SampleClip(body, SeatedIdle); break;
                case Pose.SeatedTalking: SampleClip(body, SeatedTalking); break;
                case Pose.LeaningForward: LeanForward(body); break;
            }
        }

        static void SampleClip(GameObject body, string clipName)
        {
            var clip = FindClip(clipName);
            var animator = body.GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            var graph = PlayableGraph.Create("g73a_pose");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "out", animator).SetSourcePlayable(playable);
            playable.SetTime(clip.length * ClipSamplePoint);
            graph.Play();
            graph.Evaluate();
            Debug.Log($"[G7.3a-pose] {clipName} hips={animator.GetBoneTransform(HumanBodyBones.Hips).position} knee={animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position} human={clip.isHumanMotion}");
            graph.Destroy();
        }

        static AnimationClip FindClip(string name)
        {
#if UNITY_EDITOR
            var clip = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(ClipLibrary)
                .OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
            Assert.IsNotNull(clip, $"{name} in {ClipLibrary}");
            return clip;
#else
            Assert.Ignore("needs the Editor's AssetDatabase");
            return null;
#endif
        }

        /// <summary>Bends the lower spine forward about the hip axis, whichever way the rig faces.</summary>
        static void LeanForward(GameObject body)
        {
            var a = body.GetComponentInChildren<Animator>();
            var right = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position
                        - a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            right.y = 0f;
            var spine = a.GetBoneTransform(HumanBodyBones.Spine);
            spine.rotation = Quaternion.AngleAxis(LeanDegrees, right.normalized) * spine.rotation;
        }
    }
}
