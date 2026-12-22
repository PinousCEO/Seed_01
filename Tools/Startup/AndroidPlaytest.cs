// The Python wrapper copies this into the disposable project's Editor folder only.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SevenBells.Editor
{
    public static class AndroidPlaytest
    {
        public static void Build()
        {
            string output = Environment.GetEnvironmentVariable("SB_PLAYTEST_APK");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output) || File.Exists(output))
                throw new BuildFailedException("Expected a new absolute APK path.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Open the scratch project with -buildTarget Android.");

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.productName = "세븐벨즈 테스트";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sevenbells.playtest");
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/SevenBells/Content/Library/Watermill/Plaza/summon.png");
            if (!icon) throw new BuildFailedException("Missing playtest icon.");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // Configure enables BuildWithPlayer. Building the player produces the matching local catalog.
            ContentDelivery.Select(false);
            EntrySetup.Configure();
            ContentBuild.Validate();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (!scenes.SequenceEqual(new[] { "Assets/SevenBells/Entry.unity", "Assets/SevenBells/Main.unity",
                                              "Assets/SevenBells/SevenBells.unity" }))
                throw new BuildFailedException("Check startup scene order.");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, target = BuildTarget.Android, locationPathName = output,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
                throw new BuildFailedException($"APK build failed with {report.summary.totalErrors} errors.");
            Debug.Log($"PLAYTEST built {report.summary.totalSize} bytes");
        }
    }
}
