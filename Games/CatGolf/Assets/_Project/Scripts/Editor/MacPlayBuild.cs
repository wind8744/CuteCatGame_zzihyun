using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using CatGames.Core;

namespace CatGames.CatGolf.Editor
{
    /// <summary>맥에서 해 보는 앱을 만든다 (출시용이 아니다). 임시 판의 씬 하나를 아이폰 세로 비율의 창으로 연다.</summary>
    public static class MacPlayBuild
    {
        private const string OutputPath = "Builds/Mac/CatGolfProto.app";

        // 창은 이 빌드에만 준다. 프로젝트 설정에는 남기지 않는다. 단위가 픽셀이라 레티나 화면에서 폰의 크기(390×844 pt)가 되게 두 배로 준다.
        private const int WindowWidth = 780;
        private const int WindowHeight = 1688;

        /// <summary>배치 모드에서 -buildTarget StandaloneOSX -executeMethod CatGames.CatGolf.Editor.MacPlayBuild.Build 로 부른다.</summary>
        public static void Build()
        {
            int width = PlayerSettings.defaultScreenWidth;
            int height = PlayerSettings.defaultScreenHeight;
            FullScreenMode mode = PlayerSettings.fullScreenMode;
            bool isResizable = PlayerSettings.resizableWindow;
            try
            {
                PlayerSettings.defaultScreenWidth = WindowWidth;
                PlayerSettings.defaultScreenHeight = WindowHeight;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.resizableWindow = true;
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { GolfPaths.ProtoScene },
                    locationPathName = OutputPath,
                    target = BuildTarget.StandaloneOSX,
                    targetGroup = BuildTargetGroup.Standalone,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("맥 빌드가 실패했다: " + report.summary.result);
                CatLog.Info("[MacPlayBuild] " + OutputPath);
            }
            finally
            {
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.resizableWindow = isResizable;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
