using CatGames.CatPool.Bots;

namespace CatGames.CatPool.Editor
{
    /// <summary>첫 샷에 보이는 길 하나: 어느 공을 어느 구멍으로, 어떻게 겨눠, 얼마나 세게.</summary>
    internal readonly struct OpeningLine
    {
        public OpeningLine(int ball, int pocket, bool isCatch, in AimLine aim, double speed)
        {
            Ball = ball;
            Pocket = pocket;
            IsCatch = isCatch;
            Aim = aim;
            Speed = speed;
        }

        public int Ball { get; }
        public int Pocket { get; }

        /// <summary>내 고양이 앞에 세우는 길. 아니면 열린 구멍에 바로 넣는 길이다.</summary>
        public bool IsCatch { get; }
        public AimLine Aim { get; }
        public double Speed { get; }
    }
}
