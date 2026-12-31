using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 한 수 여럿을 한 장의 그림(SVG)으로 그린다: 배치, 처음 자리(끊긴 동그라미), 답의 자리와 앞발의 호, 답을 쳤을 때 공마다의 길. 고르는 눈이 보는 것이다.
    /// </summary>
    internal sealed class OneShotSheet
    {
        private const double Scale = 150.0;
        private const double Side = 32.0;
        private const double Head = 48.0;
        private const string Mine = "#f08a24";
        private const string Rivals = "#3f6fd8";
        private static readonly string[] s_ink = { "#ffffff", "#ffd23f", "#ff7aa8" };

        private readonly StringBuilder _svg = new StringBuilder();
        private readonly OneShotBed _bed;
        private readonly int _columns;
        private int _count;

        public OneShotSheet(OneShotBed bed, int columns)
        {
            _bed = bed;
            _columns = columns;
        }

        private static double TileWidth => Scale + 2.0 * Side;
        private static double TileHeight => Scale * 1.65 + 2.0 * Side + Head;

        public void Add(OneShot problem, string title, string note)
        {
            PoolTable table = _bed.Table(problem.Table);
            MatchSetup setup = problem.ToSetup(_bed.Tuning, table);
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            match.TryRestore(problem.Lay(problem.AnswerSeat, false));
            match.Shoot(problem.ToAnswer(_bed.Tuning), record);

            Put($"<g transform=\"translate({_count % _columns * TileWidth:F0},{_count / _columns * TileHeight:F0})\">");
            _count++;
            Put($"<text x=\"{Side}\" y=\"16\" font-size=\"15\" font-weight=\"bold\">{title}</text><text x=\"{Side}\" y=\"32\" font-size=\"11\">{note}</text>");
            Put($"<g transform=\"translate({Side},{Head})\"><rect x=\"-8\" y=\"-8\" width=\"{Scale + 16}\" height=\"{Scale * table.Length + 16}\" rx=\"8\" fill=\"#7a4a2a\"/><rect width=\"{Scale}\" height=\"{Scale * table.Length}\" fill=\"#2f7d57\"/>");
            for (int i = 0; i < table.PocketCount; i++) Circle(table, table.PocketAt(i).X, table.PocketAt(i).Y, table.PocketAt(i).Radius, "fill=\"#111\"");
            for (int i = 0; i < table.SleeperCount; i++) Circle(table, table.SleeperAt(i).X, table.SleeperAt(i).Y, table.SleeperAt(i).Radius, "fill=\"#9a9a9a\"");
            DrawCat(table, problem.RivalSeat, problem.Reach, Rivals);
            DrawCat(table, problem.AnswerSeat, _bed.Tuning.PawReach, Mine);
            Circle(table, table.PocketAt(problem.Seat).X, table.PocketAt(problem.Seat).Y, 0.085, $"fill=\"none\" stroke=\"{Mine}\" stroke-width=\"2\" stroke-dasharray=\"4 3\"");
            for (int ball = problem.ColourCount; ball >= 0; ball--) DrawPath(table, record, ball);
            for (int ball = 0; ball <= problem.ColourCount; ball++)
            {
                record.PositionAt(ball, record.Duration, out double x, out double y);
                if (record.IsRolling(ball, record.Duration)) Circle(table, x, y, _bed.Tuning.BallRadius, $"fill=\"{s_ink[ball]}\" fill-opacity=\"0.3\" stroke=\"{s_ink[ball]}\"");
                Circle(table, problem.X(ball), problem.Y(ball), _bed.Tuning.BallRadius, $"fill=\"{s_ink[ball]}\" stroke=\"#222\"");
            }

            Put("</g></g>");
        }

        public void Write(string path)
        {
            double width = TileWidth * _columns;
            double height = TileHeight * ((_count + _columns - 1) / _columns);
            File.WriteAllText(path, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width:F0}\" height=\"{height:F0}\" font-family=\"Apple SD Gothic Neo, sans-serif\"><rect width=\"{width:F0}\" height=\"{height:F0}\" fill=\"#fff\"/>{_svg}</svg>");
        }

        private void DrawCat(PoolTable table, int seat, double reach, string colour)
        {
            ref readonly Pocket hole = ref table.PocketAt(seat);
            Circle(table, hole.X, hole.Y, reach, $"fill=\"{colour}\" fill-opacity=\"0.12\" stroke=\"{colour}\" stroke-width=\"1.5\"");
            Circle(table, hole.X, hole.Y, _bed.Tuning.CatRadius, $"fill=\"{colour}\"");
        }

        private void DrawPath(PoolTable table, ShotRecord record, int ball)
        {
            const double Step = 1.0 / 60.0;
            var points = new StringBuilder();
            for (double time = 0.0; time <= record.Duration; time += Step)
            {
                record.PositionAt(ball, time, out double x, out double y);
                points.Append((x * Scale).ToString("F1", CultureInfo.InvariantCulture)).Append(',').Append(((table.Length - y) * Scale).ToString("F1", CultureInfo.InvariantCulture)).Append(' ');
            }

            Put($"<polyline points=\"{points}\" fill=\"none\" stroke=\"{s_ink[ball]}\" stroke-width=\"2\"/>");
        }

        private void Circle(PoolTable table, double x, double y, double radius, string style)
        {
            Put($"<circle cx=\"{x * Scale:F1}\" cy=\"{(table.Length - y) * Scale:F1}\" r=\"{radius * Scale:F1}\" {style}/>");
        }

        private void Put(FormattableString text) => _svg.Append(text.ToString(CultureInfo.InvariantCulture)).Append('\n');

        private void Put(string text) => _svg.Append(text).Append('\n');

        /// <summary>후보의 파일에서 from 부터 count 개.</summary>
        public static void OfCandidates(OneShotBed bed, List<OneShotCandidate> candidates, int from, int count, string path)
        {
            const int Columns = 8;
            var sheet = new OneShotSheet(bed, Columns);
            for (int i = from; i < Math.Min(candidates.Count, from + count); i++)
            {
                OneShotCandidate found = candidates[i];
                sheet.Add(found.Problem, $"{i} · #{found.Index}", $"손{found.Measure.Hand:F0} 첫{found.Measure.Naive:F0} 자리{found.Measure.Seats} 꺾{found.Measure.CueCushions}+{found.Measure.BallCushions} 세기{found.Problem.AnswerPower * OneShotMap.Pushes:F0}");
            }

            sheet.Write(path);
        }

        /// <summary>고른 문제를 from 번째부터 count 개. 0부터 35 까지가 서른여섯이고 그 뒤가 오늘의 한 수다. 한 줄에 묶음 하나나 한 주다.</summary>
        public static void OfBook(OneShotBed bed, List<OneShot> problems, int from, int count, string path)
        {
            var sheet = new OneShotSheet(bed, from < OneShot.BookCount ? OneShot.PerKind : OneShotDays.DaysPerWeek);
            foreach (OneShot problem in problems.GetRange(from, count)) sheet.Add(problem, $"{problem.Number} {problem.Kind}", $"{problem.Cat} 세기{problem.AnswerPower * OneShotMap.Pushes:F0}");
            sheet.Write(path);
        }
    }
}
