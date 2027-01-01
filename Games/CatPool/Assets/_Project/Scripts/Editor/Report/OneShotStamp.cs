using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 한 수의 도장 (`OneShotStamps.txt`): 문제마다 허브 §9 의 기준으로 잰 값과, 그것을 잰 문제와 수치의 지문. 답의 지도를 다시 만드는 데 오래 걸려 시험은 지문과 기준만 본다.
    /// 지문이 다르면 `Tools/PoolRunner/run.sh oneshots stamp` 를 돌린다.
    /// </summary>
    internal sealed class OneShotStamp
    {
        private const string PrintKey = "print";
        private const string PreviewKeys = "Preview";
        private const int Fields = 10;

        private readonly SortedDictionary<int, OneShotMeasure> _measures = new SortedDictionary<int, OneShotMeasure>();

        public string Print { get; private set; } = string.Empty;

        /// <summary>문제의 번호마다 잰 값.</summary>
        public IReadOnlyDictionary<int, OneShotMeasure> Measures => _measures;

        /// <summary>
        /// 문제와 답, 재는 데 든 수치 (공과 고양이, 당구대, 보통 손), 그리고 지금의 코드로 답을 쳤을 때 일어나는 일과 보이는 대로 치는 봇이 고르는 샷의 지문.
        /// 미리보기의 길이와 주석은 넣지 않는다.
        /// </summary>
        public static string PrintOf(PoolData data, IEnumerable<OneShot> problems)
        {
            var hash = new StateHash();
            foreach (string line in DataLines.Read(data.TuningText)) if (!line.StartsWith(PreviewKeys, StringComparison.Ordinal)) hash.AddText(line);
            hash.AddText(data.TextOf(PoolDataKind.Hands, PoolData.NormalHand));
            var tables = new Dictionary<string, PoolTable>();
            foreach (string name in data.NamesOf(PoolDataKind.Tables))
            {
                hash.AddText(name);
                hash.AddText(data.TextOf(PoolDataKind.Tables, name));
                tables.Add(name, data.Table(name));
            }

            Hand hand = data.Hand(PoolData.NormalHand);
            foreach (OneShot problem in problems) AddProblem(ref hash, problem, data.Tuning, tables[problem.Table], hand);
            return StampBook.ToText(hash.Value);
        }

        public static OneShotStamp Read(string path)
        {
            var stamp = new OneShotStamp();
            foreach (string line in DataLines.Read(File.ReadAllText(path)))
            {
                if (DataLines.Key(line) == PrintKey)
                {
                    stamp.Print = DataLines.Words(line, 1)[1];
                    continue;
                }

                string[] words = DataLines.Words(line, Fields);
                stamp._measures.Add(DataLines.Whole(words[0]), new OneShotMeasure
                {
                    IsRobust = true,
                    UsesKind = true,
                    Seats = DataLines.Whole(words[2]),
                    Hand = DataLines.Number(words[3]),
                    Blind = DataLines.Number(words[4]),
                    Naive = DataLines.Number(words[5]),
                    WithoutCat = DataLines.Whole(words[6]),
                    Knocks = DataLines.Whole(words[7]),
                    CueCushions = DataLines.Whole(words[8]),
                    BallCushions = DataLines.Whole(words[9]),
                    Seconds = DataLines.Number(words[10]),
                });
            }

            return stamp;
        }

        /// <summary>도장을 쓴다. 손으로 되는 답이 아니거나 묶음의 것을 안 쓰는 문제에는 찍지 않는다: 그것은 예, 아니오라 적을 값이 없다.</summary>
        public static void Write(string path, string print, IReadOnlyList<OneShot> problems, IReadOnlyList<OneShotMeasure> measures)
        {
            var text = new StringBuilder();
            text.Append("# 한 수의 도장 (허브 §9). 손으로 고치지 않는다: Games/CatPool/Tools/PoolRunner/run.sh oneshots stamp\n");
            text.Append("# 번호 묶음 되는자리 알고치면% 아무렇게나% 첫생각% 고양이없이되는답 부딪힘 흰공이먼저닿은쿠션 색공이닿은쿠션 초. 1001 부터는 오늘의 한 수다.\n");
            text.Append(PrintKey).Append(' ').Append(print).Append('\n');
            for (int i = 0; i < problems.Count; i++)
            {
                OneShotMeasure m = measures[i];
                if (!m.IsRobust || !m.UsesKind) throw new InvalidOperationException("도장을 찍을 수 없는 문제다: " + problems[i].Number);
                text.Append(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3:0.##} {4:0.###} {5:0.##} {6} {7} {8} {9} {10:0.##}\n", problems[i].Number, problems[i].Kind, m.Seats, m.Hand, m.Blind, m.Naive, m.WithoutCat, m.Knocks, m.CueCushions, m.BallCushions, m.Seconds));
            }

            File.WriteAllText(path, text.ToString());
        }

        private static void AddProblem(ref StateHash hash, OneShot problem, PoolTuning tuning, PoolTable table, Hand hand)
        {
            hash.Add((long)problem.Number);
            hash.AddText(OneShotWriter.ToLine(problem));
            MatchSetup setup = problem.ToSetup(tuning, table);
            var match = new PoolMatch(setup);
            hash.Add(problem.IsSolvedBy(match, problem.Lay(problem.AnswerSeat, false), problem.ToAnswer(tuning)) ? 1L : 0L);
            hash.Add((long)match.Fingerprint());
            var bot = new PoolBot(setup, BotStyle.Sight(), hand);
            for (int seat = 0; seat < table.PocketCount; seat++)
            {
                if (!match.TryRestore(problem.Lay(seat, false))) continue;
                BotShot chosen = bot.ChooseShot(match);
                hash.Add(chosen.Shot.DirectionX);
                hash.Add(chosen.Shot.DirectionY);
                hash.Add(chosen.Shot.Speed);
            }
        }
    }
}
