using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Studio.Editor
{
    /// <summary>
    /// Configures Domino Spark metadata, WebGL Portrait PWA + Gzip settings, and Android ARM64 APK settings,
    /// and executes versioned builds into Builds/Build vN/ and Builds/Android/.
    /// </summary>
    public static class WebBuildTool
    {
        public static void ApplyCommonProductMetadata()
        {
            PlayerSettings.companyName = "ApoNanii Studio";
            PlayerSettings.productName = "Domino Spark";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/app_icon.png");
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

                // Explicitly set Android Adaptive icon so Unity's default icon never appears on Android!
                ApplyPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, iconTex);
            }
        }

        private static void ApplyPlatformIcons(NamedBuildTarget target, PlatformIconKind kind, Texture2D iconTex)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
            if (icons == null || icons.Length == 0) return;
            for (int i = 0; i < icons.Length; i++)
            {
                int layerCount = Mathf.Max(1, icons[i].maxLayerCount);
                var layers = new Texture2D[layerCount];
                for (int l = 0; l < layerCount; l++)
                {
                    layers[l] = iconTex;
                }
                icons[i].SetTextures(layers);
            }
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }

        [MenuItem("Tools/Studio/Apply WebGL Portrait Settings")]
        public static void ApplyWebSettings()
        {
            ApplyCommonProductMetadata();

            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:MobilePortraitPWA";

            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            AssetDatabase.SaveAssets();
            Debug.Log("[WebBuildTool] Applied Domino Spark WebGL Portrait PWA + Gzip + DecompressionFallback settings.");
        }

        [MenuItem("Tools/Studio/Apply Android Portrait APK Settings")]
        public static void ApplyAndroidSettingsMenu()
        {
            ApplyAndroidSettings(1);
        }

        public static void ApplyAndroidSettings(int versionNumber = 1)
        {
            ApplyCommonProductMetadata();

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.aponanii.dominospark");
            PlayerSettings.bundleVersion = $"1.{versionNumber}.0";
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, versionNumber);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            EditorUserBuildSettings.buildAppBundle = false;

            AssetDatabase.SaveAssets();
            Debug.Log("[WebBuildTool] Applied Domino Spark Android ARM64 Portrait APK settings.");
        }

        private static string[] EnsureEnabledScenes()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
                };
                AssetDatabase.SaveAssets();
            }
            return scenes;
        }

        public static string BuildWebGLVersion(int versionNumber)
        {
            ApplyWebSettings();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string buildsRoot = Path.Combine(projectRoot, "Builds");
            Directory.CreateDirectory(buildsRoot);

            string outputDir = Path.Combine(buildsRoot, $"Build v{versionNumber}");
            if (Directory.Exists(outputDir) && versionNumber > 0)
            {
                throw new InvalidOperationException($"Refusing to overwrite existing build folder: {outputDir}");
            }

            string[] scenes = EnsureEnabledScenes();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                if (!switched)
                {
                    throw new InvalidOperationException("Failed to switch active build target to WebGL.");
                }
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"WebGL build failed: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
            }

            Debug.Log($"[WebBuildTool] WebGL Build v{versionNumber} succeeded ({summary.totalSize / (1024f * 1024f):F2} MB) -> {outputDir}");
            return outputDir;
        }

        public static string BuildAndroidApkVersion(int versionNumber)
        {
            ApplyAndroidSettings(versionNumber);

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string androidDir = Path.Combine(projectRoot, "Builds", "Android");
            Directory.CreateDirectory(androidDir);

            string apkPath = Path.Combine(androidDir, $"DominoSpark-v{versionNumber}.apk");
            if (File.Exists(apkPath))
            {
                throw new InvalidOperationException($"Refusing to overwrite existing APK: {apkPath}");
            }

            string[] scenes = EnsureEnabledScenes();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    throw new InvalidOperationException("Failed to switch active build target to Android.");
                }
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android APK build failed: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
            }

            var fi = new FileInfo(apkPath);
            Debug.Log($"[WebBuildTool] Android APK v{versionNumber} succeeded ({fi.Length / (1024f * 1024f):F2} MB) -> {apkPath}");
            return apkPath;
        }

        [MenuItem("Tools/Studio/Build WebGL Preflight (v0)")]
        public static void BuildPreflightV0()
        {
            BuildWebGLVersion(0);
        }
    }
}
