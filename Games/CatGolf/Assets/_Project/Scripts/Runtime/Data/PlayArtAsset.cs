using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>홀 위에 그리는 그림 전부 (`SO_PlayArt_Main`). 빌더가 채운다: 여기서 고치지 않는다. 홀의 바닥 그림은 HoleAsset 에, 배경과 장치의 것은 GimmickArtAsset 에, 고양이의 것은 HeroLookAsset 에 있다.</summary>
    public sealed class PlayArtAsset : ScriptableObject
    {
        /// <summary>공 하나가 구르는 그림의 수.</summary>
        public const int BallRollCount = 4;

        [Header("Materials")]
        [SerializeField] private Material _spriteMaterial;
        [SerializeField] private Material _trailMaterial;

        [Header("Course")]
        [SerializeField] private Sprite _teeMat;
        [SerializeField] private Sprite _cupHole;
        [SerializeField] private Sprite _cupWand;
        [SerializeField] private Sprite _mochiCushion;

        [Header("Ball and cat")]
        [Tooltip("Every ball in the order of BallKind, the four rolling pictures of each one after another.")]
        [SerializeField] private Sprite[] _ballRolls = Array.Empty<Sprite>();
        [SerializeField] private Sprite _ballShadow;
        [SerializeField] private Sprite _catShadow;
        [Tooltip("The faint ball of the player's best round.")]
        [SerializeField] private Sprite _ballGhost;

        [Header("Aim")]
        [SerializeField] private Sprite _aimDot;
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
        [Tooltip("Around the ball at the moment of the pounce.")]
        [SerializeField] private Sprite _impact;
        [Tooltip("Beside the cat that looks away and licks its paw.")]
        [SerializeField] private Sprite _groom;
        [Tooltip("At the nose of a sleeping cat: small, middle, big.")]
        [SerializeField] private Sprite[] _breaths = Array.Empty<Sprite>();

        public Material SpriteMaterial => _spriteMaterial;
        public Material TrailMaterial => _trailMaterial;
        public Sprite TeeMat => _teeMat;
        public Sprite CupHole => _cupHole;
        public Sprite CupWand => _cupWand;
        public Sprite MochiCushion => _mochiCushion;
        public Sprite BallShadow => _ballShadow;
        public Sprite CatShadow => _catShadow;
        public Sprite BallGhost => _ballGhost;
        public Sprite AimDot => _aimDot;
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
        public Sprite Impact => _impact;
        public Sprite Groom => _groom;

        /// <summary>자는 고양이의 숨방울. 작은 것부터다.</summary>
        public IReadOnlyList<Sprite> Breaths => _breaths;

        /// <summary>먼지가 옅어지는 차례의 그림.</summary>
        public IReadOnlyList<Sprite> Dust => _dust;

        /// <summary>그 공이 위로 step 걸음 굴렀을 때의 그림. 넉 장이 되풀이된다. 가는 쪽으로 돌려 쓴다.</summary>
        public Sprite GetBallRoll(BallKind kind, int step)
        {
            return _ballRolls[(int)kind * BallRollCount + step % BallRollCount];
        }
    }
}
