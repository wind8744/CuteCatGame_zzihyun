namespace CatGames.CatPool.Progress
{
    /// <summary>한 수 문제 하나에서 한 것 (허브 §9).</summary>
    public readonly struct OneShotMark
    {
        /// <summary>세는 가장 큰 수.</summary>
        public const int MostTries = 999;

        public OneShotMark(bool isSolved, int tries)
        {
            IsSolved = isSolved;
            Tries = tries;
        }

        public bool IsSolved { get; }

        /// <summary>처음 풀 때까지 친 수. 푼 그 샷도 센다. 푼 뒤에는 늘지 않는다.</summary>
        public int Tries { get; }

        internal OneShotMark Tried() => IsSolved ? this : new OneShotMark(false, System.Math.Min(Tries + 1, MostTries));

        // 치지 않고 풀 수는 없다
        internal OneShotMark Solved() => new OneShotMark(true, System.Math.Max(Tries, 1));
    }
}
