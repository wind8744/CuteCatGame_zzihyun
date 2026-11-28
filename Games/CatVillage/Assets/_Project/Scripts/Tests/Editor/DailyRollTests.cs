using System;
using System.Globalization;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 날짜·자리·씨앗에서 주사위를 내는 식을 Unity 없이 확인한다.
    /// 골든 값은 한 번 정해지면 고치지 않는다: 값이 바뀌면 모든 날의 채집물과 물고기가 바뀐다.
    /// </summary>
    public sealed class DailyRollTests
    {
        private const int Seed = 612;
        private const int PercentRange = 100;

        // 범위를 훑어 보는 날과 자리 (채집 자리 여덟 곳의 주사위 열여섯 자리).
        private const int LastScannedDay = 400;
        private const int ScannedSlotCount = 16;

        [TestCase(1, 0, 612, 100, 31)]
        [TestCase(1, 1, 612, 2, 0)]
        [TestCase(2, 5, 612, 100, 20)]
        [TestCase(57, 2201, 612, 100, 18)]
        [TestCase(999999, 15, 612, 100, 21)]
        [TestCase(1, 2200, 612, 100, 58)]
        [TestCase(-5, 3, 612, 7, 3)]
        [TestCase(1, 0, 613, 100, 76)]
        public void Roll_KnownInputs_ReturnsGoldenValue(int day, int slot, int seed, int range, int expected)
        {
            Assert.AreEqual(expected, DailyRoll.Roll(day, slot, seed, range));
        }

        [Test]
        public void Roll_ManyInputs_StaysInRange()
        {
            int[] ranges = { 1, 2, 7, PercentRange };

            for (int day = 1; day <= LastScannedDay; day++)
            {
                for (int slot = 0; slot < ScannedSlotCount; slot++)
                {
                    foreach (int range in ranges)
                    {
                        int roll = DailyRoll.Roll(day, slot, Seed, range);
                        if (roll < 0 || roll >= range)
                        {
                            Assert.Fail(
                                "주사위가 범위를 벗어났다: 날 " + Text(day) + ", 자리 " + Text(slot) + ", 범위 " + Text(range)
                                + " → " + Text(roll));
                        }
                    }

                    // 범위가 1 이면 나올 수 있는 값이 0 하나다.
                    Assert.AreEqual(0, DailyRoll.Roll(day, slot, Seed, 1));
                }
            }
        }

        [Test]
        public void Roll_RangeBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyRoll.Roll(1, 0, Seed, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyRoll.Roll(1, 0, Seed, -1));
        }

        [Test]
        public void Roll_Called_DoesNotAllocate()
        {
            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            int roll = -1;
            TestDelegate measured = () => { roll = DailyRoll.Roll(1, 0, Seed, PercentRange); };
            measured();
            Assert.AreEqual(31, roll, "준비: 골든 값");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
