using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 키보드 시험용 macOS 앱을 뽑는다. 사용자가 아이폰 없이 키보드 손맛을 보는 길이다 (M10d 체크리스트 A 절).
    /// 번들 id 와 제품 이름을 바꿔 저장 폴더를 이 맥의 실제 저장(에디터의 <c>CatGames/Cat Village</c>)과 가른다.
    /// </summary>
    /// <remarks>
    /// 맥 플레이어의 저장 폴더는 <c>~/Library/Application Support/&lt;번들 id&gt;</c> 였다 (6000.6 실측:
    /// <c>com.catgames.catvillage.keytest/Save/save.json</c>). 그래서 번들 id 가 주인이고, 제품 이름은 앱·로그 이름을 가르는 둘째 울타리다.
    /// 둘 다 Build Profile 덮어쓰기가 아니라 빌드 동안만 PlayerSettings 를 바꿨다가 되돌린다. 프로필은 커밋할 에셋이 하나 늘고,
    /// 활성 프로필이 남으면 에디터 Play 의 제품 이름(곧 실제 저장 경로)까지 따라 바뀔 수 있다.
    /// 빌드 뒤 ProjectSettings 는 그대로이고 URP 설정 두 파일만 바뀐다. 그것은 git 으로 되돌린다 (ios-sim-check 스킬).
    /// </remarks>
    public static class MacKeyTestBuild
    {
        // 앱과 Player.log 폴더 이름. 실제 게임의 "Cat Village" 와 겹치면 안 된다.
        private const string ProductName = "Cat Village KeyTest";

        // 저장 폴더 이름이 된다. 실제 게임(iOS 의 com.catgames.catvillage)과 겹치면 안 된다.
        private const string BundleId = "com.catgames.catvillage.keytest";
        private const string Output = "Builds/macOS-KeyTest/" + ProductName + ".app";
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        // CatLog 는 개발 빌드에서만 Player.log 에 남는다. 앱이 이상할 때 이 변수를 1 로 두고 다시 뽑아 로그를 본다.
        private const string DevelopmentEnvVar = "CATGAMES_DEV_BUILD";

        /// <summary>키보드 시험용 .app 을 <c>Builds/macOS-KeyTest/</c> 에 만든다. 서명하지 않는다.</summary>
        [MenuItem("CatGames/Build macOS (Key test)")]
        public static void BuildKeyTest()
        {
            string previousName = PlayerSettings.productName;
            string previousId = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone);
            BuildTarget previousTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            if (previousName == ProductName)
            {
                throw new InvalidOperationException("제품 이름이 이미 KeyTest 다. 지난 빌드가 되돌리지 못한 것이다. ProjectSettings.asset 을 git 으로 되돌린 뒤 다시 한다.");
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, BundleId);
            try
            {
                // Addressables(현지화 표와 글꼴)는 활성 플랫폼으로 묶인다. 맥으로 바꾼 뒤 빌드해야 맞는 번들이 실린다 (iOS 실측과 같은 까닭).
                if (previousTarget != BuildTarget.StandaloneOSX)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { BootScenePath, TitleScenePath, GameScenePath },
                    locationPathName = Output,
                    target = BuildTarget.StandaloneOSX,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = Environment.GetEnvironmentVariable(DevelopmentEnvVar) == "1" ? BuildOptions.Development : BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"macOS 빌드 실패: {report.summary.result}, 오류 {report.summary.totalErrors}개");
                }

                Debug.Log($"[MacKeyTestBuild] {Output} 완료, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}");
            }
            finally
            {
                PlayerSettings.productName = previousName;
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, previousId);
                // 빌드가 막 끝난 같은 호출 안에서는 전환이 거절될 수 있다 (IosBuild 와 같음). 그때는 다음 틱에 다시 한다.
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
                Debug.LogError($"[MacKeyTestBuild] 활성 플랫폼을 {target} 로 되돌리지 못했다. File > Build Profiles 에서 직접 되돌린다.");
            }
        }
    }
}
