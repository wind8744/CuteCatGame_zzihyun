using CatGames.UI.Editor;

namespace CatGames.CatMakja.Editor
{
    /// <summary>빌더와 에디터 테스트가 함께 쓰는 경로와 에셋 이름.</summary>
    internal static class MakjaPaths
    {
        public const string ProjectRoot = "Assets/_Project";
        public const string DataFolder = ProjectRoot + "/Data";
        public const string ScenesFolder = ProjectRoot + "/Scenes";
        public const string SettingsFolder = ProjectRoot + "/Settings";

        // URP 2D 템플릿의 씬 (카메라 + Global Light 2D). 새 씬은 이것을 복사해 2D 조명 구성을 그대로 가져온다.
        public const string Renderer2D = SettingsFolder + "/Renderer2D.asset";
        public const string TemplateScene = SettingsFolder + "/Scenes/URP2DSceneTemplate.unity";
        public const string BootScene = ScenesFolder + "/Boot.unity";
        public const string TitleScene = ScenesFolder + "/Title.unity";
        public const string GameScene = ScenesFolder + "/Game.unity";
        public const string ProtoScene = ScenesFolder + "/ProtoMatch.unity";

        // UI 가 받는 포인터 액션 (Point, Click, ScrollWheel). 키보드 바인딩을 넣지 않는다 (SceneKit.CreateEventSystem).
        public const string UiActions = SettingsFolder + "/IA_UI.inputactions";

        // 시작값 글. Unity 밖의 묶음 실행이 읽는 것과 같은 형식이다 (SimConfigText).
        public const string StartValues = ProjectRoot + "/Scripts/Editor/Data/MakjaStartValues.ini";

        public const string SimTuning = DataFolder + "/SO_SimTuning_Main.asset";
        public const string ItemTuning = DataFolder + "/SO_ItemTuning_Main.asset";
        public const string AiTuning = DataFolder + "/SO_AiTuning_Main.asset";
        public const string FeelSettings = DataFolder + "/SO_FeelSettings_Main.asset";
        public const string Cup = DataFolder + "/SO_Cup_Main.asset";
        public const string HeroFurs = DataFolder + "/SO_HeroFurs_Main.asset";
        public const string Practice = DataFolder + "/SO_Practice_Main.asset";
        public const string HazardTuning = DataFolder + "/SO_HazardTuning_Main.asset";

        public const string ArtFolder = ProjectRoot + "/Art";
        public const string ArtManifest = ArtFolder + "/MakjaArt.json";
        public const string AppIcon = ArtFolder + "/App/SPR_App_Icon.png";
        public const string LaunchMark = ArtFolder + "/App/SPR_App_Launch.png";
        public const string AtlasFolder = ArtFolder + "/Atlases";
        public const string AudioFolder = ProjectRoot + "/Audio";
        public const string PrefabsFolder = ProjectRoot + "/Prefabs";
        public const string MatchCatPrefab = PrefabsFolder + "/P_MatchCat.prefab";
        public const string WordStickerPrefab = PrefabsFolder + "/P_WordSticker.prefab";
        public const string CatMove = DataFolder + "/SO_CatMove_Main.asset";
        public const string ItemFx = DataFolder + "/SO_ItemFx_Main.asset";
        public const string HazardFx = DataFolder + "/SO_HazardFx_Main.asset";
        public const string ImpactFx = DataFolder + "/SO_ImpactFx_Main.asset";
        public const string MatchMotion = DataFolder + "/SO_CatMotion_Match.asset";
        public const string AudioSet = DataFolder + "/SO_AudioSet_Main.asset";
        public const string CommentarySet = DataFolder + "/SO_CommentarySet_Main.asset";
        public const string MatchArt = DataFolder + "/SO_MatchArt_Main.asset";

        // URP 가 주는, 빛을 계산하지 않는 스프라이트 머티리얼 (판에 조명이 없다)
        public const string SpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        public const string CatMotion = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";

        public const string FontsFolder = ProjectRoot + "/Art/Fonts";
        public const string EnglishFont = FontsFolder + "/FNT_FredokaOne_SDF.asset";
        public const string EnglishFontSource = FontsFolder + "/FNT_FredokaOne.ttf";

        public const string LocalizationFolder = ProjectRoot + "/Localization";
        public const string LocalesFolder = LocalizationFolder + "/Locales";
        public const string TablesFolder = LocalizationFolder + "/Tables";
        public const string LocalizationSettings = LocalizationFolder + "/SO_LocalizationSettings_Main.asset";
        public const string LocalePrefix = LocalesFolder + "/Locale_";

        public const string CoursePrefix = DataFolder + "/SO_Course_";
        public const string CupRoundPrefix = DataFolder + "/SO_CupRound_";
        public const string League = DataFolder + "/SO_Cup_League.asset";
        public const string MatchMenu = DataFolder + "/SO_MatchMenu_Main.asset";
        public const string StickerAlbum = DataFolder + "/SO_StickerAlbum_Main.asset";
        public const string MutatorPrefix = DataFolder + "/SO_Mutator_";
        public const string MapPrefix = DataFolder + "/SO_Map_";
        public const string CatClassPrefix = DataFolder + "/SO_CatClass_";
        public const string PersonaPrefix = DataFolder + "/SO_Persona_";
        public const string AiLevelPrefix = DataFolder + "/SO_AiLevel_";
        public const string CatLookPrefix = DataFolder + "/SO_CatLook_";
        public const string CatVoicePrefix = DataFolder + "/SO_CatVoice_";
        public const string AssetExtension = ".asset";

        /// <summary>앱에 실리는 글꼴의 라이선스 전문. Liberation Sans 는 TextMesh Pro 의 기본 글꼴이라 쓰지 않아도 실린다.</summary>
        public static readonly string[] FontLicenses =
        {
            JuaFontBuilder.FontsFolder + "/FNT_Jua_OFL.txt", FontsFolder + "/FNT_FredokaOne_OFL.txt", "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt",
        };

        /// <summary>코스 여덟. 맵의 순서대로 A, B 다.</summary>
        public static readonly string[] Courses = { "AlleyA", "AlleyB", "RooftopA", "RooftopB", "MarketA", "MarketB", "LivingA", "LivingB" };

        /// <summary>연습의 골목. 경기의 코스가 아니라 위의 목록과 시작값 글에는 없다.</summary>
        public const string PracticeCourse = "Practice";

        public static string Locale(string code)
        {
            return LocalePrefix + code + AssetExtension;
        }

        public static string Course(string name)
        {
            return CoursePrefix + name + AssetExtension;
        }

        public static string CupRound(string name)
        {
            return CupRoundPrefix + name + AssetExtension;
        }

        public static string Mutator(string name)
        {
            return MutatorPrefix + name + AssetExtension;
        }

        public static string Map(string name)
        {
            return MapPrefix + name + AssetExtension;
        }

        public static string CatClass(string name)
        {
            return CatClassPrefix + name + AssetExtension;
        }

        public static string Persona(string name)
        {
            return PersonaPrefix + name + AssetExtension;
        }

        public static string CatVoice(string name)
        {
            return CatVoicePrefix + name + AssetExtension;
        }

        public static string CatLook(string name)
        {
            return CatLookPrefix + name + AssetExtension;
        }

        public static string AiLevel(string name)
        {
            return AiLevelPrefix + name + AssetExtension;
        }
    }
}
