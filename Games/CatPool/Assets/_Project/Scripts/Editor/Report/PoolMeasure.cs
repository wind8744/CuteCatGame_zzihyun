using System;
using System.Collections.Generic;
using CatGames.CatPool.Bots;

namespace CatGames.CatPool.Editor
{
    /// <summary>도장에 적을 숫자를 모두 잰다 (허브 §18.2, §8.2, M1 §7.4, §7.6). 실행기가 부른다. 몇 분 걸린다.</summary>
    internal static class PoolMeasure
    {
        private const int HumanGames = 4000;
        private const int PlanGames = 600;
        private const int NightGames = 4000;
        private const int LastNightGames = 1500;
        private const double Most = 0.9;
        private const double Second = 1000.0;
        private const double TapPower = 0.8;

        public static void Fill(PoolData data, StampBook book, Action<string> log)
        {
            void Add(string name, double value)
            {
                book.Add(name, value);
                log($"{name} {value:0.##}");
            }

            foreach (string person in data.NamesOf(PoolDataKind.Hands)) AddHuman(data, person, Add);
            Hand novice = data.Hand("Novice");
            Hand normal = data.Hand(PoolData.NormalHand);
            Hand expert = data.Hand("Expert");
            Add("skill.normal-novice", Skill(data, normal, novice, true));
            Add("skill.expert-normal", Skill(data, expert, normal, true));
            Add("skill.expert-novice", Skill(data, expert, novice, true));
            Add("skill.normal-novice.nocats", Skill(data, normal, novice, false));
            Add("skill.expert-normal.nocats", Skill(data, expert, normal, false));
            Add("skill.expert-novice.nocats", Skill(data, expert, novice, false));
            AddPlan(data, normal, Add);
            AddHabits(data, normal, Add);
            AddNights(data, normal, Add);
            foreach (KeyValuePair<string, string> pair in PoolSurvey.Openings)
            {
                Add($"opening.{pair.Key}.{pair.Value}", OpeningSearch.Find(data.Setup(pair.Value, pair.Key), normal).Percent);
                Add($"line.{pair.Key}.{pair.Value}", OpeningLines.Best(data.Setup(pair.Value, pair.Key), normal));
            }

            Add("tap." + PoolSurvey.FirstRack, OpeningSearch.TapNearest(data.Setup(PoolData.PlainTable, PoolSurvey.FirstRack), novice, TapPower));
        }

        private static void AddHuman(PoolData data, string person, Action<string, double> add)
        {
            Hand hand = data.Hand(person);
            BotStyle usual = BotStyle.Sight();
            MatchStats s = PoolSurvey.OnAllRacks(data, usual, hand, usual, hand, HumanGames);
            string name = "sight." + person + ".";
            add(name + "sideA", s.WinRate);
            AddShape(s, name, add);
            add(name + "blind", s.Percent(Tally.BlindShots, Tally.Shots));
            AddWait(s, name, add);
            double Against(BotStyle style) => PoolSurvey.OnAllRacks(data, style, hand, usual, hand, HumanGames).WinRate;
            add(name + "seatRandom", Against(BotStyle.Sight(SeatHabit.Random)));
            add(name + "seatStay", Against(BotStyle.Sight(SeatHabit.Stay)));
            add(name + "catchOnly", Against(new BotStyle { Shots = ShotHabit.CatchOnly }));
            add(name + "directOnly", Against(new BotStyle { Shots = ShotHabit.DirectOnly }));
        }

