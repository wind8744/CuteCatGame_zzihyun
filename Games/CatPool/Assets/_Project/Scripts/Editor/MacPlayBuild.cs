using UnityEditor;
using UnityEngine;
using CatGames.Core.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>맥에서 해 보는 앱을 만든다 (출시용이 아니다). 게임 전체를 아이폰 세로 비율의 창으로 연다.</summary>
    public static class MacPlayBuild
    {
        private const string OutputPath = "Builds/Mac/CatPool.app";

        // 단위가 픽셀이라 레티나 화면에서 폰의 크기(390×844 pt)가 되게 두 배로 준다
        private const int WindowWidth = 780;
        private const int WindowHeight = 1688;

        /// <summary>배치 모드에서 -buildTarget StandaloneOSX -executeMethod CatGames.CatPool.Editor.MacPlayBuild.Build 로 부른다.</summary>
        [MenuItem("CatGames/Build Mac (Play)")]
        public static void Build()
        {
            using (new KeptFiles(PoolPaths.RenderPipeline, PoolPaths.RenderPipelineGlobals, KeptFiles.UnityConnectSettings))
            {
                MacPlayerBuild.Build(OutputPath, ProjectSetup.GameScenes(), new Vector2Int(WindowWidth, WindowHeight));
            }
        }
    }
}
