using System;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 발자국 한 칸의 따라가기를 Unity 오브젝트 없이 확인한다: 이끄는 쪽이 이웃 칸으로 걸으면 쉴 칸이 방금 떠난 칸이 되고,
    /// 이웃이 아닌 칸으로 옮겨지면 걸음이 아니라 다시 놓기다.
    /// </summary>
    public sealed class FollowTrailTests
    {
        private const int NeighborCount = 8;

        [Test]
        public void New_IsNotSet_AndObserveThrows()
        {
            var trail = new FollowTrail();

            Assert.IsFalse(trail.IsSet);
            Assert.AreEqual(Vector2Int.zero, trail.LeaderCell);
            Assert.AreEqual(Vector2Int.zero, trail.RestCell);
            Assert.Throws<InvalidOperationException>(() => trail.Observe(Cell(3, 3)));
            Assert.IsFalse(trail.IsSet, "던진 뒤에도 그대로다");
        }

        [Test]
        public void Reset_RemembersBothCells()
        {
            var trail = new FollowTrail();

            trail.Reset(Cell(3, 3), Cell(2, 3));

            Assert.IsTrue(trail.IsSet);
            Assert.AreEqual(Cell(3, 3), trail.LeaderCell);
            Assert.AreEqual(Cell(2, 3), trail.RestCell);

            // 두 칸이 이웃인지 보지 않는다. 겹쳐 놓일 때는 둘이 같다.
            trail.Reset(Cell(6, 1), Cell(6, 1));
            Assert.AreEqual(Cell(6, 1), trail.LeaderCell);
            Assert.AreEqual(Cell(6, 1), trail.RestCell);
        }

        [Test]
        public void Observe_SameCell_Stayed()
        {
            FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

            Assert.AreEqual(FollowStep.Stayed, trail.Observe(Cell(3, 3)));
            Assert.AreEqual(FollowStep.Stayed, trail.Observe(Cell(3, 3)));

            Assert.AreEqual(Cell(3, 3), trail.LeaderCell);
            Assert.AreEqual(Cell(2, 3), trail.RestCell, "쉴 칸이 바뀌었다");
        }

        [Test]
        public void Observe_EachOfEightNeighbors_MovedAndRestIsTheOldLeader()
        {
            var center = Cell(3, 3);
            for (int i = 0; i < NeighborCount; i++)
            {
                FollowTrail trail = CreateAt(center, Cell(9, 9));
                Vector2Int neighbor = FollowTrail.NeighborOf(center, i);

                Assert.AreEqual(FollowStep.Moved, trail.Observe(neighbor), "이웃 " + i);
                Assert.AreEqual(center, trail.RestCell, "이웃 " + i + " 로 걸은 뒤의 쉴 칸");
                Assert.AreEqual(neighbor, trail.LeaderCell, "이웃 " + i + " 로 걸은 뒤의 이끄는 칸");
            }

            Assert.AreEqual(NeighborCount, FollowTrail.NeighborCount);
        }

        [Test]
        public void Observe_ThreeSteps_RestIsAlwaysThePreviousLeader()
        {
            FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(4, 3)));
            Assert.AreEqual(Cell(3, 3), trail.RestCell);

            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(5, 3)));
            Assert.AreEqual(Cell(4, 3), trail.RestCell);

            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(5, 4)));
            Assert.AreEqual(Cell(5, 3), trail.RestCell);
            Assert.AreEqual(Cell(5, 4), trail.LeaderCell);
        }

        [Test]
        public void Observe_ThereAndBack_RestSwaps()
        {
            FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(4, 3)));
            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(3, 3)));

            Assert.AreEqual(Cell(4, 3), trail.RestCell);
            Assert.AreEqual(Cell(3, 3), trail.LeaderCell);
        }

        [Test]
        public void Observe_TwoCellsAway_JumpedAndRestUnchanged()
        {
            Vector2Int[] targets = { Cell(5, 3), Cell(5, 5), Cell(4, 5) };

            foreach (Vector2Int target in targets)
            {
                FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

                Assert.AreEqual(FollowStep.Jumped, trail.Observe(target), "(3, 3) → " + target);
                Assert.AreEqual(Cell(2, 3), trail.RestCell, target + " 로 옮겨진 뒤의 쉴 칸");
                Assert.AreEqual(target, trail.LeaderCell, target + " 로 옮겨진 뒤의 이끄는 칸");
            }

            // 2칸을 걸음으로 읽으면 쉴 칸이 이끄는 칸의 이웃이 아니게 된다.
            Assert.AreEqual(1, FollowTrail.JumpCells);
        }

        [Test]
        public void Observe_FarAway_JumpedAndRestUnchanged()
        {
            Vector2Int[] targets = { Cell(6, 3), Cell(3, 0), Cell(40, -9) };

            foreach (Vector2Int target in targets)
            {
                FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

                Assert.AreEqual(FollowStep.Jumped, trail.Observe(target), "(3, 3) → " + target);
                Assert.AreEqual(Cell(2, 3), trail.RestCell, target + " 로 옮겨진 뒤의 쉴 칸");
                Assert.AreEqual(target, trail.LeaderCell, target + " 로 옮겨진 뒤의 이끄는 칸");
            }
        }

        [Test]
        public void Observe_SameCellAfterJump_Stayed()
        {
            FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));
            Assert.AreEqual(FollowStep.Jumped, trail.Observe(Cell(40, -9)));

            // 옮겨진 것은 한 번만 알린다. 부른 쪽이 Reset 하지 않아도 다음에는 같은 칸이다.
            Assert.AreEqual(FollowStep.Stayed, trail.Observe(Cell(40, -9)));
            Assert.AreEqual(Cell(2, 3), trail.RestCell);
            Assert.AreEqual(Cell(40, -9), trail.LeaderCell);
        }

        [Test]
        public void Clear_Unsets()
        {
            FollowTrail trail = CreateAt(Cell(3, 3), Cell(2, 3));

            trail.Clear();

            Assert.IsFalse(trail.IsSet);
            Assert.AreEqual(Vector2Int.zero, trail.LeaderCell);
            Assert.AreEqual(Vector2Int.zero, trail.RestCell);
            Assert.Throws<InvalidOperationException>(() => trail.Observe(Cell(3, 3)));

            trail.Reset(Cell(5, 5), Cell(5, 4));
            Assert.IsTrue(trail.IsSet);
            Assert.AreEqual(FollowStep.Moved, trail.Observe(Cell(6, 5)));
            Assert.AreEqual(Cell(5, 5), trail.RestCell);
        }

        [Test]
        public void NeighborOf_Order_IsWestEastSouthNorthThenDiagonals()
        {
            // 서, 동, 남, 북, 남서, 남동, 북서, 북동. 다시 놓기가 이 순서로 빈 칸을 찾는다.
            Vector2Int[] expected =
            {
                Cell(4, 5), Cell(6, 5), Cell(5, 4), Cell(5, 6), Cell(4, 4), Cell(6, 4), Cell(4, 6), Cell(6, 6),
            };

            Assert.AreEqual(NeighborCount, expected.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], FollowTrail.NeighborOf(Cell(5, 5), i), "이웃 " + i);
            }
        }

        [Test]
        public void NeighborOf_IndexOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FollowTrail.NeighborOf(Cell(5, 5), -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => FollowTrail.NeighborOf(Cell(5, 5), NeighborCount));
        }

        private static FollowTrail CreateAt(Vector2Int leaderCell, Vector2Int restCell)
        {
            var trail = new FollowTrail();
            trail.Reset(leaderCell, restCell);
            return trail;
        }

        private static Vector2Int Cell(int x, int y)
        {
            return new Vector2Int(x, y);
        }
    }
}
