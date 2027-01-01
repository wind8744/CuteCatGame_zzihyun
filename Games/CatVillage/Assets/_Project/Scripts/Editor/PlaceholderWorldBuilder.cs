using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// M6a 까지의 임시 월드를 코드로 만든다. 임시 타일 그림, 타일 에셋, 지역 프리팹, 데이터 에셋,
    /// 농사의 작물 타일·아이콘·아이템·작물 에셋을 만들고 Boot / Title / Game 씬의 내용을 채운다.
    /// 경제의 것은 출하 상자와 가게 좌판(타일, 지역 프리팹의 오브젝트), 아이템의 값, 재화의 상한, 오프라인 하루의 수치, 재화 표시와 가게 창이다.
    /// 주민의 것은 임시 그림 셋, 주민 정의와 호감도 수치, Game 씬의 주민 오브젝트와 대사 창이다 (고양이 정의는 공통 패키지의 것을 불러온다).
    /// 계절의 것은 계절의 길이와 날씨의 수치(SO_SeasonSettings_Main), 계절의 풀·나무 타일, 날씨의 그림과 떨어지는 무늬다.
    /// 의뢰와 목장의 것은 축사의 산출물(달걀, 우유)의 아이템과 아이콘, 의뢰 묶음(SO_Quest_Barn), 마을의 의뢰 게시판과 게시판 창이다 (PlaceholderRanch).
    /// 목장 지역(Ranch)과 농장의 막힌 길, 동물의 종과 자리(SO_Animal_*, SO_RanchSettings_Main), 동물과 하트의 그림, Game 씬의 목장 주인도 여기서 만든다.
    /// 요리의 것은 요리 여섯의 아이템과 아이콘, 레시피 여섯과 요리의 수치, 집의 화덕과 요리 창, 먹은 표시다 (PlaceholderCooking).
    /// 일꾼의 것은 일과 일당, 일꾼이 될 주민, 받는 상자의 상한, 채집 일꾼의 하루치의 수치다 (PlaceholderWork).
    /// 꾸미기의 것은 가구 여덟의 아이템·아이콘·타일, 가구의 레시피 넷과 꾸미기의 수치, 마을의 가구 진열대와 집의 작업대, 넓힌 집의 프리팹이다 (PlaceholderDecor).
    /// 애완동물의 것은 종 셋의 정의와 그림, 나타남과 친밀도의 수치, Game 씬의 애완동물 주인과 오브젝트 셋이다 (PlaceholderPets).
    /// 도감의 것은 분류(탭)마다의 칸의 표다 (SO_AlmanacSettings_Main. PlaceholderAlmanac).
    /// 소리의 것은 효과음의 들여오기와 소리 묶음(SO_AudioSet_Main)이다 (VillageAudioBuilder).
    /// 다시 실행하면 같은 경로의 에셋을 덮어쓴다. 씬이나 프리팹을 손으로 고치기 시작하면 이 빌더로 다시 만들지 않는다.
    /// </summary>
    public static class PlaceholderWorldBuilder
    {
        internal const string ProjectRoot = "Assets/_Project";
        internal const string DataFolder = ProjectRoot + "/Data";
        internal const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        internal const string DaySettingsAssetPath = DataFolder + "/SO_DaySettings_Main.asset";
        internal const string PlayerPrefabPath = GameplayPrefabsFolder + "/P_CatPlayer.prefab";

        private const string GameplayPrefabsFolder = ProjectRoot + "/Prefabs/Gameplay";
        private const string InputActionsPath = ProjectRoot + "/Settings/IA_Gameplay.inputactions";

        /// <summary>Game 씬의 UI 모듈이 쓰는 포인터 액션 에셋 (M11b S15). 손가락·마우스·펜만 있고 키보드가 없다.</summary>
        internal const string UiInputActionsPath = ProjectRoot + "/Settings/IA_Ui.inputactions";

        /// <summary>입력 에셋의 탭 액션. 접는 핫바의 "바깥 누름" 만 쓴다 (월드는 탭을 받지 않는다, M10d).</summary>
        internal const string TapActionPath = "Gameplay/Tap";

        // 조종 걸음과 동작 버튼의 액션 (M10d). 화면 조이스틱·동작 버튼, 키보드, 게임패드가 같은 액션에 묶인다.
        internal const string MoveActionPath = "Gameplay/Move";
        internal const string ActActionPath = "Gameplay/Act";

        // 하루의 수치 (Docs/CatVillage.md 의 가정). 빌더를 쓰는 동안은 에셋이 아니라 이 상수가 원본이다.
        // 빌더는 실행할 때마다 SO_DaySettings_Main 의 모든 필드를 이 값으로 다시 쓴다.
        // 일어나는 시각과 잠드는 시각은 주민의 일과 검증도 쓴다.
        internal const int WakeMinute = 360;
        internal const int BedtimeMinute = 1440;
        private const float SecondsPerGameMinute = 0.5f;
        internal const int ClockStepMinutes = 10;
        private const float SleepFadeSeconds = 0.6f;

        // 침대 안에서 자기 (M10h): 스스로 누운 고양이가 침대에 내려앉는 시간·처음 떠 있는 높이 (유닛)·덮개가 한 번 부푸는 몫, 깨어나 통 튀는 높이 (몸의 단위)·시간.
        // 내려앉기는 어두워지는 0.6 초와 함께 돈다 (잠의 길이를 늘리지 않는다).
        private const float BedSettleSeconds = 0.18f;
        private const float BedSettleDrop = 0.12f;
        private const float BedCoverPuff = 0.08f;
        private const float WakeHopHeight = 0.25f;
        private const float WakeHopSeconds = 0.26f;

        // 정산 판의 바탕 (M10h S4): 검은 막이 걷혀 밤의 방이 보이기까지, 판을 닫은 뒤 밤이 걷히기까지의 시간 (초).
        private const float NightRevealSeconds = 0.3f;
        private const float MorningSeconds = 0.4f;

        // 정산 때의 밤 (M10h S8c): 방에 곱하는 푸른색 (sRGB) 과 침대 곁의 달빛 (sRGB), 달빛이 다 비치는 반지름과 밤으로 다 번지는 반지름 (침대 칸의 가운데에서, 칸).
        private static readonly Color32 s_nightColor = new Color32(112, 130, 205, 255);
        private static readonly Color32 s_moonColor = new Color32(168, 182, 234, 255);
        private const float MoonInnerCells = 0.5f;
        private const float MoonOuterCells = 2.9f;
        private const int MinutesPerHour = 60;

        // 앱을 꺼 둔 동안 한꺼번에 넘기는 날의 상한. 일꾼의 받는 상자의 검증도 쓴다.
        internal const int MaxAwayDays = 3;

        // 앱을 꺼 둔 동안 하루가 넘어가는 데 걸리는 실제 시간 (초). 30분이다.
        // 깨어 있는 하루(9분)보다 길게 둔다: 잠깐 다른 앱을 보거나 통화하고 돌아왔을 때 하루가 넘어가 있지 않게 한다.
        private const int AwayDaySeconds = 1800;

        [MenuItem("CatGames/Setup/Rebuild Placeholder World (overwrites)")]
        public static void Build()
        {
            if (AssetDatabase.LoadMainAssetAtPath("Assets/TextMesh Pro/Resources/TMP Settings.asset") == null)
            {
                throw new InvalidOperationException(
                    "TMP 필수 리소스가 없다. 먼저 CatGames/Setup/Import TMP Essentials 를 실행한다.");
            }

            // 지도나 농사 표가 틀리면 에셋을 건드리기 전에 여기서 멈춘다.
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.Validate(specs);

            // 넓힌 집의 지도도 같은 검증을 지난다 (집의 자리에 넣은 네 지도로).
            PlaceholderRegions.RegionSpec expandedHome = PlaceholderRegions.CreateHomeExpandedSpec();
            PlaceholderRegions.Validate(PlaceholderRegions.CreateSpecsWithExpandedHome());
            PlaceholderFarming.Validate();

            // 공방의 표는 아이템 표와 축사·요리의 표를 읽는다. 넓히는 값이 그 단계의 수를 읽으므로 그보다 먼저 견준다.
            PlaceholderAtelier.Validate();

            // 밭을 넓히는 값의 수가 지도의 단계의 수와 맞아야 한다.
            PlaceholderExpansion.Validate(specs);

            // 새 게임의 첫 자리와 남은 작물은 지도의 걷는 칸과 흙, 작물 표를 읽는다.
            PlaceholderNewGame.Validate(specs);
            PlaceholderGuide.Validate();
            PlaceholderResidents.Validate(specs);
            PlaceholderSeasons.Validate();
            PlaceholderWilds.Validate(specs);
            PlaceholderRanch.Validate(specs);

            // 공방의 자리는 목장의 지도와 동물의 자리를 읽는다.
            PlaceholderAtelier.ValidateLayout(specs);
            PlaceholderCooking.Validate();
            PlaceholderWork.Validate(specs);

            // 아이템 표가 맞은 뒤에 가구의 표를 견준다.
            PlaceholderDecor.Validate(specs);
            PlaceholderPets.Validate(specs);
            PlaceholderAlmanac.Validate();

            // 축제의 표는 아이템·가구·주민의 표와 다른 빌더의 상수를 읽는다. 전부 맞은 뒤에 견준다.
            PlaceholderFestival.Validate(specs);

            // 지도의 카드는 지역마다 하나이고 도착 스폰이 그 지역에 있어야 한다.
            PlaceholderMap.Validate(specs);

            EnsureFolder(PlaceholderArt.TileSpritesFolder);
            EnsureFolder(PlaceholderArt.CatSpritesFolder);
            EnsureFolder(PlaceholderFarming.ItemIconsFolder);
            EnsureFolder(PlaceholderSeasons.WeatherSpritesFolder);
            EnsureFolder(PlaceholderWilds.SpritesFolder);
            EnsureFolder(PlaceholderRanch.SpritesFolder);
            EnsureFolder(PlaceholderPets.SpritesFolder);
            EnsureFolder(PlaceholderArt.TilesFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(PlaceholderRegions.EnvironmentPrefabsFolder);
            EnsureFolder(GameplayPrefabsFolder);

            // 프리팹을 조립할 빈 작업 씬.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            PlaceholderArt.TileSet tiles = PlaceholderArt.BuildTiles();
            PlaceholderFarming.FarmArt farmArt = PlaceholderFarming.BuildArt();
            PlaceholderResidents.BuildArt();
            PlaceholderSeasons.BuildArt();
            PlaceholderWilds.BuildArt();
            PlaceholderRanch.BuildArt();
            PlaceholderPets.BuildArt();
            PlaceholderStickPaw.BuildArt();
            PlaceholderTargetMark.BuildArt();
            PlaceholderPlayerCues.BuildArt();
            PlaceholderExpansion.BuildArt();
            PlaceholderAtelier.BuildArt();

            // 바깥 지역의 그림 층이 따르는 표. 임시 타일(계절·축제 포함)과 새 그림의 타일(Build Painted Art)이 모두 있은 뒤, 지역 프리팹보다 먼저 만든다.
            PaintedRegions.BuildTerrain(tiles);

            // 하루의 수치. 집의 침대 (자는 자리) 가 가리키므로 지역 프리팹보다 먼저 만든다. 다른 에셋을 가리키지 않는다.
            BuildDaySettings();

            var definitions = new List<RegionDefinition>();
            for (int i = 0; i < specs.Length; i++)
            {
                Region prefab = PlaceholderRegions.BuildRegionPrefab(specs[i], tiles);
                definitions.Add(BuildRegionDefinition(specs[i], prefab));
            }

            // 넓힌 집은 월드의 지역이 아니라 집의 정의가 가리키는 둘째 프리팹이다. 넓힐 수 없는 지역에는 예전 값이 남지 않게 매번 비운다.
            Region expandedHomePrefab = PlaceholderRegions.BuildRegionPrefab(expandedHome, tiles);
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].Id == PlaceholderRegions.HomeId)
                {
                    SetObject(definitions[i], "_expandedPrefab", expandedHomePrefab);
                }
                else
                {
                    ClearObject(definitions[i], "_expandedPrefab");
                }
            }

            // 지도의 카드 그림과 값 (이름 키, 칸, 도착 스폰). 씬의 지도 창이 이 값으로 카드를 놓는다.
            PlaceholderMap.BuildDataAssets(specs, definitions);

            BuildWorldDefinition(definitions);
            PlaceholderSeasons.BuildSettings();
            PlaceholderFarming.BuildDataAssets(farmArt);

            // 넓히기의 수치. 씬의 밭의 주인이 가리키므로 씬보다 먼저 만든다.
            PlaceholderExpansion.BuildDataAssets();

            // 새 게임의 시작은 지역과 작물을 가리킨다. 둘이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderNewGame.BuildDataAssets();

            // 안내의 목표 표. 다른 에셋을 가리키지 않는다. 씬보다 먼저 만든다.
            PlaceholderGuide.BuildDataAssets();

            // 물고기와 채집물의 정의는 아이템을 가리킨다. 주민의 선물 취향이 그 아이템을 읽으므로 주민보다 먼저 만든다.
            PlaceholderWilds.BuildDataAssets();

            // 동물과 애완동물의 자세 모음. 종의 에셋이 가리키므로 그보다 먼저 만든다. 그림은 Build Painted Art 가 들여온 것이다.
            PaintedCreatures.Build();

            // 의뢰와 동물의 종은 아이템을 가리킨다. 아이템이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderRanch.BuildDataAssets();

            // 공방의 설비는 아이템을 가리킨다. 아이템이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderAtelier.BuildDataAssets();

            // 레시피는 아이템을 가리킨다. 아이템이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderCooking.BuildDataAssets();

            // 주민 정의는 아이템과 지역 정의를 가리킨다. 둘이 만들어진 뒤에 만든다.
            PlaceholderResidents.BuildDataAssets();

            // 일꾼의 수치는 주민 정의와 낚시·채집의 표를 가리킨다. 둘이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderWork.BuildDataAssets();

            // 꾸미기의 수치는 아이템과 레시피의 타입을 가리킨다. 아이템이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderDecor.BuildDataAssets();

            // 애완동물의 종은 아이템을 가리킨다. 아이템이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderPets.BuildDataAssets();

            // 도감의 표는 아이템을 가리킨다. 아이템·주민·애완동물의 에셋이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderAlmanac.BuildDataAssets();

            // 축제의 설정은 아이템과 부스의 타일을 가리킨다. 둘이 만들어진 뒤, 씬보다 먼저 만든다.
            PlaceholderFestival.BuildDataAssets();
            // 새 고양이 그림의 자세 모음과 털 색 후보. 플레이어 프리팹과 씬의 주민이 가리키므로 그 둘보다 먼저 만든다.
            PaintedCats.Build();

            // 조작의 수치 (M10d). 플레이어 프리팹과 씬의 조이스틱·동작 버튼이 가리키므로 그 둘보다 먼저 만든다.
            PlaceholderScenes.BuildControlSettings();
            BuildPlayerPrefab();
            AssetDatabase.SaveAssets();

            // 화면 문구의 설정·Locale·표를 만들고 채운다. 씬은 표를 이름으로 가리키므로 씬 빌더보다 먼저 만든다.
            PlaceholderLocalization.EnsureSettings();
            PlaceholderStrings.Build();

            // 언어마다의 글꼴(영어 사본, Jua 동적 에셋)을 만들어 글꼴 표에 넣는다. 씬은 영어 사본을 굽고 Asset Table 이 실행 중에 바꾼다.
            PlaceholderFonts.EnsureFonts();
            PlaceholderLocalization.EnsureFontTable();

            // UI 키트의 틀 그림 (UiStyle.Current). 씬의 창·버튼·HUD 가 이 한 장을 가리키므로 씬보다 먼저 만든다.
            UiKit.Build(UiStyle.Current);
            UiKit.BuildActionIcons(UiStyle.Current);

            // 소리의 들여오기와 소리 묶음 (SO_AudioSet_Main). 산출물의 소리가 아이템을 가리키고 씬이 묶음을 가리키므로 그 사이에 만든다.
            VillageAudioBuilder.Build();

            // 씬을 열면 그 전에 불러온 에셋 참조가 무효가 되므로, 씬 빌더는 필요한 에셋을 경로로 다시 불러온다.
            PlaceholderScenes.BuildBootScene();
            PlaceholderScenes.BuildTitleScene();
            PlaceholderScenes.BuildGameScene();

            // 씬이 화풍 그림을 가리키게 된 뒤에 표·깃발·먹은 표시의 임시 그림을 지운다 (M10i).
            foreach (string retired in PaintedIcons.CreateRetiredFiles())
            {
                PlaceholderFarming.DeleteRetiredAsset(retired);
            }

            ProjectSetup.SyncGitKeepFiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 마지막에 연 씬을 Boot 로 돌려놓는다.
            EditorSceneManager.OpenScene(
                PlaceholderScenes.ScenesFolder + "/" + SceneNames.Boot + ".unity", OpenSceneMode.Single);
            Debug.Log("[PlaceholderWorldBuilder] done");
        }

        // ------------------------------------------------------------------ 데이터

        private static RegionDefinition BuildRegionDefinition(PlaceholderRegions.RegionSpec spec, Region prefab)
        {
            var definition = LoadOrCreateAsset<RegionDefinition>(DataFolder + "/SO_Region_" + spec.Id + ".asset");
            SetString(definition, "_id", spec.Id);
            SetString(definition, "_displayName", spec.Id);
            SetObject(definition, "_prefab", prefab);
            SetBool(definition, "_isIndoor", spec.IsIndoor);

            // 흙 칸은 지도가 원본이다. 지역이 떠 있지 않아도 어느 칸이 밭인지 이 목록으로 안다.
            SetVector2IntArray(definition, "_soilCells", PlaceholderRegions.FindSoilCells(spec));

            // 밭을 넓히면 흙이 되는 칸과 그 칸이 열리는 단계 (M11). 단계의 오름차순이다.
            var expansionCells = new List<Vector2Int>();
            var expansionLevels = new List<int>();
            PlaceholderRegions.FindExpansionSoil(spec, expansionCells, expansionLevels);
            SetVector2IntArray(definition, "_expansionSoilCells", expansionCells);
            SetIntArray(definition, "_expansionSoilLevels", expansionLevels.ToArray());
            SetVector2IntArray(definition, "_waterCells", PlaceholderRegions.FindWaterCells(spec));

            // 지도를 넓히기 전의 저장이 심어 둔 밭을 옮겨 읽는다 (M10b S4g).
            var movedFrom = new List<Vector2Int>();
            var movedTo = new List<Vector2Int>();
            PlaceholderRegions.FindMovedSoil(spec, movedFrom, movedTo);
            SetVector2IntArray(definition, "_movedSoilFrom", movedFrom);
            SetVector2IntArray(definition, "_movedSoilTo", movedTo);
            return definition;
        }

        private static void BuildWorldDefinition(List<RegionDefinition> definitions)
        {
            var world = LoadOrCreateAsset<WorldDefinition>(WorldAssetPath);
            SetObjectArray(world, "_regions", new List<Object>(definitions));
            SetObject(world, "_startRegion", FindDefinition(definitions, PlaceholderRegions.VillageId));
            SetString(world, "_startSpawnId", PlaceholderRegions.StartSpawnId);
            SetObject(world, "_homeRegion", FindDefinition(definitions, PlaceholderRegions.HomeId));
            SetString(world, "_wakeSpawnId", PlaceholderRegions.BedSideSpawnId);
        }

        private static RegionDefinition FindDefinition(List<RegionDefinition> definitions, string id)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].Id == id)
                {
                    return definitions[i];
                }
            }

            throw new InvalidOperationException("지역 정의가 없다: " + id);
        }

        private static void BuildDaySettings()
        {
            var settings = LoadOrCreateAsset<DaySettings>(DaySettingsAssetPath);
            SetInt(settings, "_wakeMinute", WakeMinute);
            SetInt(settings, "_bedtimeMinute", BedtimeMinute);
            SetFloat(settings, "_secondsPerGameMinute", SecondsPerGameMinute);
            SetInt(settings, "_clockStepMinutes", ClockStepMinutes);
            SetFloat(settings, "_sleepFadeSeconds", SleepFadeSeconds);
            SetFloat(settings, "_bedSettleSeconds", BedSettleSeconds);
            SetFloat(settings, "_bedSettleDrop", BedSettleDrop);
            SetFloat(settings, "_bedCoverPuff", BedCoverPuff);
            SetFloat(settings, "_wakeHopHeight", WakeHopHeight);
            SetFloat(settings, "_wakeHopSeconds", WakeHopSeconds);
            SetColor(settings, "_nightColor", s_nightColor);
            SetColor(settings, "_moonColor", s_moonColor);
            SetFloat(settings, "_moonInnerCells", MoonInnerCells);
            SetFloat(settings, "_moonOuterCells", MoonOuterCells);
            SetFloat(settings, "_nightRevealSeconds", NightRevealSeconds);
            SetFloat(settings, "_morningSeconds", MorningSeconds);
            SetInt(settings, "_awayDaySeconds", AwayDaySeconds);
            SetInt(settings, "_maxAwayDays", MaxAwayDays);
            SetGradient(settings, "_outdoorLight", CreateOutdoorLight());
            SetColor(settings, "_outdoorBackground", new Color32(74, 122, 84, 255));
            SetColor(settings, "_indoorLight", new Color(1.00f, 0.94f, 0.84f, 1f));
            SetColor(settings, "_indoorBackground", new Color(0.12f, 0.10f, 0.10f, 1f));
        }

        // 바깥 지역의 Global Light 2D 색. 왼쪽 끝이 일어나는 시각, 오른쪽 끝이 잠드는 시각이다.
        // 숫자는 선형 공간에서 스프라이트에 곱해지는 배수라서 0.34 는 화면에서 약 61 % 로 보인다.
        // 화면을 보지 않고 정한 출발값이다. 캡처를 보고 고칠 때는 에셋이 아니라 여기를 고치고 빌더를 다시 돌린다.
        private static Gradient CreateOutdoorLight()
        {
            var gradient = new Gradient();
            gradient.mode = GradientMode.Blend;
            gradient.SetKeys(
                new[]
                {
                    CreateLightKey(6, new Color(0.80f, 0.82f, 0.96f)),
                    CreateLightKey(8, new Color(1.00f, 1.00f, 1.00f)),
                    CreateLightKey(17, new Color(1.00f, 1.00f, 1.00f)),
                    CreateLightKey(19, new Color(1.00f, 0.78f, 0.62f)),
                    CreateLightKey(21, new Color(0.42f, 0.46f, 0.72f)),
                    CreateLightKey(24, new Color(0.34f, 0.37f, 0.62f)),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        // 색 키의 위치는 DaySettings.EvaluateOutdoorLight 가 읽는 방식과 같게 계산한다.
        private static GradientColorKey CreateLightKey(int hour, Color color)
        {
            return new GradientColorKey(color, Mathf.InverseLerp(WakeMinute, BedtimeMinute, hour * MinutesPerHour));
        }

        // ------------------------------------------------------------------ 플레이어 프리팹

        // 플레이어 고양이: 이동·입력·애니메이션 상태·털 색의 주인이 뿌리에, 그림은 자식 Sprite 에 있다 (PaintedCats.AddCatBody).
        private static void BuildPlayerPrefab()
        {
            var furs = LoadRequiredAsset<PlayerFurSettings>(PaintedCats.FurSettingsPath);
            var gameSettings = LoadRequiredAsset<GameSettings>(PlaceholderFarming.GameSettingsAssetPath);
            var controls = LoadRequiredAsset<ControlSettings>(PlaceholderScenes.ControlSettingsAssetPath);

            var root = new GameObject("P_CatPlayer");
            root.AddComponent<CatMover>();
            var controller = root.AddComponent<PlayerController>();
            CatStateDriver cat = PaintedCats.AddCatBody(root, furs.GetPoses(furs.IndexOf(furs.DefaultFurId)));
            var fur = root.AddComponent<PlayerFurController>();

            SetObject(controller, "_settings", gameSettings);
            SetObject(controller, "_moveAction", LoadActionReference(MoveActionPath));
            SetObject(controller, "_actAction", LoadActionReference(ActActionPath));
            SetObject(controller, "_controls", controls);
            SetObject(fur, "_settings", furs);
            SetObject(fur, "_player", cat.Animator);

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>IA_Gameplay 에서 그 경로의 액션 참조. 없으면 던진다.</summary>
        internal static InputActionReference LoadActionReference(string actionPath)
        {
            return LoadActionReference(InputActionsPath, actionPath);
        }

        /// <summary>그 입력 에셋에서 그 경로의 액션 참조. 없으면 던진다.</summary>
        internal static InputActionReference LoadActionReference(string assetPath, string actionPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is InputActionReference reference && reference.name == actionPath)
                {
                    return reference;
                }
            }

            throw new InvalidOperationException(assetPath + " 에 액션이 없다: " + actionPath);
        }
    }
}
