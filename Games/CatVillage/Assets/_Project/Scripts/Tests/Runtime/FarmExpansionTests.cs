using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭의 단계를 Game 씬에서 검증한다 (M11 S2): 버전 1 의 저장이 단계 0 으로 읽히고 기록이 줄지 않는가, 버전 2 의 단계 복원과 고쳐 읽기,
    /// 잠긴 칸에는 밭일이 없고 넓히면 생기는가, 단계가 저장을 건너 남는가. 화면(표지판·사는 길·덮개)은 아직 없어 넓히기는 Farm.Expand 를 직접 부른다.
    /// 전부 [정지] 다. 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class FarmExpansionTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string FarmSectionId = "farm";
        private const string CorruptSuffix = ".corrupt-";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipCropId = "Catnip";
        private const string TilledTileName = "TILE_SoilTilled";
        private const string WateredTileName = "TILE_SoilWatered";
        private const string RefreshOfferMethodName = "RefreshOffer";
        private const string FocusFieldName = "_focus";

        // 섹션 "farm" 버전 1 의 골든 문자열 (FarmSaveLoadTests 의 상수와 글자까지 같다). 고치지 않는다.
        private const string GoldenFarmText = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2}";

        // 위 골든을 읽은 밭을 지금 빌드가 다시 쓴 글자: 흙이 옮겨 간 자리 (M10b S4g) 에 끝의 단계 0 이 붙는다 (버전 2).
        private const string GoldenFarmTextRewritten = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":5,\"_cellY\":10,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":6,\"_cellY\":10,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":16,\"_cellY\":4,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2,\"_level\":0}";

        private const int GoldenPlotCount = 3;
        private const int GoldenHarvestedToday = 2;

        // 밭의 끝 단계와 단계마다의 흙 칸의 수 (모든 지역).
        private const int MaxLevel = 2;
        private const int BaseSoilCount = 26;
        private const int FullSoilCount = 48;

        // 예전 지도 (M10b S4g 이전) 의 Farm 흙의 칸 수와, 그 칸이 지금 지도로 옮겨 간 거리.
        private const int PreviousFarmSoilCount = 18;
        private const int MovedByX = 2;
        private const int MovedByY = 3;

        // 끝 단계를 넘는 저장된 단계.
        private const int LevelAboveMax = 9;

        private const int NothingHarvested = 0;
        private const int NoGrowthDays = 0;
        private const int OneGrowthDay = 1;
        private const int DryFlag = 0;
        private const float WorldTolerance = 0.001f;

        // 처음부터 열린 흙 (x 5–10, y 10–12), 1 단계에 열리는 흙 (x 11–14, y 10–12), 2 단계에 열리는 흙 (x 5–14, y 9).
        private static readonly RectInt s_baseSoil = new RectInt(5, 10, 6, 3);
        private static readonly RectInt s_firstSoil = new RectInt(11, 10, 4, 3);
        private static readonly RectInt s_secondSoil = new RectInt(5, 9, 10, 1);

        // Village 의 흙 (x 16–19, y 4–5). 넓어지지 않는다.
        private static readonly RectInt s_villageSoil = new RectInt(16, 4, 4, 2);

        // 예전 지도의 Farm 흙 (x 3–8, y 7–9). (5..8, 9) 네 칸은 지금 2 단계에 열리는 칸과 겹친다.
        private static readonly RectInt s_previousSoil = new RectInt(3, 7, 6, 3);

        private readonly Vector2Int _baseCell = new Vector2Int(5, 10);
        private readonly Vector2Int _firstCell = new Vector2Int(11, 12);
        private readonly Vector2Int _secondCell = new Vector2Int(5, 9);

        // 잠긴 칸을 보는 자리: 1 단계의 칸 (11, 12) 의 위, 2 단계의 칸 (5, 9) 의 왼쪽.
        private readonly Vector2Int _aboveFirstCell = new Vector2Int(11, 13);
        private readonly Vector2Int _besideSecondCell = new Vector2Int(4, 9);

        // ---- 버전 1 의 저장 ----

        [UnityTest]
        public IEnumerator Relaunch_LegacyGoldenFarm_ReadsLevelZeroAndKeepsEveryPlot()
        {
            yield return LoadLegacyFarm(GoldenFarmText);

            Assert.AreEqual(0, Farm.Level, "버전 1 의 저장이 넓힌 밭으로 읽혔다");
            Assert.AreEqual(MaxLevel, Farm.MaxLevel);
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "버전 1 의 밭 기록이 줄었다");
            Assert.AreEqual(GoldenHarvestedToday, Farm.HarvestedToday);
            Assert.AreEqual(CatnipCropId, PlotAt(FarmRegionId, new Vector2Int(5, 10)).CropId);
            Assert.IsTrue(PlotAt(FarmRegionId, new Vector2Int(6, 10)).HasCrop);
            Assert.IsFalse(PlotAt(VillageRegionId, new Vector2Int(16, 4)).HasCrop);

            // 다시 쓰면 버전 2 다: 기록은 그대로고 끝에 단계 0 이 붙는다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenFarmTextRewritten, ReadSavedSection(FarmSectionId));

            // 그 파일을 다시 읽어도 같다.
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(0, Farm.Level);
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator Relaunch_LegacyFarmFullOnPreviousMap_MovesEveryPlotAndStaysAtLevelZero()
        {
            // 예전 지도의 밭 18 칸이 가득 찬 저장. (5..8, 9) 의 네 칸은 지금 2 단계에 열리는 칸이기도 하다.
            var plots = new List<string>();
            foreach (Vector2Int cell in CellsOf(s_previousSoil))
            {
                plots.Add(PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, CatnipCropId, OneGrowthDay, DryFlag));
            }

            yield return LoadLegacyFarm(PlayModeTestHelpers.LegacyFarmJson(NothingHarvested, plots.ToArray()));

            // 버전 1 의 빌드에는 넓히기가 없었다. 그 칸의 기록은 예전 지도의 것이라 옮겨 읽고, 밭은 공짜로 넓어지지 않는다.
            Assert.AreEqual(0, Farm.Level, "예전 지도의 기록이 밭을 넓혔다");
            Assert.AreEqual(PreviousFarmSoilCount, Farm.PlotCount, "예전 지도의 기록이 줄었다");
            foreach (Vector2Int cell in CellsOf(s_previousSoil))
            {
                var moved = new Vector2Int(cell.x + MovedByX, cell.y + MovedByY);
                Assert.AreEqual(CatnipCropId, PlotAt(FarmRegionId, moved).CropId, "옮겨 간 칸의 작물: " + moved);
            }

            foreach (Vector2Int cell in CellsOf(s_secondSoil))
            {
                Assert.IsFalse(Farm.TryGetPlot(FarmRegionId, cell, out _), "잠긴 칸에 기록이 남았다: " + cell);
            }
        }

        [UnityTest]
        public IEnumerator Relaunch_LegacyFarmFullOnCurrentMap_KeepsAllTwentySix()
        {
            // M10d 의 빌드로 밭 26 칸을 전부 갈아 둔 저장.
            var plots = new List<string>();
            AddTilled(plots, FarmRegionId, s_baseSoil);
            AddTilled(plots, VillageRegionId, s_villageSoil);

            yield return LoadLegacyFarm(PlayModeTestHelpers.LegacyFarmJson(NothingHarvested, plots.ToArray()));

            Assert.AreEqual(0, Farm.Level);
            Assert.AreEqual(BaseSoilCount, Farm.PlotCount, "버전 1 의 밭 기록이 줄었다");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _baseCell));
        }

        // ---- 버전 2 의 단계 ----

        [UnityTest]
        public IEnumerator Relaunch_LevelOneSave_RestoresLevelAndExpandedPlots()
        {
            string farm = PlayModeTestHelpers.FarmLevelJson(
                1,
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _baseCell.x, _baseCell.y, CatnipCropId, OneGrowthDay, DryFlag),
                PlayModeTestHelpers.PlotJson(FarmRegionId, _firstCell.x, _firstCell.y, string.Empty, NoGrowthDays, DryFlag));

            yield return LoadFarm(farm);

            Assert.AreEqual(1, Farm.Level);
            Assert.AreEqual(2, Farm.PlotCount);
            Assert.IsFalse(PlotAt(FarmRegionId, _firstCell).HasCrop);
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _firstCell), "넓힌 칸의 갈린 흙이 그려지지 않았다");

            // 2 단계의 칸은 아직 잠겨 있다.
            Assert.AreEqual(FarmAction.None, Farm.GetAction(_secondCell), "저장된 단계보다 높은 칸이 열렸다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(farm, ReadSavedSection(FarmSectionId), "읽은 것을 다시 쓰면 같은 글자다");
        }

        [UnityTest]
        public IEnumerator Relaunch_FullyExpandedFarm_KeepsAllFortyEight()
        {
            var plots = new List<string>();
            AddTilled(plots, FarmRegionId, s_baseSoil);
            AddTilled(plots, FarmRegionId, s_firstSoil);
            AddTilled(plots, FarmRegionId, s_secondSoil);
            AddTilled(plots, VillageRegionId, s_villageSoil);

            yield return LoadFarm(PlayModeTestHelpers.FarmLevelJson(MaxLevel, NothingHarvested, plots.ToArray()));

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.AreEqual(FullSoilCount, Farm.PlotCount, "넓힌 밭의 기록이 줄었다");
            Assert.AreEqual(FullSoilCount, Farm.DryPlotCount, "마른 칸의 수가 넓힌 칸을 세지 않는다");
            Assert.IsFalse(Farm.Expand(), "끝 단계에서 또 넓어졌다");
        }

        [UnityTest]
        public IEnumerator Relaunch_PlotAboveSavedLevel_RaisesLevelAndKeepsThePlot()
        {
            // 단계는 0 으로 적혔는데 2 단계에 열리는 칸에 작물이 있다 (손댄 저장이나 뒤에 옮긴 지도).
            string farm = PlayModeTestHelpers.FarmLevelJson(
                0,
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _baseCell.x, _baseCell.y, string.Empty, NoGrowthDays, DryFlag),
                PlayModeTestHelpers.PlotJson(FarmRegionId, _secondCell.x, _secondCell.y, CatnipCropId, OneGrowthDay, DryFlag));

            // 기록을 버리지 않고 그 칸까지 넓힌 것으로 읽는다. 경고 한 줄을 남긴다.
            LogAssert.Expect(LogType.Warning, new Regex("LevelAdjusted"));
            yield return LoadFarm(farm);

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.AreEqual(2, Farm.PlotCount, "저장된 단계보다 높은 칸의 기록을 버렸다");
            Assert.AreEqual(CatnipCropId, PlotAt(FarmRegionId, _secondCell).CropId);
            Assert.AreNotEqual(FarmAction.None, Farm.GetAction(_firstCell), "사이의 단계의 칸이 열리지 않았다");
        }

        [UnityTest]
        public IEnumerator Relaunch_LevelAboveMax_ClampsToMax()
        {
            string farm = PlayModeTestHelpers.FarmLevelJson(
                LevelAboveMax,
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _secondCell.x, _secondCell.y, string.Empty, NoGrowthDays, DryFlag));

            LogAssert.Expect(LogType.Warning, new Regex("LevelAdjusted"));
            yield return LoadFarm(farm);

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.AreEqual(1, Farm.PlotCount);

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            StringAssert.EndsWith("\"_level\":2}", ReadSavedSection(FarmSectionId), "자른 단계가 저장되지 않았다");
        }

        [UnityTest]
        public IEnumerator Relaunch_NegativeLevel_KeepsEmptyFarmAndPreservesFile()
        {
            string farm = PlayModeTestHelpers.FarmLevelJson(
                -1,
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _baseCell.x, _baseCell.y, string.Empty, NoGrowthDays, DryFlag));

            // 밭의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadFarm(farm);

            Assert.AreEqual(0, Farm.PlotCount, "던진 복원의 기록이 밭에 남았다");
            Assert.AreEqual(0, Farm.Level);
            AssertClock(SeededDay, SeededMinute);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(path);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = path + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        // ---- 잠긴 칸과 넓히기 ----

        [UnityTest]
        public IEnumerator LockedCells_AtLevelZero_OfferNoFarmWork()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmJson(NothingHarvested));
            Assert.AreEqual(0, Farm.Level, "전제: 넓히지 않은 밭");

            // 잠긴 칸은 걷는 풀밭이다. 빈손에도 씨앗에도 밭일이 없다.
            foreach (Vector2Int cell in LockedCells())
            {
                Assert.AreEqual(FarmAction.None, Farm.GetAction(cell), "잠긴 칸에 밭일이 있다: " + cell);
                Assert.IsFalse(Farm.CanUseAt(cell), "잠긴 칸에 밭일이 있다: " + cell);
                Assert.IsFalse(Farm.UseAt(cell), "잠긴 칸이 갈렸다: " + cell);
            }

            // 동작 버튼도 잠긴 칸을 보고 갈기를 제안하지 않는다.
            StandFacing(_aboveFirstCell, Vector2Int.down);
            yield return null;
            AssertNoFarmOffer("1 단계의 칸 앞");
            StandFacing(_besideSecondCell, Vector2Int.right);
            yield return null;
            AssertNoFarmOffer("2 단계의 칸 앞");

            // 처음부터 열린 흙은 그대로 갈린다.
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(_baseCell));

            SelectItem(CatnipSeedsItemId);
            Assert.AreEqual(FarmAction.None, Farm.GetAction(_firstCell), "씨앗을 들었더니 잠긴 칸에 밭일이 생겼다");
            yield return null;
            AssertNoFarmOffer("씨앗을 들고 2 단계의 칸 앞");
            Assert.AreEqual(0, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator Expand_OpensEachStageInOrder()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmJson(NothingHarvested));

            Assert.IsTrue(Farm.Expand(), "넓히지 못했다");
            Assert.AreEqual(1, Farm.Level);
            Assert.AreEqual(0, Farm.PlotCount, "넓히는 것만으로 기록이 생겼다");
            foreach (Vector2Int cell in CellsOf(s_firstSoil))
            {
                Assert.AreEqual(FarmAction.Till, Farm.GetAction(cell), "1 단계의 칸이 열리지 않았다: " + cell);
            }

            foreach (Vector2Int cell in CellsOf(s_secondSoil))
            {
                Assert.AreEqual(FarmAction.None, Farm.GetAction(cell), "1 단계에서 2 단계의 칸이 열렸다: " + cell);
            }

            Assert.IsTrue(Farm.Expand(), "두 번째로 넓히지 못했다");
            Assert.AreEqual(MaxLevel, Farm.Level);
            foreach (Vector2Int cell in CellsOf(s_secondSoil))
            {
                Assert.AreEqual(FarmAction.Till, Farm.GetAction(cell), "2 단계의 칸이 열리지 않았다: " + cell);
            }

            Assert.IsFalse(Farm.Expand(), "끝 단계에서 또 넓어졌다");
            Assert.AreEqual(MaxLevel, Farm.Level);
        }

        [UnityTest]
        public IEnumerator Act_OnExpandedCell_TillsPlantsAndWaters()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmJson(NothingHarvested));
            StandFacing(_aboveFirstCell, Vector2Int.down);
            yield return null;
            AssertNoFarmOffer("전제: 넓히기 전");

            Assert.IsTrue(Farm.Expand());
            yield return null;

            // 넓힌 그 자리에서 동작 버튼이 갈기를 제안한다 (지역을 다시 띄우지 않아도).
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "넓힌 칸은 갈기");
            Assert.AreEqual(_firstCell, Player.Offer.Cell);
            Assert.IsTrue(Player.Act(), "갈지 못했다");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _firstCell));

            SelectItem(CatnipSeedsItemId);
            yield return null;
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "넓힌 칸에 심기");
            Assert.IsTrue(Player.Act(), "심지 못했다");
            yield return null;
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "넓힌 칸에 물");

            // 일꾼과 비의 물도 넓힌 칸을 센다.
            Assert.AreEqual(1, Farm.DryPlotCount);
            Assert.AreEqual(1, Farm.WaterAll());
            Assert.AreEqual(0, Farm.DryPlotCount);
            Assert.IsTrue(PlotAt(FarmRegionId, _firstCell).IsWatered);
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _firstCell));
        }

        [UnityTest]
        public IEnumerator Expand_ThenSaveAndRelaunch_KeepsLevelAndPlots()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmJson(NothingHarvested));
            Assert.IsTrue(Farm.Expand());

            // 기록이 하나도 없어도 단계는 저장에 실린다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.FarmLevelJson(1, NothingHarvested), ReadSavedSection(FarmSectionId));

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(1, Farm.Level, "넓힌 단계가 저장을 건너 남지 않았다");
            Assert.IsTrue(Farm.UseAt(_firstCell), "다시 켠 뒤 넓힌 칸이 갈리지 않았다");
            Assert.IsTrue(Farm.Expand());
            Assert.IsTrue(Farm.UseAt(_secondCell), "2 단계의 칸이 갈리지 않았다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.AreEqual(2, Farm.PlotCount, "넓힌 칸의 기록이 저장을 건너 남지 않았다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, _firstCell, out _));
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, _secondCell, out _));
        }

        [UnityTest]
        public IEnumerator CameraFocus_FollowsTheOpenSoil()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmJson(NothingHarvested));
            CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow, "게임 씬에 CameraFollow 가 없다");

            // 카메라가 치우쳐 보여 주는 사각형은 지금 열린 흙이다. 넓히면 그 자리에서 함께 넓어진다.
            AssertFocus(follow, new RectInt(5, 10, 6, 3), "넓히기 전");
            Assert.IsTrue(Farm.Expand());
            AssertFocus(follow, new RectInt(5, 10, 10, 3), "1 단계");
            Assert.IsTrue(Farm.Expand());
            AssertFocus(follow, new RectInt(5, 9, 10, 4), "2 단계");

            // 다시 켜도 저장된 단계의 흙을 본다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);
            follow = Object.FindAnyObjectByType<CameraFollow>();
            AssertFocus(follow, new RectInt(5, 9, 10, 4), "다시 켠 뒤");
        }

        [UnityTest]
        public IEnumerator Offer_OnFullyExpandedFarm_DoesNotAllocate()
        {
            yield return LoadFarm(PlayModeTestHelpers.FarmLevelJson(
                MaxLevel,
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _baseCell.x, _baseCell.y, string.Empty, NoGrowthDays, DryFlag)));
            StandFacing(_besideSecondCell, Vector2Int.right);
            yield return null;
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "전제: 넓힌 칸의 맨흙을 보고 있다");
            Assert.AreEqual(_secondCell, Player.Offer.Cell, "전제: 넓힌 칸을 보고 있다");

            // 동작 버튼의 제안은 프레임마다 후보 칸마다 흙인지 묻는다. 단계를 알게 된 뒤에도 할당이 없어야 한다.
            MethodInfo method = typeof(PlayerController).GetMethod(
                RefreshOfferMethodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "PlayerController." + RefreshOfferMethodName + " 이 없다");
            var refresh = (Action)Delegate.CreateDelegate(typeof(Action), Player, method);
            TestDelegate frame = () =>
            {
                refresh();
                Farm.GetAction(_firstCell);
                Farm.CanUseAt(_baseCell);
            };
            frame();

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ---- 도우미 ----

        // 버전 2 의 farm 을 심고 Farm 의 2 단계 칸 옆에서 [정지] 로 켠다. 가방은 시작 물품이고 아무것도 고르지 않았다.
        private IEnumerator LoadFarm(string farmJson)
        {
            return LoadGameWithFarm(
                true, FarmRegionId, _besideSecondCell, farmJson, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
        }

        // farm 만 버전 1 로 쓴 저장을 심고 [정지] 로 켠다: 밭 넓히기가 없던 빌드가 쓴 farm 섹션이다.
        private IEnumerator LoadLegacyFarm(string farmJson)
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSaveWithLegacyFarm(
                SaveDirectory,
                Now,
                "clock", PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(FarmRegionId, _besideSecondCell.x, _besideSecondCell.y),
                FarmSectionId, farmJson);

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 가 한다).
            yield return Relaunch(SceneNames.Game);
        }

        private string ReadSavedSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private void AssertNoFarmOffer(string label)
        {
            ActionKind kind = Player.Offer.Kind;
            Assert.IsFalse(
                kind == ActionKind.Till || kind == ActionKind.Plant || kind == ActionKind.Water,
                label + ": 잠긴 칸에 밭일을 제안했다 (" + kind + ")");
        }

        // 카메라가 치우쳐 보는 사각형이 그 칸들의 가장자리까지인지 본다.
        private void AssertFocus(CameraFollow follow, RectInt cells, string label)
        {
            FieldInfo field = typeof(CameraFollow).GetField(FocusFieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "CameraFollow." + FocusFieldName + " 이 없다");
            var focus = (Bounds)field.GetValue(follow);
            Region region = World.CurrentRegion;
            Rect first = region.CellArea(new Vector2Int(cells.xMin, cells.yMin));
            Rect last = region.CellArea(new Vector2Int(cells.xMax - 1, cells.yMax - 1));
            Assert.AreEqual(first.xMin, focus.min.x, WorldTolerance, label + ": 왼쪽");
            Assert.AreEqual(first.yMin, focus.min.y, WorldTolerance, label + ": 아래");
            Assert.AreEqual(last.xMax, focus.max.x, WorldTolerance, label + ": 오른쪽");
            Assert.AreEqual(last.yMax, focus.max.y, WorldTolerance, label + ": 위");
        }

        // 넓히지 않은 밭에서 잠겨 있는 Farm 의 칸 전부.
        private static List<Vector2Int> LockedCells()
        {
            List<Vector2Int> cells = CellsOf(s_firstSoil);
            cells.AddRange(CellsOf(s_secondSoil));
            return cells;
        }

        private static void AddTilled(List<string> plots, string regionId, RectInt rect)
        {
            foreach (Vector2Int cell in CellsOf(rect))
            {
                plots.Add(PlayModeTestHelpers.PlotJson(regionId, cell.x, cell.y, string.Empty, NoGrowthDays, DryFlag));
            }
        }

        private static List<Vector2Int> CellsOf(RectInt rect)
        {
            var cells = new List<Vector2Int>();
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }
    }
}
