using System;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 많은 판의 셈. 모두 정수라 어느 순서로 더해도 같은 수가 나온다.</summary>
    internal sealed class CaromStats
    {
        private const int TurnRoom = 1200;
        private const int RollRoom = 100;
        private const long TurnStep = 100;
        private const long RollStep = 100;
        private const double SecondMillis = 1000.0;

        private readonly long[] _counts = new long[(int)CaromTally.Count];
        private readonly long[] _rivalTurns = new long[TurnRoom];
        private readonly long[] _rolls = new long[RollRoom];

        public long this[CaromTally tally]
        {
            get => _counts[(int)tally];
            set => _counts[(int)tally] = value;
        }

        public double Games => this[CaromTally.Games];

        /// <summary>A 가 이긴 비율 (%).</summary>
        public double WinRate => Percent(CaromTally.WinsOfA, CaromTally.Games);

        /// <summary>판에서 A 가 보기만 하는 때의 몫 (%).</summary>
        public double WatchShare => Percent(CaromTally.WatchMillis, CaromTally.GameMillis);
        public double MinutesPerGame => this[CaromTally.GameMillis] / Games / SecondMillis / 60.0;

        public double Percent(CaromTally part, CaromTally whole) => this[whole] == 0 ? 0.0 : 100.0 * this[part] / this[whole];

        /// <summary>그만큼의 B 의 차례가 이 초 안에 끝난다.</summary>
        public double RivalTurnWithin(double share) => Within(_rivalTurns, share) * TurnStep / SecondMillis;

        /// <summary>그만큼의 샷이 이 초 안에 멎는다.</summary>
        public double RollWithin(double share) => Within(_rolls, share) * RollStep / SecondMillis;

        public void EndRivalTurn(long millis) => _rivalTurns[Math.Min(TurnRoom - 1, millis / TurnStep)]++;

        public void EndRoll(long millis) => _rolls[Math.Min(RollRoom - 1, millis / RollStep)]++;

        public void Add(CaromStats other)
        {
            AddAll(_counts, other._counts);
            AddAll(_rivalTurns, other._rivalTurns);
            AddAll(_rolls, other._rolls);
        }

        // 그만큼이 들어가는 칸의 끝
        private static int Within(long[] counts, double share)
        {
            long all = 0;
            foreach (long count in counts) all += count;
            long seen = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                seen += counts[i];
                if (seen >= all * share) return i + 1;
            }

            return counts.Length;
        }

        private static void AddAll(long[] to, long[] from)
        {
            for (int i = 0; i < to.Length; i++) to[i] += from[i];
        }
    }
}
