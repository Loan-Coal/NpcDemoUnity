using System;
using System.IO;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Pixel work behind the vegetation materials: repacks a Poly Haven arm map into the URP Lit mask layout and
    /// merges a separate alpha map into a base map. Pure functions over pixel arrays plus PNG read/write that
    /// only touches a file when its bytes change, so a rebuild is content-equal.
    /// </summary>
    public static class VegetationTexturePacker
    {
        const byte Opaque = 255;

        /// <summary>
        /// Poly Haven arm (R = AO, G = roughness, B = metallic) to URP Lit layout:
        /// R = metallic, G = occlusion, B = unused, A = smoothness (1 - roughness).
        /// </summary>
        public static Color32[] PackMask(Color32[] arm)
        {
            var mask = new Color32[arm.Length];
            for (var i = 0; i < arm.Length; i++)
                mask[i] = new Color32(arm[i].b, arm[i].r, 0, (byte)(Opaque - arm[i].g));
            return mask;
        }

        /// <summary>Base colour with its alpha taken from the (grey) alpha map; both maps must match in size.</summary>
        public static Color32[] ApplyAlpha(Color32[] rgb, Color32[] alphaMap)
        {
            if (rgb.Length != alphaMap.Length)
                throw new ArgumentException($"alpha map has {alphaMap.Length} pixels, base map {rgb.Length}");
            var merged = new Color32[rgb.Length];
            for (var i = 0; i < rgb.Length; i++)
                merged[i] = new Color32(rgb[i].r, rgb[i].g, rgb[i].b, alphaMap[i].r);
            return merged;
        }

        /// <summary>Decodes the image file at <paramref name="path"/> to raw RGBA bytes.</summary>
        public static Color32[] Read(string path, out int width, out int height)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path)))
                    throw new InvalidDataException($"cannot decode image '{path}'");
                width = tex.width;
                height = tex.height;
                return tex.GetPixels32();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Writes <paramref name="pixels"/> as a PNG; returns true when the file changed.</summary>
        public static bool WritePng(string path, Color32[] pixels, int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                tex.SetPixels32(pixels);
                var bytes = tex.EncodeToPNG();
                if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                    return false;
                File.WriteAllBytes(path, bytes);
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
