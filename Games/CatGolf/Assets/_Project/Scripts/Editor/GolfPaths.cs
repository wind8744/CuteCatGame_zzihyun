namespace CatGames.CatGolf.Editor
{
    /// <summary>빌더와 에디터 테스트가 함께 쓰는 경로와 에셋 이름.</summary>
    internal static class GolfPaths
    {
        public const string ProjectRoot = "Assets/_Project";
        public const string ScriptsFolder = ProjectRoot + "/Scripts";
        public const string DataFolder = ProjectRoot + "/Data";
        public const string ScenesFolder = ProjectRoot + "/Scenes";
        public const string SettingsFolder = ProjectRoot + "/Settings";

        // URP 2D 템플릿의 씬 (카메라 + Global Light 2D). 새 씬은 이것을 복사해 2D 조명 구성을 그대로 가져온다.
        public const string Renderer2D = SettingsFolder + "/Renderer2D.asset";
        public const string TemplateScene = SettingsFolder + "/Scenes/URP2DSceneTemplate.unity";
        public const string BootScene = ScenesFolder + "/Boot.unity";
        public const string TitleScene = ScenesFolder + "/Title.unity";
        public const string GameScene = ScenesFolder + "/Game.unity";
        public const string LocalizationFolder = ProjectRoot + "/Localization";

        // 화면의 손가락만 듣는 액션 (키보드 없음)
        public const string UiActions = SettingsFolder + "/IA_UI.inputactions";

        // 플레이어를 빌드하면 바뀌는 설정 (KeptFiles)
        public const string RenderPipeline = SettingsFolder + "/UniversalRP.asset";
        public const string RenderPipelineGlobals = SettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset";

        // 사람이 읽고 고치는 글. Unity 밖의 실행기(Tools/HoleRunner)도 같은 파일을 읽는다.
        public const string TextFolder = ScriptsFolder + "/Editor/Data";
        public const string HolesFolder = TextFolder + "/Holes";
        public const string HoleStamps = TextFolder + "/HoleStamps.txt";
        public const string ShotTuningText = TextFolder + "/ShotTuning.txt";

        public const string ShotTuning = DataFolder + "/SO_ShotTuning_Main.asset";
        public const string FeelSettings = DataFolder + "/SO_FeelSettings_Main.asset";
        public const string HoleAssetsFolder = DataFolder + "/Holes";
    }
}
