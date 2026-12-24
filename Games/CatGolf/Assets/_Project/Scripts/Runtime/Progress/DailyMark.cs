namespace CatGames.CatGolf.Progress
{
    /// <summary>오늘의 홀을 한 하루.</summary>
    public readonly struct DailyMark
    {
        public DailyMark(int bestStrokes, int tries)
        {
            BestStrokes = bestStrokes;
            Tries = tries;
        }

        /// <summary>그날의 가장 적은 타수. 아직 못 넣었으면 0 이다.</summary>
        public int BestStrokes { get; }

        /// <summary>몇 번째 판에 처음 넣었나. 아직 못 넣었으면 지금까지 한 판의 수다.</summary>
        public int Tries { get; }
        public bool IsHoled => BestStrokes > 0;
    }
}
