using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 손가락의 겨눔을 눈금에 맞춘다. 실행 환경마다 마지막 자리가 다를 수 있는 함수(Atan2, Pow)는 이 파일에만 있고,
    /// 눈금에 맞춘 뒤의 값만 시뮬레이션과 기록에 들어간다 (허브 §16.3).
    /// </summary>
    public static class AimGrid
    {
        /// <summary>한 바퀴의 눈금 수 (한 눈금 0.0055도).</summary>
        public const int DirectionSteps = 65536;

        /// <summary>1 u 의 눈금 수.</summary>
        public const int RangeStepsPerUnit = 1000;

        private const double FullTurn = 360.0;
        private const double FullTurnRadians = 6.283185307179586;
        private const double Half = 0.5;

        /// <summary>방향 벡터의 눈금. 길이는 상관없다.</summary>
        public static ushort DirectionOf(double dx, double dy)
        {
            return DirectionOfRadians(Math.Atan2(dy, dx));
        }

        /// <summary>각도(라디안)의 눈금.</summary>
        public static ushort DirectionOfRadians(double radians)
        {
            double turns = radians / FullTurnRadians;
            turns -= Math.Floor(turns);
            return (ushort)((int)(turns * DirectionSteps + Half) % DirectionSteps);
        }

        /// <summary>눈금의 단위 벡터.</summary>
        public static void GetDirection(ushort step, out double x, out double y)
        {
            DetMath.UnitFromDegrees(step * FullTurn / DirectionSteps, out x, out y);
        }

        /// <summary>세기(u)의 눈금. 가장 약한 톡과 가장 센 톡 안으로 자른다.</summary>
        public static ushort RangeOf(double range, ShotTuning tuning)
        {
            double clamped = Math.Min(tuning.MaxRange, Math.Max(tuning.MinRange, range));
            return (ushort)(clamped * RangeStepsPerUnit + Half);
        }

        /// <summary>당긴 정도 (0–1) 를 세기(u)로 바꾼다. 약한 쪽의 눈금이 넓은 곡선이다.</summary>
        public static double RangeFromPull(double pull, ShotTuning tuning)
        {
            double clamped = Math.Min(1.0, Math.Max(0.0, pull));
            return tuning.MinRange + (tuning.MaxRange - tuning.MinRange) * Math.Pow(clamped, tuning.PullExponent);
        }
    }
}
