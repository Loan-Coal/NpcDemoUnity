using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>U3: channel packing into the URP Lit mask layout (metallic R, occlusion G, smoothness A).</summary>
    public class MaskMapPackerTests
    {
        [Test]
        public void Arm_Moves_Metallic_To_R_Occlusion_To_G_And_Inverts_Roughness_Into_A()
        {
            var arm = new[] { new Color32(200, 40, 90, 255), new Color32(0, 255, 255, 255) };

            var mask = MaskMapPacker.FromArm(arm);

            Assert.That(mask[0], Is.EqualTo(new Color32(90, 200, 0, 215)));
            Assert.That(mask[1], Is.EqualTo(new Color32(255, 0, 0, 0)));
        }

        [Test]
        public void Roughness_Becomes_Smoothness_With_Constant_Metallic_And_Full_Occlusion()
        {
            var rough = new[] { new Color32(255, 255, 255, 255), new Color32(64, 64, 64, 255) };

            var mask = MaskMapPacker.FromRoughness(rough, 0);

            Assert.That(mask[0], Is.EqualTo(new Color32(0, 255, 0, 0)));
            Assert.That(mask[1], Is.EqualTo(new Color32(0, 255, 0, 191)));
        }

        [Test]
        public void Roughness_Pack_Carries_The_Metallic_Scalar()
        {
            var mask = MaskMapPacker.FromRoughness(new[] { new Color32(10, 10, 10, 255) }, 128);

            Assert.That(mask[0].r, Is.EqualTo(128));
        }

        [Test]
        public void Packing_Does_Not_Mutate_Its_Input()
        {
            var arm = new[] { new Color32(1, 2, 3, 4) };

            MaskMapPacker.FromArm(arm);

            Assert.That(arm[0], Is.EqualTo(new Color32(1, 2, 3, 4)));
        }
    }
}
