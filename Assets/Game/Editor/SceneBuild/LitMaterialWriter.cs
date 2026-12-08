using UnityEngine;
using UnityEngine.Rendering;

namespace NpcDemo.Editor.SceneBuild
{
    public enum SurfaceKind { Opaque, Cutout, Glass }

    /// <summary>Everything one URP Lit material needs; textures are already imported assets.</summary>
    public sealed class LitMaterialInputs
    {
        public Texture2D BaseMap;
        public Texture2D NormalMap;
        public Texture2D MaskMap;
        public bool MaskHasOcclusion;
        public Color BaseColor = Color.white;
        public float Metallic;
        public float Smoothness = 0.5f;
        public SurfaceKind Surface;
    }

    /// <summary>Writes <see cref="LitMaterialInputs"/> onto a Universal Render Pipeline/Lit material.</summary>
    public static class LitMaterialWriter
    {
        public const string ShaderName = "Universal Render Pipeline/Lit";
        public const float CutoutThreshold = 0.4f;
        const float GlassMinAlpha = 0.15f;
        const int CutoutQueue = 2450;
        const int TransparentQueue = 3000;

        public static Shader FindShader() =>
            Shader.Find(ShaderName) ?? throw new System.InvalidOperationException($"shader '{ShaderName}' not found");

        /// <summary>Overwrites every property this builder owns, so a re-run is a no-op.</summary>
        public static void Apply(Material m, LitMaterialInputs i)
        {
            m.shader = FindShader();
            ApplyBase(m, i);
            ApplyNormal(m, i);
            ApplyMask(m, i);
            ApplySurface(m, i);
        }

        static void ApplyBase(Material m, LitMaterialInputs i)
        {
            m.SetTexture("_BaseMap", i.BaseMap);
            m.SetTexture("_MainTex", i.BaseMap); // Unity mirrors _BaseMap here on reload; write it so a first build equals a re-run
            m.SetColor("_BaseColor", i.BaseColor);
        }

        static void ApplyNormal(Material m, LitMaterialInputs i)
        {
            m.SetTexture("_BumpMap", i.NormalMap);
            m.SetFloat("_BumpScale", 1f);
            SetKeyword(m, "_NORMALMAP", i.NormalMap != null);
        }

        static void ApplyMask(Material m, LitMaterialInputs i)
        {
            bool packed = i.MaskMap != null;
            m.SetTexture("_MetallicGlossMap", i.MaskMap);
            m.SetTexture("_OcclusionMap", i.MaskHasOcclusion ? i.MaskMap : null);
            m.SetFloat("_OcclusionStrength", 1f);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Metallic", packed ? 0f : i.Metallic);
            m.SetFloat("_Smoothness", packed ? 1f : i.Smoothness);
            SetKeyword(m, "_METALLICSPECGLOSSMAP", packed);
            SetKeyword(m, "_OCCLUSIONMAP", packed && i.MaskHasOcclusion);
        }

        static void ApplySurface(Material m, LitMaterialInputs i)
        {
            bool cutout = i.Surface == SurfaceKind.Cutout;
            bool glass = i.Surface == SurfaceKind.Glass;
            m.SetFloat("_Surface", glass ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            m.SetFloat("_Cutoff", CutoutThreshold);
            m.SetFloat("_Cull", cutout ? (float)CullMode.Off : (float)CullMode.Back);
            m.SetFloat("_SrcBlend", glass ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", glass ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", glass ? 0f : 1f);
            if (m.HasProperty("_AlphaToMask")) m.SetFloat("_AlphaToMask", cutout ? 1f : 0f);
            SetKeyword(m, "_ALPHATEST_ON", cutout);
            SetKeyword(m, "_SURFACE_TYPE_TRANSPARENT", glass);
            m.SetOverrideTag("RenderType", glass ? "Transparent" : cutout ? "TransparentCutout" : "Opaque");
            m.SetShaderPassEnabled("ShadowCaster", !glass);
            m.renderQueue = glass ? TransparentQueue : cutout ? CutoutQueue : -1;
            if (glass) m.SetColor("_BaseColor", WithGlassAlpha(i.BaseColor));
        }

        static Color WithGlassAlpha(Color c) => new Color(c.r, c.g, c.b, Mathf.Max(GlassMinAlpha, c.a));

        static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }
    }
}
