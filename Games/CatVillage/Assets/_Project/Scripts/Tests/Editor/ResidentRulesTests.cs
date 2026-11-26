using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>주민의 시간대와 대사를 고르는 순수 함수를 Unity 없이 확인한다.</summary>
    public sealed class ResidentRulesTests
    {
        private const int MinutesPerDay = 1440;
        private const int TierCount = 6;
        private const int LinesPerTier = 2;

        [TestCase(360, 0)]
        [TestCase(599, 0)]
        [TestCase(600, 1)]
        [TestCase(1019, 1)]
        [TestCase(1020, 2)]
        [TestCase(1199, 2)]
        [TestCase(1200, 3)]
        [TestCase(1440, 3)]
        [TestCase(359, 3)]
        [TestCase(0, 3)]
        public void FindSlot_MinuteOfDay_ReturnsLastSlotStartedByThen(int minuteOfDay, int expectedSlot)
        {
            // 첫 시작(06:00)보다 이르면 전날 밤에서 이어지는 마지막 시간대다.
            int[] startMinutes = CreateFourSlots();

            Assert.AreEqual(expectedSlot, ResidentRules.FindSlot(startMinutes, minuteOfDay));
        }

        [TestCase(359, 2)]
        [TestCase(600, 1)]
        [TestCase(1020, 2)]
        [TestCase(1200, 2)]
        public void FindSlot_CountShorterThanArray_StaysBelowCount(int minuteOfDay, int expectedSlot)
        {
            // 일과 배열의 길이가 어긋난 에셋: 앞의 세 시간대만 쓴다.
            int[] startMinutes = CreateFourSlots();

            Assert.AreEqual(expectedSlot, ResidentRules.FindSlot(startMinutes, 3, minuteOfDay));
        }

        [Test]
        public void FindSlot_CountOutOfRange_IsClampedOrNoSlot()
        {
            int[] startMinutes = CreateFourSlots();

            Assert.AreEqual(3, ResidentRules.FindSlot(startMinutes, 9, 1200));
            Assert.AreEqual(-1, ResidentRules.FindSlot(startMinutes, 0, 600));
            Assert.AreEqual(-1, ResidentRules.FindSlot(null, 3, 600));
        }

        [Test]
        public void FindSlot_SingleSlot_IsAlwaysThatSlot()
        {
            int[] startMinutes = { 480 };

            Assert.AreEqual(0, ResidentRules.FindSlot(startMinutes, 0));
            Assert.AreEqual(0, ResidentRules.FindSlot(startMinutes, 480));
            Assert.AreEqual(0, ResidentRules.FindSlot(startMinutes, MinutesPerDay));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FindSlot_NoSlots_ReturnsMinusOne(bool isNull)
        {
            int[] startMinutes = isNull ? null : new int[0];

            Assert.AreEqual(-1, ResidentRules.FindSlot(startMinutes, 600));
        }

        [Test]
        public void FindSlot_EveryMinute_DoesNotAllocate()
        {
            int[] startMinutes = CreateFourSlots();

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            int sum = 0;
            TestDelegate measured = () =>
            {
                for (int minute = 0; minute <= MinutesPerDay; minute++)
                {
                    sum += ResidentRules.FindSlot(startMinutes, minute);
                }
            };
            measured();
            int expectedSum = sum;
            Assert.Greater(expectedSum, 0, "준비: 시간대 번호의 합이 0 보다 커야 한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(expectedSum * 2, sum, "재는 호출이 돌지 않았다");
        }

        [TestCase(0, 1, 0)]
        [TestCase(0, 2, 1)]
        [TestCase(0, 3, 0)]
        [TestCase(3, 1, 6)]
        [TestCase(3, 2, 7)]
        [TestCase(5, 4, 11)]
        [TestCase(9, 1, 10)]
        [TestCase(-1, 2, 1)]
        public void PickLineIndex_LevelAndDay_PicksLineOfThatLevel(int level, int day, int expectedIndex)
        {
            // 단계가 범위를 벗어나면 가장 가까운 단계로 잘라 넣는다.
            Assert.AreEqual(expectedIndex, ResidentRules.PickLineIndex(level, day, TierCount, LinesPerTier));
        }

        [TestCase(1, 0, LinesPerTier)]
        [TestCase(1, TierCount, 0)]
        [TestCase(0, TierCount, LinesPerTier)]
        public void PickLineIndex_InvalidArgument_Throws(int day, int tierCount, int linesPerTier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => ResidentRules.PickLineIndex(0, day, tierCount, linesPerTier));
        }

        // 06:00, 10:00, 17:00, 20:00.
        private static int[] CreateFourSlots()
        {
            return new[] { 360, 600, 1020, 1200 };
        }
    }
}
