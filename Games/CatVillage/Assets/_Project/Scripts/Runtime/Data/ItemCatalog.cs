using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// id 로 아이템과 작물을 찾는 목록. 목록의 순서가 새 게임의 가방에 시작 물품을 넣는 순서다.
    /// 찾기는 전부 선형 탐색이고 할당이 없다 (아이템이 열넷이다).
    /// </summary>
    [CreateAssetMenu(fileName = "SO_ItemCatalog_New", menuName = "CatGames/CatVillage/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] _items;

        public int ItemCount => _items == null ? 0 : _items.Length;

        /// <summary>목록의 index 번째 아이템. 비어 있는 자리면 null.</summary>
        public ItemDefinition GetItem(int index)
        {
            return _items[index];
        }

        /// <summary>id 가 같은 첫 아이템을 찾는다. id 가 null 이거나 비었으면 못 찾은 것이다.</summary>
        public bool TryGetItem(string id, out ItemDefinition item)
        {
            if (!string.IsNullOrEmpty(id))
            {
                int count = ItemCount;
                for (int i = 0; i < count; i++)
                {
                    ItemDefinition candidate = _items[i];
                    if (candidate != null && candidate.Id == id)
                    {
                        item = candidate;
                        return true;
                    }
                }
            }

            item = null;
            return false;
        }

        /// <summary>씨앗 아이템들의 Crop 에서 찾는다. 작물 목록을 따로 두지 않는다.</summary>
        public bool TryGetCrop(string id, out CropDefinition crop)
        {
            if (!string.IsNullOrEmpty(id))
            {
                int count = ItemCount;
                for (int i = 0; i < count; i++)
                {
                    ItemDefinition candidate = _items[i];
                    if (candidate != null
                        && candidate.Kind == ItemKind.Seed
                        && candidate.Crop != null
                        && candidate.Crop.Id == id)
                    {
                        crop = candidate.Crop;
                        return true;
                    }
                }
            }

            crop = null;
            return false;
        }

        /// <summary>
        /// 그 계절에 가게가 파는 씨앗 (심을 작물이 있는 것) 가운데 사는 값이 가장 싼 것. 값이 같으면 목록에서 앞선 것. 없으면 null.
        /// 밭을 넓힐 때의 덤이 쓴다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public ItemDefinition FindCheapestSeedSoldIn(Season season)
        {
            ItemDefinition cheapest = null;
            int count = ItemCount;
            for (int i = 0; i < count; i++)
            {
                ItemDefinition candidate = _items[i];
                if (candidate == null || candidate.Kind != ItemKind.Seed || candidate.Crop == null || !candidate.IsSoldIn(season))
                {
                    continue;
                }

                if (cheapest == null || candidate.BuyPrice < cheapest.BuyPrice)
                {
                    cheapest = candidate;
                }
            }

            return cheapest;
        }

        /// <summary>그 아이템의 최대 묶음. 목록에 없으면 0.</summary>
        public int GetMaxStack(string itemId)
        {
            return TryGetItem(itemId, out ItemDefinition item) ? item.MaxStack : 0;
        }

        /// <summary>그 아이템을 출하했을 때 1개가 팔리는 값. 목록에 없으면 0.</summary>
        public int GetSellPrice(string itemId)
        {
            return TryGetItem(itemId, out ItemDefinition item) ? item.SellPrice : 0;
        }

        /// <summary>그 작물의 일수. 목록에 없으면 0.</summary>
        public int GetDaysToGrow(string cropId)
        {
            return TryGetCrop(cropId, out CropDefinition crop) ? crop.DaysToGrow : 0;
        }

        /// <summary>그 작물을 그 계절에 심을 수 있으면 true. 목록에 없는 작물이나 빈 id 는 false.</summary>
        public bool CanGrowIn(string cropId, Season season)
        {
            return TryGetCrop(cropId, out CropDefinition crop) && crop.CanGrowIn(season);
        }
    }
}
