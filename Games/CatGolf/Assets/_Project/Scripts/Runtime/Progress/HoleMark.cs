using System;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Progress
{
    /// <summary>홀 하나에 남은 것: 가장 적은 타수, 도장, 넘어갔는지. 더 나쁜 결과는 아무것도 덮지 않는다.</summary>
    public readonly struct HoleMark
    {
        /// <summary>적어 두는 가장 큰 타수. 게임에는 한도가 없으므로 넘으면 이것으로 적는다.</summary>
        public const int MaxStrokes = 999;

        public HoleMark(int bestStrokes, bool isSkipped, bool hasPar, bool hasTrick)
        {
            BestStrokes = bestStrokes;
            IsSkipped = isSkipped;
            HasPar = hasPar;
            HasTrick = hasTrick;
        }

        /// <summary>가장 적은 타수. 아직 못 넣었으면 0 이다.</summary>
        public int BestStrokes { get; }

        /// <summary>못 넣고 넘어간 홀이다. 나중에 넣으면 거짓이 된다.</summary>
        public bool IsSkipped { get; }
        public bool HasPar { get; }
        public bool HasTrick { get; }
        public bool IsHoled => BestStrokes > 0;

        /// <summary>넣었거나 넘어갔다: 다음 홀이 열린다.</summary>
        public bool IsPassed => IsHoled || IsSkipped;
        public int StampCount => (IsHoled ? 1 : 0) + (HasPar ? 1 : 0) + (HasTrick ? 1 : 0);

        public bool Has(StampKind stamp)
        {
            switch (stamp)
            {
                case StampKind.In: return IsHoled;
                case StampKind.Par: return HasPar;
                case StampKind.Trick: return HasTrick;
                default: throw new ArgumentOutOfRangeException(nameof(stamp), stamp, "모르는 도장이다");
            }
        }

        /// <summary>이 결과까지 더한 것.</summary>
        public HoleMark With(in HoleResult result)
        {
            int strokes = Math.Min(result.Strokes, MaxStrokes);
            return new HoleMark(IsHoled ? Math.Min(BestStrokes, strokes) : strokes, false, HasPar || result.IsPar, HasTrick || result.IsBest);
        }

        /// <summary>넘어간 것. 이미 넣은 홀이면 그대로다.</summary>
        public HoleMark WithSkip()
        {
            return IsHoled ? this : new HoleMark(0, true, false, false);
        }
    }
}
