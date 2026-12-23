using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.HoleRunner
{
    /// <summary>
    /// 오늘의 홀을 만든다 (허브 §9.2): 방마다 티와 컵을 옮기고 좌우를 뒤집어 보고, 합격 기준을 넘고 바탕 홀의 답이 안 통하는 것만 남긴다.
    /// 씨앗이 방의 번호라 같은 방과 수치에서는 늘 같은 목록이 나온다.
    /// </summary>
    internal sealed class DailyMaker
    {
        public const int Count = 120;

        // 첫 홀은 덮치기 앞의 홀이라 뺀다
        private const int FirstRoom = 2;
        private const int MostTries = 260;
        private const int RestDays = 7;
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

        // 바탕 홀의 답을 그대로 쳐서 사람이 이만큼 넘게 넣으면 새 문제가 아니다
        private const double MostOldAnswer = 0.3;

        private readonly ShotTuning _tuning;
        private readonly List<string> _rooms;

        public DailyMaker(List<string> rooms, ShotTuning tuning)
        {
            _rooms = rooms;
            _tuning = tuning;
        }

        /// <summary>방마다 most 개까지 만들고 도는 차례대로 섞는다. onSolved 는 새로 만든 것의 보고를 받는다.</summary>
        /// <param name="known">앞서 만들어 도장이 아직 맞는 것. 다시 풀지 않고 그다음 자리부터 잇는다. 비어 있을 때와 결과가 같다.</param>
        public List<DailyHole> Make(int most, List<DailyHole> known, Action<DailyHole, HoleReport> onSolved)
        {
            var found = new List<DailyHole>[_rooms.Count];
            Parallel.For(FirstRoom - 1, _rooms.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                found[i] = FindFor(i + 1, _rooms[i], most, known.FindAll(hole => hole.Variant.Number == i + 1), onSolved);
                Console.Error.WriteLine("방 " + (i + 1).ToString("00") + ": " + found[i].Count + "개");
            });
            return Shuffle(found);
        }

        private List<DailyHole> FindFor(int number, string text, int most, List<DailyHole> known, Action<DailyHole, HoleReport> onSolved)
        {
            HoleData room = HoleText.Parse(text);
            HoleData bare = HoleText.HasGimmick(text) ? HoleText.Parse(text, true) : null;
            var random = new BotRandom(number);
            List<AceAnswer> old = AnswersOf(room);
            var kept = new List<DailyHole>();
            for (int i = 0; i < MostTries && kept.Count < most; i++)
            {
                // 뒤집은 것과 아닌 것을 번갈아 찾는다
                bool isFlipped = kept.Count % 2 == 0;
                double teeX = Near(room.TeeX, random);
                double teeY = Near(room.TeeY, random);
                double cupX = Near(room.CupX, random);
                double cupY = Near(room.CupY, random);
                var draft = new HoleVariant(number, isFlipped, teeX, teeY, cupX, cupY, room.Par);
                if (known.Count > 0)
                {
                    // 아는 것이 남은 동안 지나는 자리는 앞서 버린 자리다
                    int at = known.FindIndex(hole => IsSamePlace(hole.Variant, draft));
                    if (at < 0) continue;
                    kept.Add(known[at]);
                    known.RemoveAt(at);
                    continue;
                }

                if (!IsPlaceable(room, draft) || !IsNew(room, kept, draft)) continue;
                DailyHole hole = Judge(room, bare, draft, old, onSolved);
                if (hole == null) continue;
                kept.Add(hole);
                Console.Error.WriteLine("  " + hole.Name + " (" + (i + 1) + "번째 자리)");
            }

            return kept;
        }

        private DailyHole Judge(HoleData room, HoleData bare, HoleVariant draft, List<AceAnswer> old, Action<DailyHole, HoleReport> onSolved)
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
                if (!HoleVerdict.IsHumanInBand(draft.Number, PercentOf(human))) return null;
            }

            double average = new SightBot(field, map, BotNoise.Novice, false).Play(new ReportOptions().SightEpisodes).AverageStrokes;
            var hole = new DailyHole(new HoleVariant(draft.Number, draft.IsFlipped, draft.TeeX, draft.TeeY, draft.CupX, draft.CupY, HoleVerdict.ParOf(average)));
            HoleReport report = HoleReport.Solve(hole.Name, hole.Variant.Apply(room), bare != null ? hole.Variant.Apply(bare) : null, _tuning, new ReportOptions());
            List<HoleFault> faults = HoleVerdict.FindFaults(hole.Name, hole.Variant.Number, report.ToScore());
            if (faults.Count > 0) return null;
            onSolved(hole, report);
            return hole;
        }

        // 바탕의 답 셋. 한 타의 길이 없는 긴 홀은 비어 있다.
        private List<AceAnswer> AnswersOf(HoleData room)
        {
            const int Remembered = 3;
            var field = new Field(room, _tuning);
            var map = new WalkMap(field);
            var search = new AceSearch(field, map, BotNoise.Human, new DropTable(field, map));
            List<AceRoute> routes = search.FindRoutes(Remembered);
            if (routes.Count == 0 || routes[0].Chance < HoleReport.LongHoleChance) return new List<AceAnswer>();
            return routes.ConvertAll(search.AnswerOf);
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

        private static bool IsSamePlace(HoleVariant a, HoleVariant b)
        {
            const double Tiny = 1e-6;
            return a.IsFlipped == b.IsFlipped && Math.Abs(a.TeeX - b.TeeX) + Math.Abs(a.TeeY - b.TeeY) + Math.Abs(a.CupX - b.CupX) + Math.Abs(a.CupY - b.CupY) < Tiny;
        }

        private static double Difference(double teeX, double teeY, double cupX, double cupY, HoleVariant draft)
        {
            return Geometry.Distance(teeX, teeY, draft.TeeX, draft.TeeY) + Geometry.Distance(cupX, cupY, draft.CupX, draft.CupY);
        }

        // 많이 남은 방부터 놓되 같은 방은 일주일 안에 다시 놓지 않는다. 끝에서 처음으로 이어지는 곳도 그렇다.
        // 남은 수가 같으면 코스를 건너뛰는 차례를 따른다.
        private static List<DailyHole> Shuffle(List<DailyHole>[] found)
        {
            const int CourseLeap = 11;
            int[] left = Share(found);
            var used = new int[found.Length];
            var holes = new List<DailyHole>();
            while (holes.Count < Count)
            {
                int best = -1;
                for (int i = 0; i < found.Length; i++)
                {
                    int room = i * CourseLeap % found.Length;
                    if (left[room] == 0 || best >= 0 && left[room] <= left[best] || !HasRested(holes, room + 1)) continue;
                    best = room;
                }

                if (best < 0) break;
                holes.Add(found[best][used[best]++]);
                left[best]--;
            }

            return holes;
        }

        // 방마다 고르게 나눠 모두 Count 개를 쓴다
        private static int[] Share(List<DailyHole>[] found)
        {
            var shares = new int[found.Length];
            int total = 0;
            for (int round = 0; total < Count; round++)
            {
                int before = total;
                for (int i = 0; i < found.Length && total < Count; i++)
                {
                    if (found[i] == null || found[i].Count <= round) continue;
                    shares[i]++;
                    total++;
                }

                if (total == before) break;
            }

            return shares;
        }

        private static bool HasRested(List<DailyHole> holes, int number)
        {
            for (int apart = 1; apart < RestDays; apart++)
            {
                int before = holes.Count - apart;
                if (before >= 0 && holes[before].Variant.Number == number) return false;
                int after = holes.Count + apart - Count;
                if (after >= 0 && after < holes.Count && holes[after].Variant.Number == number) return false;
            }

            return true;
        }
    }
}
