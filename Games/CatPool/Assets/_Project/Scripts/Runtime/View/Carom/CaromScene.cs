using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// Carom 씬의 당구대 (포켓볼의 GameTable 의 자리). 판 하나를 열고, 누르는 판의 손가락을 손에 넘기고, 때를 흘리고, 그림을 놓는다. 여기서 정하는 규칙은 없다.
    /// 판을 닫거나 씬을 떠나면 상대의 스레드와 만든 메시를 거둔다.
    /// </summary>
    public sealed class CaromScene : MonoBehaviour
    {
        // 멎었다 돌아온 앱이 한 프레임에 연출을 건너뛰지 않게 한다 (초)
        private const float LongestFrame = 0.1f;

        [SerializeField] private Camera _camera;
        [SerializeField] private CanvasScaler _scaler;
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private TouchPad _pad;
        [SerializeField] private CaromHallAsset _hall;
        [SerializeField] private CaromFeelAsset _feel;
        [SerializeField] private PoolFeelAsset _handFeel;
        [SerializeField] private PoolShapesAsset _shapes;
        [SerializeField] private CaromArtAsset _art;
        [SerializeField] private TableArtAsset _room;
        [SerializeField] private CatLooksAsset _looks;

        private CaromTableHand _hand;
        private CaromView _view;
        private TablePlan _plan;
        private Vector2 _arrangedScreen;
        private Rect _arrangedSafe;
        private float _arrangedPoint;
        private bool _isFresh;

        /// <summary>판에서 일이 일어났다. 그림이 그려지기 전에 온다.</summary>
        public event Action<CaromMoment> Happened;

        /// <summary>당점이 가운데에 막 붙었다.</summary>
        public event Action TipCentred;

        /// <summary>지금 판. 없으면 null 이다.</summary>
        public CaromPlay Play { get; private set; }
        public TableLayout Layout { get; } = new TableLayout();
        public PoolFeelAsset Feel => _handFeel;
        internal PoolShapesAsset Shapes => _shapes;

        /// <summary>칠판의 줄에 소식이 떠 있다 (CaromLines 가 적는다). 그동안 알은 비켜 준다.</summary>
        public bool IsBoardSpoken { get; set; }

        /// <summary>칠판의 줄을 쿠션의 알이 쓰나: 삼구를 내가 겨누는 동안과 구르는 동안. 연습의 겨눔에서는 가르치는 글이 선다.</summary>
        public bool IsBoardCounting => Play != null && Play.Setup.Game == CaromGame.Three && !IsBoardSpoken
            && (Play.Stage == CaromStage.Roll || Play.Stage == CaromStage.Hush || (Play.Stage == CaromStage.Aim && Play.Lesson == null));

        /// <summary>당점의 단추와 큰 공의 자리.</summary>
        public TipLayout TipPlace { get; private set; }

        /// <summary>띠 자리에 큰 공이 서 있나.</summary>
        public bool IsTipOpen => _hand.IsTipOpen;

        /// <summary>지금의 당점 (원판 안의 두 수, 끝이 1).</summary>
        public Vector2 Tip => _hand.Tip;

        /// <summary>당긴 세기가 띠의 몇째 칸인가. 당기지 않으면 0 이다.</summary>
        internal int PullCell => _hand.IsPulling ? (int)(_hand.Power * BandView.Cells) : 0;

        /// <summary>1 pt 의 픽셀 수를 정해 준다 (시험과 그림 남기기). 0 이면 기기에서 읽는다.</summary>
        internal float PointOverride { get; set; }

        /// <summary>지금 손이 하는 일.</summary>
        internal CaromTableHand Hand => _hand;
        internal CaromView View => _view;
        internal CaromHallAsset Hall => _hall;
        internal CaromFeelAsset CaromFeel => _feel;

        private void Awake()
        {
            TipPlace = new TipLayout(_feel, Layout);
            _hand = new CaromTableHand(_handFeel, _feel, Layout, TipPlace);
        }

        private void OnEnable()
        {
            _pad.Pressed += OnPressed;
            _pad.Moved += OnMoved;
            _pad.Released += OnReleased;
            _pad.Lost += _hand.Drop;
            _hand.Shot += OnShot;
            _hand.Centred += OnCentred;
            _hand.Refused += OnRefused;
        }

        private void OnDisable()
        {
            _pad.Pressed -= OnPressed;
            _pad.Moved -= OnMoved;
            _pad.Released -= OnReleased;
            _pad.Lost -= _hand.Drop;
            _hand.Shot -= OnShot;
            _hand.Centred -= OnCentred;
            _hand.Refused -= OnRefused;
        }

        private void Update()
        {
            float point = PointOverride > 0f ? PointOverride : ScreenPoints.PixelsPerPoint;
            if (_scaler.scaleFactor != point) _scaler.scaleFactor = point;
            Advance(Mathf.Min(LongestFrame, Time.deltaTime));
        }

        // 이 프레임의 Update 뒤에 연 판은 아직 아무것도 제자리에 없다. 그리기 전에 놓는다.
        private void LateUpdate()
        {
            if (_isFresh) Advance(0f);
        }

        private void OnDestroy()
        {
            Release();
        }

        /// <summary>판을 새로 연다. 하던 판은 접는다.</summary>
        /// <param name="rival">상대의 번호 (쉬운 쪽부터 0).</param>
        /// <param name="step">목표의 칸: 0 은 한 점 받고, 1 은 똑같이, 2 는 한 점 접어 준다.</param>
        /// <param name="first">먼저 치는 편.</param>
        public void Open(int rival, CaromGame game, int step, ulong seed, int first)
        {
            Close();
            CaromRival chosen = _hall.Rivals[rival].ToRival();
            CaromSetup setup = chosen.ToSetup(_hall.Tuning.ToTuning(), _hall.Table.ToTable(), game, step);
            Begin(new CaromPlay(setup, new CaromRivalMind(setup, chosen, _hall.NormalHand.ToHand()), _feel, _handFeel), chosen.Cat, SkyOf(rival));
            Play.Open(seed, first);
        }

        /// <summary>연습 하나를 놓는다. 하던 판은 접는다.</summary>
        /// <param name="lesson">여섯 가운데 몇째인가 (CaromHallAsset.Lessons).</param>
        public void OpenLesson(int lesson)
        {
            Close();
            CaromLesson chosen = _hall.Lessons[lesson].ToLesson();
            CaromSetup setup = chosen.ToSetup(_hall.Tuning.ToTuning(), _hall.Table.ToTable());

            // 저쪽 고양이가 앉는 연습이 하나 있다. 연습 뒤에 만날 모찌다.
            Begin(new CaromPlay(setup, chosen, _feel, _handFeel), _hall.Rivals[0].ToRival().Cat, SkyOf(0));
            Play.OpenLesson();
        }

        private void Begin(CaromPlay play, string rivalCat, NightSky sky)
        {
            CaromSetup setup = play.Setup;
            _plan = TablePlan.Of(setup.Table, setup.Tuning.BallRadius);
            Play = play;

            // 꾸미기와 설정은 타이틀에서만 바뀐다. 그래서 판을 열 때마다 읽으면 된다.
            var device = Services.Get<DeviceSettings>();
            var style = new TableStyle(_room, _looks, WornLooks.Now(), device.IsReduceShakeOn);
            _view = new CaromView(setup, _handFeel, _shapes, _art, style, rivalCat, sky, play.Lesson);
            var own = Services.Get<PoolSettings>();
            _hand.IsFine = own.IsFineAimOn;
            _hand.IsAlwaysFast = own.IsAlwaysFast;
            Layout.IsLeftHanded = device.IsLeftHanded;
            Play.Happened += OnHappened;
            _hand.Take(Play);
            _arrangedPoint = 0f;
            _isFresh = true;
        }

        // 쉬운 상대는 초저녁, 다음은 깊은 밤, 마지막은 비
        private static NightSky SkyOf(int rival) => rival == 0 ? NightSky.Dusk : rival == 1 ? NightSky.Night : NightSky.Rain;

        /// <summary>판을 떠난다. 아무것도 없으면 아무 일도 없다.</summary>
        public void Close() => Release();

        /// <summary>지금 겨눈 쪽으로, 지금의 당점으로 친다.</summary>
        internal void Shoot(double power)
        {
            if (Play == null || Play.Stage != CaromStage.Aim) return;
            _view.LeaveChalk(power);
            if (Play.Shoot(power)) _hand.ForgetTip();
        }

        private void Advance(float seconds)
        {
            _isFresh = false;
            if (Play == null) return;
            Arrange(_scaler.scaleFactor);
            Play.Tick(seconds, _hand.IsHurrying);
            _view.Draw(Play, _hand, TipPlace, Layout, IsBoardCounting, seconds);
        }

        private void Release()
        {
            if (Play == null) return;
            _hand.Take(null);
            Play.Happened -= OnHappened;
            Play.Mind?.Dispose();
            _view.Release();
            Play = null;
            _view = null;
        }

        // 화면의 크기나 안전 영역이 바뀔 때만 다시 놓는다
        private void Arrange(float point)
        {
            var screen = new Vector2(_camera.pixelWidth, _camera.pixelHeight);
            Vector4 insets = _fitter.AppliedInsets * _scaler.scaleFactor;
            Rect safe = Rect.MinMaxRect(insets.x, insets.y, screen.x - insets.z, screen.y - insets.w);
            if (screen == _arrangedScreen && safe == _arrangedSafe && point == _arrangedPoint) return;
            _arrangedScreen = screen;
            _arrangedSafe = safe;
            _arrangedPoint = point;
            Layout.Arrange(screen, safe, point, _plan, _feel.TipRoom);
            Layout.Frame(_camera);

            // 자리가 바뀌는 동안 쥐고 있던 손가락은 다른 것을 가리킨다
            _hand.Drop();
        }

        private void OnPressed(Vector2 point) => _hand.Press(point, Time.unscaledTimeAsDouble);

        private void OnMoved(Vector2 point) => _hand.Move(point, Time.unscaledTimeAsDouble);

        private void OnReleased(Vector2 point) => _hand.Release(point, Time.unscaledTimeAsDouble);

        private void OnShot(double power) => Shoot(power);

        private void OnCentred() => TipCentred?.Invoke();

        private void OnRefused() => _view.Coach();

        private void OnHappened(CaromMoment moment)
        {
            _view.On(Play, moment);
            Happened?.Invoke(moment);
        }
    }
}
