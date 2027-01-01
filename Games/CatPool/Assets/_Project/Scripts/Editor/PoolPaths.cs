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
        public const string CaromScene = ScenesFolder + "/Carom.unity";

        // 화면의 손가락만 듣는 액션 (키보드 없음)
        public const string UiActions = SettingsFolder + "/IA_UI.inputactions";

        // 수치, 당구대, 여는 그림, 손, 상대의 원본 글과 봇이 잰 도장 (게임에 실리지 않는다). 에셋은 여기서만 나온다.
        public const string DataSources = ScriptsFolder + "/Editor/Data";
        public const string Goals = DataSources + "/PoolGoals.txt";
        public const string Stamps = DataSources + "/PoolStamps.txt";
        public const string OneShotStamps = DataSources + "/OneShotStamps.txt";
        public const string DataFolder = ProjectRoot + "/Data";
        public const string PoolTuning = DataFolder + "/SO_PoolTuning_Main.asset";

        public const string Night = DataFolder + "/SO_Night_Main.asset";
        public const string OneShotShelf = DataFolder + "/SO_OneShotShelf_Main.asset";
        public const string PoolFeel = DataFolder + "/SO_PoolFeel_Main.asset";
        public const string PoolShapes = DataFolder + "/SO_PoolShapes_Main.asset";
        public const string TableArt = DataFolder + "/SO_TableArt_Main.asset";
        public const string CatLooks = DataFolder + "/SO_CatLooks_Main.asset";

        // 소리와 곡, 그 표 (Art/Pipeline/pool/sound/make_sounds.py 가 쓴다. 프로젝트 폴더에서 센 경로다)
        public const string AudioFolder = ProjectRoot + "/Audio";
        public const string SoundManifest = "../../Art/Pipeline/pool/sound/sounds.json";
        public const string SoundSet = DataFolder + "/SO_SoundSet_Main.asset";
        public const string SoundCues = DataFolder + "/SO_SoundCue_";

        // 공통 고양이 그림과, 조명을 받지 않는 그림의 재질
        public const string CatPoses = "Packages/com.catgames.cats/Runtime/PoseSets/SO_CatPoseSet_";
        public const string CatRunBacks = "Packages/com.catgames.cats/Runtime/PoseSets/SO_CatRunBackSet_";
        public const string CatActions = "Packages/com.catgames.cats/Runtime/PoseSets/SO_CatActionSet_";
        public const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        /// <summary>앱에 실리는 글꼴과 코드가 데리고 온 라이선스 전문. 크레딧의 뒷장들이다. 빠진 것은 LicenseTests 가 찾는다.</summary>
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

        // 플레이어를 빌드하면 바뀌는 설정 (KeptFiles)
        public const string RenderPipeline = SettingsFolder + "/UniversalRP.asset";
        public const string RenderPipelineGlobals = SettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset";

        /// <summary>실행 화면을 채우는 바탕색 한 장. ProjectSetup 이 만든다 (그림 스크립트의 것이 아니라 Art 에 두지 않는다).</summary>
        public const string LaunchPicture = SettingsFolder + "/SPR_App_Launch.png";

        // 그림의 표는 만드는 스크립트의 옆에 있다 (게임에 실리지 않는다)
        public const string ArtFolder = ProjectRoot + "/Art";
        public const string AtlasFolder = ArtFolder + "/Atlases";
        public const string ArtManifest = "../../Art/Pipeline/pool/PoolArt.json";

        /// <summary>앱 아이콘. 게임 안에서는 쓰지 않는다.</summary>
        public const string AppIcon = ArtFolder + "/App/SPR_App_Icon.png";

        /// <summary>그 언어의 로고. 지금 이름(GameName)으로 구운 것이다.</summary>
        public static string Logo(string code) => ArtFolder + "/Logo/SPR_Logo_" + (code == PoolStrings.KoreanCode ? "Ko" : "En") + ".png";

        public static string TableAsset(string name) => DataFolder + "/" + PoolDataKind.Tables + "/SO_PoolTable_" + name + ".asset";

        public static string RackAsset(string name) => DataFolder + "/" + PoolDataKind.Racks + "/SO_Rack_" + name + ".asset";

        public static string HandAsset(string name) => DataFolder + "/" + PoolDataKind.Hands + "/SO_Hand_" + name + ".asset";

        public static string OneShotAsset(string name) => DataFolder + "/" + PoolDataKind.OneShots + "/SO_OneShot_" + name + ".asset";

        public static string RivalAsset(string name) => DataFolder + "/" + PoolDataKind.Rivals + "/SO_Rival_" + name + ".asset";
    }
}
