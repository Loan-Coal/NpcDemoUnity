using System;
using System.IO;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Raw pixel IO for generated maps: reads image files as stored (no colour-space conversion).</summary>
    public static class TexturePixels
    {
        /// <summary>Decodes the PNG/JPG at <paramref name="path"/> into raw 8-bit RGBA values.</summary>
        public static Color32[] Read(string path, out int width, out int height)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path)))
                    throw new InvalidDataException($"'{path}' is not a readable image");
                width = tex.width;
                height = tex.height;
                return tex.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        /// <summary>True when any texel's alpha falls below <paramref name="threshold"/> (0..1).</summary>
        public static bool HasTransparentTexels(Color32[] pixels, float threshold)
        {
            var limit = (byte)Mathf.RoundToInt(threshold * 255f);
            foreach (var p in pixels)
                if (p.a < limit) return true;
            return false;
        }

        /// <summary>Writes a linear PNG, leaving the file untouched when the bytes are identical.</summary>
        public static void WritePngIfChanged(string path, Color32[] pixels, int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            try
            {
                tex.SetPixels32(pixels);
                var bytes = ImageConversion.EncodeToPNG(tex);
                if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) return;
                File.WriteAllBytes(path, bytes);
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }
    }
}
