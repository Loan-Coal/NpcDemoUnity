using System.Collections;
using System.Linq;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.7: Lira has the shapes, her mouth moves while a reply reveals, and review stills.</summary>
    public class FaceDriverPlayTests
    {
        const string LiraPath = "Assets/Art/Characters/lira_fence/character.fbx";
        const string ReviewDir = "docs/review/G7.7";
        const string Reply = "Papa brought me bread and wine from the market this morning, friend.";
        const float MidRevealSeconds = 1.0f;
        const float EndMarginSeconds = 0.5f;
        const string Sil = "viseme_sil";

        static readonly string[] Visemes =
        {
            "viseme_sil", "viseme_PP", "viseme_FF", "viseme_TH", "viseme_DD", "viseme_kk", "viseme_CH", "viseme_SS",
            "viseme_nn", "viseme_RR", "viseme_aa", "viseme_E", "viseme_I", "viseme_O", "viseme_U"
        };

        DialogueCameraRig _rig = null!;
        DialoguePanel? _panel;

        [SetUp] public void SetUp() { _rig = new DialogueCameraRig(); _rig.Begin(); }

        [TearDown]
        public void TearDown()
        {
            _rig.End();
            if (_panel != null) Object.DestroyImmediate(_panel.gameObject);
        }

        [Test]
        public void Lira_Has_All_Visemes_And_Expression_Shapes()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var shapes = shot.Body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(r => r.sharedMesh != null)
                .SelectMany(r => Enumerable.Range(0, r.sharedMesh.blendShapeCount).Select(r.sharedMesh.GetBlendShapeName))
                .ToHashSet();
            foreach (var v in Visemes) Assert.That(shapes, Does.Contain(v), v);
            var data = FacialExpressions.Load(FacialExpressions.DataPath);
            foreach (var e in data.expressions)
                foreach (var s in e.shapes)
                    Assert.That(shapes, Does.Contain(s.shape), $"{e.name}.{s.shape}");
            Assert.That(data.expressions.Count, Is.GreaterThanOrEqualTo(10), "smile plus nine emotions");
        }

        [UnityTest]
        public IEnumerator Lira_Mouth_Moves_While_Reply_Reveals()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            Attach(shot.Body);
            yield return OpenWithReply();
            Assert.That(_panel!.IsRevealing, Is.True, "reveal started");
            yield return new WaitForSeconds(MidRevealSeconds);
            Assert.That(_panel.IsRevealing, Is.True, "still revealing mid-reply");
            Assert.That(VisemeWeights(shot.Body).Any(w => w.name != Sil && w.weight > 0f), Is.True,
                "a viseme other than viseme_sil is > 0 mid-reveal");
            yield return new WaitForSeconds(Reply.Length / DialoguePanel.CharsPerSecond + EndMarginSeconds);
            Assert.That(_panel.IsRevealing, Is.False, "reveal ended");
            yield return null;
            Assert.That(VisemeWeights(shot.Body).All(w => w.weight == 0f), Is.True, "all visemes are 0 after the reveal");
        }

        [UnityTest]
        public IEnumerator Stills_Per_Emotion_And_Mid_Reveal()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var driver = Attach(shot.Body);
            foreach (var label in EmotionBadge.KnownLabels.Where(l => l != EmotionBadge.Neutral))
            {
                driver.SetEmotion(label);
                yield return null;
                DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "emotion_" + label);
            }
            driver.SetEmotion(EmotionBadge.Neutral);
            yield return OpenWithReply();
            yield return new WaitForSeconds(MidRevealSeconds);
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "mid_reveal");
        }

        FaceDriver Attach(GameObject body)
        {
            _panel = new GameObject("DialoguePanel").AddComponent<DialoguePanel>();
            var driver = body.AddComponent<FaceDriver>();
            driver.Panel = _panel;
            return driver;
        }

        IEnumerator OpenWithReply()
        {
            var config = new EngineConfig();
            var session = new DialogueSession("lira_fence", new RestTransport(config, new SystemHttpSender()),
                FallbackLines.Load(FallbackLines.DataPath), config.PlayerId);
            _panel!.Open(session, Reply);
            yield return null;
        }

        static (string name, float weight)[] VisemeWeights(GameObject body) =>
            body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(r => r.sharedMesh != null)
                .SelectMany(r => Visemes
                    .Select(v => (name: v, index: r.sharedMesh.GetBlendShapeIndex(v), smr: r))
                    .Where(t => t.index >= 0)
                    .Select(t => (t.name, t.smr.GetBlendShapeWeight(t.index))))
                .ToArray();
    }
}
