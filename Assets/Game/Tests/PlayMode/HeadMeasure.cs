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

        /// <summary>How far the head is tipped from upright, in degrees: the angle from the vertical of the line from the
        /// head bone to the middle of the head-weighted skin. Turning the head about the vertical does not change it, so a
        /// head shake is not mistaken for a bow. Reads the skin, not the production code.</summary>
        public static float Bow(GameObject body)
        {
            var animator = body.GetComponentInChildren<Animator>();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var skin = Skin(body);
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var points = HeadWeighted(skin, baked, head).ToList();
            Object.DestroyImmediate(baked);
            Assert.That(points.Count, Is.GreaterThan(100), "head-weighted vertices found");
            var mid = points.Aggregate(Vector3.zero, (a, p) => a + p) / points.Count;
            var d = mid - head.position;
            return Vector3.Angle(d, Vector3.up);
        }

        /// <summary>The head bone's own axis that points the way the body faces in the pose it stands in now (read it
        /// at a level, rested pose): the one most aligned with the feet direction.</summary>
        public static Vector3 HeadForwardAxis(GameObject body)
        {
            var head = body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var feet = FootForward(body);
            var axes = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            return axes.OrderByDescending(a => Vector3.Dot(head.TransformDirection(a), feet)).First();
        }

        /// <summary>Compass heading in degrees of a head bone axis: the side-to-side turn of the head, whatever its bow.</summary>
        public static float HeadYaw(GameObject body, Vector3 localAxis)
        {
            var head = body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var d = head.TransformDirection(localAxis);
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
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

        /// <summary>The way the face points: head bone to the eyeballs when the body has them (they sit in front of the
        /// head bone), else the feet direction. Neither reads the root's axes or the production code's bones.</summary>
        public static Vector3 Facing(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.name == EyeMesh)
                ? EyeForward(body) : FootForward(body);

        public const string EyeMesh = "Human.high-poly";

        static Vector3 EyeForward(GameObject body)
        {
            var a = body.GetComponentInChildren<Animator>();
            var eyes = body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == EyeMesh);
            var baked = new Mesh();
            eyes.BakeMesh(baked, true);
            var sum = Vector3.zero;
            var verts = baked.vertices;
            foreach (var v in verts) sum += eyes.transform.TransformPoint(v);
            Object.DestroyImmediate(baked);
            var d = sum / verts.Length - a.GetBoneTransform(HumanBodyBones.Head).position;
            d.y = 0f;
            return d.normalized;
        }
    }
}
