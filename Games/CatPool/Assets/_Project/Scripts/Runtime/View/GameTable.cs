using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.UI;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// Game 씬의 당구대. 판 하나를 열고, 누르는 판의 손가락을 손(TableHand)에 넘기고, 때를 흘리고, 그림을 놓는다. 여기서 정하는 규칙은 없다.
    /// 판을 닫거나 씬을 떠나면 상대의 스레드와 만든 메시를 거둔다.
    /// </summary>
    public sealed class GameTable : MonoBehaviour
    {
        // 멎었다 돌아온 앱이 한 프레임에 연출을 건너뛰지 않게 한다 (초)
        private const float LongestFrame = 0.1f;

        [SerializeField] private Camera _camera;
        [SerializeField] private CanvasScaler _scaler;
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private TouchPad _pad;
        [SerializeField] private NightAsset _night;
        [SerializeField] private PoolTuningAsset _tuning;
        [SerializeField] private HandAsset _normalHand;
        [SerializeField] private PoolFeelAsset _feel;
        [SerializeField] private PoolShapesAsset _shapes;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private CatLooksAsset _looks;

        private TableHand _hand;
        private MatchView _view;
        private ShotWatch _watch;
        private MatchKeeper _keeper;
        private int _hour;
        private PoolTable _table;
        private Vector2 _arrangedScreen;
        private Rect _arrangedSafe;
        private float _arrangedPoint;

        /// <summary>판에서 일이 일어났다. 그림이 그려지기 전에 온다.</summary>
        public event Action<PlayMoment> Happened;

        /// <summary>지금 판. 없으면 null 이다.</summary>
        public MatchPlay Play { get; private set; }
        public TableLayout Layout { get; } = new TableLayout();
        public PoolFeelAsset Feel => _feel;

        /// <summary>열 수 있는 열 판.</summary>
        public NightAsset Night => _night;

        /// <summary>지금 판의 시각. 판이 없으면 NightHours.None 이다.</summary>
        public int Hour => Play == null ? NightHours.None : _hour;

        /// <summary>1 pt 의 픽셀 수를 정해 준다 (시험과 그림 남기기). 0 이면 기기에서 읽는다.</summary>
        internal float PointOverride { get; set; }

        /// <summary>지금 손이 하는 일.</summary>
        internal TableHand Hand => _hand;

        /// <summary>보통 솜씨의 손 (말로 치는 창구가 이 오차로 친다).</summary>
        internal HandAsset NormalHand => _normalHand;
        internal PoolShapesAsset Shapes => _shapes;

        private void Awake()
        {
            _hand = new TableHand(_feel, Layout);
        }

        private void OnEnable()
        {
            _pad.Pressed += OnPressed;
            _pad.Moved += OnMoved;
            _pad.Released += OnReleased;
            _pad.Lost += _hand.Drop;
            _hand.Peeked += OnPeeked;
            _hand.Shot += OnShot;
        }

        private void OnDisable()
        {
            _pad.Pressed -= OnPressed;
            _pad.Moved -= OnMoved;
            _pad.Released -= OnReleased;
            _pad.Lost -= _hand.Drop;
            _hand.Peeked -= OnPeeked;
            _hand.Shot -= OnShot;
        }

        private void Update()
        {
            float point = PointOverride > 0f ? PointOverride : ScreenPoints.PixelsPerPoint;
            if (_scaler.scaleFactor != point) _scaler.scaleFactor = point;
            if (Play == null) return;
            float seconds = Mathf.Min(LongestFrame, Time.deltaTime);
            Arrange(point);
            Play.Tick(seconds, _hand.IsHurrying);
            _view.Draw(Play, _hand, Layout, seconds);
        }

        // 씬이 사라지는 것은 판을 떠난 것이 아니다. 저장은 그대로 둔다: 끝난 판이면 다시 켰을 때 결과부터 보인다.
        private void OnDestroy()
        {
            Release();
        }

        /// <summary>그 시각의 판을 새로 연다. 앞의 판과 저장된 판은 버린다. 지난 판을 진 쪽이 먼저 친다. 이 밤에 없는 시각이면 아무것도 하지 않고 false 다.</summary>
        public bool Open(int hour, ulong seed)
        {
            if (!_night.TryGet(hour, out RivalAsset rival)) return false;
            Close();
            Prepare(rival);
            Play.Open(seed, Services.Get<NightBook>().First);
            return true;
        }

        /// <summary>저장된 판을 이어 간다. 없거나 지금의 데이터로 되살릴 수 없는 판이면 false 고, 그런 판은 버린다.</summary>
        public bool TryResume()
        {
            var book = Services.Get<MatchBook>();
            if (!book.HasMatch) return false;
            Release();
            if (_night.TryGet(book.Hour, out RivalAsset rival))
            {
                Prepare(rival);
                if (Play.TryResume(book.State)) return true;
            }

            CatLog.Warn("하던 판을 되살릴 수 없어 버린다: " + book.Hour + "시");
            NewKeeper().Discard();
            Release();
            return false;
        }

        /// <summary>판을 떠난다. 하던 판이면 저장에 남아 이어 할 수 있고, 끝난 판이면 저장에서도 치운다. 판이 없으면 아무 일도 없다.</summary>
        public void Close()
        {
            if (Play == null) return;
            _keeper.Leave();
            Release();
        }

        /// <summary>지금 겨눈 쪽으로 친다.</summary>
        internal void Shoot(double power)
        {
            if (Play == null || Play.Stage != PlayStage.Aim) return;
            _watch?.Note(power);
            _view.LeaveChalk(power);
            Play.Shoot(power);
        }

        // 판에 딸린 것은 모두 여기서 새로 만든다: 앞의 판에서 넘어오는 것이 없다
        private void Prepare(RivalAsset asset)
        {
            Rival rival = asset.ToRival();
            MatchSetup setup = asset.ToSetup(_tuning.ToTuning(), rival);
            _hour = asset.Hour;
            _table = setup.Table;
            _keeper = NewKeeper();
            Play = new MatchPlay(setup, new RivalMind(setup, rival, _normalHand.ToHand()), _feel);
            _view = new MatchView(setup, _feel, _shapes, _art, _looks, rival.Cat, asset.Sky);
            _watch = Services.TryGet(out ShotLog log) ? new ShotWatch(Play, log, asset.name) : null;
            Play.Happened += OnHappened;
            _hand.Take(Play);
            _arrangedPoint = 0f;
        }

        private void Release()
        {
            if (Play == null) return;
            _hand.Take(null);
            Play.Happened -= OnHappened;
            Play.Mind.Dispose();
            _view.Release();
            Play = null;
            _view = null;
            _watch = null;
            _keeper = null;
        }

        private static MatchKeeper NewKeeper()
        {
            return new MatchKeeper(Services.Get<SaveSystem>(), Services.Get<NightBook>(), Services.Get<MatchBook>());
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
            Layout.Arrange(screen, safe, point, _table);
            Layout.Frame(_camera);

            // 자리가 바뀌는 동안 쥐고 있던 손가락은 다른 것을 가리킨다
            _hand.Drop();
        }

        private void OnPressed(Vector2 point) => _hand.Press(point, Time.unscaledTimeAsDouble);

        private void OnMoved(Vector2 point) => _hand.Move(point, Time.unscaledTimeAsDouble);

        private void OnReleased(Vector2 point) => _hand.Release(point, Time.unscaledTimeAsDouble);

        private void OnPeeked(int side) => _view.Peek(side);

        private void OnShot(double power) => Shoot(power);

        private void OnHappened(PlayMoment moment)
        {
            _view.On(Play, moment);

            // 그림이 발자국을 남긴 뒤, 그리고 화면이 다음 프레임을 그리기 전에 적는다
            _keeper.On(Play, _hour, moment, _view.RunOf(MatchPlay.Me));
            Happened?.Invoke(moment);
        }
    }
}
