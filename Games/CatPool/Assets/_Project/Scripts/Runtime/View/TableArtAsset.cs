using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;

namespace CatGames.CatPool.View
{
    /// <summary>당구장의 그림 묶음: 당구대, 공, 창밖, 칠판. 에셋 `SO_TableArt_Main`. 빌더가 채운다. 당구대의 그림은 월드의 단위 그대로다.</summary>
    public sealed class TableArtAsset : ScriptableObject
    {
        [Header("Table")]
        [Tooltip("In the order of ClothChoice.")]
        [SerializeField] private Sprite[] _tables;
        [Tooltip("In the order of ClothChoice.")]
        [SerializeField] private Sprite[] _mouseHoles;
        [SerializeField] private Sprite _mat;
        [Tooltip("The first one is the cue ball.")]
        [SerializeField] private Sprite[] _balls;

        [Header("Room")]
        [Tooltip("In the order of NightSky.")]
        [SerializeField] private Sprite[] _skies;
        [Tooltip("The rainy sky with no rain falling, for reduced motion.")]
        [SerializeField] private Sprite _stillRain;
        [Tooltip("In the order of NightSky. Empty where the sky has no moon. The pivot is the pivot of the sky.")]
        [SerializeField] private Sprite[] _moons;
        [SerializeField] private Sprite _mullion;
        [SerializeField] private Sprite _sill;
        [SerializeField] private Sprite _floor;
        [Tooltip("In the order of ChalkChoice.")]
        [SerializeField] private Sprite[] _chalks;
        [SerializeField] private Sprite _board;
        [SerializeField] private Sprite _band;

        /// <summary>쥐구멍에 마개가 꽂힌 당구대. 피벗이 천의 왼아래다.</summary>
        public Sprite Table(ClothChoice cloth) => _tables[(int)cloth];

        /// <summary>마개가 빠진 먼 난간의 한가운데. 피벗이 구멍의 중심이고 당구대 위에 꼭 맞는다.</summary>
        public Sprite MouseHole(ClothChoice cloth) => _mouseHoles[(int)cloth];

        /// <summary>자는 고양이의 방석.</summary>
        public Sprite Mat => _mat;

        /// <summary>큰 창의 창살. 위아래로 늘인다.</summary>
        public Sprite Mullion => _mullion;
        public Sprite Sill => _sill;
        public Sprite Floor => _floor;
        public Sprite Chalk(ChalkChoice chalk) => _chalks[(int)chalk];

        /// <summary>늘이는 칠판과 세기 띠.</summary>
        public Sprite Board => _board;
        public Sprite Band => _band;

        /// <summary>공의 그림. 0 은 흰 공이고 지름이 1 이다.</summary>
        public Sprite Ball(int ball) => _balls[ball];

        /// <param name="isCalm">움직임을 줄인다: 비 오는 하늘에 빗줄기가 없다.</param>
        public Sprite Sky(NightSky sky, bool isCalm = false) => isCalm && sky == NightSky.Rain ? _stillRain : _skies[(int)sky];

        /// <summary>그 하늘의 달. 비 오는 하늘에는 없다 (null). 하늘의 그림과 같은 자리에 같은 크기로 놓으면 제자리에 뜬다.</summary>
        public Sprite Moon(NightSky sky) => _moons[(int)sky];
    }
}
