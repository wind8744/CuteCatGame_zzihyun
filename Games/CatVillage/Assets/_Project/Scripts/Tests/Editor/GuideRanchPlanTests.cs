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
        private const int NotFull = -1;

        // 안내가 게시판을 보이고 의뢰의 것을 모으라 하기 시작하는 날.
        private const int BoardDay = 4;

        [TestCase(CatnipSeeds, 9)]
        [TestCase(CarrotSeeds, 9)]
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
        public void BoardOpenedEarly_LosesNoTime([Values(1, 2, 3)] int openedOn, [Values(CatnipSeeds, CarrotSeeds)] string firstSeedId)
        {
            // 안내보다 먼저 게시판을 열어 본 사람이다. 본 순간부터 상자가 의뢰의 것을 남기면 첫 수입이 없어 11–12일이 걸렸다. 작물까지 넷째 날부터 남겨도 10일이다.
            var village = new GuideVillageSim(1) { FirstSeedId = firstSeedId, BoardOpenedOn = openedOn };
            Assert.LessOrEqual(village.Play(DaysPerSeason), 9, village.Log);
            AssertNothingWasted(village);
        }

        [Test]
        public void LeavingTheVillageHalfway_NeverSellsWhatWasGathered(
            [Values(0, 1, 2, 3)] int openedOn, [Values(CatnipSeeds, CarrotSeeds)] string firstSeedId, [Values] bool isPressingBox)
        {
            // 넷째 날에 안내대로 게시판을 보고 클로버나 피라미를 몇 개 모으다 말고 농장으로 돌아온다. 게시판을 며칠 먼저 스스로 본 사람도 같다.
            // 앞 규칙에서는 상자가 다섯째 날부터 남겨, 돌아온 농장의 목표가 "출하 상자에 넣기" 였고 모은 것이 한 번에 다 팔렸다 (고침 7).
            for (int seed = 1; seed <= 3; seed++)
            {
                for (int gathers = 1; gathers <= 6; gathers++)
                {
                    var village = new GuideVillageSim(seed)
                    {
                        FirstSeedId = firstSeedId, BoardOpenedOn = openedOn, LeavesVillageOn = BoardDay, LeavesAfter = gathers, PressesBoxOnLeaving = isPressingBox,
                    };
                    Assert.LessOrEqual(village.Play(DaysPerSeason), 9, village.Log);
                    Assert.IsTrue(village.HasLeftVillage, "전제: 모으다 말고 돌아왔다\n" + village.Log);
                    Assert.LessOrEqual(village.MostVillageTrips, 2, "마을과 농장을 여러 번 오갔다\n" + village.Log);
                    AssertNothingWasted(village);
                }
            }
        }

        [Test]
        public void EveryChoiceOnDayOne_OpensTheRanchByDayNine()
        {
            // 첫날에는 캣닙과 당근을 여섯씩 준다. 넷부터 다 심는 것까지 모든 조합이다. 고침 3 앞에서는 당근이 많은 열세 칸이 13–21일이었다.
            var table = new StringBuilder("첫날의 캣닙 (줄) 과 당근 (칸) 마다 축사를 고친 날");
            int latest = 0;
            int gifts = 0;
            int choices = 0;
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
                    gifts += village.GiftDay == 3 || village.GiftDay == 4 ? 1 : 0;
                    choices++;
                    table.Append(day.ToString().PadLeft(4));
                    AssertNothingWasted(village);
                }
            }

            TestContext.Out.WriteLine(table);
            Assert.LessOrEqual(latest, 9, table.ToString());

            // 선물하기는 줄 것이 있을 때만 뜬다. 셋째 날에 팔 것이 밭에서 나는 판 (당근만 심음) 에서는 마을에 빈손으로 가 뜨지 않기도 한다.
            Assert.GreaterOrEqual(gifts, choices * 8 / 10, "선물하기가 거의 뜨지 않는다: " + gifts + "/" + choices);
        }

        [Test]
        public void MoneyIsThereButNotTheSeeds_BoardTakesOnlyTheGoods([Values(QuestCoins, QuestCoins + 40)] int coins)
        {
            // 게시판은 재화를 마지막에 받는다 (결정 202). 재화 500 을 든 채 클로버 하나를 내러 가도 씨앗 값이 남는다.
            var village = new GuideVillageSim(1) { Day = 5, Coins = coins };
            village.SkipFirstDays();
            village.Give(Clover, 1);
            village.Give(Minnow, 2);
            Assert.LessOrEqual(village.Play(DaysPerSeason), 11, village.Log);
            AssertNothingWasted(village);
        }

        [TestCase(4, 0, 14, TestName = "Restart_DayFour_NothingLeft")]
        [TestCase(DaysPerSeason, 0, DaysPerSeason + 5, TestName = "Restart_TheLastDayOfSpring_CarrotsWaitForAutumn")]
        [TestCase(2 * DaysPerSeason - 6, 0, 14, TestName = "Restart_LateSummer")]
        [TestCase(2 * DaysPerSeason - 4, 760, 14, TestName = "Restart_LateSummerWithMoney")]
        [TestCase(4 * DaysPerSeason, 540, 14, TestName = "Restart_TheLastDayOfWinter")]
        [TestCase(4 * DaysPerSeason + 1, 540, 14, TestName = "Restart_TheFirstDayOfSpring")]
        public void Restart_NearTheEndOfASeason_LosesNoTime(int day, int coins, int within)
        {
            // 밭도 가방도 비운 채 다시 시작한 사람이다 (리뷰 3 의 재현). 앞 규칙에서는 넷째 날이 56일, 겨울의 마지막 날이 60일 걸렸다.
            var village = new GuideVillageSim(1) { Day = day };
            village.LoseEverything(coins);
            int last = village.Play(day + 6 * DaysPerSeason);
            TestContext.Out.WriteLine(day + "일에서 " + (last - day) + "일");
            Assert.LessOrEqual(last - day, within, village.Log);
            AssertNothingWasted(village);
        }

        [Test]
        public void PlayingAlone_AnyHabit_OpensTheRanchInSpring([Values] bool isShippingAll)
        {
            // 안내를 끈 사람: 낼 것이 생길 때마다 내거나, 보이는 것을 다 상자에 넣는다. 앞 규칙에서는 다 넣는 사람이 65일이었다 (상자가 의뢰의 것까지 팔았다).
            var days = new List<int>();
            for (int seed = 1; seed <= 100; seed++)
            {
                var village = new GuideVillageSim(seed);
                days.Add(village.PlayAlone(isShippingAll, 6 * DaysPerSeason));
            }

            days.Sort();
            TestContext.Out.WriteLine("안내 없이: 가운데 " + days[days.Count / 2] + ", 끝 " + days[days.Count - 1]);
            Assert.LessOrEqual(days[days.Count / 2], 14);
            Assert.LessOrEqual(days[days.Count - 1], DaysPerSeason);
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
                Assert.LessOrEqual(village.MostVillageTrips, 2, "하루에 마을을 여러 번 오갔다\n" + village.Log);
            }
        }

        [TestCase(0, 3)]
        [TestCase(1, 3)]
        [TestCase(2, 2)]
        [TestCase(NotFull, 1)]
        public void AnyStart_NeverWalksToTheVillageAgainAndAgain(int emptySlots, int mostTrips)
        {
            // 한 해의 여러 날에 여러 형편으로 시작한다. 자리가 있으면 하루 한 번이다. 한 칸뿐이면 서로 다른 씨앗 셋을 한 가지씩 사 나르는 날이 세 번으로 가장 많다.
            // 앞 규칙에서는 마지막 칸을 주운 것과 딴 물고기로 채우고 비우러 다니느라 여덟 번까지 갔다.
            for (int day = 4; day <= 4 * DaysPerSeason; day += 3)
            {
                foreach (int[] delivered in new[] { new[] { 0, 0, 0, 0 }, new[] { 10, 4, 5, 5 }, new[] { 5, 5, 2, 2 }, new[] { 10, 10, 5, 0 } })
                {
                    foreach (int coins in new[] { 0, 30, 100, 400 })
                    {
                        var village = new GuideVillageSim(1) { Day = day };
                        village.LoseEverything(coins);
                        village.SetDeliveredItems(delivered);
                        if (emptySlots != NotFull)
                        {
                            village.FillWithFurniture(emptySlots);
                        }

                        village.Play(day + 6 * DaysPerSeason);
                        Assert.LessOrEqual(village.MostVillageTrips, mostTrips, "하루에 마을을 여러 번 오갔다\n" + village.Log);
                    }
                }
            }
        }

        [Test]
        public void FieldFullOfWhatCannotRipen_UsesTheOtherField()
        {
            // 여름의 끝에 집의 밭 열여덟 칸이 갓 심은 토마토다. 캣닙 다섯이 모자라다. 마을의 빈 흙에 심으면 되는데 안내가 말이 없어 다음 봄까지 갔다.
            const int day = 2 * DaysPerSeason - 2;
            var village = new GuideVillageSim(1) { Day = day };
            village.LoseEverything(700);
            village.SetDeliveredItems(5, 10, 5, 5);
            village.Sow("TomatoSeeds", 18);
            Assert.LessOrEqual(village.Play(day + 6 * DaysPerSeason), day + 4, village.Log);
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

        // 시킨 대로만 한 판에서: 의뢰의 것을 팔지 않았고, 할 수 없는 일을 시키지 않았고, 팔 것을 든 채 자게 하지 않았다.
        private static void AssertNothingWasted(GuideVillageSim village)
        {
            Assert.AreEqual(0, village.GatheredThenSold, "의뢰에 쓰라고 모으게 한 것을 상자에 넣게 했다\n" + village.Log);
            Assert.AreEqual(0, village.Refusals, "할 수 없는 일을 시켰다\n" + village.Log);
            Assert.LessOrEqual(village.LongestHeld, 1, "팔 것을 든 채 두 밤 넘게 자게 했다\n" + village.Log);
        }
    }
}
