namespace CatGames.CatPool.Editor
{
    /// <summary>빌더와 에디터 테스트가 함께 쓰는 경로와 에셋 이름.</summary>
    internal static class PoolPaths
    {
        public const string ProjectRoot = "Assets/_Project";
        public const string ScriptsFolder = ProjectRoot + "/Scripts";
        public const string ScenesFolder = ProjectRoot + "/Scenes";
        public const string SettingsFolder = ProjectRoot + "/Settings";
        public const string LocalizationFolder = ProjectRoot + "/Localization";

        // URP 2D 템플릿의 씬 (카메라 + Global Light 2D). 새 씬은 이것을 복사해 2D 조명 구성을 그대로 가져온다.
        public const string TemplateScene = SettingsFolder + "/Scenes/URP2DSceneTemplate.unity";
        public const string Renderer2D = SettingsFolder + "/Renderer2D.asset";
        public const string BootScene = ScenesFolder + "/Boot.unity";
        public const string TitleScene = ScenesFolder + "/Title.unity";
        public const string GameScene = ScenesFolder + "/Game.unity";

        // 화면의 손가락만 듣는 액션 (키보드 없음)
        public const string UiActions = SettingsFolder + "/IA_UI.inputactions";

        // 플레이어를 빌드하면 바뀌는 설정 (KeptFiles)
        public const string RenderPipeline = SettingsFolder + "/UniversalRP.asset";
        public const string RenderPipelineGlobals = SettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset";

        // 그림의 표는 만드는 스크립트의 옆에 있다 (게임에 실리지 않는다)
        public const string ArtFolder = ProjectRoot + "/Art";
        public const string AtlasFolder = ArtFolder + "/Atlases";
        public const string ArtManifest = "../../Art/Pipeline/pool/PoolArt.json";
    }
}
