using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>목장의 동물 한 종: 그림과 그 크기, 돌본 다음 날 아침에 내는 산출물과 그것이 땅에 놓인 그림. 자리는 여기에 없다 (RanchSettings 가 갖는다).</summary>
    [CreateAssetMenu(fileName = "SO_Animal_New", menuName = "CatGames/CatVillage/Animal Definition")]
    public sealed class AnimalDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Item this animal leaves the morning after it was tended.")]
        [SerializeField] private ItemDefinition _product;
        [Tooltip("Sprite scale. 1 fills one cell.")]
        [SerializeField, Min(0.1f)] private float _scale = 1f;
        [Tooltip("The product lying on the ground: its own small picture, drawn as it is (the bag icon shrunk to this size loses its lines).")]
        [SerializeField] private Sprite _productSprite;

        public string Id => _id;

        public Sprite Sprite => _sprite;

        /// <summary>돌본 다음 날 아침에 내는 아이템.</summary>
        public ItemDefinition Product => _product;

        /// <summary>그림의 배율. 1 이면 한 칸을 채운다.</summary>
        public float Scale => _scale;

        /// <summary>땅에 놓인 산출물의 그림. 가방 아이콘과 같은 꼴을 땅에 놓이는 크기로 따로 그린 것이라 줄이지 않고 그대로 놓는다 (M11b S18).</summary>
        public Sprite ProductSprite => _productSprite;
    }
}
