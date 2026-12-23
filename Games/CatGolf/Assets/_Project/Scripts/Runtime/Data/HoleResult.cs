namespace CatGames.CatGolf.Data
{
    /// <summary>한 홀을 넣은 결과: 타수의 이름과 도장 셋 (허브 §6.5).</summary>
    public readonly struct HoleResult
    {
        private const int EagleUnder = 2;

        public HoleResult(int holeNumber, int par, int strokes)
        {
            Strokes = strokes;
            Name = NameOf(par, strokes);
            IsPar = strokes <= par;
            IsBest = strokes <= HoleNumbers.BestStrokesOf(holeNumber);
        }

        public int Strokes { get; }
        public ScoreName Name { get; }

        /// <summary>파 안에 넣었다.</summary>
        public bool IsPar { get; }

        /// <summary>고양이의 한 수.</summary>
        public bool IsBest { get; }

        private static ScoreName NameOf(int par, int strokes)
        {
            if (strokes == 1) return ScoreName.Ace;
            if (strokes <= par - EagleUnder) return ScoreName.Eagle;
            if (strokes < par) return ScoreName.Birdie;
            if (strokes == par) return ScoreName.Par;
            return strokes == par + 1 ? ScoreName.Bogey : ScoreName.Done;
        }
    }
}
