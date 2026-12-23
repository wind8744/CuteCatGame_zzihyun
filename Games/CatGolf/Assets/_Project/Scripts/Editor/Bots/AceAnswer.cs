using System;

namespace CatGames.CatGolf.Bots
{
    /// <summary>한 타의 답: 어디로 얼마나 톡 치고, 언제 어떻게 덮치나. 오늘의 홀에서 바탕 홀의 답을 그대로 쳐 볼 때 쓴다.</summary>
    public readonly struct AceAnswer
    {
        /// <param name="pounceTick">뛰어오르는 틱. 덮치지 않으면 -1.</param>
        public AceAnswer(double angle, double range, int pounceTick, bool isCatch, double pounceAngle)
        {
            Angle = angle;
            Range = range;
            PounceTick = pounceTick;
            IsCatch = isCatch;
            PounceAngle = pounceAngle;
        }

        /// <summary>톡의 방향 (라디안).</summary>
        public double Angle { get; }

        /// <summary>톡의 세기 (u).</summary>
        public double Range { get; }

        /// <summary>뛰어오르는 틱. 덮치지 않으면 -1.</summary>
        public int PounceTick { get; }

        /// <summary>치지 않고 잡는다.</summary>
        public bool IsCatch { get; }

        /// <summary>덮치며 보내는 방향 (라디안).</summary>
        public double PounceAngle { get; }

        /// <summary>좌우를 뒤집은 방에서 같은 답.</summary>
        public AceAnswer Mirrored => new AceAnswer(Math.PI - Angle, Range, PounceTick, IsCatch, Math.PI - PounceAngle);
    }
}
