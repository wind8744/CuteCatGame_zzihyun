using UnityEditor;
using CatGames.Core.Editor;

namespace CatGames.CatVillage.Editor
{
    /// <summary>iOS Xcode 프로젝트를 뽑는 메뉴. 절차는 공통 패키지의 IosPlayerBuild 가 맡고, 여기서는 이 게임의 씬만 정한다.</summary>
    public static class IosBuild
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        /// <summary>실제 아이폰에 올릴 Xcode 프로젝트. 서명 팀은 Xcode 에서 고른다.</summary>
        [MenuItem("CatGames/Build iOS (Device)")]
        public static void BuildDevice()
        {
            IosPlayerBuild.Build(iOSSdkVersion.DeviceSDK, IosPlayerBuild.DeviceOutput, Scenes());
        }

        /// <summary>iOS 시뮬레이터에서 돌릴 Xcode 프로젝트.</summary>
        [MenuItem("CatGames/Build iOS (Simulator)")]
        public static void BuildSimulator()
        {
            IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, IosPlayerBuild.SimulatorOutput, Scenes());
        }

        private static string[] Scenes()
        {
            return new[] { BootScenePath, TitleScenePath, GameScenePath };
        }
    }
}
