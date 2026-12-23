using UnityEngine;

namespace CatGames.CatGolf.Play
{
    /// <summary>한 순간: 무엇이, 어디서, 얼마나 세게.</summary>
    public readonly struct GolfMoment
    {
        public GolfMoment(MomentKind kind, Vector2 place, Vector2 direction, float power)
        {
            Kind = kind;
            Place = place;
            Direction = direction;
            Power = power;
        }

        public MomentKind Kind { get; }

        /// <summary>일어난 자리 (u). 따로 적지 않은 종류는 공의 자리다.</summary>
        public Vector2 Place { get; }

        /// <summary>그 뒤에 공이 가는 쪽 (길이 1). 서 있으면 0 이다.</summary>
        public Vector2 Direction { get; }

        /// <summary>종류마다 뜻이 다르다 (MomentKind). 없으면 0 이다.</summary>
        public float Power { get; }
    }
}
