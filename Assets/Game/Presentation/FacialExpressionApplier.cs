using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Applies an authored <see cref="FacialExpressions.Expression"/> to every SkinnedMeshRenderer of a body
    /// (skin, eyelashes, eyebrows, ...). Meshes without a shape skip it. No blending, no state.</summary>
    public static class FacialExpressionApplier
    {
        /// <summary>Unity blendshape weights run 0..100; the data runs 0..1. The only place that converts.</summary>
        public const float BlendshapeScale = 100f;

        /// <summary>Sets the expression's weights; returns how many renderers had at least one of its shapes.
        /// Throws when none did, because the body then cannot show the expression at all.</summary>
        public static int Apply(Transform body, FacialExpressions.Expression expression)
        {
            int touched = 0;
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (ApplyTo(smr, expression)) touched++;
            if (touched == 0)
                throw new System.InvalidOperationException(
                    $"FacialExpressionApplier: no renderer under '{body.name}' has a blendshape of expression '{expression.name}'");
            return touched;
        }

        static bool ApplyTo(SkinnedMeshRenderer smr, FacialExpressions.Expression expression)
        {
            if (smr.sharedMesh == null) return false;
            bool any = false;
            foreach (var s in expression.shapes)
            {
                int index = smr.sharedMesh.GetBlendShapeIndex(s.shape);
                if (index < 0) continue;
                smr.SetBlendShapeWeight(index, s.weight * BlendshapeScale);
                any = true;
            }
            return any;
        }
    }
}
