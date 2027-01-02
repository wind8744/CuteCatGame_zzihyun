using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// Carom 씬의 진입점이고 판의 길이다 (M2 §5.1, §5.2, §5.8, §5.11): 이어 할 판이 있으면 바로 잇고, 없으면 구슬판에서 시작한다. 놀이마다 처음이면 연습 셋을 지나 모찌의 첫 칸으로 간다.
    /// 첫 실패 뒤부터 연습을 넘길 수 있다. 판을 떠나면 구슬판이고, 타이틀로는 구슬판에서만 나간다 (밤의 벽시계와 같다).
    /// </summary>
    public sealed class CaromScreen : MonoBehaviour
    {
        private const int Mochi = 0;
        private const int FirstStep = 0;
        private const int EvenStep = 1;
        private const int LessonsPerGame = 3;

        // 이긴 샷의 고리와 얼굴을 본 뒤에 결과가 선다 (초)
        private const double ResultAfter = 0.9;

        // 연습이 됐다는 줄을 읽고 다음 배치로 간다 (초)
        private const double NextAfter = 1.3;

        // 연습이 다 끝났다는 줄을 읽고 첫 판으로 간다 (초). 말없이 열리면 아직 연습인 줄 안다.
        private const float ReadySeconds = 2.2f;

        [SerializeField] private CaromScene _table;
        [SerializeField] private CaromLines _lines;
        [SerializeField] private BeadBoard _board;
        [SerializeField] private CaromDuoPanel _duo;
        [SerializeField] private ResultBar _result;
        [SerializeField] private WonBeads _beads;
        [SerializeField] private Button _menu;
        [SerializeField] private Button _skip;

        private ISceneFlow _sceneFlow;
        private CaromBook _book;
        private bool _isResultShown;
        private int _lesson;
        private float _untilMatch;

        /// <summary>지금 몇째 연습인가 (0–5). 판이면 -1 이다.</summary>
        internal int Lesson => _table.Play?.Lesson == null ? -1 : _lesson;

        /// <summary>연습이 끝나고 첫 판이 열리기를 기다리는 중인가.</summary>
        internal bool IsGettingReady { get; private set; }

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _sceneFlow = Services.Get<ISceneFlow>();
            _book = Services.Get<CaromBook>();
        }

        private void OnEnable()
        {
            _menu.onClick.AddListener(OnMenuClicked);
            _skip.onClick.AddListener(OnSkipped);
            _result.Moved += OnNextAsked;
            _result.Repeated += OnRepeated;
            _result.ClockAsked += OnMenuClicked;
            _board.Left += OnLeft;
            _board.Played += OnPlayed;
            _board.Resumed += OnResumed;
            _board.DuoAsked += OnDuoAsked;
            _board.LessonsAsked += Teach;
            _duo.Left += ShowBoard;
            _duo.Played += OnDuoPlayed;
            _duo.Resumed += OnDuoResumed;
        }

        private void OnDisable()
        {
            _menu.onClick.RemoveListener(OnMenuClicked);
            _skip.onClick.RemoveListener(OnSkipped);
            _result.Moved -= OnNextAsked;
            _result.Repeated -= OnRepeated;
            _result.ClockAsked -= OnMenuClicked;
            _board.Left -= OnLeft;
            _board.Played -= OnPlayed;
            _board.Resumed -= OnResumed;
            _board.DuoAsked -= OnDuoAsked;
            _board.LessonsAsked -= Teach;
            _duo.Left -= ShowBoard;
            _duo.Played -= OnDuoPlayed;
            _duo.Resumed -= OnDuoResumed;
        }

        private void Start()
        {
            if (_book.TakeLoss()) Services.Get<SessionNotes>().IsMatchLost = true;
            CaromGoing latest = _book.Latest;
            if (latest != null) Resume(latest);
            else ShowBoard(CaromGame.Four);
        }

        private void Update()
        {
            CaromPlay play = _table.Play;
            if (play == null) return;
            bool canSkip = play.Lesson != null && play.Tries > 0 && play.Stage != CaromStage.Over && !IsGettingReady;
            if (_skip.gameObject.activeSelf != canSkip) _skip.gameObject.SetActive(canSkip);
            if (IsGettingReady)
            {
                _untilMatch -= Time.deltaTime;
                if (_untilMatch <= 0f) OpenFirst(GameOfLesson);
                return;
            }

            if (play.Stage != CaromStage.Over) return;
            if (play.Lesson != null)
            {
                if (play.StageTime >= NextAfter) FollowLesson();
                return;
            }

            if (_isResultShown || play.StageTime < ResultAfter) return;
            ShowResult(play);
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        /// <summary>그 놀이의 연습 셋을 처음부터 한다. 처음 배우는 놀이면 끝나고 모찌의 첫 칸이 열린다.</summary>
        internal void Teach(CaromGame game) => OpenLesson((int)game * LessonsPerGame);

        /// <summary>그 연습부터 한다 (사구 셋, 삼구 셋의 차례).</summary>
        internal void OpenLesson(int lesson)
        {
            ClearTheTable();
            _lesson = lesson;
            _lines.BeginLesson(lesson);
            _table.OpenLesson(lesson);
        }

        /// <summary>그 상대와의 판을 그 씨앗으로 새로 연다.</summary>
        /// <param name="step">목표의 칸 (0–2).</param>
        internal void Open(int rival, CaromGame game, int step, ulong seed, int first)
        {
            ClearTheTable();
            _lines.Begin(rival, game);
            _table.Open(rival, game, step, seed, first);
        }

        /// <summary>모찌와의 사구 3 : 3 을 그 씨앗으로 새로 연다.</summary>
        internal void Open(ulong seed, int first) => Open(Mochi, CaromGame.Four, EvenStep, seed, first);

        /// <summary>둘이서 칠 판을 그 씨앗으로 새로 연다.</summary>
        internal void OpenDuo(CaromDeal deal, ulong seed, int first)
        {
            ClearTheTable();
            _lines.BeginBare();
            _table.OpenDuo(deal, seed, first);
        }

        // 되살릴 수 없는 판이면 그 판만 버리고 구슬판이 그렇다고 말한다
        private void Resume(CaromGoing going)
        {
            ClearTheTable();
            if (!going.IsDuo && going.State.ShotCount == 0) _lines.Begin(going.Cell.Rival, going.Deal.Game);
            else _lines.BeginBare();
            if (_table.TryResume(going)) _lines.SayWaiting();
            else ShowBoard(going.Deal.Game);
        }

        private void ShowBoard(CaromGame game)
        {
            ClearTheTable();
            _table.Close();
            _lines.BeginBare();
            _menu.gameObject.SetActive(false);
            _skip.gameObject.SetActive(false);
            _board.Open(game);
        }

        // 판이나 구슬판이 설 자리를 치운다
        private void ClearTheTable()
        {
            IsGettingReady = false;
            _isResultShown = false;
            _result.Hide();
            _beads.Hide();
            _board.Close();
            _duo.Close();
            _menu.gameObject.SetActive(true);
        }

        private void ShowResult(CaromPlay play)
        {
            _isResultShown = true;
            _menu.gameObject.SetActive(false);
            CaromGoing going = _table.Going;
            int winner = play.Match.Winner;
            if (going.IsDuo)
            {
                _lines.SayAfter();
                _result.ShowDuo(winner, play.ScoreOf(CaromPlay.Me), play.ScoreOf(CaromPlay.Rival));
                return;
            }

            _result.ShowBeads(winner == CaromPlay.Me, play.ScoreOf(CaromPlay.Me), play.ScoreOf(CaromPlay.Rival), _book.TryFindNext(going.Cell, out _));
            _beads.Show(_book, going.Cell, going.IsBeadNew);
        }

        private CaromGame GameOfLesson => (CaromGame)(_lesson / LessonsPerGame);

        // 다시 보러 온 연습이거나 하던 판이 있으면 그것을 접지 않고 구슬판으로 돌아간다
        private void FollowLesson()
        {
            if (_lesson % LessonsPerGame < LessonsPerGame - 1)
            {
                OpenLesson(_lesson + 1);
                return;
            }

            CaromGame game = GameOfLesson;
            bool isFirst = !_book.IsTaught(game) && _book.Solo == null;
            _book.Teach(game);
            Services.Get<SaveSystem>().Save();
            if (!isFirst)
            {
                ShowBoard(game);
                return;
            }

            IsGettingReady = true;
            _untilMatch = ReadySeconds;
            _lines.SayReady();
        }

        // 배운 것을 처음 써 보는 판이다. 길이 안 보이는 배치를 만나지 않게 재어 고른 씨앗으로 연다. 그 뒤의 판은 늘 새로 뽑는다.
        private void OpenFirst(CaromGame game) => Open(Mochi, game, FirstStep, _table.Hall.FirstSeedIn(game), CaromPlay.Me);

        // 진 쪽이 먼저 친다
        private void Open(CaromCell cell) => Open(cell.Rival, cell.Game, cell.Step, NewSeed(), _book.FirstIn(cell.Game));

        private void OpenDuo(CaromDeal deal) => OpenDuo(deal, NewSeed(), _book.DuoFirst);

        private void OnSkipped() => FollowLesson();

        private static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks;

        private void OnPlayed(CaromCell cell)
        {
            if (_book.IsTaught(cell.Game))
            {
                Open(cell);
                return;
            }

            // 하던 판은 접겠다고 답했다. 연습은 적히지 않으므로 지금 치운다.
            if (_book.Solo != null)
            {
                _book.Clear(_book.Solo);
                Services.Get<SaveSystem>().Save();
            }

            Teach(cell.Game);
        }

        private void OnResumed() => Resume(_book.Solo);

        private void OnDuoAsked(CaromGame game)
        {
            _board.Close();
            _duo.Open(game);
        }

        // 고른 것은 판을 열 때의 쓰기에 함께 들어간다
        private void OnDuoPlayed(CaromDeal deal)
        {
            _book.Choose(deal);
            OpenDuo(deal);
        }

        private void OnDuoResumed() => Resume(_book.Duo);

        private void OnNextAsked()
        {
            if (_book.TryFindNext(_table.Going.Cell, out CaromCell next)) Open(next);
        }

        private void OnRepeated()
        {
            CaromGoing going = _table.Going;
            if (going.IsDuo) OpenDuo(going.Deal);
            else Open(going.Cell);
        }

        private void OnMenuClicked()
        {
            if (_table.Play == null) return;
            ShowBoard(_table.Play.Setup.Game);
        }

        private async void OnLeft()
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;

            // 부르는 동안 판을 열면 그 판을 둔 채 타이틀로 간다
            _board.Shut(true);
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
                _board.Shut(false);
            }
        }
    }
}
