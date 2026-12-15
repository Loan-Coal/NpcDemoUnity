using System.IO;
using System.Linq;
using System.Reflection;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G7.7: viseme timing from the 12 chars/s reveal, an expression per emotion, the panel reveal rate.</summary>
    public class FaceDriverTests
    {
        const float Cps = 12f;
        const string Neutral = "neutral";
        const string ReviewDir = "docs/review/G7.7";
        const string EmotionStillsDir = "docs/review/G7.12";
        const string ReviewFile = "planning/REVIEW.md";

        [Test]
        public void Visemes_Follow_Text_At_12_Chars_Per_Second()
        {
            Assert.That(VisemeMap.AtTime("papa", 0f, Cps), Is.EqualTo("viseme_PP"));
            Assert.That(VisemeMap.AtTime("papa", 1.5f / Cps, Cps), Is.EqualTo("viseme_aa"));
            Assert.That(VisemeMap.AtTime("papa", 5f / Cps, Cps), Is.EqualTo("viseme_sil"));
        }

        [TestCase('a', "viseme_aa")] [TestCase('e', "viseme_E")] [TestCase('i', "viseme_I")] [TestCase('y', "viseme_I")]
        [TestCase('o', "viseme_O")] [TestCase('u', "viseme_U")] [TestCase('w', "viseme_U")]
        [TestCase('p', "viseme_PP")] [TestCase('b', "viseme_PP")] [TestCase('m', "viseme_PP")]
        [TestCase('f', "viseme_FF")] [TestCase('v', "viseme_FF")] [TestCase('t', "viseme_DD")] [TestCase('d', "viseme_DD")]
        [TestCase('k', "viseme_kk")] [TestCase('g', "viseme_kk")] [TestCase('c', "viseme_kk")] [TestCase('q', "viseme_kk")]
        [TestCase('j', "viseme_CH")] [TestCase('s', "viseme_SS")] [TestCase('z', "viseme_SS")] [TestCase('x', "viseme_SS")]
        [TestCase('n', "viseme_nn")] [TestCase('l', "viseme_nn")] [TestCase('r', "viseme_RR")] [TestCase('h', "viseme_TH")]
        [TestCase(' ', "viseme_sil")] [TestCase('.', "viseme_sil")] [TestCase('7', "viseme_sil")] [TestCase('!', "viseme_sil")]
        public void For_Maps_Character_Class(char c, string viseme) =>
            Assert.That(VisemeMap.For(c), Is.EqualTo(viseme));

        [Test]
        public void For_Is_Case_Insensitive()
        {
            foreach (var c in "AEIYOUWPBMFVTDKGCQJSZXNLRH")
                Assert.That(VisemeMap.For(c), Is.EqualTo(VisemeMap.For(char.ToLowerInvariant(c))), c.ToString());
        }

        [Test]
        public void AtTime_Uses_Floor_Of_Seconds_Times_Rate()
        {
            Assert.That(VisemeMap.AtTime("papa", 0.99f / Cps, Cps), Is.EqualTo("viseme_PP"));
            Assert.That(VisemeMap.AtTime("papa", 1f / Cps, Cps), Is.EqualTo("viseme_aa"));
            Assert.That(VisemeMap.AtTime("papa", 4f / Cps, Cps), Is.EqualTo("viseme_sil"));
            Assert.That(VisemeMap.AtTime("", 0f, Cps), Is.EqualTo("viseme_sil"));
        }

        [Test]
        public void Every_Emotion_Label_Has_An_Expression()
        {
            var data = FacialExpressions.Load(FacialExpressions.DataPath);
            var names = data.expressions.Select(e => e.name).ToList();
            var labels = EmotionBadge.KnownLabels
                .Where(l => !string.Equals(l, Neutral, System.StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.That(labels, Is.Not.Empty);
            foreach (var label in labels)
                Assert.That(names, Does.Contain(label.ToLowerInvariant()), $"expression for '{label}'");
            Assert.That(names, Does.Contain(FacialExpressions.Smile), "smile is kept");
        }

        [Test]
        public void Dialogue_Panel_Reveals_At_12_Chars_Per_Second_And_Drops_Seconds_Per_Word()
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            var cps = typeof(DialoguePanel).GetField("CharsPerSecond", flags);
            Assert.That(cps, Is.Not.Null, "CharsPerSecond exists");
            Assert.That((float)cps!.GetRawConstantValue(), Is.EqualTo(12f));
            Assert.That(typeof(DialoguePanel).GetField("SecondsPerWord", flags), Is.Null, "SecondsPerWord is gone");
        }

        [Test]
        public void Stills_One_Per_Non_Neutral_Emotion_And_One_Mid_Reveal_Are_Listed_In_Review()
        {
            Assert.That(Directory.Exists(EmotionStillsDir), Is.True, EmotionStillsDir);
            Assert.That(Directory.Exists(ReviewDir), Is.True, ReviewDir);
            var emotionFiles = Directory.GetFiles(EmotionStillsDir, "*.png").Select(Path.GetFileNameWithoutExtension).ToList();
            foreach (var label in EmotionBadge.KnownLabels.Where(l => l != Neutral))
                Assert.That(emotionFiles.Any(f => f.Contains(label)), Is.True, $"a still for '{label}'");
            var files = Directory.GetFiles(ReviewDir, "*.png").Select(Path.GetFileNameWithoutExtension).ToList();
            Assert.That(files.Any(f => f.Contains("reveal")), Is.True, "a still mid-reveal (file name contains 'reveal')");
            var review = File.ReadAllText(ReviewFile);
            StringAssert.Contains("docs/review/G7.12/", review);
            StringAssert.Contains("docs/review/G7.7/", review);
        }
    }
}
