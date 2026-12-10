using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>iOS Xcode 프로젝트를 뽑는다. 기기용과 시뮬레이터용은 SDK 가 달라 폴더를 나눈다.</summary>
    public static class IosBuild
    {
        private const string DeviceOutput = "Builds/iOS-Device";
        private const string SimulatorOutput = "Builds/iOS-Simulator";
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        /// <summary>실제 아이폰에 올릴 Xcode 프로젝트. 서명 팀은 Xcode 에서 고른다.</summary>
        [MenuItem("CatGames/Build iOS (Device)")]
        public static void BuildDevice()
        {
            Build(iOSSdkVersion.DeviceSDK, DeviceOutput);
        }

        /// <summary>iOS 시뮬레이터에서 돌릴 Xcode 프로젝트.</summary>
        [MenuItem("CatGames/Build iOS (Simulator)")]
        public static void BuildSimulator()
        {
            Build(iOSSdkVersion.SimulatorSDK, SimulatorOutput);
        }

        private static void Build(iOSSdkVersion sdk, string output)
        {
            // SDK 는 프로젝트 설정에 저장되므로, 빌드 뒤 원래 값으로 돌려 git 에 흔적을 남기지 않는다.
            iOSSdkVersion previous = PlayerSettings.iOS.sdkVersion;
            BuildTarget previousTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            PlayerSettings.iOS.sdkVersion = sdk;
            try
            {
                // Addressables(현지화 표와 글꼴)는 활성 플랫폼으로 묶인다. iOS 로 바꾸지 않으면 Mac 용 번들이 들어가
                // 기기에서 표를 읽지 못한다 (시뮬레이터에서 실측: "No Locales were available").
                if (previousTarget != BuildTarget.iOS)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { BootScenePath, TitleScenePath, GameScenePath },
                    locationPathName = output,
                    target = BuildTarget.iOS,
                    targetGroup = BuildTargetGroup.iOS,
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"iOS 빌드 실패: {report.summary.result}, 오류 {report.summary.totalErrors}개");
                }

                Debug.Log($"[IosBuild] {output} 완료, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}");
            }
            finally
            {
                PlayerSettings.iOS.sdkVersion = previous;
                // 테스트와 캡처는 원래 플랫폼(텍스처 압축 등)에서 돈다. 되돌린다.
                // 빌드가 막 끝난 같은 호출 안에서는 전환이 거절된다 (GUI 에디터에서 실측). 그때는 다음 틱에 다시 한다.
                if (EditorUserBuildSettings.activeBuildTarget != previousTarget
                    && !EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget))
                {
                    EditorApplication.delayCall += () => RestoreTarget(previousGroup, previousTarget);
                }

                AssetDatabase.SaveAssets();
            }
        }

        private static void RestoreTarget(BuildTargetGroup group, BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return;
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                Debug.LogError($"[IosBuild] 활성 플랫폼을 {target} 로 되돌리지 못했다. File > Build Profiles 에서 직접 되돌린다.");
            }
        }
    }
}
