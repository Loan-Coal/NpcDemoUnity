using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G9.2: every clip under Assets/Art/Audio has one cc0 row in docs/ASSET_MANIFEST.md.</summary>
    public class AudioManifestTests
    {
        static string ProjectRoot => Directory.GetParent(Application.dataPath)!.FullName;

        [Test]
        public void Every_Audio_File_Has_One_Cc0_Manifest_Row()
        {
            var audioDir = Path.Combine(ProjectRoot, "Assets", "Art", "Audio");
            var files = Directory.GetFiles(audioDir, "*.ogg").Select(Path.GetFileName).ToList();
            var manifest = File.ReadAllLines(Path.Combine(ProjectRoot, "docs", "ASSET_MANIFEST.md"));

            Assert.That(files, Has.Count.EqualTo(7), "the seven G9.2a clips");
            foreach (var file in files)
            {
                var rows = manifest.Where(l => l.StartsWith("|") && l.Contains("| " + file + " |")).ToList();
                Assert.That(rows, Has.Count.EqualTo(1), file + ": one manifest row");
                var cells = rows[0].Split('|').Select(c => c.Trim()).ToArray();
                Assert.That(cells, Does.Contain("Assets/Art/Audio/" + file), file + ": path");
                Assert.That(cells, Does.Contain("cc0"), file + ": route");
                Assert.That(cells, Does.Contain("CC0"), file + ": licence");
                Assert.That(cells, Does.Contain("yes"), file + ": redistributable");
                Assert.That(rows[0], Does.Contain("OpenGameArt"), file + ": source");
                Assert.That(rows[0], Does.Contain("https://opengameart.org/content/"), file + ": page URL");
            }
        }
    }
}
