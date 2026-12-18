#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HamsterPusher.Editor
{
    public static class AndroidBuildHelper
    {
        private const string MainScenePath = "Assets/_Project/Scenes/M1_PhysicsPrototype.unity";
        private const string OutputDir = "Builds/Android";
        private const string ApkFileName = "hamster-dancing-pusher-dev.apk";

        [MenuItem("HamsterPusher/Build Android APK (Dev)")]
        public static void BuildDevApk()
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

            // Ensure Landscape & ARM64 / IL2CPP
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

            string outputPath = Path.Combine(OutputDir, ApkFileName);
            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HamsterPusher] Android Dev APK built successfully: {outputPath} ({summary.totalSize / (1024f * 1024f):F1} MB)");
                EditorUtility.RevealInFinder(outputPath);
            }
            else
            {
                Debug.LogError($"[HamsterPusher] Android Dev APK build failed: {summary.result}");
            }
        }
    }
}
#endif
