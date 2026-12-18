using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 목장의 동물 한 종: 그림과 그 키, 돌본 다음 날 아침에 내는 산출물과 그것이 땅에 놓인 그림. 자리는 여기에 없다 (RanchSettings 가 갖는다).
    /// 그림은 고양이와 같은 규격의 화풍 그림이다 (256², 발 피벗. M11c S20). 월드는 고양이와 같은 배율로 놓아 겉선의 굵기가 같다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Animal_New", menuName = "CatGames/CatVillage/Animal Definition")]
    public sealed class AnimalDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private Sprite _sprite;
        [Tooltip("Item this animal leaves the morning after it was tended.")]
        [SerializeField] private ItemDefinition _product;
        [Tooltip("Visible height in cells, from the feet to the top of the head. Places the heart and sizes the arrival dust; the picture itself is drawn at the cats' body scale.")]
        [SerializeField, Min(0.1f)] private float _height = 0.5f;
        [Tooltip("How far the middle of the head sits ahead of the middle of the body, toward the side it faces, in cells. The heart floats there.")]
        [SerializeField] private float _headOffset;
        [Tooltip("Standing, happy and sad pictures with the side each one faces. The standing one is Sprite.")]
        [SerializeField] private CatPoseSet _poses;
        [Tooltip("The product lying on the ground: its own small picture, drawn as it is (the bag icon shrunk to this size loses its lines).")]
        [SerializeField] private Sprite _productSprite;

        public string Id => _id;

        /// <summary>선 그림. 자세 모음(Poses)의 선 자세와 같다.</summary>
        public Sprite Sprite => _sprite;

        /// <summary>돌본 다음 날 아침에 내는 아이템.</summary>
        public ItemDefinition Product => _product;

        /// <summary>보이는 키 (칸): 발에서 머리 끝까지. 하트가 뜨는 높이와 오는 연출의 먼지 크기를 정한다. 그림의 배율이 아니다.</summary>
        public float Height => _height;

        /// <summary>머리의 가운데가 몸의 가운데에서 보는 쪽으로 나간 거리 (칸). 하트가 그 위에 뜬다.</summary>
        public float HeadOffset => _headOffset;

        /// <summary>선 자세·기쁨·시무룩의 그림과 그림마다 보는 옆쪽 (고양이의 자세 모음과 같은 꼴이다. 안 쓰는 자세는 선 그림이다).</summary>
        public CatPoseSet Poses => _poses;

        /// <summary>땅에 놓인 산출물의 그림. 가방 아이콘과 같은 꼴을 땅에 놓이는 크기로 따로 그린 것이라 줄이지 않고 그대로 놓는다 (M11b S18).</summary>
        public Sprite ProductSprite => _productSprite;
    }
}
