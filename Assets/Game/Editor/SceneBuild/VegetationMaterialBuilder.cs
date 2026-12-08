using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Builds one URP Lit material per FBX material slot from the Poly Haven maps beside it, named by slot:
    /// <c>&lt;slot&gt;_diff_2k.jpg</c>, <c>_alpha_2k.jpg</c>, <c>_nor_gl_2k.jpg</c>, <c>_arm_2k.jpg</c>.
    /// A map that does not exist is left unbound (and logged), never replaced by another slot's map.
    /// Leaves (any slot not named trunk) are two-sided; a slot with an alpha map is cut out through a
    /// generated base map whose A channel is that alpha. Existing material assets are updated in place so
    /// their GUIDs survive a rebuild.
    /// </summary>
    public static class VegetationMaterialBuilder
    {
        const string TrunkMarker = "trunk";
        const string ShaderName = "Universal Render Pipeline/Lit";
        const float AlphaCutoff = 0.5f;
        const float FullStrength = 1f;
        const float UnmappedSmoothness = 0.2f;
        const int CullBack = (int)CullMode.Back, CullOff = (int)CullMode.Off;

        /// <summary>Builds (or updates) <c>&lt;folder&gt;/&lt;slot&gt;.mat</c> and returns it.</summary>
        public static Material Build(string folder, string slot)
        {
            var path = $"{folder}/{slot}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(ShaderName)) { name = slot };
                AssetDatabase.CreateAsset(mat, path);
            }
            var isLeaf = !slot.Contains(TrunkMarker);
            var cutout = isLeaf && File.Exists(Map(folder, slot, "alpha"));
            Apply(mat, folder, slot, isLeaf, cutout);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static string Map(string folder, string slot, string kind) => $"{folder}/{slot}_{kind}_2k.jpg";

        static void Apply(Material mat, string folder, string slot, bool twoSided, bool cutout)
        {
            var baseMap = BaseMap(folder, slot, cutout);
            var normal = NormalMap(folder, slot);
            var mask = MaskMap(folder, slot);
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", FullStrength);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", FullStrength);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", mask != null ? FullStrength : UnmappedSmoothness);
            mat.SetFloat("_Cull", twoSided ? CullOff : CullBack);
            mat.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            mat.SetFloat("_Cutoff", AlphaCutoff);
            mat.doubleSidedGI = twoSided;
            SetKeyword(mat, "_NORMALMAP", normal != null);
            SetKeyword(mat, "_METALLICSPECGLOSSMAP", mask != null);
            SetKeyword(mat, "_OCCLUSIONMAP", mask != null);
            SetKeyword(mat, "_ALPHATEST_ON", cutout);
            mat.renderQueue = cutout ? (int)RenderQueue.AlphaTest : -1;
        }

        static void SetKeyword(Material mat, string keyword, bool on)
        {
            if (on) mat.EnableKeyword(keyword);
            else mat.DisableKeyword(keyword);
        }

        static Texture2D BaseMap(string folder, string slot, bool cutout)
        {
            var diff = Map(folder, slot, "diff");
            if (!File.Exists(diff))
            {
                Debug.LogError($"[VegetationMaterialBuilder] missing base map '{diff}'");
                return null;
            }
            if (!cutout) return AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
            var rgb = VegetationTexturePacker.Read(diff, out var w, out var h);
            var alpha = VegetationTexturePacker.Read(Map(folder, slot, "alpha"), out _, out _);
            var path = $"{folder}/{slot}_base.png";
            Write(path, VegetationTexturePacker.ApplyAlpha(rgb, alpha), w, h);
            ConfigureImport(path, importer =>
            {
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = AlphaCutoff;
            });
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D NormalMap(string folder, string slot)
        {
            var path = Map(folder, slot, "nor_gl");
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[VegetationMaterialBuilder] no normal map for slot '{slot}' ('{path}'): left unbound");
                return null;
            }
            ConfigureImport(path, importer => importer.textureType = TextureImporterType.NormalMap);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D MaskMap(string folder, string slot)
        {
            var arm = Map(folder, slot, "arm");
            if (!File.Exists(arm))
            {
                Debug.LogWarning($"[VegetationMaterialBuilder] no arm map for slot '{slot}' ('{arm}'): metallic/smoothness/occlusion left unbound");
                return null;
            }
            var path = $"{folder}/{slot}_mask.png";
            var pixels = VegetationTexturePacker.Read(arm, out var w, out var h);
            Write(path, VegetationTexturePacker.PackMask(pixels), w, h);
            ConfigureImport(path, importer => importer.sRGBTexture = false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Write(string path, Color32[] pixels, int w, int h)
        {
            if (VegetationTexturePacker.WritePng(path, pixels, w, h))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>Applies <paramref name="configure"/> to the texture importer and reimports only when it changed the settings.</summary>
        static void ConfigureImport(string path, System.Action<TextureImporter> configure)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var before = EditorJsonUtility.ToJson(importer);
            configure(importer);
            if (EditorJsonUtility.ToJson(importer) != before)
                importer.SaveAndReimport();
        }
    }
}
