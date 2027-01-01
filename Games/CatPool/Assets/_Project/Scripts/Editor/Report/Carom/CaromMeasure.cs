using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 도장에 적을 숫자를 잰다 (M2 §8 S1 의 표). 실행기가 부른다.</summary>
    internal static class CaromMeasure
    {
        private const int LessonShots = 4000;
        private const double Most = 0.9;
        private const double Half = 0.5;

        /// <summary>손이 같고 자리만 다르게 고르는 둘, 그리고 먼저 친 쪽.</summary>
        /// <param name="only">`Four.Normal` 처럼 이름이 이렇게 시작하는 짝만 잰다. 비면 모두다.</param>
        public static void Seats(CaromData data, int games, Action<string, double> add, string only = "", ulong series = 1)
        {
            foreach (string person in new[] { "Novice", PoolData.NormalHand })
            {
                CaromHand hand = data.Hand(person);
                void Pair(CaromGame game, CaromSeatHabit a, CaromSeatHabit b)
                {
                    string key = $"{game}.{person}";
                    string pair = $"{key}.{a.ToString().ToLowerInvariant()}-{b.ToString().ToLowerInvariant()}";
                    if (!pair.StartsWith(only, StringComparison.Ordinal)) return;
                    CaromStats s = CaromSurvey.Seats(data, game, hand, a, b, games, series);
                    if (a == b) add("first." + key, s.Percent(CaromTally.WinsOfFirst, CaromTally.Games));
                    else add("seat." + pair, s.WinRate);
                }

                Pair(CaromGame.Four, CaromSeatHabit.Claim, CaromSeatHabit.Random);
                Pair(CaromGame.Four, CaromSeatHabit.Claim, CaromSeatHabit.Stay);
                Pair(CaromGame.Three, CaromSeatHabit.Best, CaromSeatHabit.Random);
                Pair(CaromGame.Three, CaromSeatHabit.Best, CaromSeatHabit.Stay);
                Pair(CaromGame.Four, CaromSeatHabit.Claim, CaromSeatHabit.Claim);
                Pair(CaromGame.Three, CaromSeatHabit.Best, CaromSeatHabit.Best);
            }
        }

        /// <summary>열여덟 칸을 사람 대역이 치른다. 첫손은 모찌하고만 친다.</summary>
        /// <param name="only">`Four.Kkami.Normal` 처럼 이름이 이렇게 시작하는 짝만 잰다. 비면 모두다.</param>
        public static void Levels(CaromData data, int games, Action<string, double> add, string only = "")
        {
            var people = new[] { CaromPerson.First(data), CaromPerson.Novice(data), CaromPerson.Normal(data), CaromPerson.Expert(data) };
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                foreach (string name in new[] { "Mochi", "Nabi", "Kkami" })
                {
                    CaromRival rival = data.Rival(name);
                    foreach (CaromPerson person in people)
                    {
                        string key = $"{game}.{name}.{person.Name}";
                        if ((person == people[0] && name != "Mochi") || !key.StartsWith(only, StringComparison.Ordinal)) continue;
                        var all = new CaromStats();
                        for (int step = 0; step < CaromRival.Steps; step++)
                        {
                            CaromStats s = CaromSurvey.Against(data, person, rival, game, step, games);
                            add($"win.{key}.{step + 1}", s.WinRate);
                            all.Add(s);
                        }

                        add("turn90." + key, all.RivalTurnWithin(Most));
                        add("watch." + key, all.WatchShare);
                        add("minutes." + key, all.MinutesPerGame);
                        add("points." + key, all.Percent(CaromTally.PointsOfA, CaromTally.ShotsOfA));
                        add("endless." + key, all.Percent(CaromTally.Endless, CaromTally.Games));
                        if (person.Name == PoolData.NormalHand && name == "Kkami")
                        {
                            add($"roll50.{game}", all.RollWithin(Half));
                            add($"roll90.{game}", all.RollWithin(Most));
                        }
                    }
                }
            }
        }

        /// <summary>연습에서 이어지는 첫 판의 첫 샷.</summary>
        public static void FirstShots(CaromData data, Action<string, double> add)
        {
            const int Shots = 2000;
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                var shot = new CaromFirstShot(data, game, (ulong)data.FirstSeedIn(game));
                add($"opening.{game}.novice", shot.ByNovice(Shots));
                add($"opening.{game}.untouched", shot.Untouched(Shots));
            }
        }

        public static void Lessons(CaromData data, Action<string, double> add)
        {
            foreach (string name in data.NamesOf(CaromData.Lessons))
            {
                var check = new CaromLessonCheck(data, name);
                add($"lesson.{name}.taught", check.Taught(LessonShots));
                add($"lesson.{name}.untaught", check.Untaught(LessonShots));
                add($"lesson.{name}.untouched", check.Untouched(LessonShots));
            }
        }
    }
}
