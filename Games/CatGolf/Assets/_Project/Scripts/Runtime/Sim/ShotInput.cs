using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>톡 한 번의 입력: 눈금에 맞춘 방향과 세기. 기록에는 이것만 남는다.</summary>
    public readonly struct ShotInput : IEquatable<ShotInput>
    {
        public ShotInput(ushort directionStep, ushort rangeStep)
        {
            DirectionStep = directionStep;
            RangeStep = rangeStep;
        }

        public ushort DirectionStep { get; }
        public ushort RangeStep { get; }

        /// <summary>곧은 바닥에서 굴러갈 거리 (u).</summary>
        public double Range => RangeStep / (double)AimGrid.RangeStepsPerUnit;

        /// <summary>공이 나갈 방향과 당긴 정도 (0–1) 로 만든다. 게임의 손가락이 쓴다.</summary>
        public static ShotInput FromPull(double directionX, double directionY, double pull, ShotTuning tuning)
        {
            return new ShotInput(AimGrid.DirectionOf(directionX, directionY), AimGrid.RangeOf(AimGrid.RangeFromPull(pull, tuning), tuning));
        }

        /// <summary>각도(라디안)와 세기(u)로 만든다.</summary>
        public static ShotInput FromAngle(double radians, double range, ShotTuning tuning)
        {
            return new ShotInput(AimGrid.DirectionOfRadians(radians), AimGrid.RangeOf(range, tuning));
        }

        public void GetDirection(out double x, out double y)
        {
            AimGrid.GetDirection(DirectionStep, out x, out y);
        }

        public bool Equals(ShotInput other)
        {
            return DirectionStep == other.DirectionStep && RangeStep == other.RangeStep;
        }

        public override bool Equals(object obj)
        {
            return obj is ShotInput other && Equals(other);
        }

        public override int GetHashCode()
        {
            return DirectionStep * AimGrid.DirectionSteps + RangeStep;
        }
    }
}
