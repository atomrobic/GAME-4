using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>One-shot project settings pass for Truck Rush (Android landscape, IL2CPP, URP tuning) plus an
/// execute-method APK build fallback. Run with:
/// unity command script run --file AgentScripts/TruckPolish.cs --entry TruckPolish.Apply</summary>
public static class TruckPolish
{
    public static string Apply()
    {
        PlayerSettings.productName = "Truck Rush";
        PlayerSettings.companyName = "Akhil Games";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.akhil.truckrush");
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;

        // Landscape only (both ways up so the player can flip the phone).
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.useDefaultAutorotate = false;
        PlayerSettings.Android.renderOutsideSafeArea = true;

        // 64-bit + 32-bit devices: IL2CPP is required for ARM64.
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

        // Keep the screen on while driving and allow normal sleep otherwise? Keep Unity defaults for the rest.
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.Android.hideStatusBar = true;

        string urpInfo = "no URP asset";
        var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            urp.shadowDistance = 85f;
            urp.msaaSampleCount = 2;
            urp.renderScale = 1f;
            EditorUtility.SetDirty(urp);
            urpInfo = "shadowDistance=" + urp.shadowDistance + " msaa=" + urp.msaaSampleCount + " hdr=" + urp.supportsHDR;
        }
        AssetDatabase.SaveAssets();
        return "TruckPolish OK: " + PlayerSettings.productName + " / " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)
            + " / orientation=" + PlayerSettings.defaultInterfaceOrientation + " / backend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)
            + " / arch=" + PlayerSettings.Android.targetArchitectures + " / URP[" + urpInfo + "]";
    }

    /// <summary>Fallback APK build via execute-method (CLI -buildOutput is honoured when present).</summary>
    public static string BuildApk()
    {
        string outPath = "Build/TruckRush.apk";
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-buildOutput") outPath = args[i + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        return "BuildApk " + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings + " size=" + s.totalSize + " output=" + s.outputPath;
    }
}
