using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WildBond.Editor
{
    /// <summary>
    /// Headless Android build used by GitHub Actions / GameCI.
    /// Sets every PlayerSettings value the APK needs, then builds the Bootstrap scene.
    /// </summary>
    public static class WildBondBuild
    {
        private const string ScenePath = "Assets/Scenes/Bootstrap.unity";
        private const string OutputPath = "build/Android/WildBond.apk";

        public static void PerformAndroidBuild()
        {
            PlayerSettings.companyName = "WildBond";
            PlayerSettings.productName = "WildBond";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.wildbond.game");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Android build failed: " + report.summary.result +
                                    " (" + report.summary.totalErrors + " errors)");
            }
            Debug.Log("WildBond Android build succeeded: " + OutputPath);
        }
    }
}
