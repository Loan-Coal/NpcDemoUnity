using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>
    /// Finds a body's head without reading its meshes (hair and whole-body bounds would distort them), and from nothing
    /// that a seat or a lean changes: size comes from the avatar (Animator.humanScale), position from the Head bone, and
    /// the way up and the facing from the bones' directions at the moment of the call.
    /// A body without a Humanoid Head falls back to a standing 1.7 m figure at the root, facing the root's +Z.
    /// Residual error on the two rigs we ship, in metres on a 0.22-0.25 m head: the Head bone is mid-head on Lira and at the
    /// skull base on the mannequin, so the centre lands about +0.03 high on Lira and -0.04 low on the mannequin; head
    /// height lands within 0.01 of the measured value on both.
    /// </summary>
    public static class HeadLocator
    {
        /// <summary>Chin-to-crown per unit of Animator.humanScale (Lira 0.238, the mannequin 0.244 when measured).</summary>
        public const float HeadHeightPerHumanScale = 0.24f;
        /// <summary>Head centre above the Head bone, as a fraction of head height: Lira 0.15, the mannequin 0.45, so the mean.</summary>
        public const float CrownOffsetPerHeadHeight = 0.30f;
        public const float FallbackBodyHeight = 1.7f;
        const float FallbackHeadHeightPerBody = 0.13f;

        public static HeadFrame Locate(Transform root)
        {
            var animator = root.GetComponentInChildren<Animator>();
            if (animator != null && animator.avatar != null && animator.avatar.isHuman)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) return FromHumanoid(root, animator, head);
            }
            return Fallback(root);
        }

        static HeadFrame FromHumanoid(Transform root, Animator animator, Transform head)
        {
            float headHeight = HeadHeightPerHumanScale * animator.humanScale * Mathf.Abs(animator.transform.lossyScale.y);
            var centre = head.position + HeadUp(animator, head) * (CrownOffsetPerHeadHeight * headHeight);
            return new HeadFrame(centre, headHeight, Facing(animator, root));
        }

        /// <summary>The Head bone's own axis (one of its six) that points most along neck-to-head, so it follows the head's
        /// orientation however the rig orients its bones; world up when there is no Neck.</summary>
        static Vector3 HeadUp(Animator animator, Transform head)
        {
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            var reference = neck != null ? head.position - neck.position : Vector3.up;
            if (reference.sqrMagnitude < 1e-8f) reference = Vector3.up;
            var best = Vector3.up;
            float bestDot = float.MinValue;
            foreach (var axis in new[] { head.right, head.up, head.forward })
                foreach (var signed in new[] { axis, -axis })
                {
                    float dot = Vector3.Dot(signed, reference.normalized);
                    if (dot > bestDot) { bestDot = dot; best = signed; }
                }
            return best;
        }

        static HeadFrame Fallback(Transform root)
        {
            float bodyHeight = FallbackBodyHeight * root.lossyScale.y;
            float headHeight = bodyHeight * FallbackHeadHeightPerBody;
            var centre = root.position + Vector3.up * (bodyHeight - headHeight * 0.5f);
            return new HeadFrame(centre, headHeight, Flat(root.forward, Vector3.forward));
        }

        /// <summary>Forward = (left-to-right axis) x up. The shoulders follow the upper body, so a seated, leaning or turned
        /// torso is faced correctly; the legs are the fallback, then the root.</summary>
        static Vector3 Facing(Animator animator, Transform root)
        {
            foreach (var pair in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm),
                                         (HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg) })
            {
                var left = animator.GetBoneTransform(pair.Item1);
                var right = animator.GetBoneTransform(pair.Item2);
                if (left == null || right == null) continue;
                var across = right.position - left.position;
                across.y = 0f;
                var forward = Vector3.Cross(across, Vector3.up);
                if (forward.sqrMagnitude > 1e-6f) return forward.normalized;
            }
            return Flat(root.forward, Vector3.forward);
        }

        static Vector3 Flat(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : fallback;
        }
    }
}
