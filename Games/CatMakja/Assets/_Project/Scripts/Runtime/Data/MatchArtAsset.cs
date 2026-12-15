using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>맵 넷이 함께 쓰는 경기의 그림: 고양이에 붙는 표시, 틈과 결승선, 부딪친 자리의 효과. 에셋 `SO_MatchArt_Main` 은 빌더가 만든다.</summary>
    public sealed class MatchArtAsset : ScriptableObject
    {
        // 조명이 없는 판이라 빛을 계산하지 않는 머티리얼 하나를 모든 그림이 함께 쓴다 (한 묶음으로 그려진다)
        [SerializeField] private Material _spriteMaterial;

        // 고양이에 붙는 것
        [SerializeField] private Sprite _shadow;
        [SerializeField] private Sprite _allyRing;
        [SerializeField] private Sprite _enemyRing;
        [SerializeField] private Sprite _playerArrow;
        [SerializeField] private Sprite _partnerMark;
        [SerializeField] private Sprite[] _flags = Array.Empty<Sprite>();
        [SerializeField] private Sprite _gritEmpty;
        [SerializeField] private Sprite _gritFull;
        [SerializeField] private Sprite _gritAura;

        // 골목에 놓이는 것
        [SerializeField] private Sprite _gapPost;
        [SerializeField] private Sprite _gapMark;
        [SerializeField] private Sprite[] _chokeNumbers = Array.Empty<Sprite>();
        [SerializeField] private Sprite _recordLine;
        [SerializeField] private Sprite _archPost;
        [SerializeField] private Sprite _archBanner;

        // 맞은 자리
        [SerializeField] private Sprite _starBig;
        [SerializeField] private Sprite _starSmall;
        [SerializeField] private Sprite _speedLine;
        [SerializeField] private Sprite[] _dust = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _confetti = Array.Empty<Sprite>();

        public Material SpriteMaterial => _spriteMaterial;
        public Sprite Shadow => _shadow;

        /// <summary>이어진 고리 (우리 편).</summary>
        public Sprite AllyRing => _allyRing;

        /// <summary>끊긴 고리 (상대 편).</summary>
        public Sprite EnemyRing => _enemyRing;
        public Sprite PlayerArrow => _playerArrow;
        public Sprite PartnerMark => _partnerMark;
        public int FlagCount => _flags.Length;
        public Sprite GritEmpty => _gritEmpty;
        public Sprite GritFull => _gritFull;
        public Sprite GritAura => _gritAura;
        public Sprite GapPost => _gapPost;
        public Sprite GapMark => _gapMark;
        public int ChokeNumberCount => _chokeNumbers.Length;
        public Sprite RecordLine => _recordLine;
        public Sprite ArchPost => _archPost;
        public Sprite ArchBanner => _archBanner;
        public Sprite StarBig => _starBig;
        public Sprite StarSmall => _starSmall;
        public Sprite SpeedLine => _speedLine;

        /// <summary>펄럭이는 생선 깃발의 한 장.</summary>
        public Sprite GetFlag(int frame)
        {
            return _flags[frame];
        }

        /// <summary>퍼지는 먼지의 그림들, 차례대로. 새 배열이라 판을 차릴 때만 부른다.</summary>
        public Sprite[] CopyDust()
        {
            return (Sprite[])_dust.Clone();
        }

        /// <summary>색종이의 종류마다 그림 하나짜리 배열. 새 배열이라 판을 차릴 때만 부른다.</summary>
        public Sprite[][] CopyConfetti()
        {
            return Array.ConvertAll(_confetti, sprite => new[] { sprite });
        }

        /// <summary>길목 번호판 (0 부터).</summary>
        public Sprite GetChokeNumber(int choke)
        {
            return _chokeNumbers[choke];
        }
    }
}
