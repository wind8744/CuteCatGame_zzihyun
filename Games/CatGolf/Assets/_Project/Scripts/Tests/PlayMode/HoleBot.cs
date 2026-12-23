#if UNITY_EDITOR
using System;
using UnityEngine;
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

        /// <summary>한 타로 넣을 수 있는 톡의 방향(도)과 세기(u). Tools/HoleRunner 의 plans 가 찾은 길이다.</summary>
        public static (double Degrees, double Range) RouteOf(int number)
        {
            switch (number)
            {
                case 1: return (39.0, 8.8);
                case 2: return (140.0, 10.4);
                case 3: return (125.0, 9.3);
                case 4: return (78.0, 7.1);
                case 5: return (148.0, 8.8);
                case 7: return (4.0, 10.1);
                case 8: return (108.0, 9.3);
                case 6: return (96.0, 10.4);
                case 11: return (48.0, 8.2);
                case 20: return (66.0, 10.8);
                case 22: return (46.0, 10.8);
                default: return (90.0, 10.4);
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
