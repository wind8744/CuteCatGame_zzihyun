using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>고양이마다의 모습: 공통 자세 그림, 앞발의 털색, 뒤집기와 덧색 (창에 비친 나). 에셋 `SO_CatLooks_Main`. 빌더가 채운다.</summary>
    public sealed class CatLooksAsset : ScriptableObject
    {
        [Tooltip("The first one is the player.")]
        [SerializeField] private Look[] _looks;

        public Look Mine => _looks[0];

        /// <summary>상대의 이름으로 찾는다. 없으면 예외다.</summary>
        public Look Find(string cat)
        {
            foreach (Look look in _looks)
            {
                if (look.Cat == cat) return look;
            }

            throw new ArgumentException("모습이 없는 고양이다: " + cat, nameof(cat));
        }

        [Serializable]
        public sealed class Look
        {
            [SerializeField] private string _cat;
            [SerializeField] private CatPoseSet _poses;
            [SerializeField] private Color _paw = Color.white;
            [SerializeField] private Color _tint = Color.white;
            [SerializeField] private bool _isFlipped;
            [Tooltip("How much higher the head is in the Happy sprite (share of the picture).")]
            [SerializeField] private float _happyLift;

            public string Cat => _cat;
            public CatPoseSet Poses => _poses;
            public Color Paw => _paw;
            public Color Tint => _tint;
            public bool IsFlipped => _isFlipped;
            public float HappyLift => _happyLift;
        }
    }
}
