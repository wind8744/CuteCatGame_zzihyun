using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 애완동물 한 종. id 는 저장 파일에 들어가므로 한번 정하면 바꾸지 않는다.
    /// 그림은 고양이와 같은 규격의 화풍 그림이다 (256², 발 피벗. M11c S20). 월드는 고양이와 같은 배율로 놓아 겉선의 굵기가 같다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Pet_New", menuName = "CatGames/CatVillage/Pet Definition")]
    public sealed class PetDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Visible height in cells, from the feet to the top of the head. The picture itself is drawn at the cats' body scale.")]
        [SerializeField, Min(0.1f)] private float _height = 0.42f;
        [Tooltip("Standing, happy and sad pictures with the side each one faces. The standing one is Sprite.")]
        [SerializeField] private CatPoseSet _poses;
        [Tooltip("Picture for UI cells (icon canvas, pivot in the middle). The world pictures have a large empty canvas.")]
        [SerializeField] private Sprite _portrait;
        [Tooltip("Region where this pet shows up while it is still wild.")]
        [SerializeField] private string _regionId;
        [SerializeField] private Vector2Int _wildCell;
        [SerializeField] private ItemDefinition[] _foods = new ItemDefinition[0];
        [Tooltip("One of the foods. Raises the bond more than the others.")]
        [SerializeField] private ItemDefinition _favorite;

        public string Id => _id;

        /// <summary>월드의 선 그림. 자세 모음(Poses)의 선 자세와 같다.</summary>
        public Sprite Sprite => _sprite;

        /// <summary>보이는 키 (칸): 발에서 머리 끝까지. 그림의 배율이 아니다.</summary>
        public float Height => _height;

        /// <summary>선 자세·기쁨·시무룩의 그림과 그림마다 보는 옆쪽 (고양이의 자세 모음과 같은 꼴이다. 안 쓰는 자세는 선 그림이다).</summary>
        public CatPoseSet Poses => _poses;

        /// <summary>UI 의 칸에 놓는 그림 (도감). 월드의 그림은 캔버스가 커서 칸에 넣으면 작게 보인다.</summary>
        public Sprite Portrait => _portrait;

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
