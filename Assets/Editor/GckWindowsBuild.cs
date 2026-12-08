using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>Batch-mode Windows x64 player build → Builds/Windows/DearThreads.exe (project root).</summary>
    public static class GckWindowsBuild
    {
        [MenuItem("Memory Shop/Build Windows x64")]
        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/Main.unity" };

            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outPath = Path.Combine(root, "Builds", "Windows", "DearThreads.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"GCK_WINDOWS_BUILD result={s.result} path={s.outputPath} size={s.totalSize} bytes " +
                      $"time={s.totalTime} errors={s.totalErrors} warnings={s.totalWarnings}");

            if (Application.isBatchMode)
                EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