        private static void AddPlan(PoolData data, Hand hand, Action<string, double> add)
        {
            BotStyle usual = BotStyle.Planner();
            MatchStats s = PoolSurvey.OnAllRacks(data, usual, hand, usual, hand, PlanGames);
            add("plan.sideA", s.WinRate);
            AddShape(s, "plan.", add);
            double Against(BotStyle style) => PoolSurvey.OnAllRacks(data, style, hand, usual, hand, PlanGames).WinRate;
            add("plan.seatSecond", Against(BotStyle.Planner(SeatHabit.SecondBest)));
            add("plan.seatRandom", Against(BotStyle.Planner(SeatHabit.Random)));
            add("plan.seatStay", Against(BotStyle.Planner(SeatHabit.Stay)));
            add("plan.seatKnack", Against(BotStyle.Planner(SeatHabit.ReachOrBlock)));
            add("plan.ignoresRival", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, IgnoresRivalCat = true }));
            add("plan.noForesight", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Foresight = 0.0 }));
            add("plan.sight", Against(BotStyle.Sight()));
            add("plan.directOnly", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.DirectOnly }));
            add("plan.catchOnly", Against(new BotStyle { IsPlanner = true, Seat = SeatHabit.LookAhead, Shots = ShotHabit.CatchOnly }));
        }

        private static void AddShape(MatchStats s, string name, Action<string, double> add)
        {
            add(name + "first", s.Percent(Tally.WinsOfFirst, Tally.Games));
            add(name + "shots", s.ShotsPerGame);
            add(name + "shots90", s.ShotsWithin(Most));
            add(name + "direct", s.Share(Tally.Direct));
            add(name + "ownPaw", s.Share(Tally.OwnPaw));
            add(name + "rivalPaw", s.Share(Tally.RivalPaw));
            add(name + "directPerGame", s.PerGame(Tally.Direct));
            add(name + "comebacks", s.Percent(Tally.Comebacks, Tally.Games));
            add(name + "sweeps", s.Percent(Tally.Sweeps, Tally.Games));
            add(name + "dry", s.Percent(Tally.DryGames, Tally.Games));
            add(name + "seats", s.PerGame(Tally.SeatPicksOfA));
            add(name + "fewSeats", s.Percent(Tally.GamesOfFewSeats, Tally.Games));
        }

        private static void AddWait(MatchStats s, string name, Action<string, double> add)
        {
            add(name + "wait", s[Tally.LongestWaitMillis] / s.Games / Second);
            add(name + "waitToEnd", s[Tally.LongestWaitToEndMillis] / s.Games / Second);
        }

        private static void AddHabits(PoolData data, Hand hand, Action<string, double> add)
        {
            double paw = data.Tuning.PawReach;
            void Add(string name, BotStyle rival, double reach, double scale)
            {
                add("habit." + name, PoolSurvey.AgainstHabit(data, rival, hand, hand.Times(scale), reach, HumanGames).WinRate);
            }

            foreach (SeatHabit seat in new[] { SeatHabit.Stay, SeatHabit.Random, SeatHabit.Clockwise, SeatHabit.ReachOnly, SeatHabit.Block }) Add(seat.ToString(), BotStyle.Sight(seat), paw, 1.0);
            Add("DirectOnly", new BotStyle { Shots = ShotHabit.DirectOnly }, paw, 1.0);
            Add("CatchOnly", new BotStyle { Shots = ShotHabit.CatchOnly }, paw, 1.0);
            foreach (double reach in new[] { 0.16, 0.2, 0.28, 0.32 }) Add("reach" + reach, BotStyle.Sight(), reach, 1.0);
            foreach (double scale in new[] { 0.5, 1.5, 2.0, 3.0 }) Add("hand" + scale, BotStyle.Sight(), paw, scale);
        }

        private static void AddNights(PoolData data, Hand normal, Action<string, double> add)
        {
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                Rival rival = data.Rival(name);
                foreach (string person in data.NamesOf(PoolDataKind.Hands))
                {
                    MatchStats s = PoolSurvey.Against(data, rival, data.Hand(person), normal, rival.Style.IsPlanner ? LastNightGames : NightGames);
                    string key = $"night.{name}.{person}.";
                    add(key + "wins", s.WinRate);
                    add(key + "dry", s.Percent(Tally.DryGames, Tally.Games));
                    AddWait(s, key, add);
                }
            }
        }

        private static double Skill(PoolData data, Hand better, Hand worse, bool hasCats)
        {
            BotStyle usual = BotStyle.Sight();
            return PoolSurvey.OnAllRacks(data, usual, better, usual, worse, HumanGames, hasCats).WinRate;
        }
    }
}
