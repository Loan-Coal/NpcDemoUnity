using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        const string CloseUpDir = "docs/review/G7.12";
        const string Calm = "calm";
        const float MinEmotionShare = 0.5f, MinCalmShare = 0.25f, MinPairShare = 0.25f;

        static readonly string[] Emotions = EmotionBadge.KnownLabels.Where(l => l != EmotionBadge.Neutral).ToArray();
        static readonly HashSet<string> Exempt = new HashSet<string> { "calm/content", "fearful/scared" };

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
        public IEnumerator Mid_Reveal_Still()
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var driver = Attach(shot.Body);
            driver.SetEmotion(EmotionBadge.Neutral);
            yield return OpenWithReply();
            yield return new WaitForSeconds(MidRevealSeconds);
            DialogueCameraRig.SaveRender(shot.Cam, ReviewDir, "mid_reveal");
        }

        /// <summary>Close-up stills: each emotion changes at least half as many face pixels from neutral as smile; calm a quarter.</summary>
        [UnityTest]
        public IEnumerator Each_Emotion_Changes_The_Face_Close_Up()
        {
            var stills = new Dictionary<string, Texture2D>();
            yield return CaptureAll(stills);
            int unit = SmileChange(stills);
            Assert.That(unit, Is.GreaterThan(0), "the approved smile changes the face");
            foreach (var label in Emotions)
            {
                float share = label == Calm ? MinCalmShare : MinEmotionShare;
                int changed = DialogueCameraRig.ChangedPixels(stills[EmotionBadge.Neutral], stills[label]);
                Debug.Log($"[G7.12] {label}: {changed} px from neutral, {changed / (float)unit:F2} of smile");
                Assert.That(changed, Is.GreaterThanOrEqualTo(share * unit), $"{label} changes the face from neutral");
            }
        }

        /// <summary>Every pair of emotions differs by at least a quarter of the smile's change, bar the two near-synonym pairs.</summary>
        [UnityTest]
        public IEnumerator Emotions_Differ_From_Each_Other()
        {
            var stills = new Dictionary<string, Texture2D>();
            yield return CaptureAll(stills);
            int unit = SmileChange(stills);
            Assert.That(unit, Is.GreaterThan(0), "the approved smile changes the face");
            for (int i = 0; i < Emotions.Length; i++)
                for (int j = i + 1; j < Emotions.Length; j++)
                {
                    if (Exempt.Contains(Pair(Emotions[i], Emotions[j]))) continue;
                    int changed = DialogueCameraRig.ChangedPixels(stills[Emotions[i]], stills[Emotions[j]]);
                    Debug.Log($"[G7.12] {Emotions[i]} vs {Emotions[j]}: {changed / (float)unit:F2} of smile");
                    Assert.That(changed, Is.GreaterThanOrEqualTo(MinPairShare * unit),
                        $"{Emotions[i]} and {Emotions[j]} look different");
                }
        }

        /// <summary>The neutral still, one close-up still per emotion and the named sheet of all ten are written to docs/review/G7.12.</summary>
        [UnityTest]
        public IEnumerator Emotion_Stills_And_Sheet_Are_Saved_For_Review()
        {
            var stills = new Dictionary<string, Texture2D>();
            yield return CaptureAll(stills);
            var ordered = new[] { EmotionBadge.Neutral }.Concat(Emotions).ToList();
            Directory.CreateDirectory(CloseUpDir);
            foreach (var label in ordered)
            {
                var file = Path.Combine(CloseUpDir, label + ".png");
                File.WriteAllBytes(file, stills[label].EncodeToPNG());
                Assert.That(new FileInfo(file).Length, Is.GreaterThan(0), label);
            }
            DialogueCameraRig.SaveSheet(CloseUpDir, "sheet",
                ordered.Select(l => new KeyValuePair<string, Texture2D>(l, stills[l])).ToList());
            Assert.That(new FileInfo(Path.Combine(CloseUpDir, "sheet.png")).Length, Is.GreaterThan(0));
        }

        static string Pair(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "/" + b : b + "/" + a;

        static int SmileChange(Dictionary<string, Texture2D> stills) =>
            DialogueCameraRig.ChangedPixels(stills[EmotionBadge.Neutral], stills[FacialExpressions.Smile]);

        IEnumerator CaptureAll(Dictionary<string, Texture2D> stills)
        {
            var shot = _rig.Frame(LiraPath, Vector3.zero, 0f);
            var driver = Attach(shot.Body);
            DialogueCameraRig.TightFace(shot);
            foreach (var label in new[] { EmotionBadge.Neutral, FacialExpressions.Smile }.Concat(Emotions))
            {
                driver.SetEmotion(label);
                yield return null;
                stills[label] = DialogueCameraRig.Capture(shot.Cam);
            }
        }

        /// <summary>The smile the owner approved keeps its six weights: it is the unit every other emotion is measured against.</summary>
        [Test]
        public void Smile_Entry_Is_Unchanged()
        {
            var smile = FacialExpressions.Load(FacialExpressions.DataPath).Get(FacialExpressions.Smile);
            var expected = new Dictionary<string, float>
            {
                ["mouthSmileLeft"] = 0.7f, ["mouthSmileRight"] = 0.7f, ["cheekSquintLeft"] = 0.55f,
                ["cheekSquintRight"] = 0.55f, ["eyeSquintLeft"] = 0.5f, ["eyeSquintRight"] = 0.5f
            };
            Assert.That(smile.shapes.Count, Is.EqualTo(expected.Count));
            foreach (var s in smile.shapes) Assert.That(s.weight, Is.EqualTo(expected[s.shape]).Within(1e-6f), s.shape);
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
