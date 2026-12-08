using System.Collections.Generic;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>How high above the floor (y = 0) each sole is: the lowest baked mesh vertex weighted to that foot's
    /// foot or toe bone. Reads the skin, not the ankle bone and not the production code's offsets.</summary>
    public static class FootMeasure
    {
        const float MinFootWeight = 0.5f;

        public readonly struct Soles
        {
            public readonly float Left, Right;
            public Soles(float left, float right) { Left = left; Right = right; }
            public float Lowest => Mathf.Min(Left, Right);
            public float Highest => Mathf.Max(Left, Right);
            public override string ToString() => $"L={Left * 100f:F1}cm R={Right * 100f:F1}cm";
        }

        public static Soles Measure(GameObject body)
        {
            var a = body.GetComponentInChildren<Animator>();
            float left = float.MaxValue, right = float.MaxValue;
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                left = Mathf.Min(left, LowestOn(skin, baked, Bones(a, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes)));
                right = Mathf.Min(right, LowestOn(skin, baked, Bones(a, HumanBodyBones.RightFoot, HumanBodyBones.RightToes)));
                Object.DestroyImmediate(baked);
            }
            return new Soles(left, right);
        }

        static List<Transform> Bones(Animator a, params HumanBodyBones[] ids)
        {
            var list = new List<Transform>();
            foreach (var id in ids)
            {
                var t = a.GetBoneTransform(id);
                if (t != null) list.Add(t);
            }
            return list;
        }

        static float LowestOn(SkinnedMeshRenderer skin, Mesh baked, List<Transform> bones)
        {
            var indices = new HashSet<int>();
            for (int i = 0; i < skin.bones.Length; i++) if (bones.Contains(skin.bones[i])) indices.Add(i);
            var counts = skin.sharedMesh.GetBonesPerVertex();
            var weights = skin.sharedMesh.GetAllBoneWeights();
            var verts = baked.vertices;
            float lowest = float.MaxValue;
            int w = 0;
            for (int v = 0; v < verts.Length; v++)
            {
                float on = 0f;
                for (int j = 0; j < counts[v]; j++, w++)
                    if (indices.Contains(weights[w].boneIndex)) on += weights[w].weight;
                if (on > MinFootWeight) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(verts[v]).y);
            }
            return lowest;
        }
    }
}
