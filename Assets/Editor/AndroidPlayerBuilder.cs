using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// CI builder for the DuckDuckMoose Android APK (for sideloading on Tyler's
/// phone so gameplay can be screen-recorded on a real GPU).
/// Invoked from GitHub Actions via:
///   -executeMethod AndroidPlayerBuilder.Build
///
/// Mirrors LinuxPlayerBuilder (all enabled scenes in EditorBuildSettings) and
/// CrystalVizBuild (all Android player settings applied in code, signing from
/// the ANDROID_KEYSTORE_* env vars). IL2CPP + ARM64, same as the proven
/// CrystalViz APK build. Output: Builds/Android/DuckDuckMoose.apk.
/// </summary>
public static class AndroidPlayerBuilder
{
    public static void Build()
    {
        PlayerSettings.companyName = "Headspce";
        PlayerSettings.productName = "DuckDuckMoose";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.headspce.duckduckmoose");
        PlayerSettings.bundleVersion = "26.0.0";

        // The game is a landscape 2D game (the Linux tour renders 640x360 landscape).
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        var runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        if (int.TryParse(runNumber, out var versionCode) && versionCode > 0)
        {
            PlayerSettings.Android.bundleVersionCode = versionCode;
            Debug.Log("AndroidPlayerBuilder: bundleVersionCode set to " + versionCode);
        }

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        var keystorePath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
        var keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASSWORD");
        var keyPass = Environment.GetEnvironmentVariable("ANDROID_KEY_PASSWORD");
        if (!string.IsNullOrEmpty(keystorePath) && File.Exists(keystorePath)
            && !string.IsNullOrEmpty(keystorePass) && !string.IsNullOrEmpty(keyPass))
        {
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = "crystalviz";
            PlayerSettings.Android.keyaliasPass = keyPass;
            Debug.Log("AndroidPlayerBuilder: persistent signing keystore configured.");
        }
        else
        {
            Debug.LogWarning("AndroidPlayerBuilder: no signing keystore provided; falling back to Unity debug key.");
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();
        Debug.Log("AndroidPlayerBuilder: building scenes: " + string.Join(", ", scenes));
        if (scenes.Length == 0)
            throw new Exception("AndroidPlayerBuilder: no enabled scenes in EditorBuildSettings.");

        var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
        Directory.CreateDirectory(outputDir);
        var outputPath = Path.Combine(outputDir, "DuckDuckMoose.apk");

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });

        Debug.Log("AndroidPlayerBuilder: result=" + report.summary.result +
                  ", totalErrors=" + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("AndroidPlayerBuilder: build FAILED (" +
                           report.summary.totalErrors + " errors). See log.");
            EditorApplication.Exit(1);
        }
    }
}
