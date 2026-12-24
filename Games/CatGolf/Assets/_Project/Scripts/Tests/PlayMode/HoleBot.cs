#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>덮치기를 누르고 있는 동안 칠 방향을 고른다: 지금 놓으면 들어가는 방향 가운데 가장 넓은 묶음의 한가운데.</summary>
    internal sealed class HoleBot
    {
        private const int Directions = 72;

        private readonly BallTrack _track = new BallTrack();
        private readonly bool[] _isHoled = new bool[Directions];

        /// <summary>들어가는 방향이 이어진 폭 (도).</summary>
        public float Width { get; private set; }
        public float Degrees { get; private set; }

        /// <summary>한 타로 넣을 수 있는 홀 서른셋.</summary>
        public static IEnumerable<int> ShortHoles
        {
            get
            {
                for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
                {
                    if (Array.IndexOf(LongHoles, number) < 0) yield return number;
                }
            }
        }

        /// <summary>두 타가 가장 적은 긴 홀.</summary>
        public static int[] LongHoles => new[] { 9, 18, 27 };

        /// <summary>긴 홀에서 넣기 전에 차례로 세울 곳.</summary>
        public static Vector2[] StopsOf(int number)
        {
            switch (number)
            {
                // 모퉁이를 돌고, 왼쪽 위로 올라간다
                case 9: return new[] { new Vector2(2.6f, 6f), new Vector2(-2.7f, 11.5f) };
                case 18: return new[] { new Vector2(-2.6f, 6f) };

                // 상자에서 나온 왼쪽 방에 세우고, 벽 사이를 지나 위쪽 벽의 끝까지 간다
                case 27: return new[] { new Vector2(-2.4f, 8.1f), new Vector2(1.2f, 9f) };
                default: throw new ArgumentOutOfRangeException(nameof(number), number, "긴 홀이 아니다");
            }
        }

        /// <summary>한 타로 넣을 수 있는 톡의 방향(도)과 세기(u). Tools/HoleRunner 의 trace 가 찾은 가장 나은 길이다.</summary>
        public static (double Degrees, double Range) RouteOf(int number)
        {
            switch (number)
            {
                case 1: return (39.0, 8.8);
                case 2: return (140.0, 10.4);
                case 3: return (125.0, 9.3);
                case 4: return (78.0, 7.1);
                case 5: return (148.0, 8.8);
                case 6: return (95.0, 8.8);
                case 7: return (9.0, 10.1);
                case 8: return (108.0, 9.3);
                case 10: return (59.0, 7.7);
                case 11: return (62.0, 8.9);
                case 12: return (86.0, 10.4);
                case 13: return (62.3, 10.4);
                case 14: return (122.0, 10.1);
                case 15: return (53.0, 11.0);
                case 16: return (7.3, 9.5);
                case 17: return (62.3, 10.3);
                case 19: return (118.0, 10.4);
                case 20: return (141.0, 9.3);
                case 21: return (66.7, 9.3);
                case 22: return (120.0, 7.3);
                case 23: return (46.0, 11.0);
                case 24: return (43.0, 10.8);
                case 25: return (196.0, 7.7);
                case 26: return (77.0, 9.3);
                case 28: return (95.0, 7.7);
                case 29: return (51.0, 9.5);
                case 30: return (117.3, 11.0);
                case 31: return (150.0, 9.0);
                case 32: return (111.0, 11.0);
                case 33: return (132.0, 10.4);
                case 34: return (86.3, 9.9);
                case 35: return (131.0, 6.7);
                case 36: return (90.0, 10.4);
                default: throw new ArgumentOutOfRangeException(nameof(number), number, "한 타 길이 없는 홀이다");
            }
        }

        /// <summary>덮치지 않고 그 자리에 가장 가까이 세우는 톡의 방향(도)과 세기(u).</summary>
        public static (double Degrees, double Range) TapToward(HolePlay play, Vector2 stop)
        {
            const int StepDegrees = 3;
            var stroke = new Stroke(play.Field, new WalkMap(play.Field));
            (double Degrees, double Range) best = default;
            double least = double.MaxValue;
            for (double range = 4.0; range <= 11.0; range += 0.5)
            {
                for (int degrees = 0; degrees < 360; degrees += StepDegrees)
                {
                    stroke.Begin(play.Session.BallX, play.Session.BallY, ShotInput.FromAngle(degrees * Math.PI / 180.0, range, play.Field.Tuning));
                    stroke.RunTo(stroke.LastTick);
                    double x = stroke.Ball.X - stop.x;
                    double y = stroke.Ball.Y - stop.y;
                    if (x * x + y * y >= least) continue;
                    least = x * x + y * y;
                    best = (degrees, range);
                }
            }

            return best;
        }

        /// <summary>지금 선 자리에서, 덮쳐서 넣을 수 있는 때가 가장 많은 톡의 방향(도)과 세기(u). 없으면 컵 쪽이다.</summary>
        public static (double Degrees, double Range) PlanFrom(HolePlay play)
        {
            const int TapDirections = 36;
            const int PounceDirections = 24;
            const int TickStep = 8;
            HoleSession from = play.Session;
            HoleData hole = play.Field.Hole;
            var stroke = new Stroke(play.Field, new WalkMap(play.Field));
            var track = new BallTrack();
            (double Degrees, double Range) best = (Math.Atan2(hole.CupY - from.BallY, hole.CupX - from.BallX) * 180.0 / Math.PI, 8.0);
            int most = 0;
            foreach (double range in new[] { 5.0, 7.5, 10.0 })
            {
                for (int i = 0; i < TapDirections; i++)
                {
                    double angle = i * 2.0 * Math.PI / TapDirections;
                    stroke.Begin(from.BallX, from.BallY, ShotInput.FromAngle(angle, range, play.Field.Tuning));
                    int good = 0;
                    while (!stroke.IsOver)
                    {
                        stroke.Tick();
                        if (stroke.CurrentTick % TickStep != 0 || !stroke.CanPounce) continue;
                        for (int j = 0; j < PounceDirections; j++)
                        {
                            PounceInput input = PounceInput.BatAtAngle(j * 2.0 * Math.PI / PounceDirections);
                            if (stroke.TryPreviewPounce(input, track) && track.End == BallEnd.Holed) good++;
                        }
                    }

                    if (good <= most) continue;
                    most = good;
                    best = (angle * 180.0 / Math.PI, range);
                }
            }

            return best;
        }

        /// <summary>열린 홀을 넣는 입력을 찾는다: 먼저 찾은 것이고 가장 좋은 것은 아니다. 홀의 배치를 외우지 않는다.</summary>
        public static List<StrokeRecord> Solve(HolePlay play)
        {
            const int MostStrokes = 12;
            var session = new HoleSession(play.Field, play.Map);
            while (!session.IsHoled && session.Strokes < MostStrokes)
            {
                if (!TryFindLast(play, session, out StrokeRecord next)) next = Approach(play, session);
                session.Tap(next.Shot);
                while (session.IsRolling)
                {
                    HoleReplay.Feed(session, next);
                    session.Tick();
                }
            }

            return new List<StrokeRecord>(session.Records);
        }

        // 한 타로 넣을 수 없으면 덮치지 않고, 고양이가 걸어서 컵까지 가장 가까운 자리에 세운다. 벽 너머로 가까운 자리에 속지 않는다.
        private static StrokeRecord Approach(HolePlay play, HoleSession session)
        {
            const int Shots = 120;
            HoleData hole = play.Field.Hole;
            var stroke = new Stroke(play.Field, play.Map);
            double nearest = double.MaxValue;
            ShotInput best = default;
            foreach (double range in new[] { 10.4, 9.0, 7.5, 6.0, 4.5 })
            {
                for (int i = 0; i < Shots; i++)
                {
                    ShotInput shot = ShotInput.FromAngle(i * 2.0 * Math.PI / Shots, range, play.Field.Tuning);
                    stroke.Begin(session.BallX, session.BallY, shot);
                    stroke.RunTo(stroke.LastTick);
                    if (stroke.End == BallEnd.Water) continue;
                    double left = stroke.End == BallEnd.Holed ? 0.0 : play.Map.Distance(stroke.Ball.X, stroke.Ball.Y, hole.CupX, hole.CupY);
                    if (left >= nearest) continue;
                    nearest = left;
                    best = shot;
                }
            }

            return new StrokeRecord(best, 0, default);
        }

        private static bool TryFindLast(HolePlay play, HoleSession session, out StrokeRecord record)
        {
            const int Shots = 48;
            const int Bats = 24;
            const int TickStep = 6;
            var stroke = new Stroke(play.Field, play.Map);
            var track = new BallTrack();
            foreach (double range in new[] { 10.0, 7.5, 5.0 })
            {
                for (int i = 0; i < Shots; i++)
                {
                    ShotInput shot = ShotInput.FromAngle(i * 2.0 * Math.PI / Shots, range, play.Field.Tuning);
                    stroke.Begin(session.BallX, session.BallY, shot);
                    while (!stroke.IsOver)
                    {
                        stroke.Tick();
                        if (stroke.CurrentTick % TickStep != 0 || !stroke.CanPounce) continue;
                        for (int j = 0; j < Bats; j++)
                        {
                            PounceInput bat = PounceInput.BatAtAngle(j * 2.0 * Math.PI / Bats);
                            if (!stroke.TryPreviewPounce(bat, track) || track.End != BallEnd.Holed) continue;
                            record = new StrokeRecord(shot, stroke.CurrentTick, bat);
                            return true;
                        }
                    }
                }
            }

            record = default;
            return false;
        }

        public bool TryFind(HolePlay play)
        {
            Width = 0f;
            if (!play.Session.IsRolling || !play.Session.Stroke.IsAimingPounce) return false;
            for (int i = 0; i < Directions; i++)
            {
                PounceInput input = PounceInput.BatAtAngle(i * 2.0 * Math.PI / Directions);
                _isHoled[i] = play.Session.Stroke.TryPreviewPounce(input, _track) && _track.End == BallEnd.Holed;
            }

            const float Step = 360f / Directions;
            for (int start = 0; start < Directions; start++)
            {
                int length = 0;
                while (length < Directions && _isHoled[(start + length) % Directions]) length++;
                if (length * Step <= Width) continue;
                Width = length * Step;
                Degrees = (start + (length - 1) * 0.5f) * Step;
            }

            return Width > 0f;
        }
    }
}
#endif
