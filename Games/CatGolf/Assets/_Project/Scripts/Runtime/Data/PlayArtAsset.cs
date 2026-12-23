using System;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>홀 위에 그리는 그림 전부 (`SO_PlayArt_Main`). 빌더가 채운다: 여기서 고치지 않는다. 홀의 바닥 그림은 HoleAsset 에, 고양이의 것은 HeroLookAsset 에 있다.</summary>
    public sealed class PlayArtAsset : ScriptableObject
    {
        [Header("Materials")]
        [SerializeField] private Material _spriteMaterial;
        [Tooltip("The tiled stripes of the line where the pounce can land.")]
        [SerializeField] private Material _bandMaterial;
        [SerializeField] private Material _trailMaterial;

        [Header("Course")]
        [SerializeField] private Sprite _backdrop;
        [SerializeField] private Sprite _teeMat;
        [SerializeField] private Sprite _cupHole;
        [SerializeField] private Sprite _cupWand;
        [SerializeField] private Sprite _mochiCushion;

        [Header("Ball and cat")]
        [SerializeField] private Sprite[] _ballRolls = Array.Empty<Sprite>();
        [SerializeField] private Sprite _ballShadow;
        [SerializeField] private Sprite _catShadow;

        [Header("Aim")]
        [SerializeField] private Sprite _aimDot;
        [SerializeField] private Sprite _bandCap;
        [SerializeField] private Sprite _pouncePaw;
        [SerializeField] private Sprite _pounceRing;
        [SerializeField] private Sprite _pounceReach;
        [SerializeField] private Sprite _arrowShaft;
        [SerializeField] private Sprite _arrowHead;
        [SerializeField] private Sprite _arrowLanding;
        [SerializeField] private Sprite _pullOrigin;
        [SerializeField] private Sprite _pullKnob;
        [SerializeField] private Sprite _pullLine;
        [SerializeField] private Sprite _guideHand;

        [Header("Effects")]
        [SerializeField] private Sprite[] _dust = Array.Empty<Sprite>();
        [SerializeField] private Sprite _sparkle;
        [SerializeField] private Sprite _ring;
        [SerializeField] private Sprite _feather;

        public Material SpriteMaterial => _spriteMaterial;
        public Material BandMaterial => _bandMaterial;
        public Material TrailMaterial => _trailMaterial;
        public Sprite Backdrop => _backdrop;
        public Sprite TeeMat => _teeMat;
        public Sprite CupHole => _cupHole;
        public Sprite CupWand => _cupWand;
        public Sprite MochiCushion => _mochiCushion;
        public Sprite BallShadow => _ballShadow;
        public Sprite CatShadow => _catShadow;
        public Sprite AimDot => _aimDot;
        public Sprite BandCap => _bandCap;
        public Sprite PouncePaw => _pouncePaw;
        public Sprite PounceRing => _pounceRing;
        public Sprite PounceReach => _pounceReach;
        public Sprite ArrowShaft => _arrowShaft;
        public Sprite ArrowHead => _arrowHead;
        public Sprite ArrowLanding => _arrowLanding;
        public Sprite PullOrigin => _pullOrigin;
        public Sprite PullKnob => _pullKnob;
        public Sprite PullLine => _pullLine;
        public Sprite GuideHand => _guideHand;
        public Sprite Sparkle => _sparkle;
        public Sprite Ring => _ring;
        public Sprite Feather => _feather;

        /// <summary>구르는 그림의 수.</summary>
        public int BallRollCount => _ballRolls.Length;

        /// <summary>먼지가 옅어지는 그림의 수.</summary>
        public int DustCount => _dust.Length;

        /// <summary>위로 구를 때의 그림. 가는 쪽으로 돌려 쓴다.</summary>
        public Sprite GetBallRoll(int index)
        {
            return _ballRolls[index];
        }

        public Sprite GetDust(int index)
        {
            return _dust[index];
        }
    }
}
