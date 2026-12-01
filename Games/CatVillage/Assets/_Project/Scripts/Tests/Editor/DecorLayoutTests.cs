using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 집의 배치(바닥, 비워 두는 칸, 조각)와 놓기의 판정, 문에서 닿는 칸을 Unity 오브젝트 없이 확인한다.
    /// 지도는 에셋에서 읽지 않고 여기에 글자로 적는다 (에셋이 틀려도 모델의 테스트는 선다. 에셋은 DecorAssetTests 가 본다).
    /// 칸 좌표는 왼쪽 아래가 (0, 0) 이고 지도의 맨 윗줄이 북쪽이다.
    /// </summary>
    public sealed class DecorLayoutTests
    {
        private const string ChairId = "Chair";
        private const string RugId = "Rug";
        private const string PlantPotId = "PlantPot";
        private const string UnknownId = "Ghost";

        // 지도의 글자 가운데 바닥으로 읽는 것: 마루, 깨는 자리, 문 앞, 문.
        private const string FloorSymbols = "oba1";

        private const int DoorX = 4;
        private const int DoorY = 0;
        private const int BaseFloorCount = 35;
        private const int LargeFloorCount = 55;
        private const int BaseOpenCount = 29;
        private const int LargeOpenCount = 49;

        // 무작위 걸음: 씨앗, 걸음 수, 놓기를 고르는 몫(%), 헛돌지 않았다고 보는 문턱.
        private const long WalkSeed = 20261201L;
        private const int WalkSteps = 2000;
        private const int WalkPercentScale = 100;
        private const int WalkPlacePercent = 80;
        private const int MinWalkBlocked = 200;
        private const int MinWalkMaxCount = 15;

        [Test]
        public void Check_OpenFloorCell_IsOk()
        {
            DecorLayout layout = CreateBase();

            Assert.AreEqual(DecorCheck.Ok, layout.Check(ChairId, Cell(3, 3)));
            Assert.AreEqual(0, layout.Count, "Check 는 아무것도 놓지 않는다");
        }

        [TestCase(UnknownId)]
        [TestCase("")]
        [TestCase((string)null)]
        public void Check_UnknownItem_IsUnknownItem(string itemId)
        {
            DecorLayout layout = CreateBase();

            Assert.AreEqual(DecorCheck.UnknownItem, layout.Check(itemId, Cell(3, 3)));
        }

        // 벽, 침대, 작업대, 지도의 오른쪽 밖, 왼쪽 밖.
        [TestCase(0, 3)]
        [TestCase(1, 5)]
        [TestCase(2, 6)]
        [TestCase(9, 3)]
        [TestCase(-1, 3)]
        public void Check_CellThatIsNotFloor_IsNotFloor(int x, int y)
        {
            DecorLayout layout = CreateBase();

            Assert.AreEqual(DecorCheck.NotFloor, layout.Check(ChairId, Cell(x, y)));
        }

        // 문, 문 앞, 깨는 자리, 작업대 앞, 일꾼 게시판 앞, 화덕 앞.
        [TestCase(4, 0)]
        [TestCase(4, 1)]
        [TestCase(1, 4)]
        [TestCase(2, 5)]
        [TestCase(4, 5)]
        [TestCase(6, 5)]
        public void Check_KeepClearCell_IsKeepClear(int x, int y)
        {
            DecorLayout layout = CreateBase();

            Assert.AreEqual(DecorCheck.KeepClear, layout.Check(ChairId, Cell(x, y)), "길을 막는 가구");

            // 밟는 가구도 비워 두는 칸에는 놓이지 않는다.
            Assert.AreEqual(DecorCheck.KeepClear, layout.Check(RugId, Cell(x, y)), "밟는 가구");
        }

        [Test]
        public void Check_OccupiedCell_IsOccupied()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(5, 2)), "준비");

            Assert.AreEqual(DecorCheck.Occupied, layout.Check(ChairId, Cell(3, 3)), "의자 위에 의자");
            Assert.AreEqual(DecorCheck.Occupied, layout.Check(RugId, Cell(3, 3)), "의자 위에 깔개");
            Assert.AreEqual(DecorCheck.Occupied, layout.Check(ChairId, Cell(5, 2)), "깔개 위에 의자");
            Assert.AreEqual(DecorCheck.Occupied, layout.Check(RugId, Cell(5, 2)), "깔개 위에 깔개");
        }

        [Test]
        public void Place_Ok_AppendsPieceAndBlocksCell()
        {
            DecorLayout layout = CreateBase();

            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)));
            Assert.IsTrue(layout.Place(RugId, Cell(5, 2)));

            Assert.AreEqual(2, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(3, 3), false);
            AssertPiece(layout.GetPiece(1), RugId, Cell(5, 2), true);
            Assert.IsTrue(layout.TryGetAt(Cell(3, 3), out DecorPiece chair), "의자의 칸");
            AssertPiece(chair, ChairId, Cell(3, 3), false);
            Assert.IsTrue(layout.TryGetAt(Cell(5, 2), out DecorPiece rug), "깔개의 칸");
            AssertPiece(rug, RugId, Cell(5, 2), true);
            Assert.IsFalse(layout.TryGetAt(Cell(2, 2), out _), "빈 칸");

            // 의자는 길을 막고 깔개는 밟는다.
            Assert.IsFalse(layout.IsReachable(Cell(3, 3)), "의자의 칸은 닿지 않는다");
            Assert.IsTrue(layout.IsReachable(Cell(5, 2)), "깔개의 칸은 닿는다");
        }

        [Test]
        public void Place_NotOk_ChangesNothing()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 1)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 1)), "준비");
            int reachable = layout.CountReachable();

            Assert.IsFalse(layout.Place(ChairId, Cell(4, 2)), "길을 막는 칸");
            Assert.IsFalse(layout.Place(ChairId, Cell(4, 1)), "비워 두는 칸");
            Assert.IsFalse(layout.Place(UnknownId, Cell(2, 2)), "가구가 아닌 것");

            Assert.AreEqual(2, layout.Count);
            Assert.AreEqual(reachable, layout.CountReachable(), "문에서 닿는 칸의 수");
            Assert.IsFalse(layout.TryGetAt(Cell(4, 2), out _));
            Assert.IsFalse(layout.TryGetAt(Cell(2, 2), out _));
        }

        [Test]
        public void Check_ThirdCellAroundDoor_BlocksPathUntilOneIsRemoved()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 1)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 1)), "준비");

            // 문 앞 (4, 1) 의 세 이웃을 다 막으면 문과 문 앞이 나머지와 끊긴다.
            Assert.AreEqual(DecorCheck.BlocksPath, layout.Check(ChairId, Cell(4, 2)));

            Assert.IsTrue(layout.Remove(Cell(3, 1), out _));

            Assert.AreEqual(DecorCheck.Ok, layout.Check(ChairId, Cell(4, 2)), "하나를 거둔 뒤 같은 칸");
        }

        [Test]
        public void Check_CellThatWouldEncloseCorner_BlocksPathButCornerItselfIsOk()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(6, 1)), "준비");

            Assert.AreEqual(DecorCheck.BlocksPath, layout.Check(ChairId, Cell(7, 2)), "구석 (7, 1) 이 갇힌다");
            Assert.AreEqual(DecorCheck.Ok, layout.Check(ChairId, Cell(7, 1)), "구석 자체는 놓인다");
        }

        [Test]
        public void Check_WalkableItem_IgnoresPathAndDoesNotBlock()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 1)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 1)), "준비");
            int reachable = layout.CountReachable();
            Assert.AreEqual(DecorCheck.BlocksPath, layout.Check(ChairId, Cell(4, 2)), "준비: 의자는 안 되는 칸이다");

            Assert.AreEqual(DecorCheck.Ok, layout.Check(RugId, Cell(4, 2)));
            Assert.IsTrue(layout.Place(RugId, Cell(4, 2)));

            Assert.IsTrue(layout.IsReachable(Cell(4, 3)), "깔개 너머의 칸");
            Assert.AreEqual(reachable, layout.CountReachable(), "깔개는 닿는 칸을 줄이지 않는다");
        }

        [Test]
        public void Check_WholeEastColumn_IsAllowed()
        {
            DecorLayout layout = CreateBase();

            for (int y = 1; y <= 5; y++)
            {
                Assert.AreEqual(DecorCheck.Ok, layout.Check(ChairId, Cell(7, y)), "동쪽 벽 앞 y " + y);
                Assert.IsTrue(layout.Place(ChairId, Cell(7, y)), "동쪽 벽 앞 y " + y);
            }

            Assert.AreEqual(5, layout.Count);
            Assert.IsTrue(layout.AreKeepClearCellsReachable());
        }

        [Test]
        public void Check_CellInsidePocket_IsOk()
        {
            DecorLayout layout = CreatePocket();
            int reachable = layout.CountReachable();

            Assert.IsFalse(layout.IsReachable(Cell(7, 1)), "준비: 구석은 가구에 둘러싸여 닿지 않는다");
            Assert.AreEqual(DecorCheck.Ok, layout.Check(ChairId, Cell(7, 1)));
            Assert.IsTrue(layout.Place(ChairId, Cell(7, 1)));

            Assert.AreEqual(reachable, layout.CountReachable(), "닿지 않던 칸을 막아도 닿는 칸은 줄지 않는다");
        }

        [Test]
        public void Remove_ExistingPiece_FreesCellAndKeepsOrder()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(2, 2)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(3, 3)), "준비");
            Assert.IsTrue(layout.Place(PlantPotId, Cell(5, 2)), "준비");

            Assert.IsTrue(layout.Remove(Cell(3, 3), out string removedId));

            Assert.AreEqual(RugId, removedId);
            Assert.AreEqual(2, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(2, 2), false);
            AssertPiece(layout.GetPiece(1), PlantPotId, Cell(5, 2), false);
            Assert.IsTrue(layout.TryGetAt(Cell(5, 2), out DecorPiece moved), "뒤의 조각을 칸으로 찾는다");
            AssertPiece(moved, PlantPotId, Cell(5, 2), false);
            Assert.IsTrue(layout.TryGetAt(Cell(2, 2), out DecorPiece kept), "앞의 조각을 칸으로 찾는다");
            AssertPiece(kept, ChairId, Cell(2, 2), false);
            Assert.IsFalse(layout.TryGetAt(Cell(3, 3), out _));
            Assert.IsTrue(layout.IsOpen(Cell(3, 3)), "뺀 칸은 다시 열린다");
        }

        [Test]
        public void Remove_EmptyCell_ReturnsFalse()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(2, 2)), "준비");

            Assert.IsFalse(layout.Remove(Cell(3, 3), out string emptyFloor), "빈 바닥");
            Assert.AreEqual(string.Empty, emptyFloor);
            Assert.IsFalse(layout.Remove(Cell(0, 0), out string wall), "벽");
            Assert.AreEqual(string.Empty, wall);
            Assert.IsFalse(layout.Remove(Cell(99, 99), out string outside), "지도 밖");
            Assert.AreEqual(string.Empty, outside);
            Assert.AreEqual(1, layout.Count);
        }

        [Test]
        public void PlaceAndRemove_SameCellTwice_WorksBothTimes()
        {
            DecorLayout layout = CreateBase();

            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)), "첫 놓기");
            Assert.IsTrue(layout.Remove(Cell(3, 3), out string first), "첫 빼기");
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)), "둘째 놓기");
            Assert.IsTrue(layout.Remove(Cell(3, 3), out string second), "둘째 빼기");

            Assert.AreEqual(ChairId, first);
            Assert.AreEqual(ChairId, second);
            Assert.AreEqual(0, layout.Count);
            Assert.AreEqual(BaseFloorCount, layout.CountReachable());
        }

        [Test]
        public void IsOpen_FloorKeepClearOccupiedAndWall_AnswersPerCell()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 3)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(5, 2)), "준비");

            Assert.IsTrue(layout.IsOpen(Cell(2, 2)), "빈 바닥");
            Assert.IsFalse(layout.IsOpen(Cell(3, 3)), "의자의 칸");
            Assert.IsFalse(layout.IsOpen(Cell(5, 2)), "깔개의 칸");
            Assert.IsFalse(layout.IsOpen(Cell(4, 1)), "비워 두는 칸");
            Assert.IsFalse(layout.IsOpen(Cell(0, 0)), "벽");
            Assert.IsFalse(layout.IsOpen(Cell(9, 9)), "지도 밖");
        }

        [Test]
        public void IsReachable_BlockedCellPocketAndOutside_AreFalse()
        {
            DecorLayout layout = CreatePocket();

            Assert.IsFalse(layout.IsReachable(Cell(6, 1)), "길을 막는 조각의 칸");
            Assert.IsFalse(layout.IsReachable(Cell(7, 1)), "가구에 둘러싸인 빈 칸");
            Assert.IsFalse(layout.IsReachable(Cell(-1, 0)), "지도 밖");
            Assert.IsFalse(layout.IsReachable(Cell(0, 0)), "벽");
            Assert.IsTrue(layout.IsReachable(Cell(4, 0)), "문");
            Assert.IsTrue(layout.IsReachable(Cell(7, 3)), "열린 바닥");
        }

        [Test]
        public void AreKeepClearCellsReachable_FreshMap_IsTrue()
        {
            Assert.IsTrue(CreateBase().AreKeepClearCellsReachable(), "처음 집");
            Assert.IsTrue(CreateLarge().AreKeepClearCellsReachable(), "넓힌 집");
        }

        [Test]
        public void AreKeepClearCellsReachable_BedSideEnclosed_IsFalse()
        {
            // 놓기로는 둘째가 안 되는 배치다 (손상된 저장의 예). 깨는 자리 (1, 4) 가 갇힌다.
            DecorLayout layout = CreateBase();
            Assert.AreEqual(DecorCheck.Ok, layout.Restore(ChairId, Cell(1, 3)), "준비");
            Assert.AreEqual(DecorCheck.Ok, layout.Restore(ChairId, Cell(2, 4)), "준비");

            Assert.IsFalse(layout.AreKeepClearCellsReachable());

            Assert.IsTrue(layout.RemoveLastBlocking());

            Assert.IsTrue(layout.AreKeepClearCellsReachable(), "나중에 놓은 것을 뺀 뒤");
            Assert.AreEqual(1, layout.Count);
            AssertPiece(layout.GetPiece(0), ChairId, Cell(1, 3), false);
        }

        [Test]
        public void CopyPiecesTo_LargeMap_KeepsCellsAndOrder()
        {
            DecorLayout source = CreateBase();
            Assert.IsTrue(source.Place(ChairId, Cell(2, 2)), "준비");
            Assert.IsTrue(source.Place(RugId, Cell(3, 3)), "준비");
            Assert.IsTrue(source.Place(PlantPotId, Cell(5, 2)), "준비");
            DecorLayout target = CreateLarge();

            Assert.AreEqual(0, source.CopyPiecesTo(target), "옮기지 못한 수");

            Assert.AreEqual(3, target.Count);
            AssertPiece(target.GetPiece(0), ChairId, Cell(2, 2), false);
            AssertPiece(target.GetPiece(1), RugId, Cell(3, 3), true);
            AssertPiece(target.GetPiece(2), PlantPotId, Cell(5, 2), false);

            // 원본은 그대로다.
            Assert.AreEqual(3, source.Count);
            AssertPiece(source.GetPiece(0), ChairId, Cell(2, 2), false);
            AssertPiece(source.GetPiece(1), RugId, Cell(3, 3), true);
            AssertPiece(source.GetPiece(2), PlantPotId, Cell(5, 2), false);
        }

        [Test]
        public void RemoveLastBlocking_SkipsWalkablePieces()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(2, 2)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(3, 3)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 2)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(6, 3)), "준비");

            Assert.IsTrue(layout.RemoveLastBlocking(), "첫 번째");
            Assert.AreEqual(3, layout.Count);
            Assert.IsFalse(layout.TryGetAt(Cell(5, 2), out _), "나중에 놓은 의자가 빠진다");
            Assert.IsTrue(layout.TryGetAt(Cell(3, 3), out _), "깔개는 남는다");
            Assert.IsTrue(layout.TryGetAt(Cell(6, 3), out _), "깔개는 남는다");

            Assert.IsTrue(layout.RemoveLastBlocking(), "두 번째");
            Assert.IsFalse(layout.TryGetAt(Cell(2, 2), out _), "먼저 놓은 의자가 빠진다");

            Assert.IsFalse(layout.RemoveLastBlocking(), "세 번째: 길을 막는 조각이 없다");
            Assert.AreEqual(2, layout.Count);
            AssertPiece(layout.GetPiece(0), RugId, Cell(3, 3), true);
            AssertPiece(layout.GetPiece(1), RugId, Cell(6, 3), true);
        }

        [Test]
        public void Restore_SkipsPathRuleButKeepsStructureRules()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 1)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 1)), "준비");
            Assert.AreEqual(DecorCheck.BlocksPath, layout.Check(ChairId, Cell(4, 2)), "준비: 놓기로는 안 되는 칸이다");

            Assert.AreEqual(DecorCheck.Ok, layout.Restore(ChairId, Cell(4, 2)), "길은 보지 않는다");
            Assert.IsTrue(layout.TryGetAt(Cell(4, 2), out _), "들어갔다");

            Assert.AreEqual(DecorCheck.UnknownItem, layout.Restore(UnknownId, Cell(2, 2)));
            Assert.AreEqual(DecorCheck.NotFloor, layout.Restore(ChairId, Cell(0, 3)));
            Assert.AreEqual(DecorCheck.KeepClear, layout.Restore(ChairId, Cell(4, 1)));
            Assert.AreEqual(DecorCheck.Occupied, layout.Restore(RugId, Cell(4, 2)));
            Assert.AreEqual(3, layout.Count);
        }

        [Test]
        public void CheckAndCountReachable_DoNotAllocate()
        {
            DecorLayout layout = CreateBase();
            Assert.IsTrue(layout.Place(ChairId, Cell(3, 1)), "준비");
            Assert.IsTrue(layout.Place(ChairId, Cell(5, 1)), "준비");
            Assert.IsTrue(layout.Place(RugId, Cell(5, 2)), "준비");

            Vector2Int openCell = Cell(2, 2);
            Vector2Int cuttingCell = Cell(4, 2);
            Vector2Int rugCell = Cell(5, 2);
            DecorCheck open = DecorCheck.UnknownItem;
            DecorCheck cutting = DecorCheck.UnknownItem;
            bool isReachable = false;
            bool isOpen = false;
            bool hasPiece = false;

            // 탭마다 불린다. 재는 람다 자체를 미리 한 번 불러 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
            TestDelegate measured = () =>
            {
                open = layout.Check(ChairId, openCell);
                cutting = layout.Check(ChairId, cuttingCell);
                isReachable = layout.IsReachable(openCell);
                isOpen = layout.IsOpen(openCell);
                hasPiece = layout.TryGetAt(rugCell, out DecorPiece _);
            };
            measured();
            Assert.AreEqual(DecorCheck.Ok, open, "준비");
            Assert.AreEqual(DecorCheck.BlocksPath, cutting, "준비: 길의 판정까지 간다");
            Assert.IsTrue(isReachable, "준비");
            Assert.IsTrue(isOpen, "준비");
            Assert.IsTrue(hasPiece, "준비");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Large_EastWallAndNewRoom_AreFloorOnlyInLargeMap()
        {
            DecorLayout baseLayout = CreateBase();
            DecorLayout large = CreateLarge();

            Assert.AreEqual(DecorCheck.NotFloor, baseLayout.Check(ChairId, Cell(8, 3)), "처음 집의 동쪽 벽");
            Assert.AreEqual(DecorCheck.NotFloor, baseLayout.Check(ChairId, Cell(11, 5)), "처음 집의 밖");
            Assert.AreEqual(DecorCheck.Ok, large.Check(ChairId, Cell(8, 3)), "넓힌 집에서 바닥이 된 벽");
            Assert.AreEqual(DecorCheck.Ok, large.Check(ChairId, Cell(11, 5)), "새 방의 구석");
            Assert.AreEqual(DecorCheck.NotFloor, baseLayout.Check(ChairId, Cell(12, 3)), "처음 집의 밖");
            Assert.AreEqual(DecorCheck.NotFloor, large.Check(ChairId, Cell(12, 3)), "넓힌 집의 동쪽 벽");
        }

        [TestCase(false, 15, 22, 474)]
        [TestCase(true, 34, 34, 430)]
        public void RandomWalk_PlaceAndRemove_KeepClearCellsStayReachable(
            bool isLarge, int expectedCount, int expectedMaxCount, int expectedBlocked)
        {
            DecorLayout layout = isLarge ? CreateLarge() : CreateBase();

            // 놓을 수 있는 칸: y 오름차순, 같은 y 안에서 x 오름차순.
            var pool = new List<Vector2Int>();
            for (int y = 0; y < layout.Height; y++)
            {
                for (int x = 0; x < layout.Width; x++)
                {
                    if (layout.IsFloor(Cell(x, y)) && !layout.IsKeepClear(Cell(x, y)))
                    {
                        pool.Add(Cell(x, y));
                    }
                }
            }

            Assert.AreEqual(isLarge ? LargeOpenCount : BaseOpenCount, pool.Count, "준비: 놓을 수 있는 칸의 수");

            long state = WalkSeed;
            int blocked = 0;
            int maxCount = 0;
            for (int step = 0; step < WalkSteps; step++)
            {
                if (Next(ref state, WalkPercentScale) < WalkPlacePercent)
                {
                    Vector2Int cell = pool[Next(ref state, pool.Count)];
                    if (layout.Check(ChairId, cell) == DecorCheck.BlocksPath)
                    {
                        blocked++;
                    }

                    // 되든 안 되든 놓아 본다.
                    layout.Place(ChairId, cell);
                }
                else if (layout.Count > 0)
                {
                    // 고양이가 실제로 거둘 수 있는 조각만 거둔다: 여덟 이웃 가운데 문에서 닿는 칸이 있어야 한다.
                    Vector2Int cell = layout.GetPiece(Next(ref state, layout.Count)).Cell;
                    if (HasReachableNeighbour(layout, cell))
                    {
                        layout.Remove(cell, out _);
                    }
                }

                Assert.IsTrue(layout.AreKeepClearCellsReachable(), "걸음 " + step + " 뒤에 비워 두는 칸이 닿지 않는다");
                maxCount = Math.Max(maxCount, layout.Count);
            }

            // 헛돌지 않았다: 길의 규칙이 실제로 여러 번 걸렸고 집이 찼다.
            Assert.GreaterOrEqual(blocked, MinWalkBlocked, "길을 막아 거절된 수");
            Assert.GreaterOrEqual(maxCount, MinWalkMaxCount, "조각 수의 최댓값");

            // 독립된 계산과 같다. 다르면 먼저 걸음의 정의(난수, 칸의 순서)를 견주고, 같은데도 다르면 Check 의 판정이 다른 것이다.
            Assert.AreEqual(expectedCount, layout.Count, "끝의 조각 수");
            Assert.AreEqual(expectedMaxCount, maxCount, "조각 수의 최댓값");
            Assert.AreEqual(expectedBlocked, blocked, "길을 막아 거절된 수");
        }

        [Test]
        public void Large_EastColumnBlocked_NewRoomUnreachableButKeepClearReachable()
        {
            DecorLayout source = CreateBase();
            for (int y = 1; y <= 5; y++)
            {
                Assert.IsTrue(source.Place(ChairId, Cell(7, y)), "준비: 동쪽 벽 앞 y " + y);
            }

            DecorLayout large = CreateLarge();
            Assert.AreEqual(0, source.CopyPiecesTo(large), "준비: 옮기지 못한 수");

            // 새 방(스무 칸)이 가구 뒤에 갇혀 있다. 55 - 5 - 20.
            Assert.AreEqual(30, large.CountReachable());
            Assert.IsFalse(large.IsReachable(Cell(9, 3)), "새 방의 칸");
            Assert.IsTrue(large.AreKeepClearCellsReachable());

            Assert.IsTrue(large.Remove(Cell(7, 3), out _));

            Assert.IsTrue(large.IsReachable(Cell(9, 3)), "하나를 거두면 열린다");
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DecorLayout(0, 7, Cell(DoorX, DoorY), PlacementOf));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DecorLayout(9, 0, Cell(DoorX, DoorY), PlacementOf));
            Assert.Throws<ArgumentNullException>(() => new DecorLayout(9, 7, Cell(DoorX, DoorY), null));
        }

        [Test]
        public void MarkFloor_OutOfRange_Throws()
        {
            DecorLayout layout = CreateBase();

            Assert.Throws<ArgumentOutOfRangeException>(() => layout.MarkFloor(Cell(9, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.MarkKeepClear(Cell(0, 7)));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetPiece(0));
        }

        [Test]
        public void CountReachable_FreshMaps_AreThirtyFiveAndFiftyFive()
        {
            Assert.AreEqual(BaseFloorCount, CreateBase().CountReachable(), "처음 집");
            Assert.AreEqual(LargeFloorCount, CreateLarge().CountReachable(), "넓힌 집");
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

        // 넓힌 집 (13 × 7). 같은 좌표에 동쪽 벽만 네 칸 밀었다.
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

        // 구석 (7, 1) 이 가구 둘에 둘러싸인 처음 집. 놓기의 규칙으로는 둘째가 안 되는 배치라 Restore 로 넣는다.
        private static DecorLayout CreatePocket()
        {
            DecorLayout layout = CreateBase();
            Assert.AreEqual(DecorCheck.Ok, layout.Restore(ChairId, Cell(6, 1)), "준비");
            Assert.AreEqual(DecorCheck.Ok, layout.Restore(ChairId, Cell(7, 2)), "준비");
            return layout;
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

        // 걸음의 난수. 계산(walk.py)과 글자까지 같아야 기대값이 맞는다.
        private static int Next(ref long state, int count)
        {
            state = (state * 1103515245L + 12345L) & 0x7fffffffL;
            return (int)((state >> 16) % count);
        }

        private static bool HasReachableNeighbour(DecorLayout layout, Vector2Int cell)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx != 0 || dy != 0) && layout.IsReachable(Cell(cell.x + dx, cell.y + dy)))
                    {
                        return true;
                    }
                }
            }

            return false;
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
