using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>
    /// Finds a body's head without reading its meshes (hair and whole-body bounds would distort them).
    /// A Humanoid avatar gives the Head bone, the hips and the leg bones; the head's size and facing follow from them.
    /// A body without a Humanoid Head falls back to a standing 1.7 m figure at the root, facing the root's +Z.
    /// </summary>
    public static class HeadLocator
    {
        /// <summary>The Humanoid Head bone sits at the base of the skull, and rigs differ in where exactly, so the crown is
        /// estimated from the hips: a standing body is about this many times as tall as its hips are high
        /// (calibrated on Lira 1.92 and the female mannequin 2.00).</summary>
        public const float BodyHeightPerHipHeight = 1.96f;
        /// <summary>Chin-to-crown is about this fraction of standing height (Lira 0.133, the mannequin 0.130).</summary>
        public const float HeadHeightPerBodyHeight = 0.13f;
        public const float FallbackBodyHeight = 1.7f;

        public static HeadFrame Locate(Transform root)
        {
            var animator = root.GetComponentInChildren<Animator>();
            if (animator != null && animator.avatar != null && animator.avatar.isHuman)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (head != null && hips != null) return FromHumanoid(root, animator, head, hips);
            }
            return Fallback(root);
        }

        static HeadFrame FromHumanoid(Transform root, Animator animator, Transform head, Transform hips)
        {
            float floor = LowestFootY(animator, root.position.y);
            float bodyHeight = (hips.position.y - floor) * BodyHeightPerHipHeight;
            float headHeight = bodyHeight * HeadHeightPerBodyHeight;
            var centre = new Vector3(head.position.x, floor + bodyHeight - headHeight * 0.5f, head.position.z);
            return new HeadFrame(centre, headHeight, FacingFromLegs(animator, root));
        }

        static HeadFrame Fallback(Transform root)
        {
            float bodyHeight = FallbackBodyHeight * root.lossyScale.y;
            float headHeight = bodyHeight * HeadHeightPerBodyHeight;
            var centre = root.position + Vector3.up * (bodyHeight - headHeight * 0.5f);
            return new HeadFrame(centre, headHeight, Flat(root.forward, Vector3.forward));
        }

        static float LowestFootY(Animator animator, float rootY)
        {
            float lowest = float.MaxValue;
            foreach (var bone in new[] { HumanBodyBones.LeftToes, HumanBodyBones.RightToes,
                                         HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var t = animator.GetBoneTransform(bone);
                if (t != null) lowest = Mathf.Min(lowest, t.position.y);
            }
            return lowest == float.MaxValue ? rootY : lowest;
        }

        /// <summary>Forward = (left-to-right hip axis) x up, whatever way the rig's root points.</summary>
        static Vector3 FacingFromLegs(Animator animator, Transform root)
        {
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (left == null || right == null) return Flat(root.forward, Vector3.forward);
            var across = right.position - left.position;
            across.y = 0f;
            return Flat(Vector3.Cross(across, Vector3.up), root.forward);
        }

        static Vector3 Flat(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : fallback;
        }
    }
}
