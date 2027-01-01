using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// Game 씬의 당구대. 판 하나나 한 수, 장면 하나를 열고, 누르는 판의 손가락을 손(TableHand)에 넘기고, 때를 흘리고, 그림을 놓는다. 여기서 정하는 규칙은 없다.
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
        [SerializeField] private OneShotShelfAsset _shelf;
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
        private DuoKeeper _duoKeeper;
        private int _hour;

        // 놓인 것이 오늘의 한 수면 그날. 푸는 동안 자정이 지나도 연 날의 것이다.
        private int? _day;
        private TableScene _scene;
        private PoolTable _table;
        private Vector2 _arrangedScreen;
        private Rect _arrangedSafe;
        private float _arrangedPoint;
        private bool _isFresh;

        /// <summary>판에서 일이 일어났다. 그림이 그려지기 전에 온다.</summary>
        public event Action<PlayMoment> Happened;

        /// <summary>지금 판. 없으면 null 이다.</summary>
        public MatchPlay Play { get; private set; }
        public TableLayout Layout { get; } = new TableLayout();
        public PoolFeelAsset Feel => _feel;

        /// <summary>열 수 있는 열 판.</summary>
        public NightAsset Night => _night;

        /// <summary>한 수의 책꽂이.</summary>
        public OneShotShelfAsset Shelf => _shelf;

        /// <summary>지금 판의 시각. 판이 없으면 NightHours.None 이다.</summary>
        public int Hour => Play == null ? NightHours.None : _hour;

        /// <summary>지금 판의 상대가 진심인가 (허브 §8.3).</summary>
        public bool IsHard { get; private set; }

        /// <summary>지금 판을 둘이서 치나.</summary>
        public bool IsDuo => Play != null && Play.IsDuo;

        /// <summary>판이 아닌 장면 (첫 장면, 엔딩) 이 돌고 있나.</summary>
        public bool HasScene => _scene != null;

        /// <summary>돌고 있는 장면이 엔딩인가.</summary>
        public bool IsEnding => _scene is EndingScene;

        /// <summary>지금 판의 창밖.</summary>
        public NightSky Sky { get; private set; }

        /// <summary>느린 끝 구름에 앞발의 끝에서 들락 말락 하는 공이 있나.</summary>
        public bool IsTeetering => _view != null && _view.IsTeetering;

        /// <summary>당긴 세기가 띠의 몇째 칸인가. 당기지 않으면 0 이다.</summary>
        internal int PullCell => _hand.IsPulling ? (int)(_hand.Power * BandView.Cells) : 0;

        /// <summary>창턱의 초크의 자리 (픽셀).</summary>
        public Vector2 SillChalk
        {
            get
            {
                Vector2 place = RoomView.ChalkPlace((float)_table.Width, (float)_table.Length);
                return Layout.ToPixel(place.x, place.y);
            }
        }

        /// <summary>그 장면이 흐른 초와, 다 끝났는가.</summary>
        public float SceneTime => _scene == null ? 0f : _scene.Time;
        public bool IsSceneOver => _scene != null && _scene.IsOver;

        /// <summary>1 pt 의 픽셀 수를 정해 준다 (시험과 그림 남기기). 0 이면 기기에서 읽는다.</summary>
        internal float PointOverride { get; set; }

        /// <summary>지금 손이 하는 일.</summary>
        internal TableHand Hand => _hand;

        /// <summary>보통 솜씨의 손 (말로 치는 창구가 이 오차로 친다).</summary>
        internal HandAsset NormalHand => _normalHand;
        internal PoolShapesAsset Shapes => _shapes;

        /// <summary>놓인 한 수를 못 푼 수. 판이면 0 이다.</summary>
        internal int Tries => _view == null ? 0 : _view.Tries;

        /// <summary>한 수에서 앞발이 손짓을 가르치고 있나.</summary>
        internal bool IsCoaching => _view != null && _view.IsCoaching;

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
            Advance(Mathf.Min(LongestFrame, Time.deltaTime));
        }

        // 이 프레임의 Update 뒤에 연 판이나 장면은 아직 아무것도 제자리에 없다. 그리기 전에 놓는다.
        private void LateUpdate()
        {
            if (_isFresh) Advance(0f);
        }

        private void Advance(float seconds)
        {
            _isFresh = false;
            float point = _scaler.scaleFactor;
            if (_scene != null)
            {
                Arrange(point);
                _scene.Draw(Layout, seconds);
                return;
            }

            if (Play == null) return;
            Arrange(point);
            Play.Tick(seconds, _hand.IsHurrying);
            _view.Draw(Play, _hand, Layout, seconds);
        }

        // 씬이 사라지는 것은 판을 떠난 것이 아니다. 저장은 그대로 둔다: 끝난 판이면 다시 켰을 때 결과부터 보인다.
        private void OnDestroy()
        {
            Release();
        }

        /// <summary>그 시각의 판을 새로 연다. 저장된 판은 접는다: 내가 한 샷이라도 친 판이면 그 시각의 연패에 든다. 지난 판을 진 쪽이 먼저 친다. 이 밤에 없는 시각이면 아무것도 하지 않고 false 다.</summary>
        /// <param name="isHard">상대가 버릇을 버리고 앞을 내다본다 (허브 §8.3).</param>
        public bool Open(int hour, ulong seed, bool isHard = false)
        {
            if (!_night.TryGet(hour, out RivalAsset rival)) return false;
            Close();
            Prepare(rival, isHard);
            Play.Open(seed, Services.Get<NightBook>().FirstOf(hour, isHard));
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
                Prepare(rival, book.IsHard);
                if (Play.TryResume(book.State)) return true;
            }

            CatLog.Warn("하던 판을 되살릴 수 없어 버린다: " + book.Hour + "시");
            NewKeeper().Discard();
            Services.Get<SessionNotes>().IsMatchLost = true;
            Release();
            return false;
        }

        /// <summary>그 시각의 당구대와 그림으로 둘이서 치는 판을 새로 연다 (허브 §10.3). 하던 밤 판의 저장은 그대로 두고, 둘이서 하던 판은 덮는다. 이 밤에 없는 시각이면 아무것도 하지 않고 false 다.</summary>
        public bool OpenDuo(int hour, ulong seed)
        {
            if (!_night.TryGet(hour, out RivalAsset asset)) return false;
            Close();
            PrepareDuo(asset);
            Play.Open(seed, Services.Get<DuoBook>().First);
            return true;
        }

        /// <summary>둘이서 하던 판을 이어 간다. 없거나 지금의 데이터로 되살릴 수 없는 판이면 false 고, 그런 판은 버린다.</summary>
        public bool TryResumeDuo()
        {
            var book = Services.Get<DuoBook>();
            if (!book.HasMatch) return false;
            Release();
            if (_night.TryGet(book.Hour, out RivalAsset asset))
            {
                PrepareDuo(asset);
                if (Play.TryResume(book.State))
                {
                    _duoKeeper.Reopen();
                    return true;
                }
            }

            CatLog.Warn("둘이서 하던 판을 되살릴 수 없어 버린다: " + book.Hour + "시");
            NewDuoKeeper().Discard();
            Services.Get<SessionNotes>().IsMatchLost = true;
            Release();
            return false;
        }

        /// <summary>그 시각의 판 앞에 나오는 수업을 놓는다 (허브 §9). 하던 판의 저장은 그대로 둔다. 수업이 없는 시각이면 false 다.</summary>
        public bool Pose(int hour)
        {
            if (!_night.TryGetLesson(hour, out OneShotAsset lesson)) return false;
            Pose(lesson);
            return true;
        }

        /// <summary>서른여섯 가운데 하나를 놓는다.</summary>
        public void Pose(OneShotAsset problem) => Pose(problem.ToOneShot(), problem.ToTable(), null);

        /// <summary>그날의 한 수를 놓는다. 날은 2000-01-01 이 0 인 번호다. 한 것은 그날에 적힌다.</summary>
        public void PoseDay(int day)
        {
            OneShot problem = _shelf.OfDay(day);
            Pose(problem, _shelf.ToTable(problem), day);
        }

        private void Pose(OneShot problem, PoolTable table, int? day)
        {
            if (!_night.TryGet(problem.Hour, out RivalAsset rival)) throw new InvalidOperationException("이 밤에 없는 시각의 문제다: " + problem.Number);
            Close();
            _day = day;
            _hour = problem.Hour;
            _table = table;
            Sky = rival.Sky;
            MatchSetup setup = problem.ToSetup(_tuning.ToTuning(), _table);
            Play = new MatchPlay(setup, new RivalMind(setup, Rival.Watching(problem.Cat, problem.Reach, problem.Table), _normalHand.ToHand()), _feel);
            _view = new MatchView(setup, _feel, _shapes, NewStyle(), problem.Cat, rival.Sky, problem) { Tries = MarkOf(problem).Tries };
            Begin();
            Play.Pose(problem);
        }

        /// <summary>첫 실행의 4초를 튼다. 끝나면 첫 수업의 그림과 같다.</summary>
        public void PlayArrival()
        {
            Close();
            if (!_night.TryGetLesson(NightHours.First, out OneShotAsset lesson) || !_night.TryGet(NightHours.First, out RivalAsset rival)) throw new InvalidOperationException("첫 수업이 없다");
            _table = lesson.ToTable();
            Show(new ArrivalScene(_shapes, NewStyle(), _table, lesson.ToOneShot(), _tuning.ToTuning(), rival.Sky, _feel.Hop));
        }

        /// <summary>엔딩을 튼다. 천에는 그 발자국이 남아 있다.</summary>
        public void PlayEnding(IReadOnlyList<Footprint> prints)
        {
            Close();
            if (!_night.TryGet(NightHours.Last, out RivalAsset rival)) throw new InvalidOperationException("6시 판이 없다");
            _table = rival.ToSetup(_tuning.ToTuning(), rival.ToRival()).Table;
            Show(new EndingScene(_shapes, NewStyle(), _night, _table, prints));
        }

        /// <summary>장면의 다음 마디로 건너뛴다.</summary>
        public void SkipScene()
        {
            _scene?.Skip();
        }

        /// <summary>점수 칸을 가리킨다: 이것을 먼저 다 채우면 이긴다.</summary>
        public void PointAtSlots(float seconds)
        {
            _view?.PointAtSlots(seconds);
        }

        /// <summary>하던 판을 접는다. 내가 한 샷이라도 쳤으면 그 시각에서 한 번 진 것으로 센다 (허브 §8.2).</summary>
        public void Fold()
        {
            NewKeeper().Fold();
            Release();
        }

        /// <summary>판이나 장면을 떠난다. 하던 판이면 저장에 남아 이어 할 수 있고, 끝난 판이면 저장에서도 치운다. 아무것도 없으면 아무 일도 없다.</summary>
        public void Close()
        {
            _keeper?.Leave();
            _duoKeeper?.Leave();
            Release();
        }

        /// <summary>지금 겨눈 쪽으로 친다.</summary>
        internal void Shoot(double power)
        {
            if (Play == null || Play.Stage != PlayStage.Aim) return;
            _watch?.Note(power);
            _view.LeaveChalk(Play.Holder, power);
            Play.Shoot(power);
        }

        // 판에 딸린 것은 모두 여기서 새로 만든다: 앞의 판에서 넘어오는 것이 없다
        private void Prepare(RivalAsset asset, bool isHard)
        {
            Rival rival = asset.ToRival();
            if (isHard) rival = rival.InEarnest(_night.HardHandScaleOf(asset.Hour));
            IsHard = isHard;
            MatchSetup setup = asset.ToSetup(_tuning.ToTuning(), rival);
            _hour = asset.Hour;
            Sky = asset.Sky;
            _table = setup.Table;
            _keeper = NewKeeper();
            Play = new MatchPlay(setup, new RivalMind(setup, rival, _normalHand.ToHand()), _feel);
            _view = new MatchView(setup, _feel, _shapes, NewStyle(), rival.Cat, asset.Sky);
            _watch = Services.TryGet(out ShotLog log) ? new ShotWatch(Play, log, asset.name) : null;
            Begin();
        }

        // 상대의 머리도, 눈길도, 첫 말도, 샷 기록도 없다
        private void PrepareDuo(RivalAsset asset)
        {
            MatchSetup setup = asset.ToDuoSetup(_tuning.ToTuning());
            _hour = asset.Hour;
            Sky = asset.Sky;
            _table = setup.Table;
            _duoKeeper = NewDuoKeeper();
            Play = new MatchPlay(setup, null, _feel);
            _view = new MatchView(setup, _feel, _shapes, NewStyle(), CatLooksAsset.SecondOf(asset.ToRival().Cat), asset.Sky);
            Begin();
        }

        // 꾸미기와 설정은 타이틀에서만 바뀐다. 그래서 판을 열 때마다 읽으면 된다.
        private TableStyle NewStyle()
        {
            return new TableStyle(_art, _looks, WornLooks.Now(), Services.Get<DeviceSettings>().IsReduceShakeOn);
        }

        private void Begin()
        {
            var own = Services.Get<PoolSettings>();
            _hand.IsFine = own.IsFineAimOn;
            _hand.IsAlwaysFast = own.IsAlwaysFast;
            Layout.IsLeftHanded = Services.Get<DeviceSettings>().IsLeftHanded;
            Play.Happened += OnHappened;
            _hand.Take(Play);
            _arrangedPoint = 0f;
            _isFresh = true;
        }

        private void Show(TableScene scene)
        {
            _scene = scene;
            _arrangedPoint = 0f;
            _isFresh = true;
        }

        private void Release()
        {
            _scene?.Release();
            _scene = null;
            if (Play == null) return;
            _hand.Take(null);
            Play.Happened -= OnHappened;
            _watch?.Stop();
            Play.Mind?.Dispose();
            _view.Release();
            Play = null;
            _view = null;
            _watch = null;
            _keeper = null;
            _duoKeeper = null;
            _day = null;
            IsHard = false;
        }

        private static MatchKeeper NewKeeper()
        {
            return new MatchKeeper(Services.Get<SaveSystem>(), Services.Get<NightBook>(), Services.Get<MatchBook>(), Services.Get<FirstTips>());
        }

        private static DuoKeeper NewDuoKeeper() => new DuoKeeper(Services.Get<SaveSystem>(), Services.Get<DuoBook>());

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
            Layout.Arrange(screen, safe, point, TablePlan.Of(_table));
            Layout.Frame(_camera);

            // 자리가 바뀌는 동안 쥐고 있던 손가락은 다른 것을 가리킨다
            _hand.Drop();
        }

        private void OnPressed(Vector2 point)
        {
            // 장면은 누르면 다음 마디로 넘어간다
            if (_scene != null) SkipScene();
            else _hand.Press(point, Time.unscaledTimeAsDouble);
        }

        private void OnMoved(Vector2 point) => _hand.Move(point, Time.unscaledTimeAsDouble);

        private void OnReleased(Vector2 point) => _hand.Release(point, Time.unscaledTimeAsDouble);

        private void OnPeeked(int side) => _view.Peek(side);

        private void OnShot(double power) => Shoot(power);

        private void OnHappened(PlayMoment moment)
        {
            _view.On(Play, moment);

            // 그림이 발자국을 남긴 뒤, 그리고 화면이 다음 프레임을 그리기 전에 적는다
            if (_duoKeeper != null) _duoKeeper.On(Play, _hour, moment);
            else if (Play.Problem == null) _keeper.On(Play, _hour, moment, _view.RunOf(MatchPlay.Me), IsHard);
            else WriteProblem(moment.Kind);
            Happened?.Invoke(moment);
        }

        private void WriteProblem(PlayMomentKind kind)
        {
            var book = Services.Get<OneShotBook>();
            int number = Play.Problem.Number;
            bool isSolved = kind == PlayMomentKind.Solved;
            if (!isSolved && kind != PlayMomentKind.Unsolved) return;
            if (_day.HasValue && isSolved) book.SolveDay(_day.Value);
            else if (_day.HasValue) book.TryDay(_day.Value);
            else if (isSolved) book.Solve(number);
            else book.Try(number);
            _view.Tries = MarkOf(Play.Problem).Tries;
            Services.Get<SaveSystem>().Save();
        }

        private OneShotMark MarkOf(OneShot problem)
        {
            var book = Services.Get<OneShotBook>();
            return _day.HasValue ? book.MarkOfDay(_day.Value) : book.MarkOf(problem.Number);
        }
    }
}
