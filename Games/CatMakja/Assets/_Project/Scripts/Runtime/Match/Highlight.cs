using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>다시 볼 장면 하나: 언제부터 언제까지(틱), 누구를 비추는지, 얼마나 컸는지.</summary>
    internal readonly struct Highlight
    {
        public Highlight(int firstTick, int lastTick, int star, SimEventType kind, float score)
        {
            FirstTick = firstTick;
            LastTick = lastTick;
            Star = star;
            Kind = kind;
            Score = score;
        }

        /// <summary>이어진 사건의 처음과 마지막.</summary>
        public int FirstTick { get; }
        public int LastTick { get; }

        /// <summary>비출 고양이와, 그 가운데 가장 큰 사건.</summary>
        public int Star { get; }
        public SimEventType Kind { get; }
        public float Score { get; }
    }
}
