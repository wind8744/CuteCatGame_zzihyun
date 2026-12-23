using System.Collections.Generic;
using System.Text;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 진짜 목표 표와 판정을 새 게임부터 축사까지 따라가 본다 (M10f). 마을은 GuideVillageSim 이고 값과 철은 진짜 에셋의 것이다. 씬에서 하는 같은 주행은 GuideFollowTests 다.
    /// 여기서는 규칙의 결과를 본다: 며칠이 걸리는지, 헛걸음이 얼마인지, 첫날에 무엇을 심었든, 가방이 찼든, 시킨 대로 하지 않든 막다른 길에 서지 않는지.
    /// </summary>
    public sealed class GuideRanchPlanTests
    {
        private const string CatnipSeeds = "CatnipSeeds";
        private const string CarrotSeeds = "CarrotSeeds";
        private const string Clover = "Clover";
        private const string Minnow = "Minnow";
        private const int DaysPerSeason = 28;
        private const int StartingSeeds = 6;
        private const int PlantedOnDayOne = 4;
        private const int QuestCoins = 500;

        [TestCase(CatnipSeeds, 8)]
        [TestCase(CarrotSeeds, 10)]
        public void FollowingTheGuide_OpensTheRanchInTime(string firstSeedId, int latestDay)
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var village = new GuideVillageSim(seed) { FirstSeedId = firstSeedId };
                Assert.LessOrEqual(village.Play(DaysPerSeason), latestDay, village.Log);
                Assert.LessOrEqual(village.Crossings, 4 * village.Day, "마을과 농장과 집을 하루에 한 바퀴 넘게 돌았다\n" + village.Log);
                AssertNothingWasted(village);
            }
        }

        [Test]
        public void EveryChoiceOnDayOne_OpensTheRanchByDayTen()
        {
            // 첫날에는 캣닙과 당근을 여섯씩 준다. 넷부터 다 심는 것까지 모든 조합이다. 고침 3 앞에서는 당근이 많은 열세 칸이 13–21일이었다.
            var table = new StringBuilder("첫날의 캣닙 (줄) 과 당근 (칸) 마다 축사를 고친 날");
            int latest = 0;
            for (int catnip = 0; catnip <= StartingSeeds; catnip++)
            {
                table.Append('\n').Append(catnip).Append(':');
                for (int carrot = 0; carrot <= StartingSeeds; carrot++)
                {
                    if (catnip + carrot < PlantedOnDayOne)
                    {
                        table.Append("   -");
                        continue;
                    }

                    GuideVillageSim village = new GuideVillageSim(1) { FirstSeedId = CatnipSeeds }.PlantOnDayOne(CatnipSeeds, catnip, CarrotSeeds, carrot);
                    int day = village.Play(DaysPerSeason);
                    latest = System.Math.Max(latest, day);
                    table.Append(day.ToString().PadLeft(4));
                    AssertNothingWasted(village);
                }
            }

            TestContext.Out.WriteLine(table);
            Assert.LessOrEqual(latest, 10, table.ToString());
        }

        [Test]
        public void MoneyIsThereButNotTheSeeds_WildGoodsInTheBag_NeitherPaysNorSellsThem([Values(QuestCoins, QuestCoins + 40)] int coins)
        {
            var village = new GuideVillageSim(1) { Day = 5, Coins = coins };
            village.SkipFirstDays();
            village.Give(Clover, 1);
            village.Give(Minnow, 2);
            Assert.AreNotEqual(GuideTarget.Board, village.Pick().Target);
            Assert.LessOrEqual(village.Play(DaysPerSeason), 14, village.Log);
            AssertNothingWasted(village);
        }

        [Test]
        public void FullBag_StillOpensTheRanch_AndNeverAsksForWhatDoesNotFit([Values(0, 1, 2)] int emptySlots)
        {
            foreach (string firstSeedId in new[] { CatnipSeeds, CarrotSeeds })
            {
                var village = new GuideVillageSim(1) { FirstSeedId = firstSeedId };
                village.FillWithFurniture(emptySlots);
                Assert.LessOrEqual(village.Play(DaysPerSeason), 14, village.Log);
                Assert.AreEqual(0, village.Refusals, "가방에 안 들어가는 것을 시켰다\n" + village.Log);
                Assert.AreEqual(0, village.PaidTooEarlyDay, village.Log);
            }
        }

        [TestCase(DaysPerSeason - 6, TestName = "LaterStart_LastWeekOfSpring")]
        [TestCase(DaysPerSeason + 1, TestName = "LaterStart_Summer")]
        [TestCase(2 * DaysPerSeason + 1, TestName = "LaterStart_Autumn")]
        [TestCase(3 * DaysPerSeason + 1, TestName = "LaterStart_Winter")]
        public void LaterStart_ReachesTheRanchByNextSpring(int day)
        {
            // 옛 저장에서 켠 사람이다. 철이 아닌 줄은 기다리고, 늦어도 다음 봄에는 끝난다.
            foreach (int coins in new[] { 0, 100, QuestCoins })
            {
                var village = new GuideVillageSim(1) { Day = day };
                village.LoseEverything(coins);
                Assert.LessOrEqual(village.Play(6 * DaysPerSeason), 4 * DaysPerSeason + 16, village.Log);
                AssertNothingWasted(village);
            }
        }

        [Test]
        public void NotFollowing_NeverReachesADeadEnd()
        {
            // 날을 건너뛰고, 산다던 것을 덜 사고, 시키지 않은 때에 거두고 심고 다 팔고 딴 데 쓴다. 그래도 거의 다 봄 안에 닿고, 못 닿은 판도 철을 넘겨서는 닿는다.
            var days = new List<int>();
            for (int seed = 1; seed <= 300; seed++)
            {
                var village = new GuideVillageSim(seed) { Whim = 0.04, Sloppiness = 0.25, Laziness = 0.2 };
                int day = village.Play(6 * DaysPerSeason);
                Assert.LessOrEqual(day, 5 * DaysPerSeason, "막다른 길이다: 판 " + seed + village.Log);
                days.Add(day);
            }

            days.Sort();
            int late = days.FindAll(day => day > DaysPerSeason).Count;
            TestContext.Out.WriteLine(
                "축사를 고친 날: 가운데 " + days[days.Count / 2] + ", 아흔째 " + days[days.Count * 9 / 10] + ", 끝 " + days[days.Count - 1] + ", 봄을 넘긴 판 " + late);
            Assert.LessOrEqual(days[days.Count / 2], 14, "제멋대로 하는 사람의 가운데 값");
            Assert.LessOrEqual(late, days.Count / 50, "봄 안에 닿지 못한 판이 많다");
        }

        [Test]
        public void SoldEverythingAndSpentEverything_StillReachesTheRanch([Values(0, 5, 15)] int coins)
        {
            var village = new GuideVillageSim(1) { Day = 2 };
            village.LoseEverything(coins);
            Assert.LessOrEqual(village.Play(DaysPerSeason), DaysPerSeason, village.Log);
        }

        // 시킨 대로만 한 판에서: 씨앗 값 없이 재화를 내지 않았고, 의뢰의 들의 것을 팔지 않았고, 할 수 없는 일을 시키지 않았다.
        private static void AssertNothingWasted(GuideVillageSim village)
        {
            Assert.AreEqual(0, village.PaidTooEarlyDay, "씨앗 값이 모자란데 재화를 냈다\n" + village.Log);
            Assert.AreEqual(0, village.QuestGoodsSold, "의뢰에 낼 것을 상자에 넣게 했다\n" + village.Log);
            Assert.AreEqual(0, village.Refusals, "할 수 없는 일을 시켰다\n" + village.Log);
        }
    }
}
