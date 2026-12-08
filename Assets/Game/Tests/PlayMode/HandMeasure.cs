using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>How deep each hand sinks into the clothing: the hand bone, every finger bone and the fingertips, tested
    /// against the baked hoodie. Reads the cloth, not a capsule or the production code. Ignores the hand's own arm
    /// (the wrist belongs inside its own cuff), and separates the torso from the opposite arm's sleeve.</summary>
    public static class HandMeasure
    {
        const string ClothName = "hooded_sweat_jacket";
        const float SearchRadius = 0.12f, TipExtension = 0.6f;

        public readonly struct Depths
        {
            public readonly float Torso, OppositeArm;
            public Depths(float torso, float oppositeArm) { Torso = torso; OppositeArm = oppositeArm; }
            public float Worst => Mathf.Max(Torso, OppositeArm);
            public override string ToString() => $"torso={Torso * 100f:F1}cm opposite-arm={OppositeArm * 100f:F1}cm";
        }

        public readonly struct Reading
        {
            public readonly Depths Left, Right;
            public Reading(Depths left, Depths right) { Left = left; Right = right; }
            public float Worst => Mathf.Max(Left.Worst, Right.Worst);
            public override string ToString() => $"L[{Left}] R[{Right}]";
        }

        public static SkinnedMeshRenderer Cloth(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name.Contains(ClothName));

        public static Reading Measure(GameObject body)
        {
            var a = body.GetComponentInChildren<Animator>();
            var cloth = new BakedSurface(Cloth(body));
            var left = Chain(a, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            var right = Chain(a, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            var skin = new BakedSurface(HeadMeasure.Skin(body));
            return new Reading(Side(a, cloth, skin, HumanBodyBones.LeftHand, left, right),
                               Side(a, cloth, skin, HumanBodyBones.RightHand, right, left));
        }

        /// <summary>The bones of one arm: upper arm, forearm, hand and everything below the hand.</summary>
        static HashSet<Transform> Chain(Animator a, params HumanBodyBones[] bones)
        {
            var set = new HashSet<Transform>();
            foreach (var b in bones)
                foreach (var t in a.GetBoneTransform(b).GetComponentsInChildren<Transform>()) set.Add(t);
            return set;
        }

        static Depths Side(Animator a, BakedSurface cloth, BakedSurface skin, HumanBodyBones hand, HashSet<Transform> own, HashSet<Transform> other)
        {
            float torso = 0f, arm = 0f;
            foreach (var p in HandPoints(a.GetBoneTransform(hand), skin))
            {
                var t = cloth.DepthBehind(p, SearchRadius, i => !own.Contains(cloth.Dominant[i]) && !other.Contains(cloth.Dominant[i]));
                var o = cloth.DepthBehind(p, SearchRadius, i => other.Contains(cloth.Dominant[i]));
                if (t.HasValue) torso = Mathf.Max(torso, t.Value);
                if (o.HasValue) arm = Mathf.Max(arm, o.Value);
            }
            return new Depths(torso, arm);
        }

        /// <summary>The hand bone, each finger bone, an extension past every fingertip and every skin vertex of the hand.</summary>
        static IEnumerable<Vector3> HandPoints(Transform hand, BakedSurface skin)
        {
            var bones = new HashSet<Transform>(hand.GetComponentsInChildren<Transform>());
            for (int i = 0; i < skin.Points.Length; i++)
                if (skin.Dominant[i] != null && bones.Contains(skin.Dominant[i])) yield return skin.Points[i];
            foreach (var t in hand.GetComponentsInChildren<Transform>())
            {
                yield return t.position;
                if (t.childCount == 0 && t != hand && t.parent != null)
                    yield return t.position + (t.position - t.parent.position) * TipExtension;
            }
        }
    }
}
