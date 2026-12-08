using System.IO;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    public enum MapKind { Color, Normal, Mask }

    /// <summary>Enforces the importer settings each kind of material map needs; reimports only on a change.</summary>
    public static class MaterialTextureImport
    {
        /// <summary>Imports <paramref name="assetPath"/> and fixes sRGB / normal-map / alpha settings.</summary>
        public static Texture2D Configure(string assetPath, MapKind kind, bool alphaIsTransparency = false)
        {
            if (!File.Exists(assetPath))
                throw new FileNotFoundException($"MaterialTextureImport: '{assetPath}' not found");
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter
                           ?? throw new InvalidDataException($"'{assetPath}' is not a texture");
            if (Update(importer, kind, alphaIsTransparency))
                importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static bool Update(TextureImporter t, MapKind kind, bool alphaIsTransparency)
        {
            var type = kind == MapKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = kind == MapKind.Color;
            bool alpha = kind == MapKind.Color && alphaIsTransparency;
            bool same = t.textureType == type && t.sRGBTexture == srgb && t.alphaIsTransparency == alpha
                        && t.alphaSource == TextureImporterAlphaSource.FromInput && !t.isReadable;
            t.textureType = type;
            t.sRGBTexture = srgb;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = alpha;
            t.isReadable = false;
            return !same;
        }
    }
}
