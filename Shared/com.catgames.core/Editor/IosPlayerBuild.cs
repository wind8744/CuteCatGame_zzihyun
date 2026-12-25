using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace CatGames.Core.Editor
{
    /// <summary>
    /// iOS Xcode 프로젝트를 뽑는 절차의 게임을 모르는 부분. 게임의 메뉴(IosBuild)가 씬과 출력 폴더를 넘겨 부른다.
    /// 활성 플랫폼을 iOS 로 바꾼 뒤 빌드하고 (Addressables 가 활성 플랫폼으로 묶인다), 끝나면 SDK 와 활성 플랫폼을 원래대로 돌려 git 에 흔적을 남기지 않는다.
    /// </summary>
    public static class IosPlayerBuild
    {
        /// <summary>기기용 Xcode 프로젝트의 기본 출력 폴더 (프로젝트 폴더 기준).</summary>
        public const string DeviceOutput = "Builds/iOS-Device";

        /// <summary>시뮬레이터용 Xcode 프로젝트의 기본 출력 폴더 (프로젝트 폴더 기준). 기기용과 SDK 가 달라 폴더를 나눈다.</summary>
        public const string SimulatorOutput = "Builds/iOS-Simulator";

        private const int BytesPerMegabyte = 1024 * 1024;

        /// <summary>
        /// scenes 를 그 순서로 담아 sdk 의 Xcode 프로젝트를 output 에 뽑는다. 실패하면 InvalidOperationException.
        /// extraDefines 는 이 빌드에만 더하는 스크립트 정의다 (프로젝트 설정에 남지 않는다. 시험용 빌드에 쓴다).
        /// buildOptions 는 이 빌드에만 거는 선택이다 (개발용 빌드의 BuildOptions.Development. 기본은 없음: 배포와 같은 빌드).
        /// scenes 가 비었거나 output 이 비면 아무것도 바꾸지 않고 ArgumentException.
        /// </summary>
        public static void Build(iOSSdkVersion sdk, string output, string[] scenes, string[] extraDefines = null, BuildOptions buildOptions = BuildOptions.None)
        {
            Validate(output, scenes);

            // SDK 는 프로젝트 설정에 저장되므로, 빌드 뒤 원래 값으로 돌려 git 에 흔적을 남기지 않는다.
            iOSSdkVersion previous = PlayerSettings.iOS.sdkVersion;
            BuildTarget previousTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            PlayerSettings.iOS.sdkVersion = sdk;
            try
            {
                // Addressables(현지화 표와 글꼴)는 활성 플랫폼으로 묶인다. iOS 로 바꾸지 않으면 Mac 용 번들이 들어가
                // 기기에서 표를 읽지 못한다 (첫 게임의 시뮬레이터에서 실측: "No Locales were available").
                if (previousTarget != BuildTarget.iOS)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.iOS,
                    targetGroup = BuildTargetGroup.iOS,
                    options = buildOptions,
                    extraScriptingDefines = extraDefines,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "[IosPlayerBuild] iOS 빌드 실패: " + report.summary.result + ", 오류 " + report.summary.totalErrors + "개");
                }

                CatLog.Info("[IosPlayerBuild] " + output + " 완료, " + report.summary.totalSize / BytesPerMegabyte + " MB, " + report.summary.totalTime);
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

        /// <summary>Build 가 받는 인자를 본다. 출력 폴더가 비었거나 씬이 하나도 없거나 빈 경로가 있으면 ArgumentException.</summary>
        public static void Validate(string output, string[] scenes)
        {
            if (string.IsNullOrEmpty(output))
            {
                throw new ArgumentException("출력 폴더가 비어 있다", nameof(output));
            }

            if (scenes == null || scenes.Length == 0)
            {
                throw new ArgumentException("빌드할 씬이 없다", nameof(scenes));
            }

            foreach (string scene in scenes)
            {
                if (string.IsNullOrEmpty(scene))
                {
                    throw new ArgumentException("씬 경로가 비어 있다", nameof(scenes));
                }
            }
        }

        private static void RestoreTarget(BuildTargetGroup group, BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return;
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                CatLog.Error("[IosPlayerBuild] 활성 플랫폼을 " + target + " 로 되돌리지 못했다. File > Build Profiles 에서 직접 되돌린다.");
            }
        }
    }
}
