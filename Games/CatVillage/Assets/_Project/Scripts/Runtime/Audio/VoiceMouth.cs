using UnityEngine;

namespace CatGames.CatVillage.Audio
{
    /// <summary>입 하나. 고양이와 펫은 id 가 곧 입이고, 같은 종이 여럿인 목장 동물은 선 자리까지 같아야 같은 입이다 (제 칸에서 움직이지 않는다).</summary>
    public readonly struct VoiceMouth
    {
        // 칸의 반보다 가까우면 같은 자리다 (거리의 제곱)
        private const float SamePlaceSqr = 0.25f;

        private readonly Vector2 _place;

        public VoiceMouth(string id, Vector2 place = default)
        {
            Id = id;
            _place = place;
        }

        /// <summary>고양이, 펫, 동물 종의 id.</summary>
        public string Id { get; }

        /// <summary>같은 입이면 true. 할당이 없다.</summary>
        public bool IsSame(VoiceMouth other)
        {
            return Id == other.Id && (_place - other._place).sqrMagnitude < SamePlaceSqr;
        }
    }
}
