using System.Linq;
using NpcDemo.Editor;
using NUnit.Framework;
using UnityEditor;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>CharacterImportCheck validates FBXs in Assets/Art/Characters/: Humanoid rig, UAL clip
    /// playback, mesh metrics. The UAL mannequin FBX drives all tests.</summary>
    public class CharacterImportCheckTests
    {
        const string MannequinPath = "Assets/Art/Animation/Mannequin_F.fbx";
        const string Ual1Path     = "Assets/Art/Animation/UAL1_Standard.fbx";
        const string Ual2Path     = "Assets/Art/Animation/UAL2_Standard.fbx";

        [OneTimeSetUp]
        public void EnsureHumanoidImport()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(MannequinPath);
            Assert.IsNotNull(imp, "Mannequin_F.fbx not found — stage it from ArtSource/raw/");
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }
        }

        // --- RED anchor ---

        /// <summary>An FBX imported as Generic must be rejected — it has no valid Humanoid avatar.</summary>
        [Test]
        public void Generic_Rig_Is_Rejected()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(MannequinPath);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.SaveAndReimport();
            try
            {
                var result = CharacterImportCheck.Check(MannequinPath);
                Assert.That(result.Ok, Is.False, "Generic rig must not pass the check");
                Assert.That(result.Errors, Has.Some.Contains("Humanoid").IgnoreCase,
                    "error must mention Humanoid");
            }
            finally
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }
        }

        // --- Humanoid pass and metrics ---

        [Test]
        public void Mannequin_Imports_As_Valid_Humanoid()
        {
            var result = CharacterImportCheck.Check(MannequinPath);

            var rigErrors = result.Errors.Where(e =>
                e.ToLower().Contains("humanoid") || e.ToLower().Contains("avatar")).ToList();
            Assert.That(rigErrors, Is.Empty,
                "mannequin should be valid Humanoid; rig errors: " + string.Join("; ", rigErrors));
            Assert.That(result.MappedBones, Is.GreaterThan(0), "bone map must be non-empty");
        }

        [Test]
        public void Check_Records_Bones_BlendShapes_BonesPerVertex()
        {
            var result = CharacterImportCheck.Check(MannequinPath);

            Assert.That(result.MappedBones,       Is.GreaterThan(0),                    "MappedBones recorded");
            Assert.That(result.BlendShapes,        Is.GreaterThanOrEqualTo(0),           "BlendShapes recorded");
            Assert.That(result.MaxBonesPerVertex,  Is.GreaterThan(0).And.LessThanOrEqualTo(CharacterImportCheck.MaxBonesPerVertexMax),
                "MaxBonesPerVertex recorded and within budget");
        }

        // --- Clip playback ---

        [Test]
        public void Idle_Clip_Feet_Above_Threshold()
        {
            var libs   = new[] { Ual1Path, Ual2Path };
            var result = CharacterImportCheck.Check(MannequinPath, libs);

            Assert.That(result.Clips.ContainsKey("Idle_Loop"), Is.True,
                "Idle_Loop clip must be found in UAL animation libraries");
            Assert.That(result.Clips["Idle_Loop"].MinFootY, Is.GreaterThan(-0.05f),
                "lowest foot position in Idle_Loop > -5 cm");
        }

        // --- A6.3: lira_fence promoted asset ---

        /// <summary>lira_fence.fbx must pass the full check with the MPFB game-rig numbers: 52 bones
        /// mapped (22 standard humanoid + 30 finger bones), ≥ 60 blend shapes, ≤ 4 bones/vertex.</summary>
        [Test]
        public void LiraFence_Passes_Check_With_Rino_Numbers()
        {
            const string path = "Assets/Art/Characters/lira_fence/character.fbx";
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            Assert.IsNotNull(imp, "lira_fence/character.fbx not found — promote the run first (A6.3)");
            if (imp.animationType != ModelImporterAnimationType.Human
                || !imp.importBlendShapes)
            {
                imp.animationType   = ModelImporterAnimationType.Human;
                imp.avatarSetup     = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importBlendShapes = true;
                imp.SaveAndReimport();
            }

            var result = CharacterImportCheck.Check(path);

            Assert.That(result.Ok, Is.True,
                "lira_fence check must pass; errors: " + string.Join("; ", result.Errors));
            Assert.That(result.MappedBones,      Is.EqualTo(52),                    "52 bones mapped (Rino MPFB game-rig)");
            Assert.That(result.BlendShapes,       Is.GreaterThanOrEqualTo(60),       "≥ 60 blend shapes");
            Assert.That(result.MaxBonesPerVertex, Is.EqualTo(4),                     "4 bones/vertex max");
        }
    }
}
