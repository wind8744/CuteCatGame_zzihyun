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

        // 사람이 읽고 고치는 글. Unity 밖의 실행기(Tools/HoleRunner)도 같은 파일을 읽는다.
        public const string TextFolder = ScriptsFolder + "/Editor/Data";
        public const string HolesFolder = TextFolder + "/Holes";
        public const string ShotTuningText = TextFolder + "/ShotTuning.txt";

        public const string ShotTuning = DataFolder + "/SO_ShotTuning_Main.asset";
        public const string FeelSettings = DataFolder + "/SO_FeelSettings_Main.asset";

        // 임시 판 (S1b). 정식 씬과 홀 에셋이 들어오면 지운다. 빌드 목록에는 넣지 않는다.
        public const string ProtoScene = ScenesFolder + "/ProtoHole.unity";
        public const string ProtoHoles = DataFolder + "/SO_ProtoHoles_Main.asset";
    }
}
