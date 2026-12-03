using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>애완동물 한 종. id 는 저장 파일에 들어가므로 한번 정하면 바꾸지 않는다.</summary>
    [CreateAssetMenu(fileName = "SO_Pet_New", menuName = "CatGames/CatVillage/Pet Definition")]
    public sealed class PetDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Sprite scale. 1 fills one cell.")]
        [SerializeField, Min(0.1f)] private float _scale = 0.6f;
        [Tooltip("Region where this pet shows up while it is still wild.")]
        [SerializeField] private string _regionId;
        [SerializeField] private Vector2Int _wildCell;
        [SerializeField] private ItemDefinition[] _foods = new ItemDefinition[0];
        [Tooltip("One of the foods. Raises the bond more than the others.")]
        [SerializeField] private ItemDefinition _favorite;

        public string Id => _id;

        public Sprite Sprite => _sprite;

        /// <summary>그림의 배율. 1 이면 한 칸을 채운다.</summary>
        public float Scale => _scale;

        /// <summary>야생으로 나타나는 지역의 id.</summary>
        public string RegionId => _regionId;

        /// <summary>야생으로 나타나는 그 지역의 칸.</summary>
        public Vector2Int WildCell => _wildCell;

        /// <summary>먹는 것의 수.</summary>
        public int FoodCount => _foods.Length;

        /// <summary>index 번째 먹는 것. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetFood(int index)
        {
            if (index < 0 || index >= _foods.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _foods[index];
        }

        /// <summary>그 아이템이 이 종이 먹는 것이면 true. id 가 없으면 false. 할당이 없다.</summary>
        public bool Eats(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            for (int i = 0; i < _foods.Length; i++)
            {
                ItemDefinition food = _foods[i];
                if (food != null && string.Equals(food.Id, itemId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 아이템이 이 종이 좋아하는 것이면 true. id 가 없으면 false. 할당이 없다.</summary>
        public bool IsFavorite(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || _favorite == null)
            {
                return false;
            }

            return string.Equals(_favorite.Id, itemId, StringComparison.Ordinal);
        }
    }
}
