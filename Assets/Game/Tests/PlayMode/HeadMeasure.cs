using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>Chin, crown and centre of a posed head, measured from baked mesh vertices weighted to the
    /// Humanoid Head bone. Independent of the production code, which works from bone proportions.</summary>
    public readonly struct HeadExtent
    {
        public readonly Vector3 Chin, Crown, Centre;

        public HeadExtent(Vector3 chin, Vector3 crown)
        {
            Chin = chin; Crown = crown; Centre = (chin + crown) * 0.5f;
        }

        public float Height => Crown.y - Chin.y;
    }

    public static class HeadMeasure
    {
        const float MinHeadWeight = 0.5f;

        /// <summary>The body's skin renderer: the one with the most blendshapes, else the first.</summary>
        public static SkinnedMeshRenderer Skin(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .OrderByDescending(s => s.sharedMesh.blendShapeCount).First();

        public static HeadExtent Measure(GameObject body)
        {
            var animator = body.GetComponentInChildren<Animator>();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var skin = Skin(body);
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var points = HeadWeighted(skin, baked, head).ToList();
            Object.DestroyImmediate(baked);
            Assert.That(points.Count, Is.GreaterThan(100), "head-weighted vertices found");
            var chin = points.Min(p => p.y);
            var crown = points.Max(p => p.y);
            var mid = points.Aggregate(Vector3.zero, (a, p) => a + p) / points.Count;
            return new HeadExtent(new Vector3(mid.x, chin, mid.z), new Vector3(mid.x, crown, mid.z));
        }

        static System.Collections.Generic.IEnumerable<Vector3> HeadWeighted(
            SkinnedMeshRenderer skin, Mesh baked, Transform head)
        {
            int headIndex = System.Array.IndexOf(skin.bones, head);
            var counts = skin.sharedMesh.GetBonesPerVertex();
            var weights = skin.sharedMesh.GetAllBoneWeights();
            var verts = baked.vertices;
            int w = 0;
            for (int v = 0; v < verts.Length; v++)
            {
                float onHead = 0f;
                for (int j = 0; j < counts[v]; j++, w++)
                    if (weights[w].boneIndex == headIndex) onHead += weights[w].weight;
                if (onHead > MinHeadWeight) yield return skin.transform.TransformPoint(verts[v]);
            }
        }

        /// <summary>Horizontal direction the feet point (left foot to its toes): independent of the root's axes.</summary>
        public static Vector3 FootForward(GameObject body)
        {
            var a = body.GetComponentInChildren<Animator>();
            var d = a.GetBoneTransform(HumanBodyBones.LeftToes).position
                    - a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            d.y = 0f;
            return d.normalized;
        }

        /// <summary>Horizontal direction from the head bone to the eyeballs (mesh "Human.high-poly").</summary>
        public static Vector3 EyeForward(GameObject body, string eyeMeshName)
        {
            var a = body.GetComponentInChildren<Animator>();
            var eyes = body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == eyeMeshName);
            var d = eyes.bounds.center - a.GetBoneTransform(HumanBodyBones.Head).position;
            d.y = 0f;
            return d.normalized;
        }
    }
}
