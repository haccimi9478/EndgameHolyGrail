using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HGW.Editor
{
    public static class DemoBuild
    {
        [MenuItem("HGW/构建 Windows 试玩版")]
        public static void Windows()
        {
            string folder = Environment.GetEnvironmentVariable("HGW_BUILD_DIR") ??
                Path.GetFullPath("Builds/棋灵决-Demo-" + PlayerSettings.bundleVersion);
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_HGW/Scenes/Bootstrap.unity", "Assets/_HGW/Scenes/MainMenu.unity",
                    "Assets/_HGW/Scenes/GameBoard.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(folder, "棋灵决.exe"),
                options = BuildOptions.CompressWithLz4
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new UnityEditor.Build.BuildFailedException($"Windows demo {report.summary.result}");
            Debug.Log($"Windows demo ready at {folder} ({report.summary.totalSize} bytes)");
        }
    }
}
