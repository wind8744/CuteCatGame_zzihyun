using System;
using System.Globalization;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 동물마다 날짜 셋(돌본 날, 산출물이 생긴 날, 주운 날)을 적는 장부를 Unity 오브젝트 없이 확인한다.
    /// 돌본 다음 날 아침부터 산출물이 놓여 있고, 한 동물은 하루에 한 번만 내주고, 날이 바뀌어도 지우는 것이 없다.
    /// </summary>
    public sealed class RanchLedgerTests
    {
        private const int AnimalCount = 3;

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;
        private const int SixthDay = 6;
        private const int SeventhDay = 7;
        private const int EighthDay = 8;

        // 16번: 날마다 줍고 돌보는 날의 수.
        private const int EveryDayCount = 30;

        // 18번: 돌봄과 줍기의 무늬가 여덟 비트씩이고, 그 무늬를 날 1 ~ 9 로 돌린다.
        // 돌봄의 비트는 날 1 ~ 8, 줍기의 비트는 날 2 ~ 9 다 (날 1 에는 주울 것이, 날 9 의 돌봄에는 볼 다음 날이 없다).
        private const int PatternBits = 8;
        private const int PatternCount = 1 << PatternBits;
        private const int ScheduleDays = PatternBits + 1;

        [Test]
        public void Constructor_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RanchLedger(-1));

            var empty = new RanchLedger(0);
            Assert.AreEqual(0, empty.AnimalCount);
            Assert.AreEqual(0, empty.CountCollectedOn(FirstDay));
        }

        // ---- 축사의 단계 (M11) ----

        [Test]
        public void Constructor_WithLevels_RejectsBadInput()
        {
            Assert.Throws<ArgumentNullException>(() => new RanchLedger(null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RanchLedger(new[] { 0, 0 }, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RanchLedger(new[] { 0, -1 }, 1));
        }

        [Test]
        public void NewLedger_WithoutLevels_HasEveryAnimalAndCannotExpand()
        {
            var ledger = new RanchLedger(AnimalCount);

            Assert.AreEqual(0, ledger.Level);
            Assert.AreEqual(0, ledger.MaxLevel);
            Assert.AreEqual(AnimalCount, ledger.ActiveCount);
            Assert.IsFalse(ledger.Expand(), "넓힐 수 없는 장부가 넓어졌다");
            Assert.AreEqual(0, ledger.Level);
        }

        [Test]
        public void Expand_BringsTheAnimalsOfEachLevelAndStopsAtTheLast()
        {
            // 에셋의 표와 같은 모양: 처음 셋, 1 단계에 둘, 2 단계에 셋.
            int[] levels = { 0, 0, 0, 1, 1, 2, 2, 2 };
            var ledger = new RanchLedger(levels, 2);

            // 받은 배열을 베껴 둔다. 밖에서 고쳐도 장부는 그대로다.
            levels[0] = 2;

            Assert.AreEqual(8, ledger.AnimalCount, "기록의 자리는 처음부터 모든 동물만큼 있다");
            Assert.AreEqual(3, ledger.ActiveCount, "0 단계");
            Assert.AreEqual(0, ledger.GetAnimalLevel(0));
            Assert.AreEqual(1, ledger.GetAnimalLevel(4));
            Assert.AreEqual(2, ledger.GetAnimalLevel(7));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetAnimalLevel(8));

            Assert.IsTrue(ledger.Expand());
            Assert.AreEqual(1, ledger.Level);
            Assert.AreEqual(5, ledger.ActiveCount, "1 단계");

            Assert.IsTrue(ledger.Expand());
            Assert.AreEqual(2, ledger.Level);
            Assert.AreEqual(8, ledger.ActiveCount, "2 단계");

            Assert.IsFalse(ledger.Expand(), "끝 단계에서 더 넓어졌다");
            Assert.AreEqual(2, ledger.Level);

            // 어느 단계의 수든 물을 수 있다. 아무것도 바꾸지 않는다.
            Assert.AreEqual(0, ledger.CountAt(-1));
            Assert.AreEqual(3, ledger.CountAt(0));
            Assert.AreEqual(5, ledger.CountAt(1));
            Assert.AreEqual(8, ledger.CountAt(2));
            Assert.AreEqual(8, ledger.CountAt(9));
        }

        [Test]
        public void Expand_KeepsTheRecordsOfTheAnimalsAlreadyThere()
        {
            var ledger = new RanchLedger(new[] { 0, 0, 1 }, 1);
            ledger.Tend(0, FirstDay);
            ledger.Tend(1, FirstDay);
            ledger.Collect(1, SecondDay);

            Assert.IsTrue(ledger.Expand());

            AssertDays(ledger, 0, FirstDay, RanchLedger.NoDay, RanchLedger.NoDay);
            AssertDays(ledger, 1, RanchLedger.NoDay, RanchLedger.NoDay, SecondDay);
            AssertDays(ledger, 2, RanchLedger.NoDay, RanchLedger.NoDay, RanchLedger.NoDay);
        }

        [Test]
        public void CountAt_StopsAtTheFirstAnimalOfALaterLevel()
        {
            // 단계가 번호를 따라 줄면 (잘못 만든 표) 뒤의 낮은 단계의 동물은 세지 않는다: 있는 동물은 언제나 앞에서부터 이어진 번호다.
            var ledger = new RanchLedger(new[] { 0, 1, 0 }, 1);

            Assert.AreEqual(1, ledger.ActiveCount);
            Assert.IsTrue(ledger.Expand());
            Assert.AreEqual(3, ledger.ActiveCount);
        }

        [Test]
        public void SetLevel_OnlyRaisesWithinTheLastLevel()
        {
            var ledger = new RanchLedger(new[] { 0, 1, 2 }, 2);

            ledger.SetLevel(1);
            Assert.AreEqual(1, ledger.Level);
            ledger.SetLevel(1);
            Assert.AreEqual(1, ledger.Level, "같은 단계로 두는 것은 된다");

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.SetLevel(0), "단계는 내려가지 않는다");
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.SetLevel(3), "끝 단계를 넘지 않는다");
            Assert.AreEqual(1, ledger.Level);
        }

        [Test]
        public void NewLedger_NothingTendedNoProduct()
        {
            var ledger = new RanchLedger(AnimalCount);

            Assert.AreEqual(AnimalCount, ledger.AnimalCount);
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(ledger.IsTendedOn(i, FirstDay));
                Assert.IsFalse(ledger.IsTendedOn(i, FifthDay));
                Assert.IsFalse(ledger.HasProduct(i, FirstDay));
                Assert.IsFalse(ledger.HasProduct(i, FifthDay));
                AssertDays(ledger, i, RanchLedger.NoDay, RanchLedger.NoDay, RanchLedger.NoDay);
            }

            Assert.AreEqual(0, RanchLedger.NoDay);
        }

        [Test]
        public void Tend_FirstTimeToday_MarksOnlyThatAnimal()
        {
            var ledger = new RanchLedger(AnimalCount);

            Assert.IsTrue(ledger.Tend(1, FourthDay));

            Assert.IsTrue(ledger.IsTendedOn(1, FourthDay));
            Assert.IsFalse(ledger.IsTendedOn(0, FourthDay));
            Assert.IsFalse(ledger.IsTendedOn(2, FourthDay));
            AssertDays(ledger, 0, 0, 0, 0);
            AssertDays(ledger, 1, FourthDay, 0, 0);
            AssertDays(ledger, 2, 0, 0, 0);

            // 다음 날에는 다시 돌보지 않은 것이다.
            Assert.IsFalse(ledger.IsTendedOn(1, FifthDay));
        }

        [Test]
        public void Tend_TwiceSameDay_SecondReturnsFalse()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsFalse(ledger.Tend(0, FourthDay));

            AssertDays(ledger, 0, FourthDay, 0, 0);
        }

        [Test]
        public void HasProduct_OnTheTendedDay_IsFalse()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsFalse(ledger.HasProduct(0, FourthDay));
        }

        [Test]
        public void HasProduct_TheDayAfterTend_IsTrue()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsTrue(ledger.HasProduct(0, FifthDay));
            Assert.IsFalse(ledger.HasProduct(1, FifthDay), "돌보지 않은 동물");
        }

        [Test]
        public void HasProduct_DaysLaterUncollected_IsStillTrue()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            // 앱을 꺼 둔 사흘 뒤. 그동안 장부를 건드린 것이 없다.
            Assert.IsTrue(ledger.HasProduct(0, EighthDay));
            AssertDays(ledger, 0, FourthDay, 0, 0);
        }

        [Test]
        public void Collect_WithProduct_ClearsItAndRecordsTheDay()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsTrue(ledger.Collect(0, FifthDay));

            Assert.IsFalse(ledger.HasProduct(0, FifthDay));
            Assert.AreEqual(FifthDay, ledger.GetCollectedDay(0));
            Assert.AreEqual(0, ledger.GetTendedDay(0));
            Assert.AreEqual(0, ledger.GetReadyDay(0));
        }

        [Test]
        public void Collect_WithoutProduct_ReturnsFalse()
        {
            var ledger = new RanchLedger(AnimalCount);

            Assert.IsFalse(ledger.Collect(0, FourthDay), "새 장부");
            AssertDays(ledger, 0, 0, 0, 0);

            ledger.Tend(0, FourthDay);

            Assert.IsFalse(ledger.Collect(0, FourthDay), "돌본 그날");
            AssertDays(ledger, 0, FourthDay, 0, 0);
        }

        [Test]
        public void Collect_TwiceSameDay_SecondReturnsFalse()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);
            ledger.Collect(0, FifthDay);

            Assert.IsFalse(ledger.Collect(0, FifthDay));

            AssertDays(ledger, 0, 0, 0, FifthDay);
        }

        [Test]
        public void TendThenCollect_OnProductDay_KeepsTomorrowsProduct()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsTrue(ledger.Tend(0, FifthDay));
            Assert.IsTrue(ledger.HasProduct(0, FifthDay), "어제의 돌봄이 낸 것은 오늘 돌봐도 남아 있다");
            Assert.IsTrue(ledger.Collect(0, FifthDay));

            Assert.IsFalse(ledger.HasProduct(0, FifthDay), "그날은 더 없다");
            Assert.IsFalse(ledger.Collect(0, FifthDay), "그날은 더 없다");
            Assert.IsTrue(ledger.IsTendedOn(0, FifthDay));
            Assert.IsTrue(ledger.HasProduct(0, SixthDay), "오늘의 돌봄은 내일의 것이다");
        }

        [Test]
        public void CollectThenTend_OnProductDay_KeepsTomorrowsProduct()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);

            Assert.IsTrue(ledger.Collect(0, FifthDay));
            Assert.IsTrue(ledger.Tend(0, FifthDay));

            Assert.IsFalse(ledger.HasProduct(0, FifthDay), "그날은 더 없다");
            Assert.IsFalse(ledger.Collect(0, FifthDay), "그날은 더 없다");
            Assert.IsTrue(ledger.HasProduct(0, SixthDay), "오늘의 돌봄은 내일의 것이다");
        }

        [Test]
        public void Tend_ManyDaysWithoutCollecting_LeavesOne()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, SecondDay);
            ledger.Tend(0, ThirdDay);

            Assert.IsTrue(ledger.Collect(0, FourthDay));
            Assert.IsFalse(ledger.Collect(0, FourthDay));

            // 두 번의 돌봄이 하나가 됐다. 쌓이지 않는다.
            Assert.IsFalse(ledger.HasProduct(0, FifthDay));
        }

        [Test]
        public void NotTendedYesterday_NoNewProduct()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FirstDay);
            ledger.Collect(0, SecondDay);

            Assert.IsFalse(ledger.HasProduct(0, ThirdDay));
            Assert.IsFalse(ledger.HasProduct(0, FourthDay));
        }

        [Test]
        public void CountCollectedOn_CountsAnimalsCollectedThatDay()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, FourthDay);
            ledger.Tend(1, FourthDay);
            ledger.Tend(2, FourthDay);

            Assert.IsTrue(ledger.Collect(0, FifthDay));
            Assert.IsTrue(ledger.Collect(2, FifthDay));
            Assert.IsTrue(ledger.Collect(1, SixthDay));

            Assert.AreEqual(2, ledger.CountCollectedOn(FifthDay));
            Assert.AreEqual(1, ledger.CountCollectedOn(SixthDay));
            Assert.AreEqual(0, ledger.CountCollectedOn(SeventhDay));
        }

        [Test]
        public void EveryDay_CollectAndTend_YieldsOnePerDay()
        {
            var ledger = new RanchLedger(AnimalCount);

            int collected = 0;
            for (int day = FirstDay; day <= EveryDayCount; day++)
            {
                if (ledger.Collect(0, day))
                {
                    collected++;
                    Assert.Greater(day, FirstDay, "첫날에는 주울 것이 없다");
                }

                Assert.IsTrue(ledger.Tend(0, day), "날마다 한 번 돌본다");
            }

            // 날 2 ~ 30 에 하나씩이다.
            Assert.AreEqual(EveryDayCount - 1, collected);
        }

        [Test]
        public void Methods_IndexOrDayOutOfRange_Throw()
        {
            var ledger = new RanchLedger(AnimalCount);
            int[] badIndexes = { -1, AnimalCount };

            foreach (int index in badIndexes)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetTendedDay(index));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetReadyDay(index));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetCollectedDay(index));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.IsTendedOn(index, FirstDay));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.HasProduct(index, FirstDay));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Tend(index, FirstDay));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Collect(index, FirstDay));
                Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Set(index, 0, 0, 0));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Tend(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Collect(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Set(0, -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Set(0, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Set(0, 0, 0, -1));

            AssertDays(ledger, 0, 0, 0, 0);
        }

        [Test]
        public void Schedules_AllEightDayPatterns_MatchTheMorningRule()
        {
            // 기준 모형은 참거짓 하나다: 아침마다 "어제 돌봤으면 산출물이 있다", 줍기는 그것을 돌려주고 없앤다.
            // 장부는 날짜 셋으로 같은 답을 내야 한다. 어긋난 첫 무늬에서 멈추고 그 무늬를 적는다.
            string mismatch = null;
            for (int tendPattern = 0; tendPattern < PatternCount && mismatch == null; tendPattern++)
            {
                for (int collectPattern = 0; collectPattern < PatternCount && mismatch == null; collectPattern++)
                {
                    mismatch = RunSchedule(tendPattern, collectPattern, true)
                        ?? RunSchedule(tendPattern, collectPattern, false);
                }
            }

            Assert.IsNull(mismatch, mismatch);
        }

        [Test]
        public void TakeProduct_YesterdaysCare_ClearsProductAndLeavesCollectedDay()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, ThirdDay);

            bool taken = ledger.TakeProduct(0, FourthDay);

            // 플레이어가 주운 것이 아니다. 주운 날은 그대로고 그날 주운 수에 들지 않는다.
            Assert.IsTrue(taken);
            Assert.IsFalse(ledger.HasProduct(0, FourthDay));
            AssertDays(ledger, 0, 0, 0, 0);
            Assert.AreEqual(0, ledger.CountCollectedOn(FourthDay));
        }

        [Test]
        public void TakeProduct_NoProduct_ReturnsFalseAndChangesNothing()
        {
            var ledger = new RanchLedger(AnimalCount);

            Assert.IsFalse(ledger.TakeProduct(0, FourthDay), "빈 장부");
            AssertDays(ledger, 0, 0, 0, 0);

            // 오늘의 돌봄은 내일의 것이다.
            ledger.Tend(0, FourthDay);

            Assert.IsFalse(ledger.TakeProduct(0, FourthDay), "돌본 그날");
            AssertDays(ledger, 0, FourthDay, 0, 0);
        }

        [Test]
        public void TakeThenTend_ThreeDaysInARow_YieldsOneProductEachDay()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, ThirdDay);

            // 아침마다 어제의 것을 거두고 오늘 돌본다. 날마다 하나가 나온다.
            for (int day = FourthDay; day <= SixthDay; day++)
            {
                Assert.IsTrue(ledger.TakeProduct(0, day), "거두기: 날 " + Text(day));
                Assert.IsTrue(ledger.Tend(0, day), "돌보기: 날 " + Text(day));
            }

            AssertDays(ledger, 0, SixthDay, 0, 0);
        }

        [Test]
        public void TakeProduct_ReadyAndOlderCare_ClearsBothLikeCollect()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, ThirdDay);
            ledger.Tend(0, FourthDay);
            AssertDays(ledger, 0, FourthDay, FourthDay, 0);

            bool taken = ledger.TakeProduct(0, FifthDay);

            // 놓인 것은 하나다. 거두지 못한 날의 돌봄은 함께 지워진다.
            Assert.IsTrue(taken);
            AssertDays(ledger, 0, 0, 0, 0);
            Assert.IsFalse(ledger.HasProduct(0, FifthDay));
        }

        [Test]
        public void TakeProduct_DayBelowOne_Throws()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, ThirdDay);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TakeProduct(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TakeProduct(-1, FourthDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TakeProduct(AnimalCount, FourthDay));

            AssertDays(ledger, 0, ThirdDay, 0, 0);
        }

        // 한 무늬를 날 1 ~ 9 로 돌린다. 어긋나면 그 자리를 적은 글자를, 끝까지 맞으면 null 을 돌려준다.
        private static string RunSchedule(int tendPattern, int collectPattern, bool collectsFirst)
        {
            var ledger = new RanchLedger(1);
            bool has = false;
            bool tendedYesterday = false;
            for (int day = FirstDay; day <= ScheduleDays; day++)
            {
                // 아침: 어제 돌봤으면 산출물이 놓인다. 이미 놓여 있으면 하나 그대로다.
                if (tendedYesterday)
                {
                    has = true;
                }

                tendedYesterday = false;
                if (ledger.HasProduct(0, day) != has)
                {
                    return Describe("아침의 HasProduct", tendPattern, collectPattern, collectsFirst, day);
                }

                bool tends = day <= PatternBits && (tendPattern & (1 << (day - 1))) != 0;
                bool collects = day >= SecondDay && (collectPattern & (1 << (day - SecondDay))) != 0;

                // 하루 안의 걸음은 둘이다. 순서만 바꾼다.
                for (int step = 0; step < 2; step++)
                {
                    bool isCollectStep = (step == 0) == collectsFirst;
                    if (isCollectStep && collects)
                    {
                        bool expected = has;
                        has = false;
                        if (ledger.Collect(0, day) != expected)
                        {
                            return Describe("Collect 의 결과", tendPattern, collectPattern, collectsFirst, day);
                        }

                        // 한 날에 두 번 얻지 못한다.
                        if (ledger.Collect(0, day))
                        {
                            return Describe("같은 날의 둘째 Collect", tendPattern, collectPattern, collectsFirst, day);
                        }
                    }

                    if (!isCollectStep && tends)
                    {
                        tendedYesterday = true;
                        if (!ledger.Tend(0, day))
                        {
                            return Describe("Tend 의 결과", tendPattern, collectPattern, collectsFirst, day);
                        }
                    }

                    if (ledger.HasProduct(0, day) != has)
                    {
                        return Describe("걸음 뒤의 HasProduct", tendPattern, collectPattern, collectsFirst, day);
                    }
                }

                if (ledger.IsTendedOn(0, day) != tends)
                {
                    return Describe("IsTendedOn", tendPattern, collectPattern, collectsFirst, day);
                }
            }

            return null;
        }

        private static string Describe(string what, int tendPattern, int collectPattern, bool collectsFirst, int day)
        {
            return what + " 가 기준 모형과 다르다: 돌봄 무늬 " + Text(tendPattern) + " (비트 0 이 날 1), 줍기 무늬 "
                + Text(collectPattern) + " (비트 0 이 날 2), " + (collectsFirst ? "줍고 돌봄" : "돌보고 줍기") + ", 날 " + Text(day);
        }

        private static void AssertDays(RanchLedger ledger, int index, int tendedDay, int readyDay, int collectedDay)
        {
            Assert.AreEqual(tendedDay, ledger.GetTendedDay(index), "돌본 날: 동물 " + Text(index));
            Assert.AreEqual(readyDay, ledger.GetReadyDay(index), "산출물이 생긴 날: 동물 " + Text(index));
            Assert.AreEqual(collectedDay, ledger.GetCollectedDay(index), "주운 날: 동물 " + Text(index));
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
