using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>Unity 밖에서 같은 Sim 과 봇을 돌리는 실행기. 쓰는 법은 옆의 run.sh 에 있다.</summary>
    internal static class Program
    {
        private const int HumanGames = 4000;
        private const int PlanGames = 600;

        private static int Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length < 2)
            {
                Console.Error.WriteLine("쓰는 법: <일> <데이터 폴더> [값 …]");
                return 1;
            }

            var data = new PoolData(args[1]);
            var tables = new Tables(data);
            switch (args[0])
            {
                case "human":
                    tables.Human(Number(args, 2, HumanGames));
                    return 0;
                case "plan":
                    tables.Plan(Number(args, 2, PlanGames));
                    return 0;
                case "habits":
                    tables.Habits(Number(args, 2, HumanGames));
                    return 0;
                case "nights":
                    tables.Nights(Number(args, 2, HumanGames));
                    return 0;
                case "openings":
                    tables.Openings();
                    return 0;
                case "catch":
                    CatchTable.Print(data);
                    return 0;
                case "again":
                    AgainTable.Print(data, Number(args, 2, PlanGames));
                    return 0;
                case "lip":
                    LipTable.Print(data, Number(args, 2, PlanGames));
                    return 0;
                case "foretold":
                    ForetoldTable.Print(data, Number(args, 2, PlanGames));
                    return 0;
                case "lines":
                    LineTable.Print(data, Number(args, 2, HumanGames));
                    return 0;
                case "first":
                    FirstLineTable.Print(data);
                    return 0;
                case "compare":
                    CompareTable.Print(data, Number(args, 2, HumanGames), args.Length > 3 ? args[3] : string.Empty);
                    return 0;
                case "play":
                    MatchStory.Print(data, args.Length > 2 ? args[2] : null, args.Length > 3 ? ulong.Parse(args[3]) : 1UL);
                    return 0;
                case "time":
                    TimeTable.Print(data);
                    return 0;
                case "oneshots":
                    return OneShotTable.Print(data, args.Length > 2 && args[2] == "stamp" ? Path.Combine(args[1], "OneShotStamps.txt") : null) ? 0 : 1;
                case "keep":
                    OneShotCandidate.Keep(args[2], int.Parse(args[3]), int.Parse(args[4]), args[5], Path.Combine(args[1], PoolDataKind.OneShots));
                    return 0;
                case "book":
                    OneShotSheet.OfBook(new OneShotBed(data), data.AllOneShots(), int.Parse(args[2]), int.Parse(args[3]), args[4]);
                    return 0;
                case "year":
                    OneShotYear.Pick(data, args[2], ulong.Parse(args[3]), Path.Combine(args[1], "OneShotDays.txt"));
                    return 0;
                case "bake":
                    OneShotBaker.Bake(data, Enum.Parse<OneShotKind>(args[2]), args[3], int.Parse(args[4]), ulong.Parse(args[5]), args[6]);
                    return 0;
                case "sheet":
                    OneShotSheet.OfCandidates(new OneShotBed(data), OneShotCandidate.Read(args[2]), int.Parse(args[3]), int.Parse(args[4]), args[5]);
                    return 0;
                case "hard":
                    tables.Hard(Number(args, 2, PlanGames), args.Length > 3 ? double.Parse(args[3]) : (double?)null);
                    return 0;
                case "evening":
                    EveningTable.Print(data, Number(args, 2, PlanGames));
                    return 0;
                case "print":
                    Console.WriteLine($"{StampBook.DataKey} {StampBook.ToText(StampBook.OfData(data))}");
                    Console.WriteLine($"{StampBook.RulesKey} {StampBook.ToText(PoolFingerprint.OfRules(data))}");
                    Console.WriteLine($"{StampBook.BotsKey} {StampBook.ToText(PoolFingerprint.OfBots(data))}");
                    return 0;
                case "stamp":
                    return Stamp(data, args[1]);
                case "carom":
                    return CaromTables.Run(new CaromData(data, args[1]), args);
                default:
                    Console.Error.WriteLine("모르는 일: " + args[0]);
                    return 1;
            }
        }

        private static int Stamp(PoolData data, string folder)
        {
            var book = new StampBook();
            book.SetPrints(data);
            PoolMeasure.Fill(data, book, Console.WriteLine);

            // 기준을 벗어난 숫자도 그대로 적는다. 시험이 막고, 고칠 사람이 무엇이 달라졌는지 견준다.
            string path = Path.Combine(folder, "PoolStamps.txt");
            book.Write(path);
            List<string> faults = PoolGoals.FindFaults(Path.Combine(folder, "PoolGoals.txt"), StampBook.Read(path));
            Console.WriteLine(faults.Count == 0 ? "모두 기준 안이다" : "기준을 벗어난 것:\n" + string.Join("\n", faults));
            return faults.Count == 0 ? 0 : 1;
        }

        private static int Number(string[] args, int index, int usual)
        {
            return args.Length > index ? int.Parse(args[index]) : usual;
        }
    }
}
