using System;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>Pure pixel maths of <see cref="VegetationTexturePacker"/>: arm to URP mask, alpha merge.</summary>
    public class VegetationTexturePackerTests
    {
        [Test]
        public void PackMask_Puts_Metallic_In_R_Occlusion_In_G_And_Smoothness_In_A()
        {
            // Poly Haven arm: R = AO, G = roughness, B = metallic.
            var arm = new[] { new Color32(200, 40, 90, 255), new Color32(0, 255, 255, 255) };
            var mask = VegetationTexturePacker.PackMask(arm);
            Assert.That(mask[0], Is.EqualTo(new Color32(90, 200, 0, 215)));
            Assert.That(mask[1], Is.EqualTo(new Color32(255, 0, 0, 0)));
        }

        [Test]
        public void ApplyAlpha_Keeps_Colour_And_Takes_Alpha_From_The_Alpha_Map()
        {
            var rgb = new[] { new Color32(10, 20, 30, 255), new Color32(40, 50, 60, 255) };
            var alpha = new[] { new Color32(0, 0, 0, 255), new Color32(180, 180, 180, 255) };
            var merged = VegetationTexturePacker.ApplyAlpha(rgb, alpha);
            Assert.That(merged[0], Is.EqualTo(new Color32(10, 20, 30, 0)));
            Assert.That(merged[1], Is.EqualTo(new Color32(40, 50, 60, 180)));
        }

        [Test]
        public void ApplyAlpha_Rejects_Maps_Of_Different_Size()
        {
            Assert.Throws<ArgumentException>(() =>
                VegetationTexturePacker.ApplyAlpha(new Color32[4], new Color32[2]));
        }
    }
}
