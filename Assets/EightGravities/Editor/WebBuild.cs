using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace EightGravities.EditorTools
{
    /// <summary>Makes the web version in Build/EightGravities-WebGL, next to the older builds.</summary>
    public static class WebBuild
    {
        public const string Folder = "Build/EightGravities-WebGL";

        [MenuItem("Eight Gravities/Build for the Web")]
        public static void Build() => Build(null);

        public static void Build(string reportFile)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Leave play mode first."); return; }
            WasmCodeOptimization before = UserBuildSettings.codeOptimization;
            UserBuildSettings.codeOptimization = WasmCodeOptimization.RuntimeSpeed; // slower to build, faster on phones
            string text = "failed";
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/EightGravities/Scenes/EightGravities.unity" },
                    locationPathName = Folder,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = BuildOptions.None
                });
                BuildSummary sum = report.summary;
                text = $"{sum.result}, {sum.totalErrors} errors, {sum.totalWarnings} warnings, {sum.totalTime:mm\\:ss}, {sum.totalSize / 1048576f:0.0} MB";
                foreach (BuildStep step in report.steps)
                    foreach (BuildStepMessage message in step.messages)
                        if (message.type is LogType.Error or LogType.Exception) text += "\n" + message.content;
            }
            catch (Exception error) { text = "failed: " + error; }
            finally
            {
                UserBuildSettings.codeOptimization = before;
                Debug.Log("Eight Gravities web build: " + text);
                if (reportFile != null) File.WriteAllText(reportFile, text + "\nEND");
            }
        }
    }
}
