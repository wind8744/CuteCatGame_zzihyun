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
        public const string DailyHoles = TextFolder + "/DailyHoles.txt";
        public const string DailyStamps = TextFolder + "/DailyStamps.txt";
        public const string Rulebook = TextFolder + "/Rulebook.txt";
        public const string ShotTuningText = TextFolder + "/ShotTuning.txt";

        public const string ShotTuning = DataFolder + "/SO_ShotTuning_Main.asset";
        public const string FeelSettings = DataFolder + "/SO_FeelSettings_Main.asset";
        public const string HoleAssetsFolder = DataFolder + "/Holes";
        public const string PlayArt = DataFolder + "/SO_PlayArt_Main.asset";
        public const string GimmickArt = DataFolder + "/SO_GimmickArt_Main.asset";
        public const string DailySet = DataFolder + "/SO_DailySet_Main.asset";
        public const string SoundSet = DataFolder + "/SO_SoundSet_Main.asset";
        /// <summary>
        /// 앱에 실리는 제3자의 것의 라이선스 전문. 크레딧에서 읽을 수 있다. 패키지의 고지는 플레이어에 들어가는 코드가 있는 패키지의 것이다.
        /// Liberation Sans 는 TextMesh Pro 의 기본 글꼴이라 쓰지 않아도 실린다.
        /// </summary>
        public static readonly string[] Licenses =
        {
            "Packages/com.catgames.ui/Runtime/Fonts/FNT_Jua_OFL.txt",
            "Packages/com.catgames.ui/Runtime/Fonts/FNT_FredokaOne_OFL.txt",
            "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt",
            "Packages/com.unity.nuget.newtonsoft-json/Third Party Notices.md",
            "Packages/com.unity.localization/Third Party Notices.md",
            "Packages/com.unity.render-pipelines.universal/Third Party Notices.md",
            "Packages/com.unity.render-pipelines.core/THIRD PARTY NOTICES.md",
            "Packages/com.unity.2d.common/Third Party Notices.md",
            "Packages/com.unity.2d.animation/Third Party Notices.md",
            "Packages/com.unity.2d.spriteshape/Third Party Notices.md",
            "Packages/com.unity.2d.tilemap/Third Party Notices.md",
            "Packages/com.unity.2d.tilemap.extras/Third Party Notices.md",
        };

        public const string TrailMaterial = DataFolder + "/MAT_TrailChalk.mat";
        public const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // 그림과 소리. 표는 만드는 스크립트의 옆에 있다 (게임에 실리지 않는다).
        public const string ArtFolder = ProjectRoot + "/Art";
        public const string AtlasFolder = ArtFolder + "/Atlases";

        // 게임 안에서 그리지 않는 앱의 그림. 만드는 것은 Art/Pipeline/golf 의 golf_app.py 다.
        public const string AppFolder = ArtFolder + "/App";
        public const string AppIcon = AppFolder + "/SPR_App_Icon.png";
        public const string LaunchMark = AppFolder + "/SPR_App_Launch.png";
        public const string AudioFolder = ProjectRoot + "/Audio";
        public const string ArtManifest = "../../Art/Pipeline/golf/GolfArt.json";
        public const string SoundManifest = "../../Art/Pipeline/golf/sound/sounds.json";

        /// <summary>그 홀의 구운 바닥 그림.</summary>
        public static string HolePicture(int number)
        {
            return ArtFolder + "/Holes/SPR_Hole_" + number.ToString("00") + ".png";
        }

        /// <summary>내 고양이의 털 하나에 딸린 그림의 에셋.</summary>
        public static string HeroLook(string fur)
        {
            return DataFolder + "/SO_HeroLook_" + fur + ".asset";
        }

        /// <summary>타이틀의 로고 (임시: B 안). code 는 언어의 코드다.</summary>
        public static string Logo(string code)
        {
            return ArtFolder + "/UI/Logo/SPR_Logo_" + char.ToUpperInvariant(code[0]) + code.Substring(1) + ".png";
        }
    }
}
