using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>목장의 동물 한 종: 그림, 돌본 다음 날 아침에 내는 산출물, 그림의 크기. 자리는 여기에 없다 (RanchSettings 가 갖는다).</summary>
    [CreateAssetMenu(fileName = "SO_Animal_New", menuName = "CatGames/CatVillage/Animal Definition")]
    public sealed class AnimalDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Item this animal leaves the morning after it was tended.")]
        [SerializeField] private ItemDefinition _product;
        [Tooltip("Sprite scale. 1 fills one cell.")]
        [SerializeField, Min(0.1f)] private float _scale = 1f;

        public string Id => _id;

        public Sprite Sprite => _sprite;

        /// <summary>돌본 다음 날 아침에 내는 아이템.</summary>
        public ItemDefinition Product => _product;

        /// <summary>그림의 배율. 1 이면 한 칸을 채운다.</summary>
        public float Scale => _scale;
    }
}
