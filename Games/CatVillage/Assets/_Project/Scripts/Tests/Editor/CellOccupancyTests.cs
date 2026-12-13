using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class CellOccupancyTests
    {
        private readonly Vector2Int _cellA = new Vector2Int(2, 3);
        private readonly Vector2Int _cellB = new Vector2Int(3, 3);
        private readonly Vector2Int _cellC = new Vector2Int(9, 9);

        [Test]
        public void Register_ManyOccupants_GivesConsecutiveNumbersPastInitialCapacity()
        {
            var occupancy = new CellOccupancy();
            const int count = 20;
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(i, occupancy.Register());
            }

            Assert.AreEqual(count, occupancy.OccupantCount);
            occupancy.Set(count - 1, _cellC, _cellC);
            Assert.IsTrue(occupancy.IsTaken(_cellC, CellOccupancy.None));
        }

        [Test]
        public void IsTaken_StandingAndHeadingCells_AreBothTaken()
        {
            var occupancy = new CellOccupancy();
            int walker = occupancy.Register();
            occupancy.Set(walker, _cellA, _cellB);

            Assert.IsTrue(occupancy.IsTaken(_cellA, CellOccupancy.None), "서 있는 칸");
            Assert.IsTrue(occupancy.IsTaken(_cellB, CellOccupancy.None), "향하는 칸");
            Assert.IsFalse(occupancy.IsTaken(_cellC, CellOccupancy.None), "아무도 없는 칸");
        }

        [Test]
        public void IsTaken_ExceptSelf_IgnoresOwnCellsButSeesOthers()
        {
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(self, _cellA, _cellA);
            occupancy.Set(other, _cellB, _cellB);

            Assert.IsFalse(occupancy.IsTaken(_cellA, self));
            Assert.IsTrue(occupancy.IsTaken(_cellB, self));
            Assert.AreEqual(other, occupancy.OccupantAt(_cellB, self));
            Assert.AreEqual(CellOccupancy.None, occupancy.OccupantAt(_cellA, self));
        }

        [Test]
        public void OccupantAt_TwoOnOneCell_GivesLowerNumber()
        {
            var occupancy = new CellOccupancy();
            int first = occupancy.Register();
            int second = occupancy.Register();
            occupancy.Set(second, _cellA, _cellA);
            occupancy.Set(first, _cellB, _cellA);

            Assert.AreEqual(first, occupancy.OccupantAt(_cellA, CellOccupancy.None));
            Assert.AreEqual(second, occupancy.OccupantAt(_cellA, first));
        }

        [Test]
        public void Set_Again_ForgetsPreviousCells()
        {
            var occupancy = new CellOccupancy();
            int walker = occupancy.Register();
            occupancy.Set(walker, _cellA, _cellB);
            occupancy.Set(walker, _cellC, _cellC);

            Assert.IsFalse(occupancy.IsTaken(_cellA, CellOccupancy.None));
            Assert.IsFalse(occupancy.IsTaken(_cellB, CellOccupancy.None));
            Assert.IsTrue(occupancy.TryGetCells(walker, out Vector2Int standing, out Vector2Int heading));
            Assert.AreEqual(_cellC, standing);
            Assert.AreEqual(_cellC, heading);
        }

        [Test]
        public void Remove_OneOccupant_FreesOnlyItsCells()
        {
            var occupancy = new CellOccupancy();
            int gone = occupancy.Register();
            int stays = occupancy.Register();
            occupancy.Set(gone, _cellA, _cellA);
            occupancy.Set(stays, _cellB, _cellB);

            occupancy.Remove(gone);

            Assert.IsFalse(occupancy.IsTaken(_cellA, CellOccupancy.None));
            Assert.IsTrue(occupancy.IsTaken(_cellB, CellOccupancy.None));
            Assert.IsFalse(occupancy.TryGetCells(gone, out _, out _));
        }

        [Test]
        public void Clear_RegionChanged_ForgetsCellsKeepsNumbers()
        {
            var occupancy = new CellOccupancy();
            int walker = occupancy.Register();
            occupancy.Set(walker, _cellA, _cellB);

            occupancy.Clear();

            Assert.IsFalse(occupancy.IsTaken(_cellA, CellOccupancy.None));
            Assert.IsFalse(occupancy.IsTaken(_cellB, CellOccupancy.None));
            Assert.AreEqual(1, occupancy.OccupantCount);
            occupancy.Set(walker, _cellC, _cellC);
            Assert.IsTrue(occupancy.IsTaken(_cellC, CellOccupancy.None), "지운 뒤에도 같은 번호로 적는다");
        }

        [Test]
        public void Constructor_Reserved_GivesThoseNumbersFirst()
        {
            var occupancy = new CellOccupancy(1);

            Assert.AreEqual(1, occupancy.OccupantCount);
            Assert.AreEqual(1, occupancy.Register(), "미리 준 번호 다음부터 준다");
            occupancy.Set(0, _cellA, _cellA);
            Assert.IsTrue(occupancy.IsTaken(_cellA, CellOccupancy.None));
        }

        [Test]
        public void IsTakenByOthers_OwnRangeAndPlayer_AreIgnored()
        {
            var occupancy = new CellOccupancy(1);
            const int player = 0;
            int ownFirst = occupancy.Register();
            occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(player, _cellA, _cellA);
            occupancy.Set(ownFirst, _cellB, _cellB);
            occupancy.Set(ownFirst + 1, _cellB, _cellC);
            occupancy.Set(other, new Vector2Int(5, 5), new Vector2Int(5, 5));

            Assert.IsFalse(occupancy.IsTakenByOthers(_cellA, ownFirst, 2, player), "따로 보는 플레이어의 칸");
            Assert.IsFalse(occupancy.IsTakenByOthers(_cellB, ownFirst, 2, player), "제 것들의 칸");
            Assert.IsFalse(occupancy.IsTakenByOthers(_cellC, ownFirst, 2, player), "제 것의 향하는 칸");
            Assert.IsTrue(occupancy.IsTakenByOthers(new Vector2Int(5, 5), ownFirst, 2, player), "남의 칸");
        }

        [Test]
        public void Set_UnknownOccupant_Throws()
        {
            var occupancy = new CellOccupancy();
            occupancy.Register();

            Assert.Throws<ArgumentOutOfRangeException>(() => occupancy.Set(1, _cellA, _cellA));
            Assert.Throws<ArgumentOutOfRangeException>(() => occupancy.Remove(CellOccupancy.None));
        }

        [Test]
        public void SetAndIsTaken_EveryFrameCalls_DoNotAllocate()
        {
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            TestDelegate measured = () =>
            {
                occupancy.Set(self, _cellA, _cellB);
                occupancy.Set(other, _cellC, _cellC);
                occupancy.IsTaken(_cellB, other);
                occupancy.OccupantAt(_cellC, self);
                occupancy.IsTakenByOthers(_cellC, self, 1, CellOccupancy.None);
                occupancy.Remove(other);
                occupancy.Clear();
            };
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }
    }
}
