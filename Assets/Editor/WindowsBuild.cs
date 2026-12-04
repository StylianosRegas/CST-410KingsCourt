using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KingsCourt.EditorTools
{
    /// <summary>Builds the Windows desktop version. Menu: King's Court / Build Windows.</summary>
    public static class WindowsBuild
    {
        [MenuItem("King's Court/Build Windows")]
        public static void Build()
        {
            string output = "Builds/Windows";
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildOutput") output = args[i + 1];
            Directory.CreateDirectory(output);

            PlayerSettings.productName = "Kings Court";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/KingsCourtTable.unity" },
                locationPathName = Path.Combine(output, "KingsCourt.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("WINDOWSBUILD result=" + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors + " time=" + report.summary.totalTime);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
