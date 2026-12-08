using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.3a: the dialogue framing holds when the NPC sits or leans, not only when standing.</summary>
    public class DialogueCameraPoseTests
    {
        const string LiraPath      = "Assets/Art/Characters/lira_fence/character.fbx";
        const string MannequinPath = "Assets/Art/Animation/Mannequin_F.fbx";
        const float MinSeatedDrop  = 0.25f;
        const float MinLeanShift   = 0.2f;

        DialogueCameraRig _rig;

        [SetUp] public void SetUp() { _rig = new DialogueCameraRig(); _rig.Begin(); }
        [TearDown] public void TearDown() => _rig.End();

        [TestCase(Pose.SeatedIdle)]
        [TestCase(Pose.SeatedTalking)]
        [TestCase(Pose.LeaningForward)]
        public void Lira_CloseUp_Holds_In_Pose(Pose pose) => Check(LiraPath, pose, true, Vector3.zero, 0f);

        [TestCase(Pose.SeatedIdle)]
        [TestCase(Pose.SeatedTalking)]
        [TestCase(Pose.LeaningForward)]
        public void Mannequin_Medium_Holds_In_Pose(Pose pose) => Check(MannequinPath, pose, false, Vector3.zero, 0f);

        [Test]
        public void Seated_And_Turned_Lira_Rotated_And_Translated() =>
            Check(LiraPath, Pose.SeatedIdle, true, new Vector3(2f, 0.4f, 3f), 200f);

        [Test]
        public void Leaning_Mannequin_Rotated_Translated_And_Scaled() =>
            Check(MannequinPath, Pose.LeaningForward, false, new Vector3(-3f, 0f, 1f), 60f, 1.15f);

        void Check(string path, Pose pose, bool closeUp, Vector3 at, float yaw, float scale = 1f)
        {
            var standingHips = HipsHeight(path);
            var shot = _rig.FramePosed(path, pose, at, yaw, scale);
            AssertPoseTookEffect(shot.Body, pose, standingHips * scale);
            Assert.That(shot.Dc.IsCloseUp, Is.EqualTo(closeUp));
            DialogueCameraRig.AssertFraming(shot, closeUp ? DialogueCameraRig.MinCloseUpHead : 0f);
        }

        static float HipsHeight(string path)
        {
            var probe = Object.Instantiate(DialogueCameraRig.LoadPrefab(path));
            var h = probe.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips).position.y;
            Object.DestroyImmediate(probe);
            return h;
        }

        /// <summary>Guards against a vacuous test: a seat lowers the hips, a lean moves the head ahead of them.</summary>
        static void AssertPoseTookEffect(GameObject body, Pose pose, float standingHips)
        {
            var a = body.GetComponentInChildren<Animator>();
            var hips = a.GetBoneTransform(HumanBodyBones.Hips).position;
            var head = a.GetBoneTransform(HumanBodyBones.Head).position;
            if (pose == Pose.LeaningForward)
            {
                var ahead = Vector3.Dot(head - hips, HeadMeasure.Facing(body));
                Assert.That(ahead, Is.GreaterThan(MinLeanShift), "head leans ahead of the hips");
            }
            else Assert.That(hips.y - body.transform.position.y, Is.LessThan(standingHips - MinSeatedDrop), "hips lowered by the seat");
        }
    }
}
