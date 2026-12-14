using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArenaStrike.Client.Editor
{
    /// <summary>
    /// Configures and builds Android 12+ (API 31+) APKs and iOS Xcode projects
    /// locally from the Unity menu or headlessly from GitHub Actions.
    /// </summary>
    public static class MobileBuild
    {
        public const string PackageId = "com.arenastrike.client";
        public const AndroidSdkVersions MinAndroidSdk = AndroidSdkVersions.AndroidApiLevel31; // Android 12
        public const string MinIosVersion = "15.0";
        private const string ArenaScenePath = "Assets/Scenes/Arena.unity";

        [MenuItem("ArenaStrike/Build/Android 12+ APK")]
        public static void BuildAndroidApk()
        {
            EnsureSceneExists();
            ConfigureAndroidSettings();

            string outputDir = GetOutputDirectory("Android");
            string apkPath = Path.Combine(outputDir, "ArenaStrike.apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ArenaScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            RunBuild(options, "Android 12+ APK");
        }

        [MenuItem("ArenaStrike/Build/iOS Xcode Project")]
        public static void BuildIosProject()
        {
            EnsureSceneExists();
            ConfigureIosSettings();

            string outputDir = GetOutputDirectory("iOS");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ArenaScenePath },
                locationPathName = outputDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            RunBuild(options, "iOS Xcode Project");
        }

        public static void ConfigureMobileOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        public static void ConfigureAndroidSettings()
        {
            ConfigureMobileOrientation();
            ConfigureProductIdentity();
            ConfigureAndroidEntryPoint();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = MinAndroidSdk;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle = false; // Generate .apk instead of .aab
            PlayerSettings.Android.bundleVersionCode = ReadCiBuildNumber();
        }

        /// <summary>
        /// Select exactly one Unity 6.3 Android entry point. The project has no
        /// Java-thread-dependent Android plug-ins, so use Unity's GameActivity
        /// entry point rather than generating an APK without a launcher.
        /// </summary>
        public static void ConfigureAndroidEntryPoint()
        {
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        }

        public static void ConfigureProductIdentity()
        {
            AppIdentityInitializer.Apply();
        }

        public static void ConfigureIosSettings()
        {
            ConfigureMobileOrientation();
            ConfigureProductIdentity();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = MinIosVersion;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.buildNumber = ReadCiBuildNumber().ToString();
        }

        public static int ReadCiBuildNumber()
        {
            string raw = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
            if (int.TryParse(raw, out int runNumber) && runNumber > 0)
            {
                return runNumber;
            }
            return 1;
        }

        private static void EnsureSceneExists()
        {
            if (!File.Exists(ArenaScenePath))
            {
                SetupArenaScene.Setup();
            }
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ArenaScenePath, true)
            };
        }

        private static string GetOutputDirectory(string platform)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-customBuildPath" && !string.IsNullOrEmpty(args[i + 1]))
                {
                    string customDir = Path.GetDirectoryName(args[i + 1]);
                    if (!string.IsNullOrEmpty(customDir))
                    {
                        Directory.CreateDirectory(customDir);
                        return customDir;
                    }
                }
            }

            string dir = Path.Combine("Build", platform);
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void RunBuild(BuildPlayerOptions options, string label)
        {
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"[ArenaStrike] {label} build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            Debug.Log($"[ArenaStrike] {label} built successfully at: {options.locationPathName}");
        }
    }
}