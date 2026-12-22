#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HamsterPusher.Editor
{
    public static class AndroidBuildHelper
    {
        private const string MainScenePath = "Assets/_Project/Scenes/M1_PhysicsPrototype.unity";
        private const string VideoDir = "Assets/_Project/Art/Videos/Hamster";
        private const string HamsterIconSourcePath = "Assets/_Project/Art/Sprites/Hamster/hamster_dance.png";
        private const string AppIconPath = "Assets/_Project/Art/Sprites/UI/app_icon.png";
        private const string OutputDir = "Builds/Android";
        private const string AsciiGradleHome = @"C:\dev\.gradle";
        private const string AsciiTempDir = @"C:\dev\.tmp";

        private const string ProdPackageId = "com.tomorekey.hamsterdancingpusher";
        private const string ProdProductName = "Hamster Dancing Pusher";
        private const string TestPackageId = "com.tomorekey.hamsterdancingpusher.test";
        private const string TestProductName = "Hamster Dancing Pusher TEST";

        [MenuItem("HamsterPusher/Build Android APK (Test)")]
        public static void BuildTestApk()
        {
            BuildApkInternal(
                isTestBuild: true,
                packageId: TestPackageId,
                productName: TestProductName,
                apkFileName: "hamster-dancing-pusher-test.apk");
        }

        [MenuItem("HamsterPusher/Build Android APK (Release)")]
        public static void BuildReleaseApk()
        {
            BuildApkInternal(
                isTestBuild: false,
                packageId: ProdPackageId,
                productName: ProdProductName,
                apkFileName: "hamster-dancing-pusher-release.apk");
        }

        [MenuItem("HamsterPusher/Optimize Videos for Android APK (Lightweight)")]
        public static void OptimizeVideosForAndroid()
        {
            if (!Directory.Exists(VideoDir))
            {
                EditorUtility.DisplayDialog("Videos Not Found", $"動画フォルダが見つかりません:\n{VideoDir}", "OK");
                return;
            }

            string[] files = Directory.GetFiles(VideoDir, "*.mp4");
            int updated = 0;
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as VideoClipImporter;
                if (importer == null) continue;

                var settings = importer.GetTargetSettings("Android");
                settings.enableTranscoding = true;
                settings.codec = VideoCodec.H264;
                settings.bitrateMode = VideoBitrateMode.Low;
                settings.resizeMode = VideoResizeMode.HalfRes;
                settings.aspectRatio = VideoTranscodeAspectRatio.NoScaling;
                importer.SetTargetSettings("Android", settings);
                importer.SaveAndReimport();
                updated++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[HamsterPusher] Optimized {updated} video clips for Android APK (H264 / Low Bitrate / HalfRes).");
            EditorUtility.DisplayDialog(
                "Android Video Optimization Complete",
                $"Android 向けに {updated} 本の動画インポート設定を軽量化しました（H.264 / Low / HalfRes）。\n次回の APK ビルドから容量が大幅に軽くなります！",
                "OK");
        }

        public static void EnsureAndroidAppIcon()
        {
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (iconTex == null)
            {
                iconTex = CabinetArtFactory.GenerateAppIcon(HamsterIconSourcePath, AppIconPath);
            }
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { iconTex }, IconKind.Any);
            }
        }

        private static void BuildApkInternal(bool isTestBuild, string packageId, string productName, string apkFileName)
        {
            if (!File.Exists(MainScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Scene Not Found",
                    $"ビルド対象シーンが見つかりません:\n{MainScenePath}\n先に「HamsterPusher > Setup M1-M4 Complete Prototype」を実行してください。",
                    "OK");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switchNow = EditorUtility.DisplayDialog(
                    "Switch Build Target to Android",
                    "現在のビルドターゲットが Android ではありません。Android へ切り替えてビルドを続行しますか？\n（Unity Hub で Android Build Support が導入されている必要があります）",
                    "Androidへ切替",
                    "キャンセル");

                if (!switchNow) return;

                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    EditorUtility.DisplayDialog(
                        "Switch Failed",
                        "Android Build Support モジュールが見つからないため切替に失敗しました。Unity Hub から Android Build Support (SDK/NDK/OpenJDK) を追加してください。",
                        "OK");
                    return;
                }
            }

            string prevProductName = PlayerSettings.productName;
            string prevPackageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);

            // Avoid Windows non-ASCII username path corruption in Gradle/Prefab .bat execution
            Directory.CreateDirectory(AsciiGradleHome);
            Directory.CreateDirectory(AsciiTempDir);
            string prevGradleHome = Environment.GetEnvironmentVariable("GRADLE_USER_HOME");
            string prevTemp = Environment.GetEnvironmentVariable("TEMP");
            string prevTmp = Environment.GetEnvironmentVariable("TMP");
            string prevGradleOpts = Environment.GetEnvironmentVariable("GRADLE_OPTS");

            try
            {
                Environment.SetEnvironmentVariable("GRADLE_USER_HOME", AsciiGradleHome);
                Environment.SetEnvironmentVariable("TEMP", AsciiTempDir);
                Environment.SetEnvironmentVariable("TMP", AsciiTempDir);
                Environment.SetEnvironmentVariable("GRADLE_OPTS", $"-Djava.io.tmpdir={AsciiTempDir.Replace("\\", "/")}");

                PlayerSettings.productName = productName;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, packageId);
                EnsureAndroidAppIcon();
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                EditorUserBuildSettings.buildAppBundle = false;

                if (!Directory.Exists(OutputDir))
                {
                    Directory.CreateDirectory(OutputDir);
                }

                string outputPath = Path.Combine(OutputDir, apkFileName);
                var buildOptions = new BuildPlayerOptions
                {
                    scenes = new[] { MainScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = isTestBuild ? BuildOptions.Development : BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log($"[HamsterPusher] Android APK ({productName}) built successfully: {outputPath} ({summary.totalSize / (1024f * 1024f):F1} MB)");
                    EditorUtility.RevealInFinder(outputPath);
                }
                else
                {
                    Debug.LogError($"[HamsterPusher] Android APK build failed: {summary.result}");
                }
            }
            finally
            {
                // Restore environment variables and production settings so ProjectSettings.asset stays clean
                Environment.SetEnvironmentVariable("GRADLE_USER_HOME", prevGradleHome);
                Environment.SetEnvironmentVariable("TEMP", prevTemp);
                Environment.SetEnvironmentVariable("TMP", prevTmp);
                Environment.SetEnvironmentVariable("GRADLE_OPTS", prevGradleOpts);

                PlayerSettings.productName = string.IsNullOrEmpty(prevProductName) ? ProdProductName : prevProductName;
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android,
                    string.IsNullOrEmpty(prevPackageId) ? ProdPackageId : prevPackageId);
            }
        }
    }
}
#endif
