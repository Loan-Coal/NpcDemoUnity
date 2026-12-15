using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Feeds a TextMesh's font atlas to its custom sign material, which the TextMesh does not do itself.</summary>
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class DoorSignFont : MonoBehaviour
    {
        static readonly int MainTex = Shader.PropertyToID("_MainTex");

        TextMesh? _text;
        MeshRenderer? _renderer;
        MaterialPropertyBlock? _block;

        void LateUpdate()
        {
            _text ??= GetComponent<TextMesh>();
            _renderer ??= GetComponent<MeshRenderer>();
            _block ??= new MaterialPropertyBlock();
            var atlas = _text.font != null ? _text.font.material.mainTexture : null;
            if (atlas == null) return;
            _renderer.GetPropertyBlock(_block);
            _block.SetTexture(MainTex, atlas);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
