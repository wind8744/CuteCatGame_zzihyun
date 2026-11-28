using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 채집 자리마다 마지막으로 주운 날짜를 적는 장부를 Unity 오브젝트 없이 확인한다.
    /// 오늘 주웠는가는 그 날짜가 오늘과 같은가다. 날이 바뀌어도 지우는 것이 없다.
    /// </summary>
    public sealed class ForageLedgerTests
    {
        private const string VillageId = "Village";
        private const string FarmId = "Farm";

        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;

        // 지금 지도의 채집 자리의 수.
        private const int SpotCount = 8;

        [Test]
        public void New_Ledger_IsEmpty()
        {
            var ledger = new ForageLedger();

            Assert.AreEqual(0, ledger.Count);
            Assert.AreEqual(0, ledger.CountPickedOn(ThirdDay));
            Assert.IsFalse(ledger.IsPicked(VillageId, new Vector2Int(1, 11), ThirdDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetRegionId(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetCell(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetPickedDay(-1));
        }

        [Test]
        public void MarkPicked_NewSpot_IsPickedOnThatDay()
        {
            var cell = new Vector2Int(1, 11);
            var ledger = new ForageLedger();

            Assert.IsTrue(ledger.MarkPicked(VillageId, cell, ThirdDay));

            Assert.AreEqual(1, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, cell, ThirdDay));
            Assert.AreEqual(VillageId, ledger.GetRegionId(0));
            Assert.AreEqual(cell, ledger.GetCell(0));
            Assert.AreEqual(ThirdDay, ledger.GetPickedDay(0));
        }

        [Test]
        public void IsPicked_OtherDayOrOtherSpot_ReturnsFalse()
        {
            var cell = new Vector2Int(1, 11);
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, cell, ThirdDay);

            Assert.IsFalse(ledger.IsPicked(VillageId, cell, FourthDay), "다음 날");
            Assert.IsFalse(ledger.IsPicked(VillageId, new Vector2Int(2, 11), ThirdDay), "옆 칸");
            Assert.IsFalse(ledger.IsPicked(FarmId, cell, ThirdDay), "다른 지역의 같은 칸");
        }

        [Test]
        public void MarkPicked_SameSpotSameDay_ReturnsFalse()
        {
            var cell = new Vector2Int(1, 11);
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, cell, ThirdDay);

            Assert.IsFalse(ledger.MarkPicked(VillageId, cell, ThirdDay));

            Assert.AreEqual(1, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, cell, ThirdDay));
        }

        [Test]
        public void MarkPicked_SameSpotLaterDay_MovesTheDay()
        {
            var cell = new Vector2Int(1, 11);
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, cell, ThirdDay);

            Assert.IsTrue(ledger.MarkPicked(VillageId, cell, FifthDay));

            // 기록이 늘지 않는다. 날짜만 옮겨진다.
            Assert.AreEqual(1, ledger.Count);
            Assert.IsFalse(ledger.IsPicked(VillageId, cell, ThirdDay));
            Assert.IsTrue(ledger.IsPicked(VillageId, cell, FifthDay));
            Assert.AreEqual(FifthDay, ledger.GetPickedDay(0));
        }

        [Test]
        public void CountPickedOn_MixedDays_CountsOnlyThatDay()
        {
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, new Vector2Int(1, 11), ThirdDay);
            ledger.MarkPicked(FarmId, new Vector2Int(10, 4), ThirdDay);
            ledger.MarkPicked(VillageId, new Vector2Int(16, 6), FourthDay);

            Assert.AreEqual(2, ledger.CountPickedOn(ThirdDay));
            Assert.AreEqual(1, ledger.CountPickedOn(FourthDay));
            Assert.AreEqual(0, ledger.CountPickedOn(FifthDay));
        }

        [TestCase(null, 3)]
        [TestCase("", 3)]
        [TestCase("Village", 0)]
        public void MarkPicked_InvalidArguments_Throws(string regionId, int day)
        {
            var ledger = new ForageLedger();

            // 날짜가 틀린 것은 ArgumentOutOfRangeException 이다 (ArgumentException 의 한 갈래).
            Assert.Catch<ArgumentException>(() => ledger.MarkPicked(regionId, new Vector2Int(1, 11), day));

            Assert.AreEqual(0, ledger.Count);
        }

        [Test]
        public void IsPicked_NullOrEmptyRegion_ReturnsFalse()
        {
            var cell = new Vector2Int(1, 11);
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, cell, ThirdDay);

            Assert.IsFalse(ledger.IsPicked(null, cell, ThirdDay));
            Assert.IsFalse(ledger.IsPicked(string.Empty, cell, ThirdDay));
        }

        [Test]
        public void IsPicked_EightSpots_DoesNotAllocate()
        {
            var ledger = new ForageLedger();
            for (int i = 0; i < SpotCount; i++)
            {
                ledger.MarkPicked(i % 2 == 0 ? VillageId : FarmId, new Vector2Int(i, i + 2), ThirdDay);
            }

            // 마지막 자리를 물어 여덟 줄을 전부 훑게 한다.
            var lastCell = new Vector2Int(SpotCount - 1, SpotCount + 1);

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool picked = false;
            TestDelegate measured = () => { picked = ledger.IsPicked(FarmId, lastCell, ThirdDay); };
            measured();
            Assert.IsTrue(picked, "준비: 마지막 자리가 주워져 있어야 한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }
    }
}
