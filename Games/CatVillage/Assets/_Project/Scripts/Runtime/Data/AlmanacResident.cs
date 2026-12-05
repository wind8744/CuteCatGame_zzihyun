using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>도감의 주민 하나: 정의, 칸의 그림, 좋아하는 선물들 (아주 좋아하는 것이 앞이다).</summary>
    [Serializable]
    public sealed class AlmanacResident
    {
        [SerializeField] private ResidentDefinition _resident;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Favorite gifts shown as marks. Loved first, then liked.")]
        [SerializeField] private ItemDefinition[] _gifts;

        /// <summary>주민의 id. 정의가 없으면 빈 글자.</summary>
        public string Id => _resident != null ? _resident.Id : string.Empty;

        /// <summary>칸에 보이는 그림.</summary>
        public Sprite Sprite => _sprite;

        /// <summary>좋아하는 선물의 수. 목록이 없으면 0.</summary>
        public int GiftCount => _gifts == null ? 0 : _gifts.Length;

        /// <summary>index 번째 좋아하는 선물. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetGift(int index)
        {
            if (index < 0 || index >= GiftCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _gifts[index];
        }
    }
}
