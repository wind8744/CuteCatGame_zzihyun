using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using CatGames.Core;
using CatGames.Core.Editor;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 자동 대전 (M2 S5a) 을 돌릴 개발용 앱을 뽑는다: Development 빌드에 MAKJA_AUTODUEL 을 넣어 러너 (CatGames.CatMakja.AutoDuel) 가 실린다.
    /// 제품 이름과 번들 id 를 빌드 동안만 바꿔 실제 게임과 가른다: 맥 플레이어가 스스로 쓰는 폴더와 설정 파일 (~/Library 아래) 이 실제 게임의 것과 겹치지 않고,
    /// 시뮬레이터에 깐 앱도 실제 게임과 다른 앱이다. 게임의 저장은 러너가 결과 폴더로 따로 돌린다 (DuelEntry). 이 앱을 인자 없이 켜지 않는다.
    /// 출력 폴더는 환경 변수 CATMAKJA_BUILD_DIR (없으면 프로젝트의 Builds/AutoDuel) 이다.
    /// 배치 모드: `-executeMethod CatGames.CatMakja.Editor.AutoDuelBuild.BuildMac` (맥은 -buildTarget StandaloneOSX 와 함께).
    /// </summary>
    public static class AutoDuelBuild
    {
        /// <summary>러너의 어셈블리를 켜는 스크립트 정의. 이 빌드에만 들어가고 프로젝트 설정에 남지 않는다.</summary>
        public const string Define = "MAKJA_AUTODUEL";

        /// <summary>빌드 동안만 쓰는 제품 이름과 번들 id.</summary>
        public const string ProductName = "MakjaDuel";
        public const string BundleId = "com.catgames.catmakja.duel";

        private const string DirVariable = "CATMAKJA_BUILD_DIR";
        private const string DefaultDir = "Builds/AutoDuel";
        private const string MacApp = "MakjaDuel.app";
        private const string PlainApp = "MakjaPlain.app";
        private const string IosFolder = "iOS-Duel";
        private const int BytesPerMegabyte = 1024 * 1024;

        /// <summary>맥 플레이어 (Development). 러너가 실린다.</summary>
        [MenuItem("CatGames/Makja/Build Auto Duel (Mac)")]
        public static void BuildMac()
        {
            WithDuelName(() => BuildStandalone(MacApp, BuildOptions.Development, new[] { Define }));
        }

        /// <summary>
        /// 견줄 것: 같은 이름의 맥 플레이어를 Development 도 정의도 없이 뽑는다 (배포 빌드와 같은 선택). 켜려는 것이 아니다:
        /// 러너와 직접 UDP 의 입구가 산출물에 없는지 보는 데 쓴다.
        /// </summary>
        public static void BuildMacPlain()
        {
            WithDuelName(() => BuildStandalone(PlainApp, BuildOptions.None, null));
        }

        /// <summary>iOS 시뮬레이터의 Xcode 프로젝트 (Development). 러너와 골든 트레이스의 입구가 함께 실린다.</summary>
        [MenuItem("CatGames/Makja/Build Auto Duel (iOS Simulator)")]
        public static void BuildIosSimulator()
        {
            WithDuelName(() => IosPlayerBuild.Build(
                iOSSdkVersion.SimulatorSDK,
                Path.Combine(OutputDir(), IosFolder),
                ProjectSetup.GameScenes(),
                new[] { Define, GoldenTraceRunner.GoldenDefine },
                BuildOptions.Development));
        }

        private static string OutputDir()
        {
            string dir = Environment.GetEnvironmentVariable(DirVariable);
            return string.IsNullOrEmpty(dir) ? DefaultDir : dir;
        }

        private static void BuildStandalone(string app, BuildOptions buildOptions, string[] defines)
        {
            string output = Path.Combine(OutputDir(), app);
            var options = new BuildPlayerOptions
            {
                scenes = ProjectSetup.GameScenes(),
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = buildOptions,
                extraScriptingDefines = defines,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("[AutoDuelBuild] 맥 빌드가 실패했다: " + report.summary.result);
            CatLog.Info("[AutoDuelBuild] " + output + " " + (report.summary.totalSize / BytesPerMegabyte) + " MB");
        }

        // 제품 이름과 두 플랫폼의 번들 id 를 바꿔 놓고 빌드한 뒤 되돌린다 (프로젝트 설정에 흔적을 남기지 않는다)
        private static void WithDuelName(Action build)
        {
            string name = PlayerSettings.productName;
            string macId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
            string iosId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
            if (name == ProductName) throw new InvalidOperationException("제품 이름이 이미 자동 대전의 것이다. 지난 빌드가 되돌리지 못했다: ProjectSettings.asset 을 git 으로 되돌린 뒤 다시 한다.");
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            try
            {
                build();
            }
            finally
            {
                PlayerSettings.productName = name;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, macId);
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, iosId);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
