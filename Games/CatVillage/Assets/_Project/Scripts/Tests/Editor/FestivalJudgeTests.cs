using System;
using System.Globalization;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 품평회의 셈을 Unity 오브젝트 없이 확인한다: 경쟁자의 점수(날짜의 주사위), 등수(동점은 플레이어의 편), 줄의 순서.
    /// 씨앗과 범위는 에셋에서 읽지 않고 여기에 적는다 (설계의 값과 같다).
    /// </summary>
    public sealed class FestivalJudgeTests
    {
        private const int Seed = 4471;
        private const int Player = FestivalJudge.PlayerRow;
        private const int RivalCount = 3;
        private const int RowCount = RivalCount + 1;
        private const int DaysPerSeason = 28;
        private const int FirstFairDay = 20;

        [Test]
        public void RivalScore_SameInputs_IsSameValue()
        {
            const int day = 20;
            const int rival = 1;
            const int min = 0;
            const int max = 999;
            const int pairCount = 100;

            int first = FestivalJudge.RivalScore(day, rival, Seed, min, max);
            Assert.AreEqual(first, FestivalJudge.RivalScore(day, rival, Seed, min, max));
            Assert.AreEqual(first, FestivalJudge.RivalScore(day, rival, Seed, min, max));

            // 날, 경쟁자, 씨앗 가운데 하나만 바꾼 쌍 100개 가운데 값이 다른 쌍이 있다.
            bool dayMatters = false;
            bool rivalMatters = false;
            bool seedMatters = false;
            for (int i = 0; i < pairCount; i++)
            {
                int baseDay = day + i;
                int baseScore = FestivalJudge.RivalScore(baseDay, rival, Seed, min, max);
                dayMatters |= FestivalJudge.RivalScore(baseDay + DaysPerSeason, rival, Seed, min, max) != baseScore;
                rivalMatters |= FestivalJudge.RivalScore(baseDay, rival + 1, Seed, min, max) != baseScore;
                seedMatters |= FestivalJudge.RivalScore(baseDay, rival, Seed + 1, min, max) != baseScore;
            }

            Assert.IsTrue(dayMatters, "날을 바꿔도 값이 같다");
            Assert.IsTrue(rivalMatters, "경쟁자를 바꿔도 값이 같다");
            Assert.IsTrue(seedMatters, "씨앗을 바꿔도 값이 같다");
        }

        [Test]
        public void RivalScore_OverManyDays_StaysInRangeAndHitsBothEnds()
        {
            const int min = 5;
            const int max = 10;
            const int fairCount = 400;

            bool hitMin = false;
            bool hitMax = false;
            for (int k = 0; k < fairCount; k++)
            {
                int day = FirstFairDay + DaysPerSeason * k;
                int score = FestivalJudge.RivalScore(day, 0, Seed, min, max);
                Assert.GreaterOrEqual(score, min, Text(day));
                Assert.LessOrEqual(score, max, Text(day));
                hitMin |= score == min;
                hitMax |= score == max;
            }

            Assert.IsTrue(hitMin, "최소가 한 번도 나오지 않았다");
            Assert.IsTrue(hitMax, "최대가 한 번도 나오지 않았다");
        }

        [Test]
        public void RivalScore_MinEqualsMax_IsThatValue()
        {
            const int only = 7;
            const int dayCount = 10;

            for (int i = 0; i < dayCount; i++)
            {
                int day = FirstFairDay + DaysPerSeason * i;
                Assert.AreEqual(only, FestivalJudge.RivalScore(day, 0, Seed, only, only), Text(day));
            }
        }

        [Test]
        public void RivalScore_MaxBelowMin_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FestivalJudge.RivalScore(FirstFairDay, 0, Seed, 8, 7));
        }

        [Test]
        public void RivalScore_GoldenDays_MatchDesignTable()
        {
            // 봄 1년, 여름 1년, 가을 1년, 겨울 1년, 봄 2년, 가을 2년.
            int[] days = { 20, 48, 76, 104, 132, 188 };
            int[][] expected =
            {
                new[] { 60, 33, 52 },
                new[] { 3, 6, 6 },
                new[] { 8, 16, 14 },
                new[] { 146, 108, 75 },
                new[] { 48, 43, 48 },
                new[] { 7, 19, 8 },
            };
            int[][] rivalMin = RivalMin();
            int[][] rivalMax = RivalMax();

            for (int i = 0; i < days.Length; i++)
            {
                int day = days[i];
                int season = (int)GameCalendar.GetSeason(day, DaysPerSeason);
                for (int rival = 0; rival < RivalCount; rival++)
                {
                    int score = FestivalJudge.RivalScore(day, rival, Seed, rivalMin[season][rival], rivalMax[season][rival]);
                    Assert.AreEqual(expected[i][rival], score, Text(day) + ", 경쟁자 " + Number(rival));
                }
            }
        }

        [Test]
        public void Rank_AboveAll_IsFirst()
        {
            Assert.AreEqual(1, FestivalJudge.Rank(100, new[] { 60, 33, 52 }));
        }

        [Test]
        public void Rank_TiedWithRival_FavorsPlayer()
        {
            int[] rivals = { 60, 33, 52 };

            Assert.AreEqual(1, FestivalJudge.Rank(60, rivals));
            Assert.AreEqual(2, FestivalJudge.Rank(52, rivals));
            Assert.AreEqual(3, FestivalJudge.Rank(33, rivals));
        }

        [Test]
        public void Rank_BelowAll_IsFourth()
        {
            Assert.AreEqual(4, FestivalJudge.Rank(25, new[] { 60, 33, 52 }));
            Assert.AreEqual(4, FestivalJudge.Rank(0, new[] { 1, 1, 1 }));
        }

        [Test]
        public void Order_TiedWithRival_PutsPlayerFirst()
        {
            var order = new int[RowCount];

            FestivalJudge.Order(60, new[] { 60, 33, 52 }, order);
            CollectionAssert.AreEqual(new[] { Player, 0, 2, 1 }, order);

            FestivalJudge.Order(3, new[] { 3, 6, 6 }, order);
            CollectionAssert.AreEqual(new[] { 1, 2, Player, 0 }, order);
        }

        [Test]
        public void Order_TiedRivals_KeepIndexOrder()
        {
            var order = new int[RowCount];

            FestivalJudge.Order(1, new[] { 5, 5, 5 }, order);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, Player }, order);

            FestivalJudge.Order(9, new[] { 5, 5, 5 }, order);
            CollectionAssert.AreEqual(new[] { Player, 0, 1, 2 }, order);
        }

        [Test]
        public void Order_AllScoreCombinations_AgreeWithRank()
        {
            const int scoreCount = 5;
            const int expectedCases = 625;

            var rivals = new int[RivalCount];
            var order = new int[RowCount];
            var seen = new bool[RowCount];
            int cases = 0;
            for (int score = 0; score < scoreCount; score++)
            {
                for (int a = 0; a < scoreCount; a++)
                {
                    for (int b = 0; b < scoreCount; b++)
                    {
                        for (int c = 0; c < scoreCount; c++)
                        {
                            rivals[0] = a;
                            rivals[1] = b;
                            rivals[2] = c;
                            string label = Number(score) + " 대 " + Number(a) + ", " + Number(b) + ", " + Number(c);

                            FestivalJudge.Order(score, rivals, order);

                            Array.Clear(seen, 0, seen.Length);
                            int playerAt = -1;
                            int previous = int.MaxValue;
                            for (int row = 0; row < RowCount; row++)
                            {
                                int who = order[row];
                                Assert.GreaterOrEqual(who, Player, label);
                                Assert.Less(who, RivalCount, label);

                                // 값 넷(플레이어와 경쟁자 셋)이 한 번씩 나온다.
                                Assert.IsFalse(seen[who + 1], "같은 줄이 두 번 나왔다: " + label);
                                seen[who + 1] = true;
                                if (who == Player)
                                {
                                    playerAt = row;
                                }

                                int rowScore = who == Player ? score : rivals[who];
                                Assert.LessOrEqual(rowScore, previous, "점수의 내림차순이 아니다: " + label);
                                previous = rowScore;
                            }

                            Assert.AreEqual(FestivalJudge.Rank(score, rivals), playerAt + 1, label);
                            cases++;
                        }
                    }
                }
            }

            Assert.AreEqual(expectedCases, cases);
        }

        [Test]
        public void RankAndOrder_WithBadArrays_Throw()
        {
            int[] rivals = { 1, 2, 3 };

            Assert.Throws<ArgumentNullException>(() => FestivalJudge.Rank(1, null));
            Assert.Throws<ArgumentNullException>(() => FestivalJudge.Order(1, null, new int[RowCount]));
            Assert.Throws<ArgumentNullException>(() => FestivalJudge.Order(1, rivals, null));

            // 줄의 길이는 경쟁자 수 + 1 이어야 한다.
            Assert.Throws<ArgumentException>(() => FestivalJudge.Order(1, rivals, new int[RowCount - 1]));
            Assert.Throws<ArgumentException>(() => FestivalJudge.Order(1, rivals, new int[RowCount + 1]));
        }

        // 경쟁자의 범위 (계절, 경쟁자). 순서는 모찌, 나비, 까미.
        private static int[][] RivalMin()
        {
            return new[]
            {
                new[] { 20, 15, 30 },
                new[] { 2, 3, 5 },
                new[] { 6, 10, 8 },
                new[] { 90, 40, 60 },
            };
        }

        private static int[][] RivalMax()
        {
            return new[]
            {
                new[] { 70, 55, 80 },
                new[] { 6, 8, 10 },
                new[] { 14, 20, 16 },
                new[] { 200, 130, 160 },
            };
        }

        private static string Text(int day)
        {
            return "날 " + Number(day);
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
