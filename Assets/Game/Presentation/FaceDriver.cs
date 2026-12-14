using System.Collections.Generic;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Drives visemes from the panel's character reveal and an expression per emotion label.</summary>
    public sealed class FaceDriver : MonoBehaviour
    {
        static readonly string[] Visemes =
        {
            "viseme_sil", "viseme_PP", "viseme_FF", "viseme_TH", "viseme_DD", "viseme_kk", "viseme_CH", "viseme_SS",
            "viseme_nn", "viseme_RR", "viseme_aa", "viseme_E", "viseme_I", "viseme_O", "viseme_U"
        };

        FacialExpressions? _expressions;
        FacialExpressions.Expression? _current;
        bool _wasRevealing;

        public DialoguePanel? Panel;

        void LateUpdate()
        {
            bool revealing = Panel != null && Panel.IsRevealing;
            if (revealing)
            {
                var revealed = Panel!.RevealedText.Length;
                var full = Panel.FullReply;
                SetViseme(CurrentViseme(full, revealed));
            }
            else if (_wasRevealing) SetViseme(null);
            _wasRevealing = revealing;
        }

        // A space between words keeps the previous mouth shape; only punctuation closes the mouth.
        static string CurrentViseme(string full, int revealed)
        {
            int i = System.Math.Min(revealed, full.Length) - 1;
            while (i > 0 && full[i] == ' ') i--;
            return i < 0 ? VisemeMap.Silence : VisemeMap.For(full[i]);
        }

        public void SetEmotion(string label)
        {
            if (_current != null)
            {
                foreach (var s in _current.shapes) SetShape(s.shape, 0f);
                _current = null;
            }
            _expressions ??= FacialExpressions.Load(FacialExpressions.DataPath);
            var found = _expressions.expressions.Find(e => e.name == label.ToLowerInvariant());
            if (found == null) return;
            FacialExpressionApplier.Apply(transform, found);
            _current = found;
        }

        public void ResetFace()
        {
            SetEmotion(string.Empty);
            SetViseme(null);
            _wasRevealing = false;
        }

        void SetViseme(string? active)
        {
            foreach (var v in Visemes) SetShape(v, v == active ? FacialExpressionApplier.BlendshapeScale : 0f);
        }

        void SetShape(string shape, float weight)
        {
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                int i = smr.sharedMesh.GetBlendShapeIndex(shape);
                if (i >= 0) smr.SetBlendShapeWeight(i, weight);
            }
        }
    }
}
