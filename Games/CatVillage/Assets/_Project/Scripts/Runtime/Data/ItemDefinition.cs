using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>아이템 하나의 정의. id 는 저장 파일에 들어가므로 한번 정하면 바꾸지 않는다.</summary>
    [CreateAssetMenu(fileName = "SO_Item_New", menuName = "CatGames/CatVillage/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private ItemKind _kind;
        [SerializeField] private Sprite _icon;
        [SerializeField, Min(1)] private int _maxStack = 1;
        [SerializeField, Min(0)] private int _startingCount;
        [Tooltip("Crop planted by this item. Only used when the kind is Seed.")]
        [SerializeField] private CropDefinition _crop;
        [SerializeField, Min(0)] private int _buyPrice;
        [SerializeField, Min(0)] private int _sellPrice;

        public string Id => _id;

        /// <summary>이 아이템이 밭에서 하는 일.</summary>
        public ItemKind Kind => _kind;

        public Sprite Icon => _icon;

        /// <summary>한 칸에 쌓이는 최대 수. 도구는 1, 씨앗과 수확물은 99.</summary>
        public int MaxStack => _maxStack;

        /// <summary>새 게임의 가방에 넣는 수. 0 이면 넣지 않는다.</summary>
        public int StartingCount => _startingCount;

        /// <summary>씨앗일 때 심기는 작물. 그 밖에는 null.</summary>
        public CropDefinition Crop => _crop;

        /// <summary>가게에서 1개를 사는 값. 0 이면 가게에서 팔지 않는다.</summary>
        public int BuyPrice => _buyPrice;

        /// <summary>출하해서 팔리는 1개의 값. 0 이면 값이 없다.</summary>
        public int SellPrice => _sellPrice;

        /// <summary>그 계절에 가게가 파는가: 사는 값이 있고, 작물을 가리키는 씨앗이면 그 작물을 그 계절에 심을 수 있어야 한다.</summary>
        public bool IsSoldIn(Season season)
        {
            return _buyPrice > 0 && (_crop == null || _crop.CanGrowIn(season));
        }
    }
}
