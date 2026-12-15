using System.IO;
using System.Linq;
using NpcDemo.Editor.Build;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    public class PlayerBuildTests
    {
        private static string ProjectRoot => Directory.GetParent(UnityEngine.Application.dataPath)!.FullName;

        [Test]
        public void Build_Scenes_Are_Thornfield_Only()
        {
            Assert.AreEqual(new[] { WorldSceneBuilder.ScenePath }, PlayerBuild.Scenes);
        }

        [Test]
        public void Build_Output_Is_Thornfield_Exe_Under_Builds_Windows()
        {
            Assert.AreEqual("Builds/Windows/Thornfield.exe", PlayerBuild.OutputPath.Replace('\\', '/'));
        }

        private static bool IsBuildsEntry(string line)
        {
            var entry = line.Trim().Trim('/');
            return entry == "Builds" || entry == "[Bb]uilds";
        }

        [Test]
        public void Builds_Folder_Is_Gitignored()
        {
            var lines = File.ReadAllLines(Path.Combine(ProjectRoot, ".gitignore"));
            Assert.That(lines.Any(IsBuildsEntry), ".gitignore has no Builds entry");
        }

        [Test]
        public void Build_Script_Exists_And_Calls_The_Player_Build()
        {
            var path = Path.Combine(ProjectRoot, "scripts", "build-game.ps1");
            Assert.IsTrue(File.Exists(path), "scripts/build-game.ps1 is missing");
            StringAssert.Contains("Thornfield.exe", File.ReadAllText(path));
        }
    }
}
