using System.IO;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G7.10: the review stills exist and are listed in planning/REVIEW.md.</summary>
    public class DialogueBoxReviewTests
    {
        const string ReviewDir = "docs/review/G7.10";
        const string ReviewList = "planning/REVIEW.md";
        static readonly string[] Stills = { "open.png", "thinking.png", "reply.png" };

        [Test]
        public void Review_Stills_Exist()
        {
            foreach (var still in Stills)
                Assert.That(File.Exists(Path.Combine(ReviewDir, still)), Is.True, ReviewDir + "/" + still + " exists");
        }

        [Test]
        public void Review_List_Has_A_G7_10_Line_Pointing_At_The_Folder()
        {
            Assert.That(File.Exists(ReviewList), Is.True, ReviewList + " exists");
            var line = System.Array.Find(File.ReadAllLines(ReviewList),
                l => l.TrimStart().StartsWith("- [") && l.Contains("G7.10:"));
            Assert.That(line, Is.Not.Null, "REVIEW.md has a '- [ ] G7.10: ...' line");
            Assert.That(line, Does.Contain("docs/review/G7.10/"), "the line points at docs/review/G7.10/");
        }
    }
}
