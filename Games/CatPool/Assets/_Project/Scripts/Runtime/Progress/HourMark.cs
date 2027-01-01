using System;

namespace CatGames.CatPool.Progress
{
    /// <summary>시각 하나에서 지금까지 한 것 (허브 §8.2).</summary>
    public readonly struct HourMark : IEquatable<HourMark>
    {
        /// <summary>세는 가장 큰 연패.</summary>
        public const int MostLosses = 999;

        public HourMark(bool isWon, bool isSkipped, bool isHardWon, int losses)
        {
            IsWon = isWon;
            IsSkipped = isSkipped;
            IsHardWon = isHardWon;
            Losses = losses;
        }

        public bool IsWon { get; }

        /// <summary>세 번 이어 지고 두고 갔다. 나중에 이기면 없어진다.</summary>
        public bool IsSkipped { get; }

        /// <summary>진심인 상대도 이겼다.</summary>
        public bool IsHardWon { get; }

        /// <summary>이 시각에서 이어서 진 수. 이기면 0 이 된다.</summary>
        public int Losses { get; }

        /// <summary>시계가 이 시각을 지나갔다.</summary>
        public bool IsPassed => IsWon || IsSkipped;

        public bool Equals(HourMark other)
        {
            return IsWon == other.IsWon && IsSkipped == other.IsSkipped && IsHardWon == other.IsHardWon && Losses == other.Losses;
        }

        public override bool Equals(object other) => other is HourMark mark && Equals(mark);

        public override int GetHashCode() => HashCode.Combine(IsWon, IsSkipped, IsHardWon, Losses);
    }
}
