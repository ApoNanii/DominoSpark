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
    /// Configures Unity 6 WebGL release/preview settings (HTTP + Gzip + Decompression Fallback + Portrait PWA)
    /// and executes versioned WebGL builds into Builds/Build vN/.
    /// </summary>
    public static class WebBuildTool
    {
        [MenuItem("Tools/Studio/Apply WebGL Portrait Settings")]
        public static void ApplyWebSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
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
            Debug.Log("[WebBuildTool] Applied WebGL Portrait PWA + Gzip + DecompressionFallback settings.");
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

        [MenuItem("Tools/Studio/Build WebGL Preflight (v0)")]
        public static void BuildPreflightV0()
        {
            BuildWebGLVersion(0);
        }
    }
}
