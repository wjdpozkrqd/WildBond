using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
        private const string UrpAssetPath = "Assets/Settings/WildBondURP.asset";
        private const string RendererAssetPath = "Assets/Settings/WildBondRenderer.asset";

        public static void PerformAndroidBuild()
        {
            EnsureUrpAsset();

            PlayerSettings.companyName = "WildBond";
            PlayerSettings.productName = "WildBond";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.wildbond.game");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            // This phone (MediaTek Dimensity, Mali GPU) stalls on the Unity splash
            // screen with the default Vulkan-first graphics API: the first frame
            // never presents and the splash flickers. Force OpenGL ES 3, which
            // presents reliably on this device.
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { GraphicsDeviceType.OpenGLES3 });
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
            // GameCI's validateBuild only passes when the build output contains
            // the literal text "Build succeeded!" (or a "# Build results #" block).
            // Unity 2022.3 prints "Build succeeded" without "!" and no such block,
            // so a real success was rejected as a failure. This line is only reached
            // after BuildResult.Succeeded, so it is an honest success marker.
            Debug.Log("Build succeeded!");
        }

        /// <summary>
        /// URP only renders when a UniversalRenderPipelineAsset exists and is assigned
        /// in Graphics Settings; without one Unity falls back to the built-in pipeline
        /// and every URP/Lit material renders pink. The skeleton ships the URP package
        /// but no pipeline asset, so the first build creates one together with its
        /// Universal Renderer and assigns it. This never fails the build: if anything
        /// here goes wrong the build still proceeds and logs a warning.
        /// </summary>
        private static void EnsureUrpAsset()
        {
            try
            {
                UniversalRenderPipelineAsset urp =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);

                if (urp == null)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                        AssetDatabase.CreateFolder("Assets", "Settings");

                    UniversalRendererData rendererData =
                        ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererAssetPath);

                    urp = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                    AssetDatabase.CreateAsset(urp, UrpAssetPath);

                    SerializedObject serializedUrp = new SerializedObject(urp);
                    SerializedProperty rendererList =
                        serializedUrp.FindProperty("m_RendererDataList");
                    if (rendererList != null)
                    {
                        rendererList.arraySize = 1;
                        rendererList.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                        SerializedProperty defaultIndex =
                            serializedUrp.FindProperty("m_DefaultRendererIndex");
                        if (defaultIndex != null) defaultIndex.intValue = 0;
                        serializedUrp.ApplyModifiedProperties();
                    }
                    AssetDatabase.SaveAssets();
                }

                if (IsUrpWired(urp))
                {
                    GraphicsSettings.renderPipelineAsset = urp;
                    Debug.Log("WildBond URP asset ready: " + UrpAssetPath);
                }
                else
                {
                    Debug.LogWarning("WildBond: URP asset has no renderer assigned; " +
                        "leaving the built-in pipeline so the build still renders.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("WildBond: could not set up the URP pipeline asset (" +
                    e.Message + "). Build continues; materials may render pink.");
            }
        }

        private static bool IsUrpWired(UniversalRenderPipelineAsset urp)
        {
            SerializedObject serializedUrp = new SerializedObject(urp);
            SerializedProperty rendererList =
                serializedUrp.FindProperty("m_RendererDataList");
            return rendererList != null && rendererList.arraySize > 0 &&
                rendererList.GetArrayElementAtIndex(0).objectReferenceValue != null;
        }
    }
}
