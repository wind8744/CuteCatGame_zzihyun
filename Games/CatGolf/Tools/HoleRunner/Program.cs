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
    /// stamp (바뀐 홀만 풀어 검증 도장을 쓴다. 파일은 STAMPS 환경 변수).
    /// </summary>
    internal static class Program
    {
        private const string FirstTap = "01_";
        private const string StampsVariable = "STAMPS";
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
            }

            Console.WriteLine(HoleReportText.FormatHoles(reports));
            if (withAllPlans) Console.WriteLine(HoleReportText.FormatPlans(reports, name => name.StartsWith(FirstTap, StringComparison.Ordinal)));
        }

        // 도장이 지금 글과 수치에 맞는 홀은 건너뛴다. 홀끼리는 나누는 상태가 없어 한꺼번에 풀어도 결과가 같다.
        private static int Stamp(List<string> holes, string tuningText, ShotTuning tuning)
        {
            string path = Environment.GetEnvironmentVariable(StampsVariable) ?? throw new InvalidOperationException(StampsVariable + " 가 없다. run.sh 로 부른다");
            StampBook book = StampBook.Parse(File.Exists(path) ? File.ReadAllText(path) : string.Empty);
            int refused = 0;
            int solved = 0;
            Parallel.ForEach(holes, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, file =>
            {
                string name = Path.GetFileNameWithoutExtension(file);
                string text = File.ReadAllText(file);
                string stamp = HoleStamp.Of(text, tuningText);
                lock (book)
                {
                    if (book.Has(name, stamp)) return;
                }

                HoleReport report = HoleReport.Solve(name, text, tuning, new ReportOptions());
                string fault = HoleVerdict.FindFault(report);
                lock (book)
                {
                    solved++;
                    Console.Error.WriteLine(HoleReportText.FormatHole(report));
                    if (fault == null)
                    {
                        book.Set(name, stamp, HoleReportText.FormatNote(report));
                    }
                    else
                    {
                        refused++;
                        book.Remove(name);
                        Console.Error.WriteLine("도장을 주지 않는다: " + name + ". " + fault);
                    }

                    // 오래 걸리므로 하나 풀 때마다 적는다. 끊어도 푼 것은 남는다.
                    File.WriteAllText(path, book.Format());
                }
            });
            Console.WriteLine("푼 홀 " + solved + ", 도장을 못 받은 홀 " + refused + ", 도장 " + book.Count + "개: " + Path.GetFileName(path));
            return refused == 0 ? 0 : 2;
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
            var search = new AceSearch(field, map, BotNoise.Expert, true);
            var text = new StringBuilder("hole " + name + "\n");
            foreach (AceRoute route in search.FindRoutes(3))
            {
                foreach (AceTrace trace in search.TraceRoute(route, 1))
                {
                    text.Append(FormattableString.Invariant($"route {route.Angle * 180.0 / Math.PI:F1} {route.Range:F2} {route.Chance:F3} {trace.ContactTick}\n"));
                    foreach (BallState ball in trace.Balls) text.Append(FormattableString.Invariant($"{ball.X:F3} {ball.Y:F3} "));
                    text.Append('\n');
                    foreach (CatState cat in trace.Cats) text.Append(FormattableString.Invariant($"{cat.X:F3} {cat.Y:F3} "));
                    text.Append('\n');
                }
            }

            Console.Write(text);
        }
    }
}
