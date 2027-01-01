using System;
using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 규칙이나 수치의 안을 견줄 때의 숫자를 `이름 값` 줄로 찍는다: 허브 §18.2 의 목표와 자리의 무게 (M1 §7.8). 안마다 데이터 폴더를 베껴 고치고 DATA 로 준다.
    /// </summary>
    internal static class CompareTable
    {
        private const double Most = 0.9;
        private const double Second = 1000.0;

        public static void Print(PoolData data, int games, string only)
        {
            if (only != "nights") PrintEven(data, games, only == "shape");
            if (only != "shape") PrintNights(data, games);
        }

        private static void PrintEven(PoolData data, int games, bool isBrief)
        {
            Hand normal = data.Hand(PoolData.NormalHand);
            foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" })
            {
                Hand hand = data.Hand(person);
                BotStyle usual = BotStyle.Sight();
                MatchStats s = PoolSurvey.OnAllRacks(data, usual, hand, usual, hand, games, seesLooks: true);
                Shape("sight." + person, s);
                if (isBrief) continue;
                Say("sight." + person + ".seatRandom", PoolSurvey.OnAllRacks(data, BotStyle.Sight(SeatHabit.Random), hand, usual, hand, games).WinRate);
                Say("sight." + person + ".catchOnly", PoolSurvey.OnAllRacks(data, new BotStyle { Shots = ShotHabit.CatchOnly }, hand, usual, hand, games).WinRate);
                Say("sight." + person + ".directOnly", PoolSurvey.OnAllRacks(data, new BotStyle { Shots = ShotHabit.DirectOnly }, hand, usual, hand, games).WinRate);
            }

            BotStyle planner = BotStyle.Planner();
            int fewer = Fewer(games);
            Shape("plan", PoolSurvey.OnAllRacks(data, planner, normal, planner, normal, fewer, seesLooks: true));
            if (!isBrief)
            {
                Say("skill", PoolSurvey.OnAllRacks(data, BotStyle.Sight(), normal, BotStyle.Sight(), data.Hand("Novice"), games).WinRate);
                double Against(BotStyle style) => PoolSurvey.OnAllRacks(data, style, normal, planner, normal, fewer).WinRate;
                Say("plan.seatRandom", Against(BotStyle.Planner(SeatHabit.Random)));
                Say("plan.seatStay", Against(BotStyle.Planner(SeatHabit.Stay)));
                Say("plan.ignoresRival", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, IgnoresRivalCat = true }));
                Say("plan.catchOnly", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.CatchOnly }));
                Say("plan.directOnly", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.DirectOnly }));
                foreach (KeyValuePair<string, string> pair in PoolSurvey.Openings) Say($"opening.{pair.Key}.{pair.Value}", OpeningSearch.Find(data.Setup(pair.Value, pair.Key), normal).Percent);
            }
        }

        private static void PrintNights(PoolData data, int games)
        {
            Hand normal = data.Hand(PoolData.NormalHand);
            BotStyle planner = BotStyle.Planner();
            int fewer = Fewer(games);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                Rival rival = data.Rival(name);
                foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" })
                {
                    Shape($"night.{name}.{person}", PoolSurvey.Against(data, rival, data.Hand(person), normal, rival.Style.IsPlanner ? fewer : games, rival.Style.IsPlanner == false));
                }

                Shape($"night.{name}.plan", PoolSurvey.Against(data, rival, planner, normal, normal, fewer, true));
            }
        }

        // 내다보는 봇은 느려서 4분의 1만 친다. 두 편이 번갈아 먼저 치니 짝수다.
        private static int Fewer(int games) => Math.Max(2, games / 8 * 2);

        private static void Shape(string name, MatchStats s)
        {
            Say(name + ".wins", s.WinRate);
            Say(name + ".first", s.Percent(Tally.WinsOfFirst, Tally.Games));
            Say(name + ".shots", s.ShotsPerGame);
            Say(name + ".shots90", s.ShotsWithin(Most));
            Say(name + ".blind", s.Percent(Tally.BlindShots, Tally.Shots));
            Say(name + ".direct", s.Share(Tally.Direct));
            Say(name + ".ownPaw", s.Share(Tally.OwnPaw));
            Say(name + ".rivalPaw", s.Share(Tally.RivalPaw));
            Say(name + ".directPerGame", s.PerGame(Tally.Direct));
            Say(name + ".sweeps", s.Percent(Tally.Sweeps, Tally.Games));
            Say(name + ".comebacks", s.Percent(Tally.Comebacks, Tally.Games));
            Say(name + ".dry", s.Percent(Tally.DryGames, Tally.Games));
            Say(name + ".wait", s[Tally.LongestWaitMillis] / s.Games / Second);
            Say(name + ".waitToEnd", s[Tally.LongestWaitToEndMillis] / s.Games / Second);
            Say(name + ".seats", s.PerGame(Tally.SeatPicksOfA));
            Say(name + ".fewSeats", s.Percent(Tally.GamesOfFewSeats, Tally.Games));
            Say(name + ".stays", s.Percent(Tally.StaysOfA, Tally.SeatPicksOfA));
            Say(name + ".lookOpen", s.Percent(Tally.LooksAtOpenHole, Tally.LooksSeen));
            Say(name + ".lookPaw", s.Percent(Tally.LooksAtOwnPaw, Tally.LooksSeen));
            Say(name + ".lookTurns", s.Percent(Tally.LooksThatTurn, Tally.LooksSeen));
            Say(name + ".potAimed", s.Percent(Tally.PotsAimed, Tally.ShotsOfA));
            Say(name + ".potMade", s.Percent(Tally.PotsMade, Tally.PotsAimed));
            Say(name + ".potsPerGame", s.PerGame(Tally.PotsAimed));
            Say(name + ".catchAimed", s.Percent(Tally.CatchesAimed, Tally.ShotsOfA));
            Say(name + ".catchMade", s.Percent(Tally.CatchesMade, Tally.CatchesAimed));
            Say(name + ".catchAgain", s.Percent(Tally.CatchesAgain, Tally.CatchesAimed));
            Say(name + ".middle", s.Percent(Tally.MiddlePicksOfA, Tally.SeatPicksOfA));
            Say(name + ".bigTurn", s.Percent(Tally.GamesOfBigTurn, Tally.Games));
            Say(name + ".turnaround", s.Percent(Tally.GamesOfTurnaround, Tally.Games));
            Say(name + ".bigTurnaround", s.Percent(Tally.GamesOfBigTurnaround, Tally.Games));
            Say(name + ".runOut", s.Percent(Tally.GamesRunOut, Tally.Games));
        }

        private static void Say(string name, double value) => Console.WriteLine($"{name} {value:0.##}");
    }
}
