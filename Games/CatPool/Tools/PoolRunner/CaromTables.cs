using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>옆 당구대의 일 (M2 §8 S1). 쓰는 법은 run.sh 에 있다.</summary>
    internal static class CaromTables
    {
        private const int SeatGames = 1000;
        private const int LevelGames = 600;

        public static int Run(CaromData data, string[] args)
        {
            string work = args.Length > 2 ? args[2] : string.Empty;
            int games = args.Length > 3 && int.TryParse(args[3], out int given) ? given : 0;
            var clock = Stopwatch.StartNew();
            switch (work)
            {
                case "seats":
                    CaromMeasure.Seats(data, games > 0 ? games : SeatGames, Print, args.Length > 4 ? args[4] : string.Empty, args.Length > 5 ? ulong.Parse(args[5]) : 1);
                    break;
                case "levels":
                    CaromMeasure.Levels(data, games > 0 ? games : LevelGames, Print, args.Length > 4 ? args[4] : string.Empty);
                    break;
                case "lessons":
                    CaromMeasure.Lessons(data, Print);
                    CaromMeasure.FirstShots(data, Print);
                    Widths(data);
                    break;
                case "cost":
                    Cost(data);
                    break;
                case "weak":
                    CaromWeakTable.Print(data, games > 0 ? games : LevelGames);
                    break;
                case "openings":
                    CaromOpeningTable.Print(data, games > 0 ? games : LevelGames);
                    break;
                case "firstmatch":
                    CaromFirstMatch.Print(data, games > 0 ? games : SeatGames);
                    break;
                case "proto":
                    return CaromProto.Compare(data, args[3], args[4]) ? 0 : 1;
                case "print":
                    foreach (string key in new[] { StampBook.DataKey, StampBook.RulesKey, StampBook.BotsKey }) Console.WriteLine($"{key} {CaromStamp.PrintOf(data, key)}");
                    break;
                case "stamp":
                    return Stamp(data);
                default:
                    Console.Error.WriteLine("모르는 옆 당구대의 일: " + work);
                    return 1;
            }

            Console.Error.WriteLine($"{clock.Elapsed.TotalSeconds:0} 초");
            return 0;
        }

        private static void Print(string name, double value) => Console.WriteLine($"{name} {value:0.##}");

        private static int Stamp(CaromData data)
        {
            var book = new StampBook();
            void Add(string name, double value)
            {
                book.Add(name, value);
                Print(name, value);
            }

            CaromMeasure.Seats(data, SeatGames, Add);
            CaromMeasure.Levels(data, LevelGames, Add);
            CaromMeasure.Lessons(data, Add);
            CaromMeasure.FirstShots(data, Add);

            // 기준을 벗어난 숫자도 그대로 적는다. 시험이 막고, 고칠 사람이 무엇이 달라졌는지 견준다.
            CaromStamp.Write(data, book);
            List<string> faults = PoolGoals.FindFaults(data.PathOf(CaromStamp.GoalsName), StampBook.Read(data.PathOf(CaromStamp.FileName)));
            Console.WriteLine(faults.Count == 0 ? "모두 기준 안이다" : "기준을 벗어난 것:\n" + string.Join("\n", faults));
            return faults.Count == 0 ? 0 : 1;
        }

        private static void Widths(CaromData data)
        {
            const int ShotsPerAim = 100;
            foreach (string name in new[] { "Four1", "Four3", "Three1" }) Console.WriteLine($"# {name} 의 되는 겨눔의 폭 {new CaromLessonCheck(data, name).WidthOfAim(ShotsPerAim):0.0} 도");
        }

        // 샷 고르기, 자리 고르기, 미리보기, 끝까지 굴리기에 드는 때. 한 스레드다
        private static void Cost(CaromData data)
        {
            const int Warm = 20;
            const int Boards = 200;
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                CaromSetup setup = data.Setup(data.Rival("Kkami"), game, 1);
                CaromBot bot = CaromBot.Of(data.Rival("Kkami"), setup, data.Normal);
                var match = new CaromMatch(setup);
                var record = new CaromRecord(setup);
                var preview = new CaromPreview(setup);
                double choose = 0.0;
                double worst = 0.0;
                double seat = 0.0;
                double look = 0.0;
                double roll = 0.0;
                for (int i = 0; i < Warm + Boards; i++)
                {
                    match.Open((ulong)i, i % CaromMatch.Sides);
                    double one = Time(() => bot.ChooseShot(match));
                    CaromShot shot = bot.Tremble(match, bot.ChooseShot(match));
                    double seen = Time(() => preview.Compute(match, shot));
                    double sat = game == CaromGame.Three ? Time(() => bot.ChooseSeat(match)) : 0.0;
                    double rolled = Time(() => match.Shoot(shot, record));
                    if (game == CaromGame.Four && match.Phase == CaromPhase.Seat) sat = Time(() => bot.ChooseSeat(match));
                    if (i < Warm) continue;
                    choose += one;
                    worst = Math.Max(worst, one);
                    seat += sat;
                    look += seen;
                    roll += rolled;
                }

                Console.WriteLine($"{game}: 샷 고르기 {choose / Boards:0.00} ms (가장 길게 {worst:0.0}), 자리 {seat / Boards:0.00} ms, 미리보기 {look / Boards:0.000} ms, 굴리기 {roll / Boards:0.000} ms");
            }
        }

        private static double Time(Action work)
        {
            var clock = Stopwatch.StartNew();
            work();
            return clock.Elapsed.TotalMilliseconds;
        }
    }
}
