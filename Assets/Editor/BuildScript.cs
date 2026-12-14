#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Overrun.EditorTools
{
    /// <summary>
    /// 打 Windows Development Build，用于跑可信的基准数据（不受编辑器开销污染）。
    /// 菜单：Tools/Overrun/Build Benchmark Player
    /// 命令行：-executeMethod Overrun.EditorTools.BuildScript.BuildBenchmarkPlayer
    /// </summary>
    public static class BuildScript
    {
        const string OutputPath = "Build/Overrun.exe";

        [MenuItem("Tools/Overrun/Build Benchmark Player")]
        public static void BuildBenchmarkPlayer()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/StartScene.unity", "Assets/Scenes/Main.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("[Build] result=" + summary.result
                      + " size=" + (summary.totalSize / 1024 / 1024) + "MB"
                      + " time=" + summary.totalTime.TotalSeconds.ToString("0.0") + "s");
        }
    }
}
#endif
