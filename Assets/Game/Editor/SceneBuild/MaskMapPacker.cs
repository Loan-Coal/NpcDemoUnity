using System;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Packs separate PBR maps into the URP Lit mask layout: metallic in R, occlusion in G, smoothness in A.
    /// Pure pixel maths on linear data; no Unity assets are touched.
    /// </summary>
    public static class MaskMapPacker
    {
        const byte Full = 255;

        /// <summary>Packs a glTF-style ARM map (R occlusion, G roughness, B metallic).</summary>
        public static Color32[] FromArm(Color32[] arm)
        {
            if (arm == null) throw new ArgumentNullException(nameof(arm));
            var mask = new Color32[arm.Length];
            for (int i = 0; i < arm.Length; i++)
                mask[i] = new Color32(arm[i].b, arm[i].r, 0, (byte)(Full - arm[i].g));
            return mask;
        }

        /// <summary>Packs a greyscale roughness map (read from R) with a constant metallic and no occlusion.</summary>
        public static Color32[] FromRoughness(Color32[] roughness, byte metallic)
        {
            if (roughness == null) throw new ArgumentNullException(nameof(roughness));
            var mask = new Color32[roughness.Length];
            for (int i = 0; i < roughness.Length; i++)
                mask[i] = new Color32(metallic, Full, 0, (byte)(Full - roughness[i].r));
            return mask;
        }
    }
}
