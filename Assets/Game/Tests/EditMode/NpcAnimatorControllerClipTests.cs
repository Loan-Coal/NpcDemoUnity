using System.Linq;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>ISSUE-007: every state of the built NPC controller plays a looping Humanoid clip, blends into the
    /// next state, and its clip is imported with a baked root so a body never drifts.</summary>
    public class NpcAnimatorControllerClipTests
    {
        const string ControllerPath = "Assets/Game/Presentation/Resources/NpcAnimatorController.controller";
        const float MinBlend = 0.1f, MaxBlend = 0.4f;

        static AnimatorController Load()
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.IsNotNull(c, ControllerPath);
            return c;
        }

        static AnimatorState StateNamed(string name)
        {
            var found = Load().layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            Assert.IsNotNull(found, $"controller has a state {name}");
            return found;
        }

        static AnimationClip ClipOf(NpcBodyState body)
        {
            var motion = StateNamed(body.ToString()).motion;
            Assert.IsNotNull(motion, $"{body} has a Motion");
            Assert.That(motion, Is.InstanceOf<AnimationClip>(), $"{body} motion is a single clip");
            return (AnimationClip)motion;
        }

        [TestCase(NpcBodyState.Idle)]
        [TestCase(NpcBodyState.Walk)]
        [TestCase(NpcBodyState.Talk)]
        [TestCase(NpcBodyState.Think)]
        public void State_Has_A_Looping_Humanoid_Clip(NpcBodyState body)
        {
            var clip = ClipOf(body);
            Assert.That(clip.isHumanMotion, Is.True, $"{body}: {clip.name} is a Humanoid clip");
            Assert.That(clip.isLooping, Is.True, $"{body}: {clip.name} loops");
            Assert.That(clip.length, Is.GreaterThan(0.5f), $"{body}: {clip.name} has length");
        }

        [TestCase(NpcBodyState.Idle)]
        [TestCase(NpcBodyState.Walk)]
        [TestCase(NpcBodyState.Talk)]
        [TestCase(NpcBodyState.Think)]
        public void Clip_Is_Imported_With_A_Baked_Root(NpcBodyState body)
        {
            var clip = ClipOf(body);
            var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            var set = imp.clipAnimations.FirstOrDefault(c => c.name == clip.name);
            Assert.IsNotNull(set, $"{clip.name} has its own import settings");
            Assert.That(set.loopTime, Is.True, "loop time");
            Assert.That(set.lockRootRotation && set.lockRootHeightY && set.lockRootPositionXZ, Is.True,
                "root rotation, height and XZ are baked into the pose");
        }

        /// <summary>G7.2a: Think is a calm standing clip, not the folded-arms one, which pressed the hands into the
        /// hoodie; the clip table and the built controller agree.</summary>
        [Test]
        public void Think_Plays_The_Calm_Standing_Clip()
        {
            Assert.That(ClipOf(NpcBodyState.Think).name, Is.EqualTo("Armature|Idle_No_Loop"));
        }

        [Test]
        public void States_Use_Different_Clips()
        {
            var names = new[] { NpcBodyState.Idle, NpcBodyState.Walk, NpcBodyState.Talk, NpcBodyState.Think }
                .Select(s => ClipOf(s).name).ToList();
            Assert.That(names.Distinct().Count(), Is.EqualTo(names.Count), string.Join(", ", names));
        }

        [Test]
        public void Transitions_Blend_Instead_Of_Popping()
        {
            var any = Load().layers[0].stateMachine.anyStateTransitions;
            Assert.That(any.Length, Is.EqualTo(4));
            foreach (var t in any)
                Assert.That(t.duration, Is.InRange(MinBlend, MaxBlend), $"transition to {t.destinationState.name}");
        }
    }
}
