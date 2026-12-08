using System.Collections.Generic;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>A skinned mesh baked in world space: vertices, outward normals, the Humanoid bone each vertex mostly
    /// follows, and a coarse grid for nearest-vertex lookups. The meshes are not Read/Write, so there is no index
    /// buffer to walk: "inside" is judged against the normal of the nearest vertex.</summary>
    public sealed class BakedSurface
    {
        const float CellSize = 0.03f;

        public readonly Vector3[] Points, Normals;
        public readonly Transform[] Dominant;   // the bone that carries each vertex most
        readonly Dictionary<Vector3Int, List<int>> _cells = new Dictionary<Vector3Int, List<int>>();

        public BakedSurface(SkinnedMeshRenderer skin)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var t = skin.transform;
            var verts = baked.vertices;
            var normals = baked.normals;
            Points = new Vector3[verts.Length];
            Normals = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                Points[i] = t.TransformPoint(verts[i]);
                Normals[i] = t.TransformDirection(normals[i]).normalized;
                var cell = CellOf(Points[i]);
                if (!_cells.TryGetValue(cell, out var list)) _cells[cell] = list = new List<int>();
                list.Add(i);
            }
            Dominant = DominantBones(skin);
            Object.DestroyImmediate(baked);
        }

        static Vector3Int CellOf(Vector3 p) =>
            new Vector3Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.y / CellSize), Mathf.FloorToInt(p.z / CellSize));

        static Transform[] DominantBones(SkinnedMeshRenderer skin)
        {
            var counts = skin.sharedMesh.GetBonesPerVertex();
            var weights = skin.sharedMesh.GetAllBoneWeights();
            var bones = skin.bones;
            var result = new Transform[counts.Length];
            int w = 0;
            for (int v = 0; v < counts.Length; v++)
            {
                float best = -1f;
                for (int j = 0; j < counts[v]; j++, w++)
                    if (weights[w].weight > best) { best = weights[w].weight; result[v] = bones[weights[w].boneIndex]; }
            }
            return result;
        }

        /// <summary>The nearest vertex to a point among those the filter accepts (index -1 when none within the radius).</summary>
        public int Nearest(Vector3 p, float radius, System.Func<int, bool> accept)
        {
            var lo = CellOf(p - Vector3.one * radius);
            var hi = CellOf(p + Vector3.one * radius);
            int best = -1;
            float bestSq = radius * radius;
            for (int x = lo.x; x <= hi.x; x++)
                for (int y = lo.y; y <= hi.y; y++)
                    for (int z = lo.z; z <= hi.z; z++)
                    {
                        if (!_cells.TryGetValue(new Vector3Int(x, y, z), out var list)) continue;
                        foreach (var i in list)
                        {
                            float sq = (Points[i] - p).sqrMagnitude;
                            if (sq < bestSq && accept(i)) { bestSq = sq; best = i; }
                        }
                    }
            return best;
        }

        /// <summary>How far behind the surface a point lies at its nearest accepted vertex: positive = inside the cloth,
        /// negative = outside it, null when no vertex is within the radius.</summary>
        public float? DepthBehind(Vector3 p, float radius, System.Func<int, bool> accept)
        {
            int i = Nearest(p, radius, accept);
            return i < 0 ? (float?)null : -Vector3.Dot(p - Points[i], Normals[i]);
        }
    }
}
