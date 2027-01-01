namespace CatGames.CatPool.Editor
{
    /// <summary>많은 판의 셈. 모두 정수라 어느 순서로 더해도 같은 수가 나온다.</summary>
    internal sealed class MatchStats
    {
        private const int ShotRoom = 128;
        private const int SecondRoom = 1200;

        private readonly long[] _counts = new long[(int)Tally.Count];
        private readonly long[] _gamesByShots = new long[ShotRoom];
        private readonly long[] _gamesBySeconds = new long[SecondRoom];

        public long this[Tally tally]
        {
            get => _counts[(int)tally];
            set => _counts[(int)tally] = value;
        }

        public double Games => this[Tally.Games];
        public double ShotsPerGame => this[Tally.Shots] / Games;

        /// <summary>A 가 이긴 비율 (%).</summary>
        public double WinRate => Percent(Tally.WinsOfA, Tally.Games);
        public double Points => this[Tally.Direct] + this[Tally.OwnPaw] + this[Tally.RivalPaw];

        public double Percent(Tally part, Tally whole)
        {
            return this[whole] == 0 ? 0.0 : 100.0 * this[part] / this[whole];
        }

        /// <summary>점수 가운데 그 길로 얻은 몫 (%).</summary>
        public double Share(Tally source) => 100.0 * this[source] / Points;

        public double PerGame(Tally tally) => this[tally] / Games;

        /// <summary>그만큼의 판이 이 샷 수 안에 끝난다.</summary>
        public int ShotsWithin(double share) => Within(_gamesByShots, share);

        /// <summary>그만큼의 판이 이 초 안에 끝난다 (추정한 때로).</summary>
        public int SecondsWithin(double share) => Within(_gamesBySeconds, share);

        public void EndGame(int shots, long millis)
        {
            const int Second = 1000;
            _gamesByShots[System.Math.Min(ShotRoom - 1, shots)]++;
            _gamesBySeconds[System.Math.Min(SecondRoom - 1, millis / Second)]++;
        }

        public void Add(MatchStats other)
        {
            AddAll(_counts, other._counts);
            AddAll(_gamesByShots, other._gamesByShots);
            AddAll(_gamesBySeconds, other._gamesBySeconds);
        }

        private int Within(long[] games, double share)
        {
            long seen = 0;
            for (int i = 0; i < games.Length; i++)
            {
                seen += games[i];
                if (seen >= Games * share) return i;
            }

            return games.Length - 1;
        }

        private static void AddAll(long[] to, long[] from)
        {
            for (int i = 0; i < to.Length; i++) to[i] += from[i];
        }
    }
}
