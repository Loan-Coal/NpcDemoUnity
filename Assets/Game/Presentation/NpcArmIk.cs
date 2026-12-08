using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Holds both hands off their animated pose by a clearance given in body terms (outward, up, forward), by
    /// Humanoid hand IK. Never touches the hand rotation, so the clip's gesture stays.</summary>
    public static class NpcArmIk
    {
        const float NegligibleMetres = 0.0005f;

        /// <summary>The body's own axes from its skeleton: across the shoulders, up, and the way the chest faces.</summary>
        public readonly struct Frame
        {
            public readonly Vector3 Right, Up, Forward;
            public Frame(Vector3 right, Vector3 up, Vector3 forward) { Right = right; Up = up; Forward = forward; }
        }

        public static Frame FrameOf(Animator animator)
        {
            var up = animator.transform.up;
            var across = animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position
                         - animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
            var right = Vector3.ProjectOnPlane(across, up).normalized;
            return new Frame(right, up, Vector3.Cross(right, up));
        }

        /// <summary>Moves each hand goal by its clearance (outward, up, forward) in metres.</summary>
        public static void Apply(Animator animator, NpcArmClearance.Hands clearance)
        {
            var f = FrameOf(animator);
            Hold(animator, AvatarIKGoal.LeftHand, f, clearance.Left, -1f);
            Hold(animator, AvatarIKGoal.RightHand, f, clearance.Right, 1f);
        }

        static void Hold(Animator animator, AvatarIKGoal goal, Frame f, Vector3 clearance, float side)
        {
            if (clearance.sqrMagnitude < NegligibleMetres * NegligibleMetres) return;
            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKPosition(goal, animator.GetIKPosition(goal)
                + f.Right * (side * clearance.x) + f.Up * clearance.y + f.Forward * clearance.z);
        }
    }
}
