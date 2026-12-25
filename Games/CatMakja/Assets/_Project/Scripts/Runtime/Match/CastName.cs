using System;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 배역 하나를 부를 거리: 누가 모는가, 사람이면 고른 털과 (HeroFursAsset 의 이름) 같은 털끼리의 번호.
    /// 글은 여기에 없다: 표의 어느 글로 부를지는 CastNames 가 정한다.
    /// </summary>
    public readonly struct CastName : IEquatable<CastName>
    {
        public CastName(CastSide side, string fur, int number)
        {
            Side = side;
            Fur = fur;
            Number = number;
        }

        public CastSide Side { get; }

        /// <summary>사람이 고른 털의 이름. AI 의 고양이에는 null 이다.</summary>
        public string Fur { get; }

        /// <summary>같은 털을 고른 사람이 또 있으면 1 부터의 번호 (모든 기기에서 같다), 아니면 0.</summary>
        public int Number { get; }

        public bool Equals(CastName other)
        {
            return Side == other.Side && Fur == other.Fur && Number == other.Number;
        }

        public override bool Equals(object obj)
        {
            return obj is CastName other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Side * 31 + Number) * 31 + (Fur != null ? Fur.GetHashCode() : 0);
        }
    }
}
