using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>다시 볼 장면 하나: 언제부터 언제까지(틱), 누구를 비추는지, 얼마나 컸는지.</summary>
    internal readonly struct Highlight
    {
        public Highlight(int firstTick, int lastTick, int star, in SimEvent peak, float score)
        {
            FirstTick = firstTick;
            LastTick = lastTick;
            Star = star;
            Peak = peak;
            Score = score;
        }

        /// <summary>이어진 사건의 처음과 마지막.</summary>
        public int FirstTick { get; }
        public int LastTick { get; }

        /// <summary>비출 고양이와, 그 가운데 가장 큰 사건.</summary>
        public int Star { get; }
        public SimEventType Kind => Peak.Type;

        /// <summary>그 가장 큰 사건. 중계가 이 장면의 한 줄을 다시 말할 때 읽는다 (MatchCommentary).</summary>
        public SimEvent Peak { get; }
        public float Score { get; }
    }
}
