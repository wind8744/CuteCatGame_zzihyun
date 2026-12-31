using System;
using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>봇의 표를 찍는다 (M1 §7.4, §7.6, 허브 §8.2). 비율은 모두 % 다.</summary>
    internal sealed class Tables
    {
        private static readonly string[] s_people = { "Novice", "Normal", "Expert" };

        private readonly PoolData _data;

        public Tables(PoolData data)
        {
            _data = data;
        }

        public void Human(int games)
        {
            Console.WriteLine("| | A 편 | 먼저 친 쪽 | 샷 (90 %) | 바로/내 앞발/찜 | 판마다 바로 | 길이 안 보임 | 흰 공 실수 (고양이의 몫) | 뒤집기 | 5:0 | 마른 판 | 되는 대로 | 안 옮김 | 받기만 / 바로만 |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (string person in s_people)
            {
                Hand hand = _data.Hand(person);
                BotStyle usual = BotStyle.Sight();
                MatchStats s = PoolSurvey.OnAllRacks(_data, usual, hand, usual, hand, games);
                double Against(BotStyle style) => PoolSurvey.OnAllRacks(_data, style, hand, usual, hand, games / 2).WinRate;
                Console.WriteLine($"| {person} | {s.WinRate:F1} | {Row(s)} | {Against(BotStyle.Sight(SeatHabit.Random)):F0} | {Against(BotStyle.Sight(SeatHabit.Stay)):F0} | {Against(new BotStyle { Shots = ShotHabit.CatchOnly }):F0} / {Against(new BotStyle { Shots = ShotHabit.DirectOnly }):F0} |");
                double seconds = s[Tally.GameMillis] / s.Games / 1000.0;
                double wait = s[Tally.WaitMillis] / 1000.0 / s[Tally.TurnsOfB];
                Console.WriteLine($"  {person} 한 판 {seconds:F0} s, 90 % {s.SecondsWithin(0.9)} s; 상대 차례 평균 {wait:F1} s, 가장 긴 기다림 {s[Tally.LongestWaitMillis] / s.Games / 1000.0:F1} s; 구름 {s[Tally.RollTicks] / 60.0 / s[Tally.Shots]:F2} s; 60샷 {s[Tally.AtShotLimit]}판, 99.9 % 가 {s.ShotsWithin(0.999)}샷 안; 자리 옮김 {s.Percent(Tally.Moves, Tally.SeatPicks):F0}");
            }

            foreach (string rack in PoolSurvey.Racks)
            {
                foreach (string person in s_people)
                {
                    Hand hand = _data.Hand(person);
                    MatchStats s = MatchPlayer.Many(_data.Setup(PoolData.PlainTable, rack), BotStyle.Sight(), hand, BotStyle.Sight(), hand, games);
                    Console.WriteLine($"| {rack} {person} | {s.WinRate:F1} | {Row(s)} |");
                }
            }

            Skill("보통 대 초보", "Normal", "Novice", games / 2);
            Skill("전문 대 보통", "Expert", "Normal", games / 2);
            Skill("전문 대 초보", "Expert", "Novice", games / 2);
        }

        public void Plan(int games)
        {
            Hand hand = _data.Hand(PoolData.NormalHand);
            BotStyle usual = BotStyle.Planner();
            Console.WriteLine("| 그림 | A 편 | 먼저 친 쪽 | 샷 (90 %) | 바로/내 앞발/찜 | 판마다 바로 | - | 흰 공 실수 (고양이의 몫) | 뒤집기 | 5:0 | 마른 판 |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|");
            var all = new MatchStats();
            foreach (string rack in PoolSurvey.Racks)
            {
                MatchStats s = MatchPlayer.Many(_data.Setup(PoolData.PlainTable, rack), usual, hand, usual, hand, games);
                all.Add(s);
                Console.WriteLine($"| {rack} | {s.WinRate:F1} | {Row(s)} |");
            }

            Console.WriteLine($"| 평균 | {all.WinRate:F1} | {Row(all)} |");
            foreach (KeyValuePair<string, BotStyle> other in Others())
            {
                Console.WriteLine($"{other.Key} {PoolSurvey.OnAllRacks(_data, other.Value, hand, usual, hand, games).WinRate:F0}");
            }
        }

        public void Habits(int games)
        {
            Hand hand = _data.Hand(PoolData.NormalHand);
            void Print(string name, BotStyle rival, double reach, double scale)
            {
                Console.WriteLine($"{name} {PoolSurvey.AgainstHabit(_data, rival, hand, hand.Times(scale), reach, games).WinRate:F0}");
            }

            double usual = _data.Tuning.PawReach;
            Print("그대로", BotStyle.Sight(), usual, 1.0);
            Print("안 옮김", BotStyle.Sight(SeatHabit.Stay), usual, 1.0);
            Print("되는 대로", BotStyle.Sight(SeatHabit.Random), usual, 1.0);
            Print("시계 방향", BotStyle.Sight(SeatHabit.Clockwise), usual, 1.0);
            Print("닿는 공만", BotStyle.Sight(SeatHabit.ReachOnly), usual, 1.0);
            Print("늘 막기", BotStyle.Sight(SeatHabit.Block), usual, 1.0);
            Print("바로만", new BotStyle { Shots = ShotHabit.DirectOnly }, usual, 1.0);
            Print("받기만", new BotStyle { Shots = ShotHabit.CatchOnly }, usual, 1.0);
            foreach (double reach in new[] { 0.16, 0.20, 0.28, 0.32 }) Print("앞발 " + reach, BotStyle.Sight(), reach, 1.0);
            foreach (double scale in new[] { 0.5, 1.5, 2.0, 3.0 }) Print("오차 " + scale + "배", BotStyle.Sight(), usual, scale);
        }

        public void Nights(int games)
        {
            Console.WriteLine("| 상대 | 초보/보통/전문 | 샷 | 5:0 | 마른 판 (초보/보통) | 가장 긴 기다림 | 이어서 셋 | 손이 같을 때 |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|");
            Hand normal = _data.Hand(PoolData.NormalHand);
            foreach (string name in _data.NamesOf(PoolDataKind.Rivals))
            {
                Rival rival = _data.Rival(name);
                int count = rival.Style.IsPlanner ? games / 5 : games;
                var rows = new List<MatchStats>();
                foreach (string person in s_people) rows.Add(PoolSurvey.Against(_data, rival, _data.Hand(person), normal, count));
                MatchStats s = rows[1];
                double even = MatchPlayer.Many(_data.Setup(rival), BotStyle.Sight(), normal, rival.Style, normal, count).WinRate;
                Console.WriteLine($"| {name} | {rows[0].WinRate:F0}/{s.WinRate:F0}/{rows[2].WinRate:F0} | {s.ShotsPerGame:F1} | {s.Percent(Tally.Sweeps, Tally.Games):F0} | {rows[0].Percent(Tally.DryGames, Tally.Games):F0}/{s.Percent(Tally.DryGames, Tally.Games):F0} | {s[Tally.LongestWaitMillis] / s.Games / 1000.0:F1} s | {s.Percent(Tally.LongTurnsOfB, Tally.TurnsOfB):F0} | {even:F0} |");
            }
        }

        /// <summary>진심인 열 판 (허브 §8.3). 첫 판은 게임에서처럼 늘 내가 먼저 친다 (NightBook.FirstOf).</summary>
        /// <param name="handScale">모두 이 배율의 손으로 재 본다. 없으면 Hard.txt 의 것이다.</param>
        public void Hard(int games, double? handScale)
        {
            Console.WriteLine($"진심, 상대마다 {games}판");
            Console.WriteLine("| 상대 | 손 | 초보 | 보통 | 전문 | 샷 (보통) |");
            Console.WriteLine("|---|---|---|---|---|---|");
            Hand normal = _data.Hand(PoolData.NormalHand);
            var all = new[] { new MatchStats(), new MatchStats(), new MatchStats() };
            string[] names = _data.NamesOf(PoolDataKind.Rivals);
            foreach (string name in names)
            {
                Rival rival = _data.Rival(name).InEarnest(handScale ?? _data.HardHandScaleOf(name));
                var rows = new MatchStats[s_people.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    rows[i] = PoolSurvey.InEarnest(_data, rival, _data.Hand(s_people[i]), normal, games, name == names[0]);
                    all[i].Add(rows[i]);
                }

                Console.WriteLine($"| {name} | {rival.HandScale} | {rows[0].WinRate:F0} | {rows[1].WinRate:F0} | {rows[2].WinRate:F0} | {rows[1].ShotsPerGame:F1} |");
            }

            Console.WriteLine($"| 평균 | | {all[0].WinRate:F1} | {all[1].WinRate:F1} | {all[2].WinRate:F1} | {all[1].ShotsPerGame:F1} |");
        }

        public void Openings()
        {
            Hand hand = _data.Hand(PoolData.NormalHand);
            foreach (KeyValuePair<string, string> pair in PoolSurvey.Openings)
            {
                OpeningShot best = OpeningSearch.Find(_data.Setup(pair.Value, pair.Key), hand);
                Console.WriteLine($"{pair.Key} ({pair.Value}): {best.Percent:F1} % (정면에서 {best.Degrees}도, 세기 {best.Power:F1})");
            }

            // 젤리의 쉬운 첫 샷 (허브 §7)
            MatchSetup jelly = _data.Setup(PoolData.PlainTable, PoolSurvey.FirstRack);
            foreach (double power in new[] { 0.6, 0.8, 1.0 }) Console.WriteLine($"젤리에서 가까운 공을 톡, 세기 {power}, 초보: {OpeningSearch.TapNearest(jelly, _data.Hand("Novice"), power):F0} %");
        }

        private void Skill(string name, string better, string worse, int games)
        {
            BotStyle usual = BotStyle.Sight();
            double with = PoolSurvey.OnAllRacks(_data, usual, _data.Hand(better), usual, _data.Hand(worse), games).WinRate;
            double without = PoolSurvey.OnAllRacks(_data, usual, _data.Hand(better), usual, _data.Hand(worse), games, false).WinRate;
            Console.WriteLine($"{name} {with:F0} (고양이 없이 {without:F0})");
        }

        private static Dictionary<string, BotStyle> Others()
        {
            return new Dictionary<string, BotStyle>
            {
                ["둘째 자리"] = BotStyle.Planner(SeatHabit.SecondBest),
                ["되는 대로"] = BotStyle.Planner(SeatHabit.Random),
                ["안 옮김"] = BotStyle.Planner(SeatHabit.Stay),
                ["요령"] = BotStyle.Planner(SeatHabit.ReachOrBlock),
                ["요령: 닿는 공만"] = BotStyle.Planner(SeatHabit.ReachOnly),
                ["요령: 늘 막기"] = BotStyle.Planner(SeatHabit.Block),
                ["상대 고양이를 모름"] = new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, IgnoresRivalCat = true },
                ["앞날을 안 봄"] = new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Foresight = 0.0 },
                ["보이는 봇"] = BotStyle.Sight(),
                ["바로만"] = new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.DirectOnly },
                ["받기만"] = new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.CatchOnly },
            };
        }

        private static string Row(MatchStats s)
        {
            double lost = s[Tally.CuePotted] + s[Tally.CueTapped];
            return $"{s.Percent(Tally.WinsOfFirst, Tally.Games):F0} | {s.ShotsPerGame:F1} ({s.ShotsWithin(0.9)}) | {s.Share(Tally.Direct):F0}/{s.Share(Tally.OwnPaw):F0}/{s.Share(Tally.RivalPaw):F0} | {s.PerGame(Tally.Direct):F1} | {s.Percent(Tally.BlindShots, Tally.Shots):F0} | {lost / s.Games:F2} ({100.0 * s[Tally.CueTapped] / lost:F0}) | {s.Percent(Tally.Comebacks, Tally.Games):F0} | {s.Percent(Tally.Sweeps, Tally.Games):F0} | {s.Percent(Tally.DryGames, Tally.Games):F0}";
        }
    }
}
