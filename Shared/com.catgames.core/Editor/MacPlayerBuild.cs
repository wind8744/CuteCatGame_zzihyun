using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatGames.Core.Editor
{
    /// <summary>
    /// 맥에서 해 보는 앱을 만드는 절차의 게임을 모르는 부분 (출시용이 아니다). 게임의 메서드가 씬, 출력, 창의 크기를 넘겨 부른다.
    /// 배치 모드에서는 -buildTarget StandaloneOSX 를 붙인다 (Addressables 가 활성 플랫폼으로 묶인다).
    /// </summary>
    public static class MacPlayerBuild
    {
        /// <summary>
        /// scenes 를 그 순서로 담은 앱을 output 에 만든다. windowSize 는 창의 크기(픽셀)이고 이 빌드에만 준다: 프로젝트 설정에는 남기지 않는다.
        /// defines 는 이 빌드에만 더하는 기호다. 실패하면 InvalidOperationException, 씬이나 출력이 비면 아무것도 바꾸지 않고 ArgumentException.
        /// </summary>
        public static void Build(string output, string[] scenes, Vector2Int windowSize, params string[] defines)
        {
            IosPlayerBuild.Validate(output, scenes);
            int width = PlayerSettings.defaultScreenWidth;
            int height = PlayerSettings.defaultScreenHeight;
            FullScreenMode mode = PlayerSettings.fullScreenMode;
            bool isResizable = PlayerSettings.resizableWindow;
            try
            {
                PlayerSettings.defaultScreenWidth = windowSize.x;
                PlayerSettings.defaultScreenHeight = windowSize.y;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.resizableWindow = true;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneOSX,
                    targetGroup = BuildTargetGroup.Standalone,
                    extraScriptingDefines = defines,
                });
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("[MacPlayerBuild] 맥 빌드 실패: " + report.summary.result + ", 오류 " + report.summary.totalErrors + "개");
                }

                CatLog.Info("[MacPlayerBuild] " + output + " 완료, " + report.summary.totalTime);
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
