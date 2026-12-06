using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>도감의 탭 하나: 제목, 칸을 채우는 방식, 아이템의 칸들, 다 채우면 받는 기념 가구.</summary>
    [Serializable]
    public sealed class AlmanacCategory
    {
        [SerializeField] private string _title;
        [SerializeField] private AlmanacCategoryKind _kind;
        [Tooltip("Cells of this tab. Only used when the kind is Items.")]
        [SerializeField] private ItemDefinition[] _items;
        [Tooltip("Keepsake furniture given when every cell is filled. Empty means no reward.")]
        [SerializeField] private ItemDefinition _trophy;

        /// <summary>탭에 적히는 제목.</summary>
        public string Title => _title;

        /// <summary>칸을 채우는 방식.</summary>
        public AlmanacCategoryKind Kind => _kind;

        /// <summary>아이템의 칸의 수. 목록이 없으면 0.</summary>
        public int ItemCount => _items == null ? 0 : _items.Length;

        /// <summary>다 채우면 받는 기념 가구. 없으면 null (보상이 없는 분류다).</summary>
        public ItemDefinition Trophy => _trophy;

        /// <summary>index 번째 칸의 아이템. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetItem(int index)
        {
            if (index < 0 || index >= ItemCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _items[index];
        }
    }
}
