using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ApkBuilder
{
    public static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[ApkBuilder] No enabled scenes in EditorBuildSettings.");
            EditorApplication.Exit(1);
            return;
        }

        string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds"));
        Directory.CreateDirectory(outputDir);
        string apkPath = Path.Combine(outputDir, "SparkRun.apk");

        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.useCustomKeystore = false;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        Debug.Log($"[ApkBuilder] Starting Android APK build to: {apkPath}");
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[ApkBuilder] Build succeeded: {summary.totalSize} bytes -> {apkPath}");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError($"[ApkBuilder] Build failed: {summary.result} (errors: {summary.totalErrors})");
            EditorApplication.Exit(1);
        }
    }
}
