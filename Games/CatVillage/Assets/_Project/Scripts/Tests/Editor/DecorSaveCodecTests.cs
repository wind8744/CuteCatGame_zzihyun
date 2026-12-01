using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 집의 배치와 "decor" 섹션 DTO 사이의 변환, 복원 검증과 고침을 Unity 오브젝트 없이 확인한다.
    /// 지도는 에셋에서 읽지 않고 여기에 글자로 적는다. 칸 좌표는 왼쪽 아래가 (0, 0) 이다.
    /// </summary>
    public sealed class DecorSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        private const string EmptyGolden = "{\"_homeLevel\":0,\"_pieces\":[]}";

        // Chair (3, 3) 다음 Rug (5, 2) 를 놓은 처음 집.
        private const string TwoPiecesGolden =
            "{\"_homeLevel\":0,\"_pieces\":["
            + "{\"_itemId\":\"Chair\",\"_cellX\":3,\"_cellY\":3},"
            + "{\"_itemId\":\"Rug\",\"_cellX\":5,\"_cellY\":2}"
            + "]}";

        // 새 방에 PlantPot (10, 3) 을 놓은 넓힌 집.
        private const string ExpandedGolden =
            "{\"_homeLevel\":1,\"_pieces\":[{\"_itemId\":\"PlantPot\",\"_cellX\":10,\"_cellY\":3}]}";

        // 건너뛴 조각이 빠진 뒤의 저장: Chair (3, 3) 하나.
        private const string OnlyChairJson = "{\"_homeLevel\":0,\"_pieces\":[{\"_itemId\":\"Chair\",\"_cellX\":3,\"_cellY\":3}]}";

        private const string ChairId = "Chair";
        private const string RugId = "Rug";
        private const string PlantPotId = "PlantPot";
        private const string UnknownId = "Ghost";

        // 지도의 글자 가운데 바닥으로 읽는 것: 마루, 깨는 자리, 문 앞, 문.
        private const string FloorSymbols = "oba1";

        private const int DoorX = 4;
        private const int DoorY = 0;
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;
        private const int LargeWidth = 13;
        private const int NotCalled = -1;

        // 팩토리가 불린 횟수와 마지막으로 받은 단계. 테스트마다 새 픽스처 인스턴스가 아니므로 SetUp 에서 지운다.
        private int _factoryCalls;
        private int _factoryLevel;

        [SetUp]
        public void SetUp()
        {
            _factoryCalls = 0;
            _factoryLevel = NotCalled;
        }

        [Test]
        public void Capture_EmptyLayout_MatchesGolden()
        {
            DecorSaveData data = DecorSaveCodec.Capture(BaseLevel, CreateBase());

            Assert.AreEqual(EmptyGolden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Capture_TwoPieces_MatchesGoldenInPlacementOrder()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(5, 2)), "준비");

            Assert.AreEqual(TwoPiecesGolden, JsonUtility.ToJson(DecorSaveCodec.Capture(BaseLevel, layout)));

            // 같은 둘을 반대 순서로 놓으면 글자가 다르다 (놓은 순서가 저장된다).
            DecorLayout reversed = CreateBase();
            Assert.IsTrue(reversed.Place(RugId, Cell(5, 2)), "준비");
            Assert.IsTrue(reversed.Place(ChairId, Cell(3, 3)), "준비");

            Assert.AreNotEqual(TwoPiecesGolden, JsonUtility.ToJson(DecorSaveCodec.Capture(BaseLevel, reversed)));
        }

        [Test]
        public void Restore_Golden_RoundTrips()
        {
            string[] goldens = { EmptyGolden, TwoPiecesGolden, ExpandedGolden };
            int[] pieceCounts = { 0, 2, 1 };

            for (int i = 0; i < goldens.Length; i++)
            {
                var data = JsonUtility.FromJson<DecorSaveData>(goldens[i]);

                DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int homeLevel, out int adjusted);

                Assert.AreEqual(0, adjusted, "고친 수: " + goldens[i]);
                Assert.AreEqual(pieceCounts[i], layout.Count, "조각의 수: " + goldens[i]);
                Assert.AreEqual(goldens[i], JsonUtility.ToJson(DecorSaveCodec.Capture(homeLevel, layout)));
            }
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            Assert.Throws<InvalidDataException>(
                () => DecorSaveCodec.Restore(null, ExpandedLevel, CreateLayout, out int _, out int _));
            Assert.AreEqual(0, _factoryCalls, "던지기 전에 배치를 만들지 않는다");
        }

        [Test]
        public void Restore_NegativeLevel_Throws()
        {
            var data = new DecorSaveData(-1, Pieces(Piece(ChairId, 3, 3)));

            Assert.Throws<InvalidDataException>(
                () => DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int _));
            Assert.AreEqual(0, _factoryCalls, "던지기 전에 배치를 만들지 않는다");
        }

        [Test]
        public void Restore_NullPieceListOrEntry_TreatsAsEmptyOrSkips()
        {
            DecorLayout empty = DecorSaveCodec.Restore(
                new DecorSaveData(BaseLevel, null), ExpandedLevel, CreateLayout, out int _, out int emptyAdjusted);

            Assert.AreEqual(0, empty.Count, "목록이 없으면 빈 것으로 본다");
            Assert.AreEqual(0, emptyAdjusted);

            var data = new DecorSaveData(BaseLevel, Pieces(null, Piece(ChairId, 3, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count, "빈 항목 뒤의 멀쩡한 조각");
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(1, adjusted);
        }

        [Test]
        public void Restore_LevelAboveMax_ClampsAndCounts()
        {
            var data = new DecorSaveData(7, Pieces());

            DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int homeLevel, out int adjusted);

            Assert.AreEqual(ExpandedLevel, homeLevel);
            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, _factoryCalls, "팩토리가 불린 횟수");
            Assert.AreEqual(ExpandedLevel, _factoryLevel, "팩토리가 받은 단계");

            // 가장 높은 단계가 0 이면 0 으로 자른다.
            DecorSaveCodec.Restore(data, BaseLevel, CreateLayout, out int baseLevel, out int baseAdjusted);

            Assert.AreEqual(BaseLevel, baseLevel);
            Assert.AreEqual(1, baseAdjusted);
            Assert.AreEqual(BaseLevel, _factoryLevel, "팩토리가 받은 단계");
        }

        [Test]
        public void Restore_UnknownOrEmptyItemId_SkipsAndCounts()
        {
            DecorLayout layout = DecorSaveCodec.Restore(
                CreateDataWithUnknownIds(), ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count, "건너뛴 조각 뒤의 멀쩡한 조각이 남는다");
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(2, adjusted);
        }

        [Test]
        public void Restore_CellOutsideMap_Skips()
        {
            var data = new DecorSaveData(
                BaseLevel, Pieces(Piece(ChairId, 99, 99), Piece(ChairId, -1, 2), Piece(ChairId, 3, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(2, adjusted);
        }

        [Test]
        public void Restore_WallOrFacilityCell_Skips()
        {
            // 벽 (0, 0), 침대 (1, 5), 작업대 (2, 6).
            var data = new DecorSaveData(
                BaseLevel,
                Pieces(Piece(ChairId, 0, 0), Piece(ChairId, 1, 5), Piece(RugId, 2, 6), Piece(ChairId, 3, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(3, adjusted);
        }

        [Test]
        public void Restore_KeepClearCell_Skips()
        {
            var data = new DecorSaveData(
                BaseLevel,
                Pieces(
                    Piece(ChairId, 4, 0), Piece(ChairId, 4, 1), Piece(RugId, 1, 4), Piece(ChairId, 2, 5),
                    Piece(RugId, 4, 5), Piece(ChairId, 6, 5), Piece(ChairId, 3, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(6, adjusted);
        }

        [Test]
        public void Restore_DuplicateCell_KeepsFirst()
        {
            var data = new DecorSaveData(BaseLevel, Pieces(Piece(ChairId, 3, 3), Piece(RugId, 3, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(1, adjusted);
        }

        [Test]
        public void Restore_NewRoomCell_SkipsAtBaseLevelAndKeepsAtExpandedLevel()
        {
            var baseData = new DecorSaveData(BaseLevel, Pieces(Piece(ChairId, 10, 3), Piece(ChairId, 3, 3)));

            DecorLayout baseLayout = DecorSaveCodec.Restore(
                baseData, ExpandedLevel, CreateLayout, out int _, out int baseAdjusted);

            Assert.AreEqual(1, baseLayout.Count, "넓히지 않은 집의 새 방의 조각은 버려진다");
            AssertPiece(baseLayout.GetPiece(0), ChairId, Cell(3, 3), false);
            Assert.AreEqual(1, baseAdjusted);

            var expandedData = new DecorSaveData(ExpandedLevel, Pieces(Piece(ChairId, 10, 3), Piece(ChairId, 3, 3)));

            DecorLayout expanded = DecorSaveCodec.Restore(
                expandedData, ExpandedLevel, CreateLayout, out int _, out int expandedAdjusted);

            Assert.AreEqual(2, expanded.Count);
            AssertPiece(expanded.GetPiece(0), ChairId, Cell(10, 3), false);
            AssertPiece(expanded.GetPiece(1), ChairId, Cell(3, 3), false);
            Assert.AreEqual(0, expandedAdjusted);
        }

        [Test]
        public void Restore_LayoutThatCutsKeepClearCells_DropsFromTheEndUntilOpen()
        {
            // (3, 1), (5, 1), (4, 2) 가 문과 문 앞을 가둔다. 끝의 (6, 3) 은 길과 무관하지만 나중에 놓은 것부터 빠진다.
            var data = new DecorSaveData(
                BaseLevel,
                Pieces(Piece(ChairId, 3, 1), Piece(ChairId, 5, 1), Piece(ChairId, 4, 2), Piece(ChairId, 6, 3)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(2, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 1), false);
            AssertPiece(layout.GetPiece(1), ChairId, Cell(5, 1), false);
            Assert.AreEqual(2, adjusted);
            Assert.IsTrue(layout.AreKeepClearCellsReachable());
        }

        [Test]
        public void Restore_WalkablePieceOnCuttingCell_IsKept()
        {
            var data = new DecorSaveData(
                BaseLevel, Pieces(Piece(ChairId, 3, 1), Piece(ChairId, 5, 1), Piece(RugId, 4, 2)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(3, layout.Count);
            AssertPiece(layout.GetPiece(2), RugId, Cell(4, 2), true);
            Assert.AreEqual(0, adjusted);
        }

        [Test]
        public void Restore_PocketLayout_IsKeptWhole()
        {
            // 놓기의 규칙으로는 둘째가 안 되는 순서다 (구석 (7, 1) 이 갇힌다). 비워 두는 칸이 닿으므로 정상 상태다.
            var data = new DecorSaveData(BaseLevel, Pieces(Piece(ChairId, 6, 1), Piece(ChairId, 7, 2)));

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int _, out int adjusted);

            Assert.AreEqual(2, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(6, 1), false);
            AssertPiece(layout.GetPiece(1), ChairId, Cell(7, 2), false);
            Assert.AreEqual(0, adjusted);
            Assert.IsFalse(layout.IsReachable(Cell(7, 1)), "가구에 둘러싸인 빈 칸은 고치지 않는다");
        }

        [Test]
        public void Restore_ValidLayout_CallsFactoryOnceWithItsLevel()
        {
            var data = JsonUtility.FromJson<DecorSaveData>(ExpandedGolden);

            DecorLayout layout = DecorSaveCodec.Restore(data, ExpandedLevel, CreateLayout, out int homeLevel, out int adjusted);

            Assert.AreEqual(1, _factoryCalls, "팩토리가 불린 횟수");
            Assert.AreEqual(ExpandedLevel, _factoryLevel, "팩토리가 받은 단계");
            Assert.AreEqual(ExpandedLevel, homeLevel);
            Assert.AreEqual(LargeWidth, layout.Width, "돌려준 배치는 팩토리가 만든 것이다");
            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), PlantPotId, Cell(10, 3), false);
            Assert.AreEqual(0, adjusted);
        }

        [Test]
        public void Capture_AfterRestoreWithSkips_WritesOnlyKept()
        {
            DecorLayout layout = DecorSaveCodec.Restore(
                CreateDataWithUnknownIds(), ExpandedLevel, CreateLayout, out int homeLevel, out int _);

            Assert.AreEqual(OnlyChairJson, JsonUtility.ToJson(DecorSaveCodec.Capture(homeLevel, layout)));
        }

        [Test]
        public void Capture_NullLayout_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DecorSaveCodec.Capture(BaseLevel, null));
        }

        [Test]
        public void Restore_NullFactory_Throws()
        {
            var data = JsonUtility.FromJson<DecorSaveData>(TwoPiecesGolden);

            Assert.Throws<ArgumentNullException>(
                () => DecorSaveCodec.Restore(data, ExpandedLevel, null, out int _, out int _));
        }

        // 모르는 id, 빈 id, 그 뒤에 멀쩡한 Chair (3, 3).
        private static DecorSaveData CreateDataWithUnknownIds()
        {
            return new DecorSaveData(
                BaseLevel, Pieces(Piece(UnknownId, 2, 2), Piece(string.Empty, 2, 3), Piece(ChairId, 3, 3)));
        }

        private static DecorPieceSaveData Piece(string itemId, int x, int y)
        {
            return new DecorPieceSaveData(itemId, x, y);
        }

        private static List<DecorPieceSaveData> Pieces(params DecorPieceSaveData[] pieces)
        {
            return new List<DecorPieceSaveData>(pieces);
        }

        // 코덱에 넘기는 팩토리. 불린 횟수와 단계를 적는다.
        private DecorLayout CreateLayout(int level)
        {
            _factoryCalls++;
            _factoryLevel = level;
            return level > BaseLevel ? CreateLarge() : CreateBase();
        }

        // 처음 집 (9 × 7).
        private static DecorLayout CreateBase()
        {
            return Create(new[]
            {
                "WWtWjWkWW",
                "WBooooooW",
                "WbooooooW",
                "WoooooooW",
                "WoooooooW",
                "WoooaoooW",
                "WWWW1WWWW",
            });
        }

        // 넓힌 집 (13 × 7).
        private static DecorLayout CreateLarge()
        {
            return Create(new[]
            {
                "WWtWjWkWWWWWW",
                "WBooooooooooW",
                "WbooooooooooW",
                "WoooooooooooW",
                "WoooooooooooW",
                "WoooaoooooooW",
                "WWWW1WWWWWWWW",
            });
        }

        private static DecorLayout Create(string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var layout = new DecorLayout(width, height, Cell(DoorX, DoorY), PlacementOf);
            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (FloorSymbols.IndexOf(rows[row][x]) >= 0)
                    {
                        layout.MarkFloor(Cell(x, height - 1 - row));
                    }
                }
            }

            // 문, 문 앞, 깨는 자리, 작업대 앞, 일꾼 게시판 앞, 화덕 앞.
            layout.MarkKeepClear(Cell(4, 0));
            layout.MarkKeepClear(Cell(4, 1));
            layout.MarkKeepClear(Cell(1, 4));
            layout.MarkKeepClear(Cell(2, 5));
            layout.MarkKeepClear(Cell(4, 5));
            layout.MarkKeepClear(Cell(6, 5));
            return layout;
        }

        // PlantPot 을 길을 막는 가구로 알아야 넓힌 집의 골든이 왕복한다.
        private static int PlacementOf(string itemId)
        {
            switch (itemId)
            {
                case ChairId:
                case PlantPotId:
                    return DecorLayout.BlockingItem;
                case RugId:
                    return DecorLayout.WalkableItem;
                default:
                    return DecorLayout.UnknownItem;
            }
        }

        private static void AssertPiece(DecorPiece piece, string itemId, Vector2Int cell, bool isWalkable)
        {
            Assert.AreEqual(itemId, piece.ItemId, "조각의 id");
            Assert.AreEqual(cell, piece.Cell, "조각의 칸");
            Assert.AreEqual(isWalkable, piece.IsWalkable, "조각을 밟을 수 있는가: " + itemId);
        }

        private static Vector2Int Cell(int x, int y)
        {
            return new Vector2Int(x, y);
        }
    }
}
