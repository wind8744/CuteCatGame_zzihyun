using UnityEngine;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 열린 홀을 그린다: 방, 장치, 겨눔, 공, 고양이들, 덮치기의 표시, 손가락, 잠깐 나는 것, 다가가는 카메라. 상태를 읽기만 하므로 꺼도 결과가 같다.
    /// 홀을 열 때 만들고 그 뒤로는 할당하지 않는다.
    /// </summary>
    public sealed class HoleView : MonoBehaviour
    {
        private const float PounceZoom = 1.05f;
        private const float AceZoom = 1.15f;
        private const float ZoomSharpness = 11f;
        private const float AceZoomSharpness = 5f;
        private const float AceTime = 1.2f;
        private const float ZoomRest = 0.0005f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private AimPad _pad;
        [SerializeField] private HoleFraming _framing;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private PlayArtAsset _art;
        [SerializeField] private GimmickArtAsset _gimmickArt;
        [Tooltip("The player's cat. It stays when the hole changes. Off in the scene: it wakes up in the chosen fur.")]
        [SerializeField] private CatAnimator _hero;
        [Tooltip("Copied for each sleeping cat of the hole. Off in the scene.")]
        [SerializeField] private CatAnimator _mochi;
        [Tooltip("Copied for the hole's Nabi and Kkami. Off in the scene.")]
        [SerializeField] private CatAnimator _nabi;
        [SerializeField] private CatAnimator _kkami;
        [SerializeField] private CatActionSet _nabiActions;
        [SerializeField] private CatActionSet _kkamiActions;

        private Vignette _dark;
        private Camera _camera;
        private DeviceSettings _settings;
        private GolfSettings _golf;
        private FingerView _finger;
        private Transform _root;
        private HolePlay _play;
        private AimView _aim;
        private BallView _ball;
        private HeroView _cat;
        private MochiView _mochis;
        private GimmickView _gimmicks;
        private PusherView _nabis;
        private PusherView _kkamis;
        private WandView _wand;
        private PounceView _pounce;
        private GhostView _ghosts;
        private YesterdayView _yesterday;
        private EffectView _effects;
        private GuideCoach _coach;
        private float _zoom = 1f;
        private float _aceLeft;
        private Vector2 _focus;
        private BallKind _ballKind;
        private HeroLookAsset _look;

        /// <summary>그릴 공. 홀을 열 때 고른 공(BallChoice)이 되고, 구르는 중에도 바꿀 수 있다.</summary>
        public BallKind BallKind
        {
            get => _ballKind;
            set
            {
                _ballKind = value;
                if (_ball != null) _ball.Kind = value;
            }
        }

        /// <summary>안내 손이 보이는가.</summary>
        public bool IsGuideShown => _finger.IsGuideShown;

        /// <summary>그려진 고양이의 얼굴 가운데 (u). 얼굴이 안 보이는 자세면 false 다.</summary>
        internal bool TryGetHeroFace(out Vector2 face)
        {
            return _cat.TryGetFace(out face);
        }

        /// <summary>그려진 공의 가운데 (u).</summary>
        internal Vector2 ShownBall => _ball.Shown;

        /// <summary>공이 아직 티로 들어오거나 되감기는 중이다.</summary>
        internal bool IsBallArriving => _ball.IsArriving;
        internal CatAnimator Hero => _hero;

        /// <summary>내 고양이의 발 (u). 발소리가 이것을 따른다.</summary>
        internal Vector2 HeroFeet => _cat?.Feet ?? default;

        /// <summary>내 고양이가 모래를 파고 있다.</summary>
        internal bool IsHeroDigging => _cat != null && _cat.IsDigging;
        internal AimView Aim => _aim;
        internal PounceView Pounce => _pounce;
        internal FingerView Finger => _finger;
        internal YesterdayView Yesterday => _yesterday;

        private void Awake()
        {
            _dark = new Vignette();
            _camera = _framing.GetComponent<Camera>();
            _finger = new FingerView(_art, transform, _camera, _feel.CancelDistance);
        }

        private void OnEnable()
        {
            _runner.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _runner.Happened -= OnHappened;
        }

        private void LateUpdate()
        {
            if (_play == null) return;
            float seconds = Time.deltaTime;
            PlayPose pose = PlayPose.Read(_play);
            bool isCalm = _settings.IsReduceShakeOn;
            _yesterday.Draw(_runner.Ghost, _golf.IsGhostOn && !_play.Session.IsHoled, seconds);
            _aim.Draw();
            _ball.Draw(pose, seconds);
            _cat.Draw(pose, _ball.Ground, _ball.Shown, seconds);
            _mochis.Draw(seconds);
            _gimmicks.Draw(_cat.Feet, isCalm, seconds);
            _nabis.Draw(seconds);
            _kkamis.Draw(seconds);
            _wand.Draw(seconds);
            _effects.Draw(_cat.Feet, _cat.IsDigging, pose.HasCatnip, seconds);
            bool isTense = _play.IsTense;
            _ghosts.Draw(isTense && !isCalm, _hero.Renderer, _ball.Renderer, seconds);
            _pounce.Draw(pose, _cat.Feet, _ball.Shown, seconds);
            _aceLeft = _play.Session.IsHoled ? Mathf.Max(0f, _aceLeft - seconds) : 0f;
            Push(isTense && !isCalm, !isCalm && _aceLeft > 0f, seconds);
            _finger.Draw(_runner, _pad, _coach.Read(pose.Ball, seconds), seconds);
        }

        private void OnDestroy()
        {
            _dark.Dispose();
        }

        /// <summary>막 연 홀을 그리기 시작한다.</summary>
        /// <param name="picture">그 홀의 구운 방.</param>
        /// <param name="isFlipped">좌우를 뒤집은 홀이다 (오늘의 홀). 배치는 이미 뒤집혀 있고 방 그림만 여기서 뒤집는다.</param>
        public void Show(int holeNumber, Sprite picture, bool isFlipped = false)
        {
            if (_root != null) Destroy(_root.gameObject);
            _settings = Services.Get<DeviceSettings>();
            _golf = Services.Get<GolfSettings>();
            var choice = Services.Get<BallChoice>();
            _ballKind = choice.Ball;
            _look = Services.Get<HeroWardrobe>().Take(choice.Fur);
            _hero.SetPoses(_look.Poses);
            _hero.gameObject.SetActive(true);
            _play = _runner.Play;
            _root = new GameObject("Hole").transform;
            _root.SetParent(transform, false);
            HoleData hole = _play.Field.Hole;
            _framing.LookAt(hole);
            _zoom = 1f;
            _aceLeft = 0f;
            new RoomView(_art, _root, hole, picture, isFlipped, _gimmickArt.GetBackdrop(holeNumber));
            _gimmicks = new GimmickView(_art.SpriteMaterial, _gimmickArt, _root, hole, HoleNumbers.HasWheeledBoxes(holeNumber));
            _nabis = new PusherView(_nabi, _nabiActions, MomentKind.NabiBatted, _root, hole.Nabis);
            _kkamis = new PusherView(_kkami, _kkamiActions, MomentKind.KkamiPushed, _root, hole.Kkamis);
            _yesterday = new YesterdayView(_art, _look, _root);
            _aim = new AimView(_art, _look, _root, _play);
            _ball = new BallView(_art, _ballKind, _root, _play);
            _cat = new HeroView(_art, _look, HoleNumbers.IsNight(holeNumber) ? _gimmickArt.CatGlow : null, _hero, _root, _play);
            _mochis = new MochiView(_art, _mochi, _root, hole);
            _wand = new WandView(_art, _root, hole);
            _pounce = new PounceView(_art, _dark.Sprite, _root, _play, _camera, new NeighborMask(_mochis.Bodies, _nabis.Bodies, _kkamis.Bodies));
            _ghosts = new GhostView(_art, _root);
            _effects = new EffectView(_art, _gimmickArt, _look, _root, _play);
            _coach = new GuideCoach(_play, Services.Get<GameFlow>(), holeNumber);
        }

        private void OnHappened(GolfMoment moment)
        {
            if (_play != _runner.Play) return;
            bool isIn = moment.Kind == MomentKind.Holed || moment.Kind == MomentKind.Dunked;
            if (isIn && _play.Session.Strokes == 1) _aceLeft = AceTime;
            _ball.Hear(moment);
            _cat.Hear(moment);
            _mochis.Hear(moment);
            _gimmicks.Hear(moment, _ball.Renderer.sprite);
            _nabis.Hear(moment);
            _kkamis.Hear(moment);
            _wand.Hear(moment);
            _effects.Hear(moment, _cat.Feet);
            _coach.Hear(moment);
        }

        private void Push(bool isPouncing, bool isAce, float seconds)
        {
            if (isPouncing) _focus = _ball.Ground;
            else if (isAce) _focus = new Vector2((float)_play.Field.Hole.CupX, (float)_play.Field.Hole.CupY);
            float target = Mathf.Min(isAce ? AceZoom : isPouncing ? PounceZoom : 1f, _framing.MostZoom);
            _zoom = Mathf.Lerp(_zoom, target, 1f - Mathf.Exp(-(isAce ? AceZoomSharpness : ZoomSharpness) * seconds));
            if (Mathf.Abs(_zoom - target) < ZoomRest) _zoom = target;
            _framing.Push(_zoom, _focus);
        }
    }
}
