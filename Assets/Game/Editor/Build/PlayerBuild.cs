using System;
using NpcDemo.Editor.SceneBuild;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace NpcDemo.Editor.Build
{
    public static class PlayerBuild
    {
        public static string[] Scenes => new[] { WorldSceneBuilder.ScenePath };

        public static string OutputPath => "Builds/Windows/Thornfield.exe";

        [MenuItem("NpcDemo/Build/Windows Player")]
        public static void Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"PlayerBuild: {report.summary.result}, {report.summary.totalErrors} error(s)");
            }
        }
    }
}
