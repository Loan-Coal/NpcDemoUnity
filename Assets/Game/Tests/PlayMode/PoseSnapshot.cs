using System.Collections.Generic;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>How far two poses are apart: mean and largest per-bone rotation difference, in degrees.</summary>
    public readonly struct PoseDelta
    {
        public readonly float Mean, Max;

        public PoseDelta(float mean, float max) { Mean = mean; Max = max; }

        public override string ToString() => $"mean={Mean:F2}deg max={Max:F2}deg";
    }

    /// <summary>The local rotation of every Humanoid bone of a body at one moment.</summary>
    public sealed class PoseSnapshot
    {
        readonly Dictionary<HumanBodyBones, Quaternion> _local = new Dictionary<HumanBodyBones, Quaternion>();

        public static PoseSnapshot Take(Animator animator)
        {
            var snap = new PoseSnapshot();
            for (var bone = (HumanBodyBones)0; bone < HumanBodyBones.LastBone; bone++)
            {
                var t = animator.GetBoneTransform(bone);
                if (t != null) snap._local[bone] = t.localRotation;
            }
            return snap;
        }

        public PoseDelta DeltaTo(PoseSnapshot other)
        {
            float sum = 0f, max = 0f;
            int n = 0;
            foreach (var pair in _local)
            {
                if (!other._local.TryGetValue(pair.Key, out var q)) continue;
                float angle = Quaternion.Angle(pair.Value, q);
                sum += angle;
                max = Mathf.Max(max, angle);
                n++;
            }
            return new PoseDelta(n == 0 ? 0f : sum / n, max);
        }
    }
}
