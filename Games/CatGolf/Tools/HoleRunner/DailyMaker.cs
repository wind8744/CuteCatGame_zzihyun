using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.HoleRunner
{
    /// <summary>
    /// 오늘의 홀을 만든다 (허브 §9.2): 방마다 티와 컵을 옮기고 좌우를 뒤집어 보고, 합격 기준을 넘고 바탕 홀의 답이 안 통하는 것만 남겨 요일에 맞춰 놓는다.
    /// 씨앗이 방의 번호라 빈 목록에서 시작하면 같은 방과 수치에서는 늘 같은 목록이 나온다.
    /// </summary>
    internal sealed class DailyMaker
    {
        private const int MostTries = 260;
        private const int LongsPerRoom = 3;
        private const int ReversedPerRoom = 2;
        private const int ShiftedPerRoom = 2;
        private const double Shift = 2.6;
        private const double LeastShift = 1.2;
        private const double Grid = 0.2;
        private const double TeeClearance = 0.6;
        private const double CupClearance = 0.75;
        private const double ZoneClearance = 0.35;
        private const double CatClearance = 0.5;
        private const double BoxClearance = 1.0;
        private const double LeastStraight = 4.0;

        // 같은 방의 변형끼리, 그리고 바탕과 이만큼은 달라야 한다
        private const double LeastDifference = 1.6;

        // 바탕 홀의 답을 덮치기까지 그대로 쳐서 사람이 이만큼 넘게 넣으면 새 문제가 아니다
        private const double MostOldAnswer = 0.3;

        // 첫 홀은 덮치기 앞의 홀이라 뺀다
        private const int FirstTap = 1;

        // 티와 컵을 맞바꿔도 문제가 되는 방. 나머지는 돌아가는 길이 곧거나 기준을 못 넘었다.
        private static readonly int[] ReversibleRooms = { 10, 22, 31, 3, 4, 5, 24 };
        private static readonly int[] LongRooms = { 9, 18, 27 };

        private readonly ShotTuning _tuning;
        private readonly List<string> _rooms;
        private readonly Func<string, HoleScore> _scoreOf;

        /// <param name="scoreOf">이름으로 잰 값을 준다. onSolved 로 받은 것까지 알아야 한다.</param>
        public DailyMaker(List<string> rooms, ShotTuning tuning, Func<string, HoleScore> scoreOf)
        {
            _rooms = rooms;
            _tuning = tuning;
            _scoreOf = scoreOf;
        }

        /// <summary>갈래마다 찾아 여덟 주로 놓는다. onSolved 는 새로 만든 것의 보고를 받는다.</summary>
        /// <param name="known">앞서 만들어 도장이 아직 맞는 것. 다시 풀지 않고 모자란 것만 찾는다.</param>
        public List<DailyHole> Make(List<DailyHole> known, Action<DailyHole, HoleReport> onSolved)
        {
            var jobs = new List<(DailyKind Kind, int Room, int Most)>();
            foreach (int room in LongRooms) jobs.Add((DailyKind.Long, room, LongsPerRoom));
            foreach (int room in ReversibleRooms) jobs.Add((DailyKind.Reversed, room, ReversedPerRoom));
            for (int room = FirstTap + 1; room <= _rooms.Count; room++)
            {
                if (Array.IndexOf(LongRooms, room) < 0) jobs.Add((DailyKind.Shifted, room, ShiftedPerRoom));
            }

            var found = new List<DailyHole>[jobs.Count];
            for (int i = 0; i < jobs.Count; i++) found[i] = KnownFor(jobs[i].Kind, jobs[i].Room, jobs[i].Most, known);

            // 앞서 만든 것으로 이미 자리가 다 차는 갈래는 더 뒤지지 않는다
            List<int> open = Enumerable.Range(0, jobs.Count).Where(i => Of(jobs[i].Kind).Sum(list => list.Count) < WantedOf(jobs[i].Kind)).ToList();
            ForEachRoom(open.Count, k => found[open[k]] = FindFor(jobs[open[k]].Kind, jobs[open[k]].Room, jobs[open[k]].Most, known, onSolved));
            FillShort(DailyKind.Long);
            FillShort(DailyKind.Shifted);

            // 모자라면 제 몫을 다 찾은 방에서 하나씩 더 찾는다. 몫을 못 채운 방은 이미 끝까지 뒤진 방이다.
            void FillShort(DailyKind kind)
            {
                List<int> rich = Enumerable.Range(0, jobs.Count).Where(i => jobs[i].Kind == kind && found[i].Count >= jobs[i].Most).ToList();
                while (rich.Count > 0 && Of(kind).Sum(list => list.Count) < WantedOf(kind))
                {
                    var before = rich.ToDictionary(i => i, i => found[i].Count);
                    ForEachRoom(rich.Count, k => found[rich[k]] = FindFor(kind, jobs[rich[k]].Room, before[rich[k]] + 1, known.Concat(found[rich[k]]).Distinct().ToList(), onSolved));
                    rich.RemoveAll(i => found[i].Count == before[i]);
                }
            }

            List<List<DailyHole>> Of(DailyKind kind)
            {
                var lists = new List<List<DailyHole>>();
                for (int i = 0; i < jobs.Count; i++)
                {
                    if (jobs[i].Kind == kind) lists.Add(found[i]);
                }

                return lists;
            }

            return new DailyPlanner(_scoreOf).Arrange(Of(DailyKind.Long), Of(DailyKind.Reversed), Of(DailyKind.Shifted));
        }

        private static void ForEachRoom(int count, Action<int> find)
        {
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, find);
        }

        private static int WantedOf(DailyKind kind)
        {
            return kind == DailyKind.Shifted ? DailyWeeks.Weeks * DailyWeeks.WeekdayCount : DailyWeeks.Weeks;
        }

        private List<DailyHole> KnownFor(DailyKind kind, int number, int most, List<DailyHole> known)
        {
            HoleData room = HoleText.Parse(_rooms[number - 1]);
            List<DailyHole> kept = known.FindAll(hole => hole.Variant.Number == number && DailyWeeks.KindOf(hole.Variant, room, kind == DailyKind.Long) == kind);
            return kept.Count > most ? kept.GetRange(0, most) : kept;
        }

        private List<DailyHole> FindFor(DailyKind kind, int number, int most, List<DailyHole> known, Action<DailyHole, HoleReport> onSolved)
        {
            string text = _rooms[number - 1];
            HoleData room = HoleText.Parse(text);
            bool isLong = kind == DailyKind.Long;
            List<DailyHole> kept = KnownFor(kind, number, most, known);
            if (kept.Count >= most) return kept;
            var random = new BotRandom(number);
            List<AceAnswer> old = DailySolver.AnswersOf(room, _tuning);
            bool isReversed = kind == DailyKind.Reversed;
            for (int i = 0; i < MostTries && kept.Count < most; i++)
            {
                // 뒤집은 것과 아닌 것을 번갈아 찾는다
                bool isFlipped = kept.Count % 2 == 0;
                double teeX = Near(isReversed ? room.CupX : room.TeeX, random);
                double teeY = Near(isReversed ? room.CupY : room.TeeY, random);
                double cupX = Near(isReversed ? room.TeeX : room.CupX, random);
                double cupY = Near(isReversed ? room.TeeY : room.CupY, random);
                var draft = new HoleVariant(number, isFlipped, teeX, teeY, cupX, cupY, room.Par);
                if (!IsPlaceable(room, draft) || !IsNew(room, kept, draft) || DailyWeeks.KindOf(draft, room, isLong) != kind) continue;
                DailyHole hole = Judge(text, room, draft, old, onSolved);
                if (hole == null) continue;
                kept.Add(hole);
                Console.Error.WriteLine("  " + hole.Name + " (" + (i + 1) + "번째 자리)");
            }

            Console.Error.WriteLine(kind + " 방 " + number.ToString("00") + ": " + kept.Count + "개");
            return kept;
        }

        private DailyHole Judge(string text, HoleData room, HoleVariant draft, List<AceAnswer> old, Action<DailyHole, HoleReport> onSolved)
        {
            // 싼 것부터 본다: 덮치기 없이 들어가거나 옛 답이 통하면 표를 만들지 않고, 사람의 한 수가 띠 밖이면 끝까지 풀지 않는다
            var field = new Field(draft.Apply(room), _tuning);
            var map = new WalkMap(field);
            var plain = new AceSearch(field, map, BotNoise.Human, null);
            foreach (AceAnswer answer in old)
            {
                if (plain.Replay(draft.IsFlipped ? answer.Mirrored : answer) > MostOldAnswer) return null;
            }

            // 답이 없는 바탕은 긴 홀이다. 한 타의 띠가 없다.
            if (old.Count > 0)
            {
                if (!HoleVerdict.IsPlainAllowed(draft.Number, PercentOf(plain))) return null;
                var human = new AceSearch(field, map, BotNoise.Human, new DropTable(field, map));
                if (100.0 * DailySolver.OldTapOf(old, draft, human) >= HoleVerdict.MostOldTap) return null;
                if (!HoleVerdict.IsHumanInBand(draft.Number, PercentOf(human))) return null;
            }

            double average = new SightBot(field, map, BotNoise.Novice, false).Play(new ReportOptions().SightEpisodes).AverageStrokes;
            var hole = new DailyHole(new HoleVariant(draft.Number, draft.IsFlipped, draft.TeeX, draft.TeeY, draft.CupX, draft.CupY, HoleVerdict.ParOf(average)));
            HoleReport report = DailySolver.Solve(hole, text, _tuning, new ReportOptions());
            if (HoleVerdict.FindDailyFaults(hole.Variant.Number, report.ToScore()).Count > 0) return null;
            onSolved(hole, report);
            return hole;
        }

        private static double PercentOf(AceSearch search)
        {
            List<AceRoute> routes = search.FindRoutes(1);
            return routes.Count > 0 ? routes[0].Chance * 100.0 : 0.0;
        }

        private static double Near(double at, BotRandom random)
        {
            return Math.Round((at + (random.Next() * 2.0 - 1.0) * Shift) / Grid) * Grid;
        }

        private bool IsPlaceable(HoleData room, HoleVariant draft)
        {
            var field = new Field(room, _tuning);
            if (!IsClear(field, draft.TeeX, draft.TeeY, TeeClearance) || !IsClear(field, draft.CupX, draft.CupY, CupClearance)) return false;
            if (Geometry.Distance(draft.TeeX, draft.TeeY, draft.CupX, draft.CupY) < LeastStraight) return false;

            // 벽 바깥에 놓이지 않았나: 바탕의 티에서 걸어서 (상자를 지나서라도) 갈 수 있는 칸이어야 한다
            var map = new WalkMap(field);
            return IsReached(map, draft.TeeX, draft.TeeY) && IsReached(map, draft.CupX, draft.CupY);
        }

        private static bool IsReached(WalkMap map, double x, double y)
        {
            int cell = map.CellNear(x, y);
            return Geometry.Distance(x, y, map.CellX(cell), map.CellY(cell)) <= WalkMap.CellSize;
        }

        private static bool IsClear(Field field, double x, double y, double clearance)
        {
            foreach (WallSegment wall in field.Hole.Walls)
            {
                if (Geometry.PointToSegmentSquared(x, y, wall.X1, wall.Y1, wall.X2, wall.Y2) < clearance * clearance) return false;
            }

            foreach (ZoneData zone in field.Hole.Zones)
            {
                double dx = zone.IsCircle ? 0.0 : Math.Max(0.0, Math.Max(zone.X1 - x, x - zone.X2));
                double dy = zone.IsCircle ? 0.0 : Math.Max(0.0, Math.Max(zone.Y1 - y, y - zone.Y2));
                double gap = zone.IsCircle ? Geometry.Distance(x, y, zone.X1, zone.Y1) - zone.X2 : Math.Sqrt(dx * dx + dy * dy);
                if (gap < ZoneClearance) return false;
            }

            foreach (MochiData mochi in field.Hole.Mochis)
            {
                if (Geometry.Distance(x, y, mochi.X, mochi.Y) < mochi.Radius + CatClearance) return false;
            }

            foreach (PusherData cat in field.Hole.Nabis)
            {
                if (Geometry.Distance(x, y, cat.X, cat.Y) < cat.Radius + CatClearance) return false;
            }

            foreach (PusherData cat in field.Hole.Kkamis)
            {
                if (Geometry.Distance(x, y, cat.X, cat.Y) < cat.Radius + CatClearance) return false;
            }

            foreach (BoxData box in field.Hole.Boxes)
            {
                if (Geometry.Distance(x, y, box.InX, box.InY) < BoxClearance || Geometry.Distance(x, y, box.OutX, box.OutY) < BoxClearance) return false;
            }

            return true;
        }

        private static bool IsNew(HoleData room, List<DailyHole> kept, HoleVariant draft)
        {
            if (Difference(room.TeeX, room.TeeY, room.CupX, room.CupY, draft) < LeastShift) return false;
            foreach (DailyHole hole in kept)
            {
                if (Difference(hole.Variant.TeeX, hole.Variant.TeeY, hole.Variant.CupX, hole.Variant.CupY, draft) < LeastDifference) return false;
            }

            return true;
        }

        private static double Difference(double teeX, double teeY, double cupX, double cupY, HoleVariant draft)
        {
            return Geometry.Distance(teeX, teeY, draft.TeeX, draft.TeeY) + Geometry.Distance(cupX, cupY, draft.CupX, draft.CupY);
        }
    }
}
