using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "decor" 를 Game 씬에서 확인한다: 골든 글자, 껐다 켠 뒤의 조각과 그림과 길, 섹션이 없는 저장, 손상된 저장의 고침,
    /// 고양이가 조각 위나 가구에 둘러싸인 칸에 저장됐을 때 깨는 자리로 옮기는 것, 넓힌 집의 단계.
    /// 경고가 났음은 LogAssert.Expect 로, 경고가 없음은 DecorWarningCount 로 본다.
    /// </summary>
    public sealed class DecorSaveLoadTests : SceneTestBase
    {
        // 4절의 골든 글자 셋.
        private const string EmptyGolden = "{\"_homeLevel\":0,\"_pieces\":[]}";
        private const string TwoPiecesGolden =
            "{\"_homeLevel\":0,\"_pieces\":[{\"_itemId\":\"Chair\",\"_cellX\":3,\"_cellY\":3},{\"_itemId\":\"Rug\",\"_cellX\":5,\"_cellY\":2}]}";
        private const string ExpandedGolden =
            "{\"_homeLevel\":1,\"_pieces\":[{\"_itemId\":\"PlantPot\",\"_cellX\":10,\"_cellY\":3}]}";

        // M10g 까지의 게임이 쓴 저장 그대로의 글자 (M10h 가 가구의 그림을 바꾸고 집들이 깔개를 더하기 전). 도우미로 만들지 않는다: 형식이 바뀌면 함께 바뀌어 못 잡는다.
        private const string LayoutBeforeNewArt =
            "{\"_homeLevel\":0,\"_pieces\":["
            + "{\"_itemId\":\"Chair\",\"_cellX\":2,\"_cellY\":3},{\"_itemId\":\"Table\",\"_cellX\":3,\"_cellY\":3},"
            + "{\"_itemId\":\"Rug\",\"_cellX\":4,\"_cellY\":3},{\"_itemId\":\"PlantPot\",\"_cellX\":6,\"_cellY\":2},"
            + "{\"_itemId\":\"CatnipPillow\",\"_cellX\":2,\"_cellY\":1},{\"_itemId\":\"FishTank\",\"_cellX\":6,\"_cellY\":4},"
            + "{\"_itemId\":\"PumpkinLamp\",\"_cellX\":7,\"_cellY\":1},{\"_itemId\":\"PineTree\",\"_cellX\":7,\"_cellY\":5}]}";

        // M10h 까지의 게임이 쓴 저장 그대로의 글자: 넓힌 집에 기념 가구 여덟과 축제 가구 여덟 (M10i 가 그림을 바꾸기 전). 위와 같은 까닭으로 도우미로 만들지 않는다.
        private const string RewardLayoutBeforeNewArt =
            "{\"_homeLevel\":1,\"_pieces\":["
            + "{\"_itemId\":\"TrophyCrops\",\"_cellX\":7,\"_cellY\":5},{\"_itemId\":\"TrophyFish\",\"_cellX\":8,\"_cellY\":5},"
            + "{\"_itemId\":\"TrophyForage\",\"_cellX\":9,\"_cellY\":5},{\"_itemId\":\"TrophyRanch\",\"_cellX\":10,\"_cellY\":5},"
            + "{\"_itemId\":\"TrophyDishes\",\"_cellX\":7,\"_cellY\":4},{\"_itemId\":\"TrophyFurniture\",\"_cellX\":8,\"_cellY\":4},"
            + "{\"_itemId\":\"TrophyPets\",\"_cellX\":9,\"_cellY\":4},{\"_itemId\":\"TrophyResidents\",\"_cellX\":10,\"_cellY\":4},"
            + "{\"_itemId\":\"TulipVase\",\"_cellX\":7,\"_cellY\":3},{\"_itemId\":\"FlowerArch\",\"_cellX\":8,\"_cellY\":3},"
            + "{\"_itemId\":\"ShellChime\",\"_cellX\":9,\"_cellY\":3},{\"_itemId\":\"FishFlag\",\"_cellX\":10,\"_cellY\":3},"
            + "{\"_itemId\":\"AcornBasket\",\"_cellX\":7,\"_cellY\":2},{\"_itemId\":\"LeafLamp\",\"_cellX\":8,\"_cellY\":2},"
            + "{\"_itemId\":\"IceLantern\",\"_cellX\":9,\"_cellY\":2},{\"_itemId\":\"SnowCat\",\"_cellX\":10,\"_cellY\":2}]}";

        // 화풍 그림의 1칸의 픽셀.
        private const float PaintedPixelsPerUnit = 100f;
        private const string DecorTilemapName = "Decor";

        private const string BrokenJson = "{";
        private const string UnknownItemId = "Ghost";

        private const string EconomySectionId = "economy";
        private const string ResidentsSectionId = "residents";

        // 로그의 글자.
        private const string RestoreAdjustedPattern = "\\[Decor\\] RestoreAdjusted";
        private const string CatMovedPattern = "\\[Decor\\] CatMoved";

        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;
        private const int NegativeLevel = -1;
        private const int LevelAboveMax = 5;

        // 섹션이 없는 저장에 심는 것: 재화, 의자의 수, 물 주는 일(줄 0)을 맡은 주민.
        private const int SeededCoins = 77;
        private const int SeededChairs = 2;
        private const int WaterJob = 0;

        // 테스트가 가방에 심는 의자의 수 (하나를 놓고 하나가 남는다).
        private const int CarriedChairs = 2;

        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _bed = new Vector2Int(1, 5);
        private readonly Vector2Int _chairCell = new Vector2Int(3, 3);
        private readonly Vector2Int _rugCell = new Vector2Int(5, 2);
        private readonly Vector2Int _newRoomPieceCell = new Vector2Int(10, 3);
        private readonly Vector2Int _newRoomCatCell = new Vector2Int(9, 2);

        [UnityTest]
        public IEnumerator Save_NewGame_WritesEmptyGolden()
        {
            yield return LoadGame();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(
                EmptyGolden, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "새 게임의 단계");
            Assert.AreEqual(0, Decor.PieceCount, "새 게임에 조각이 있다");
        }

        [UnityTest]
        public IEnumerator Save_AfterPlacingTwo_WritesGoldenInPlacementOrder()
        {
            yield return LoadAndPlaceTwo();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 놓은 순서 그대로 적힌다.
            Assert.AreEqual(
                TwoPiecesGolden, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterPlacing_KeepsPiecesBagAndBlockedCells()
        {
            yield return LoadAndPlaceTwo();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            // 배치, 그림, 길, 가방이 함께 돌아온다.
            Assert.AreEqual(2, Decor.PieceCount, "껐다 켜니 조각의 수가 다르다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_rugCell, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(CarriedChairs - 1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "껐다 켜니 가방의 의자의 수가 다르다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RugItemId), "놓은 깔개가 가방에 돌아왔다");
            Assert.AreEqual(0, DecorWarningCount, "정상 저장을 읽는데 꾸미기의 경고가 났다");
        }

        [UnityTest]
        public IEnumerator Load_LayoutBeforeNewArt_KeepsEveryPieceAndDrawsNewPictures()
        {
            yield return LoadHome(true, _entry, null, PlayModeTestHelpers.DecorSectionId, LayoutBeforeNewArt);

            Assert.AreEqual(0, DecorWarningCount, "옛 저장을 읽는데 꾸미기의 경고가 났다");
            Assert.AreEqual(8, Decor.PieceCount, "옛 저장의 조각의 수");
            (string Id, Vector2Int Cell)[] expected =
            {
                ("Chair", new Vector2Int(2, 3)), ("Table", new Vector2Int(3, 3)), ("Rug", new Vector2Int(4, 3)),
                ("PlantPot", new Vector2Int(6, 2)), ("CatnipPillow", new Vector2Int(2, 1)), ("FishTank", new Vector2Int(6, 4)),
                ("PumpkinLamp", new Vector2Int(7, 1)), ("PineTree", new Vector2Int(7, 5)),
            };
            foreach ((string id, Vector2Int cell) in expected)
            {
                AssertPiece(cell, id);
                AssertPaintedAt(cell, id);
            }

            // 다시 저장해도 글자가 그대로다: 새 가구와 새 그림이 저장의 모양을 바꾸지 않았다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                LayoutBeforeNewArt, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));
        }

        [UnityTest]
        public IEnumerator Load_RewardLayoutBeforeNewArt_KeepsEveryPieceAndDrawsNewPictures()
        {
            yield return LoadHome(true, _entry, null, PlayModeTestHelpers.DecorSectionId, RewardLayoutBeforeNewArt);

            string[] ids =
            {
                "TrophyCrops", "TrophyFish", "TrophyForage", "TrophyRanch", "TrophyDishes", "TrophyFurniture", "TrophyPets", "TrophyResidents",
                "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
            };
            Assert.AreEqual(0, DecorWarningCount, "옛 저장을 읽는데 꾸미기의 경고가 났다");
            Assert.AreEqual(ids.Length, Decor.PieceCount, "옛 저장의 조각의 수");
            for (int i = 0; i < ids.Length; i++)
            {
                // 네 칸씩 네 줄, 위 줄부터.
                var cell = new Vector2Int(7 + i % 4, 5 - i / 4);
                AssertPiece(cell, ids[i]);
                AssertPaintedAt(cell, ids[i]);
            }

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                RewardLayoutBeforeNewArt, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterPlacingWelcomeRug_KeepsItWalkableAndPicksItUp()
        {
            yield return LoadHome(
                true,
                _entry,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.WelcomeRugItemId, 1)));
            SelectItem(PlayModeTestHelpers.WelcomeRugItemId);
            Assert.IsTrue(Decor.UseAt(_rugCell), "집들이 깔개가 놓이지 않았다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            AssertPiece(_rugCell, PlayModeTestHelpers.WelcomeRugItemId);
            AssertPaintedAt(_rugCell, PlayModeTestHelpers.WelcomeRugItemId);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_rugCell), "집들이 깔개의 칸을 걸을 수 없다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.WelcomeRugItemId), "놓은 깔개가 가방에 돌아왔다");

            SelectRod();
            Assert.IsTrue(Decor.UseAt(_rugCell), "집들이 깔개를 거두지 못했다");
            AssertNoPiece(_rugCell);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.WelcomeRugItemId), "거둔 깔개가 가방에 들지 않았다");
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutDecorSection_StartsEmptyAndKeepsOtherSections()
        {
            // 꾸미기가 생기기 전의 저장: decor 섹션이 없다. 로그 없이 읽힌다.
            yield return LoadHome(
                true,
                _entry,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, SeededChairs)),
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(SeededCoins),
                ResidentsSectionId,
                PlayModeTestHelpers.FriendlyResidentsJson(),
                PlayModeTestHelpers.WorkSectionId,
                PlayModeTestHelpers.WorkJson(
                    new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0) }));

            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "섹션이 없는데 단계가 있다");
            Assert.AreEqual(0, Decor.PieceCount, "섹션이 없는데 조각이 있다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "처음 집이 아니다");
            Assert.AreEqual(0, DecorWarningCount, "섹션이 없는 저장을 읽는데 꾸미기의 경고가 났다");

            // 다른 섹션은 심은 대로다.
            Assert.AreEqual(SeededCoins, Economy.Coins, "재화가 저장된 대로가 아니다");
            Assert.AreEqual(SeededChairs, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "가방이 저장된 대로가 아니다");
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "배정이 저장된 대로가 아니다");
        }

        [UnityTest]
        public IEnumerator Load_UnknownOffMapKeepClearAndDuplicatePieces_SkipsThemAndWarns()
        {
            var keptChair = new Vector2Int(2, 2);
            var keptTable = new Vector2Int(6, 3);

            // 모르는 id, 지도 밖, 비워 두는 칸, 같은 칸의 둘째를 건너뛴다. 넷이다.
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern + ".*: 4$"));
            yield return LoadPieces(
                true,
                _entry,
                BaseLevel,
                PlayModeTestHelpers.PieceJson(UnknownItemId, 3, 3),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, 99, 99),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _entry.x, _entry.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, keptChair.x, keptChair.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, keptChair.x, keptChair.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TableItemId, keptTable.x, keptTable.y));

            // 손상된 조각 뒤의 멀쩡한 조각이 살아 있다. 같은 칸은 먼저 적힌 것이 남는다.
            Assert.AreEqual(2, Decor.PieceCount, "남은 조각의 수");
            AssertPiece(keptChair, PlayModeTestHelpers.ChairItemId);
            AssertPiece(keptTable, PlayModeTestHelpers.TableItemId);
            AssertNoPiece(_chairCell);
            AssertNoPiece(_entry);
            Assert.AreEqual(1, DecorWarningCount, "꾸미기의 경고는 고쳤다는 것 하나다");
        }

        [UnityTest]
        public IEnumerator Load_LayoutThatCutsOffBed_DropsLastPiecesAndBedOpens()
        {
            var first = new Vector2Int(1, 3);
            var second = new Vector2Int(2, 4);

            // 둘을 다 두면 침대 옆 칸이 갇힌다. 나중에 놓은 것부터 뺀다.
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadPieces(
                false,
                _entry,
                BaseLevel,
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, first.x, first.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, second.x, second.y));
            Time.timeScale = FastTimeScale;

            Assert.AreEqual(1, Decor.PieceCount, "남은 조각의 수");
            AssertPiece(first, PlayModeTestHelpers.ChairItemId);
            AssertNoPiece(second);

            // 침대가 다시 닿는다.
            Assert.IsTrue(UseCell(_bed), "침대의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "침대 옆까지 걸어가 확인 창이 뜸");
        }

        [UnityTest]
        public IEnumerator Load_NegativeLevel_KeepsDefaultsAndOtherSections()
        {
            // 꾸미기의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadHome(
                true,
                _entry,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    NegativeLevel, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _chairCell.x, _chairCell.y)),
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(SeededCoins));

            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "벗어난 단계가 들어왔다");
            Assert.AreEqual(0, Decor.PieceCount, "던진 섹션의 조각이 들어왔다");
            AssertNoPiece(_chairCell);
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");
        }

        [UnityTest]
        public IEnumerator Load_BrokenJson_KeepsDefaultsAndOtherSections()
        {
            // 내용이 JSON 이 아니면 코덱에 닿기 전에 JsonUtility 가 던진다.
            LogAssert.Expect(LogType.Exception, new Regex("ArgumentException: JSON parse error"));
            yield return LoadHome(
                true,
                _entry,
                null,
                PlayModeTestHelpers.DecorSectionId,
                BrokenJson,
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(SeededCoins));

            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "깨진 섹션에서 단계가 들어왔다");
            Assert.AreEqual(0, Decor.PieceCount, "깨진 섹션에서 조각이 들어왔다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");
        }

        [UnityTest]
        public IEnumerator Load_CatSavedOnPiece_MovesCatToBedSide()
        {
            LogAssert.Expect(LogType.Warning, new Regex(CatMovedPattern));
            yield return LoadPieces(
                true,
                _chairCell,
                BaseLevel,
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _chairCell.x, _chairCell.y));

            // 조각은 그대로 두고 고양이를 옮긴다.
            Assert.AreEqual(_bedSide, PlayerCell, "조각 위의 고양이가 깨는 자리로 옮겨지지 않았다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(1, Decor.PieceCount, "고양이를 옮기며 조각이 바뀌었다");
            Assert.AreEqual(1, DecorWarningCount, "꾸미기의 경고는 고양이를 옮겼다는 것 하나다");
        }

        [UnityTest]
        public IEnumerator Load_CatSavedInPocket_MovesCatToBedSide()
        {
            var lower = new Vector2Int(6, 1);
            var upper = new Vector2Int(7, 2);
            var pocket = new Vector2Int(7, 1);

            LogAssert.Expect(LogType.Warning, new Regex(CatMovedPattern));
            yield return LoadPieces(
                true,
                pocket,
                BaseLevel,
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, lower.x, lower.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, upper.x, upper.y));

            // 복원은 가구에 둘러싸인 빈 칸을 고치지 않는다. 고양이만 옮긴다.
            Assert.AreEqual(_bedSide, PlayerCell, "갇힌 고양이가 깨는 자리로 옮겨지지 않았다");
            Assert.AreEqual(2, Decor.PieceCount, "둘러싸인 빈 칸이 있는 배치에서 조각이 빠졌다");
            AssertPiece(lower, PlayModeTestHelpers.ChairItemId);
            AssertPiece(upper, PlayModeTestHelpers.ChairItemId);
            AssertNoPiece(pocket);
            Assert.AreEqual(1, DecorWarningCount, "꾸미기의 경고는 고양이를 옮겼다는 것 하나다 (고쳤다는 경고가 함께 났으면 둘이다)");
        }

        [UnityTest]
        public IEnumerator Load_ExpandedLevel_SpawnsLargeHomeWithPieceAndCatInNewRoom()
        {
            yield return LoadHome(true, _newRoomCatCell, null, PlayModeTestHelpers.DecorSectionId, ExpandedGolden);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "저장된 단계");
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "넓힌 집의 지역 id");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "넓힌 집이 뜨지 않았다");
            Assert.AreEqual(1, Decor.PieceCount, "조각의 수");
            AssertPiece(_newRoomPieceCell, PlayModeTestHelpers.PlantPotItemId);

            // 넓힌 프리팹이 먼저 떠야 새 방의 칸이 걸을 수 있다. 저장된 칸 그대로면 물러나지 않은 것이다.
            Assert.AreEqual(_newRoomCatCell, PlayerCell, "새 방에 저장된 고양이가 옮겨졌다");
            Assert.AreEqual(0, DecorWarningCount, "정상 저장을 읽는데 꾸미기의 경고가 났다");
        }

        [UnityTest]
        public IEnumerator Load_BaseLevelWithPieceInNewRoom_DropsItAndStaysSmall()
        {
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadPieces(
                true,
                _entry,
                BaseLevel,
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.PlantPotItemId, _newRoomPieceCell.x, _newRoomPieceCell.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _chairCell.x, _chairCell.y));

            // 넓히지 않은 집에는 새 방이 없다. 그 뒤의 멀쩡한 조각은 남는다.
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "단계");
            Assert.AreEqual(1, Decor.PieceCount, "남은 조각의 수");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "처음 집이 아니다");
        }

        [UnityTest]
        public IEnumerator Load_LevelAboveMax_ClampsToExpanded()
        {
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadPieces(true, _entry, LevelAboveMax);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "가장 높은 단계로 잘리지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "넓힌 집이 뜨지 않았다");
            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
        }

        [UnityTest]
        public IEnumerator Relaunch_ExpandedHome_WritesLevelOneAndStaysLarge()
        {
            yield return LoadHome(true, _newRoomCatCell, null, PlayModeTestHelpers.DecorSectionId, ExpandedGolden);

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                ExpandedGolden, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "껐다 켜니 단계가 다르다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "껐다 켜니 넓힌 집이 아니다");
            Assert.AreEqual(1, Decor.PieceCount, "껐다 켜니 조각의 수가 다르다");
            AssertPiece(_newRoomPieceCell, PlayModeTestHelpers.PlantPotItemId);
            Assert.AreEqual(_newRoomCatCell, PlayerCell, "껐다 켜니 고양이의 칸이 다르다");
        }

        // 그 칸에 그려진 그림이 화풍 그림이다 (임시 그림은 1칸 16 px 이고 타일의 이름이 같아 이름으로는 못 가린다).
        private void AssertPaintedAt(Vector2Int cell, string itemId)
        {
            Sprite sprite = null;
            foreach (Tilemap tilemap in World.CurrentRegion.GetComponentsInChildren<Tilemap>())
            {
                if (tilemap.name == DecorTilemapName)
                {
                    sprite = tilemap.GetSprite(new Vector3Int(cell.x, cell.y, 0));
                }
            }

            Assert.IsTrue(sprite != null, "놓인 가구에 그림이 없다: " + itemId);
            Assert.AreEqual(PaintedPixelsPerUnit, sprite.pixelsPerUnit, "화풍 그림이 아니다: " + itemId);
        }

        // [정지] 로 집의 문 앞에서 시작해 (3, 3) 에 의자, (5, 2) 에 깔개를 차례로 놓는다. 가방에는 의자 하나가 남는다.
        private IEnumerator LoadAndPlaceTwo()
        {
            yield return LoadHome(
                true,
                _entry,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, CarriedChairs),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RugItemId, 1)));

            // 거리는 탭의 갈래가 본다. 주인을 직접 부르면 걷지 않고 놓인다.
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(Decor.UseAt(_chairCell), "의자가 놓이지 않았다");
            SelectItem(PlayModeTestHelpers.RugItemId);
            Assert.IsTrue(Decor.UseAt(_rugCell), "깔개가 놓이지 않았다");
            Assert.AreEqual(2, Decor.PieceCount, "전제: 둘을 놓았다");
        }

        // 그 단계와 조각의 "decor" 섹션을 심고 집의 그 칸에서 시작한다. 가방은 진짜 시작 가방이다.
        private IEnumerator LoadPieces(bool isFrozen, Vector2Int catCell, int homeLevel, params string[] pieceJsons)
        {
            return LoadHome(
                isFrozen,
                catCell,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(homeLevel, pieceJsons));
        }
    }
}
