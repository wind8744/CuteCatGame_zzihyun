using UnityEngine;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>옆 당구대의 그림 (Art/Pipeline/pool/pool_carom.py). 에셋 `SO_CaromArt_Main`. 포켓볼과 아틀라스가 다르다: 여기에 더해도 그쪽 그림의 자리가 바뀌지 않는다.</summary>
    public sealed class CaromArtAsset : ScriptableObject
    {
        [Tooltip("In the order of ClothChoice.")]
        [SerializeField] private Sprite[] _tables;
        [Tooltip("My ball, the rival's, a red one.")]
        [SerializeField] private Sprite[] _balls;
        [Tooltip("The dots that turn with them.")]
        [SerializeField] private Sprite[] _dots;
        [Tooltip("Chalk numbers 1 to 9.")]
        [SerializeField] private Sprite[] _digits;
        [SerializeField] private Sprite _pillow;
        [SerializeField] private Sprite _tipBall;
        [SerializeField] private Sprite _bead;

        /// <summary>구멍 없는 당구대. 피벗은 천의 왼아래 구석이다.</summary>
        public Sprite Table(ClothChoice cloth) => _tables[(int)cloth];

        /// <summary>그 공과, 공과 함께 도는 무늬. 내 것은 둥근 점, 상대 것은 세모라 색 없이도 갈린다.</summary>
        public Sprite Ball(int ball) => _balls[KindOf(ball)];
        public Sprite Dot(int ball) => _dots[KindOf(ball)];

        /// <summary>초크 숫자: 0 이 1, 8 이 9 다.</summary>
        public Sprite Digit(int index) => _digits[index];

        /// <summary>난간에 걸친 방석의 앞.</summary>
        public Sprite Pillow => _pillow;

        /// <summary>당점을 고르는 공. 지름이 1 이다.</summary>
        public Sprite TipBall => _tipBall;

        /// <summary>쿠션을 세는 알. 흰 그림이라 색을 입힌다. 지름이 1 이다.</summary>
        public Sprite Bead => _bead;

        private static int KindOf(int ball) => ball < CaromBalls.FirstRed ? ball : CaromBalls.FirstRed;
    }
}
