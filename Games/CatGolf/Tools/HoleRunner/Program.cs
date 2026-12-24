using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.HoleRunner
{
    /// <summary>
    /// Unity 밖에서 같은 Sim 과 봇을 돌리는 실행기. 쓰는 법은 옆의 run.sh 에 있다.
    /// 일: solve (홀마다의 보고), plans (계획하는 봇 다섯까지), hash (지문), time (미리보기와 길 표의 값), trace (그림용 길),
    /// stamp (바뀐 홀과 오늘의 홀만 풀어 검증 도장을 쓴다. 파일은 STAMPS, DAILY, DAILY_STAMPS 환경 변수), daily (오늘의 홀을 새로 만든다).
    /// </summary>
    internal static class Program
    {
        private const string FirstTap = "01_";
        private const int TracedEpisodes = 40;
        private const string StampsVariable = "STAMPS";
        private const string DailyVariable = "DAILY";
        private const string DailyStampsVariable = "DAILY_STAMPS";
        private const int WarmUps = 5;

        private static int Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length < 3)
            {
                Console.Error.WriteLine("쓰는 법: <일> <수치 파일> <홀 파일…>");
                return 1;
            }

            ShotTuning tuning = ShotTuningText.Parse(File.ReadAllText(args[1]));
            var holes = new List<string>();
            for (int i = 2; i < args.Length; i++) holes.Add(args[i]);
            holes.Sort(StringComparer.Ordinal);
            switch (args[0])
            {
                case "solve":
                    Solve(holes, tuning, false);
                    return 0;
                case "plans":
                    Solve(holes, tuning, true);
                    return 0;
                case "hash":
                    ForEach(holes, tuning, (name, field, map) => Console.WriteLine(name + " 0x" + Fingerprint.Of(field, map).ToString("X16")));
                    return 0;
                case "time":
                    ForEach(holes, tuning, Time);
                    return 0;
                case "trace":
                    ForEach(holes, tuning, Trace);
                    return 0;
                case "stamp":
                    return Stamp(holes, File.ReadAllText(args[1]), tuning);
                case "daily":
                    return MakeDaily(holes, File.ReadAllText(args[1]), tuning);
                default:
                    Console.Error.WriteLine("모르는 일: " + args[0]);
                    return 1;
            }
        }

        private static void Solve(List<string> holes, ShotTuning tuning, bool withAllPlans)
        {
            var reports = new List<HoleReport>();
            var options = new ReportOptions { WithAllPlans = withAllPlans };
            foreach (string path in holes)
            {
                HoleReport report = HoleReport.Solve(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path), tuning, options);
                reports.Add(report);
                Console.Error.WriteLine(HoleReportText.FormatHole(report));
                foreach (HoleFault fault in HoleVerdict.Judge(NumberOf(report.Name), report.ToScore())) Console.Error.WriteLine("  기준 밖 " + fault);
            }

            Console.WriteLine(HoleReportText.FormatHoles(reports));
            if (!withAllPlans) return;
            Predicate<string> isSkipped = name => name.StartsWith(FirstTap, StringComparison.Ordinal);
            Console.WriteLine(HoleReportText.FormatPlans(reports, isSkipped));
            Console.WriteLine(HoleReportText.FormatGoals(reports, isSkipped));
        }

        // 홀끼리는 나누는 상태가 없어 한꺼번에 풀어도 결과가 같다
        private static int Stamp(List<string> holes, string tuningText, ShotTuning tuning)
        {
            var jobs = new List<StampJob>();
            foreach (string file in holes)
            {
                string name = Path.GetFileNameWithoutExtension(file);
                string text = File.ReadAllText(file);
                jobs.Add(new StampJob(name, HoleStamp.Of(text, tuningText), () => HoleReport.Solve(name, text, tuning, new ReportOptions()), score => HoleVerdict.FindFaults(name, NumberOf(name), score)));
            }

            int refused = Stamp(jobs, Setting(StampsVariable));

            // 오늘의 홀은 바탕 방의 글까지 세므로, 방을 고치면 그 방의 변형도 다시 푼다. 방을 모두 준 때만 본다.
            string daily = Setting(DailyVariable);
            if (holes.Count < HoleVerdict.HoleCount || !File.Exists(daily)) return refused == 0 ? 0 : 2;
            jobs.Clear();
            foreach (DailyHole hole in DailyHole.Parse(File.ReadAllText(daily)))
            {
                string room = File.ReadAllText(holes[hole.Variant.Number - 1]);
                jobs.Add(new StampJob(hole.Name, hole.StampOf(room, tuningText), () =>
                    DailySolver.Solve(hole, room, tuning, new ReportOptions()), score => HoleVerdict.FindDailyFaults(hole.Variant.Number, score)));
            }

            refused += Stamp(jobs, Setting(DailyStampsVariable));
            return refused == 0 ? 0 : 2;
        }

        // 도장이 지금 글과 수치에 맞고 적힌 값이 기준 안인 것은 건너뛴다. 도장을 못 받은 수를 준다.
        private static int Stamp(List<StampJob> jobs, string path)
        {
            StampBook book = StampBook.Parse(File.Exists(path) ? File.ReadAllText(path) : string.Empty);
            int refused = 0;
            int solved = 0;
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, job =>
            {
                lock (book)
                {
                    if (book.Has(job.Name, job.Stamp) && job.FindFaults(book.ScoreOf(job.Name)).Count == 0) return;
                }

                HoleReport report = job.Solve();
                HoleScore score = report.ToScore();
                List<HoleFault> faults = job.FindFaults(score);
                lock (book)
                {
                    solved++;
                    Console.Error.WriteLine(HoleReportText.FormatHole(report));
                    if (faults.Count == 0)
                    {
                        book.Set(job.Name, job.Stamp, score);
                    }
                    else
                    {
                        refused++;
                        book.Remove(job.Name);
                        Console.Error.WriteLine("도장을 주지 않는다: " + job.Name + ". " + string.Join("; ", faults) + " (" + score.Format() + ")");
                    }

                    // 오래 걸리므로 하나 풀 때마다 적는다. 끊어도 푼 것은 남는다.
                    File.WriteAllText(path, book.Format());
                }
            });
            Console.WriteLine("푼 홀 " + solved + ", 도장을 못 받은 홀 " + refused + ", 도장 " + book.Count + "개: " + Path.GetFileName(path));
            return refused;
        }

        // 있던 목록 가운데 도장이 아직 맞는 것에서 이어 만든다. 처음부터 만들려면 목록을 비운다.
        private static int MakeDaily(List<string> holes, string tuningText, ShotTuning tuning)
        {
            if (holes.Count < HoleVerdict.HoleCount) throw new InvalidOperationException("오늘의 홀은 방을 모두 주고 만든다");
            List<string> rooms = holes.ConvertAll(File.ReadAllText);
            string list = Setting(DailyVariable);
            string stamps = Setting(DailyStampsVariable);
            StampBook book = StampBook.Parse(File.Exists(stamps) ? File.ReadAllText(stamps) : string.Empty);
            var listed = new HashSet<string>();
            List<DailyHole> known = DailyHole.Parse(File.Exists(list) ? File.ReadAllText(list) : string.Empty).FindAll(hole =>
                listed.Add(hole.Name) && book.Has(hole.Name, StampOf(hole)) && HoleVerdict.FindDailyFaults(hole.Variant.Number, book.ScoreOf(hole.Name)).Count == 0);
            var progress = new List<DailyHole>(known);
            List<DailyHole> made = new DailyMaker(rooms, tuning, book.ScoreOf).Make(known, (hole, report) =>
            {
                // 오래 걸리므로 하나 찾을 때마다 적는다. 끊어도 찾은 것에서 이어진다.
                lock (book)
                {
                    book.Set(hole.Name, StampOf(hole), report.ToScore());
                    progress.Add(hole);
                    File.WriteAllText(list, DailyHole.Format(progress));
                    File.WriteAllText(stamps, book.Format());
                }
            });
            if (made.Count != DailyWeeks.Count)
            {
                // 찾은 것은 그대로 둔다. 기준이나 방을 손본 뒤 이어서 찾는다.
                Console.Error.WriteLine("짜임을 못 채웠다: " + made.Count + "개 (" + DailyWeeks.Count + "). 찾은 것 " + progress.Count + "개는 목록에 남겼다");
                return 2;
            }

            var names = new HashSet<string>();
            foreach (DailyHole hole in made) names.Add(hole.Name);
            foreach (string name in new List<string>(book.Names))
            {
                if (!names.Contains(name)) book.Remove(name);
            }

            File.WriteAllText(list, DailyHole.Format(made));
            File.WriteAllText(stamps, book.Format());
            Console.WriteLine("오늘의 홀 " + made.Count + "개, 서로 다른 것 " + names.Count + "개");
            List<string> faults = DailyWeeks.FindFaults(made, book.ScoreOf, number => HoleText.Parse(rooms[number - 1]));
            foreach (string fault in faults) Console.Error.WriteLine(fault);
            return faults.Count == 0 ? 0 : 2;

            string StampOf(DailyHole hole)
            {
                return hole.StampOf(rooms[hole.Variant.Number - 1], tuningText);
            }
        }

        private static string Setting(string variable)
        {
            return Environment.GetEnvironmentVariable(variable) ?? throw new InvalidOperationException(variable + " 가 없다. run.sh 로 부른다");
        }

        // 이름의 앞 두 자리가 홀 번호다
        private static int NumberOf(string name)
        {
            return int.Parse(name.Substring(0, 2), CultureInfo.InvariantCulture);
        }

        private static void ForEach(List<string> holes, ShotTuning tuning, Action<string, Field, WalkMap> work)
        {
            foreach (string path in holes)
            {
                var field = new Field(HoleText.Parse(File.ReadAllText(path)), tuning);
                work(Path.GetFileNameWithoutExtension(path), field, new WalkMap(field));
            }
        }

        private static void Time(string name, Field field, WalkMap map)
        {
            // 처음 몇 백 번은 아직 덜 옮겨진 코드로 돌아 느리다
            for (int i = 0; i < WarmUps; i++) PreviewCost.Measure(field, map);
            Stopwatch clock = Stopwatch.StartNew();
            var again = new WalkMap(field);
            double build = clock.Elapsed.TotalMilliseconds;
            PreviewCost cost = PreviewCost.Measure(field, map);
            Console.WriteLine(name + " 길 표 " + build.ToString("F0") + " ms, 칸 " + again.CellCount + ", 미리보기 평균 " + cost.AverageMicroseconds.ToString("F0") + " µs, 가장 길 때 " + cost.WorstMicroseconds.ToString("F0") + " µs");
        }

        // 길마다 한 판: "route 방향 세기 확률 닿은틱" 다음 줄에 공 x y …, 그다음 줄에 고양이 x y …
        private static void Trace(string name, Field field, WalkMap map)
        {
            var search = new AceSearch(field, map, BotNoise.Expert, new DropTable(field, map));
            var text = new StringBuilder("hole " + name + "\n");
            List<AceRoute> routes = search.FindRoutes(3);
            foreach (AceRoute route in routes)
            {
                foreach (AceTrace trace in search.TraceRoute(route, 1)) Append(text, FormattableString.Invariant($"route {route.Angle * 180.0 / Math.PI:F1} {route.Range:F2} {route.Chance:F3}"), trace);
            }

            // 한 타로 못 넣는 긴 홀은 계획하는 봇의 가장 짧은 판을 타마다 낸다
            if (routes.Count == 0 || routes[0].Chance < HoleReport.LongHoleChance)
            {
                var bot = new PlannerBot(field, map, PlanPolicy.Full, BotNoise.Human);
                bot.Learn(new ReportOptions().PlanPasses);
                foreach (AceTrace trace in bot.TraceShortest(TracedEpisodes)) Append(text, "stroke", trace);
            }

            Console.Write(text);
        }

        private static void Append(StringBuilder text, string head, AceTrace trace)
        {
            text.Append(head).Append(' ').Append(trace.ContactTick).Append('\n');
            foreach (BallState ball in trace.Balls) text.Append(FormattableString.Invariant($"{ball.X:F3} {ball.Y:F3} "));
            text.Append('\n');
            foreach (CatState cat in trace.Cats) text.Append(FormattableString.Invariant($"{cat.X:F3} {cat.Y:F3} "));
            text.Append('\n');
        }

        // 도장 하나의 일
        private sealed class StampJob
        {
            public StampJob(string name, string stamp, Func<HoleReport> solve, Func<HoleScore, List<HoleFault>> findFaults)
            {
                Name = name;
                Stamp = stamp;
                Solve = solve;
                FindFaults = findFaults;
            }

            public string Name { get; }
            public string Stamp { get; }
            public Func<HoleReport> Solve { get; }
            public Func<HoleScore, List<HoleFault>> FindFaults { get; }
        }
    }
}
