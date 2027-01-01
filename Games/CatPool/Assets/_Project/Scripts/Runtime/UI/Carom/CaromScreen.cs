using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// Carom 씬의 진입점이고 연습과 판의 길이다 (M2 §5.8): 놀이마다 연습 셋을 지나 모찌의 첫 칸으로 간다. 첫 실패 뒤부터 연습을 넘길 수 있다.
    /// 지금은 들어오면 사구의 연습부터다 (M2 S3). 상대와 놀이를 고르는 구슬판과, 연습을 마쳤는지의 기록은 S4 가 이 앞에 놓는다. 타이틀에는 아직 오는 길이 없다.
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
        [SerializeField] private ResultBar _result;
        [SerializeField] private Button _menu;
        [SerializeField] private Button _skip;

        private ISceneFlow _sceneFlow;
        private bool _isResultShown;
        private int _rival;
        private CaromGame _game;
        private int _step;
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
        }

        private void OnEnable()
        {
            _menu.onClick.AddListener(OnLeft);
            _skip.onClick.AddListener(OnSkipped);
            _result.Repeated += OnRepeated;
            _result.ClockAsked += OnLeft;
        }

        private void OnDisable()
        {
            _menu.onClick.RemoveListener(OnLeft);
            _skip.onClick.RemoveListener(OnSkipped);
            _result.Repeated -= OnRepeated;
            _result.ClockAsked -= OnLeft;
        }

        private void Start()
        {
            Teach(CaromGame.Four);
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
                if (_untilMatch <= 0f) OpenFirst((CaromGame)(_lesson / LessonsPerGame));
                return;
            }

            if (play.Stage != CaromStage.Over) return;
            if (play.Lesson != null)
            {
                if (play.StageTime >= NextAfter) FollowLesson();
                return;
            }

            if (_isResultShown || play.StageTime < ResultAfter) return;
            _isResultShown = true;
            _result.Show(play.Match.Winner == CaromPlay.Me, play.ScoreOf(CaromPlay.Me), play.ScoreOf(CaromPlay.Rival), false, false);
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        /// <summary>그 놀이의 연습 셋을 처음부터 한다. 끝나면 모찌의 첫 칸이 열린다.</summary>
        internal void Teach(CaromGame game) => OpenLesson((int)game * LessonsPerGame);

        /// <summary>그 연습부터 한다 (사구 셋, 삼구 셋의 차례).</summary>
        internal void OpenLesson(int lesson)
        {
            _lesson = lesson;
            IsGettingReady = false;
            _isResultShown = false;
            _result.Hide();
            _lines.BeginLesson(lesson);
            _table.OpenLesson(lesson);
        }

        /// <summary>그 상대와의 판을 그 씨앗으로 새로 연다.</summary>
        /// <param name="step">목표의 칸 (0–2).</param>
        internal void Open(int rival, CaromGame game, int step, ulong seed, int first)
        {
            _rival = rival;
            _game = game;
            _step = step;
            IsGettingReady = false;
            _isResultShown = false;
            _result.Hide();
            _lines.Begin(rival, game);
            _table.Open(rival, game, step, seed, first);
        }

        /// <summary>모찌와의 사구 3 : 3 을 그 씨앗으로 새로 연다.</summary>
        internal void Open(ulong seed, int first) => Open(Mochi, CaromGame.Four, EvenStep, seed, first);

        private void FollowLesson()
        {
            if (_lesson % LessonsPerGame < LessonsPerGame - 1)
            {
                OpenLesson(_lesson + 1);
                return;
            }

            IsGettingReady = true;
            _untilMatch = ReadySeconds;
            _lines.SayReady();
        }

        // 배운 것을 처음 써 보는 판이다. 길이 안 보이는 배치를 만나지 않게 재어 고른 씨앗으로 연다. 그 뒤의 판은 늘 새로 뽑는다.
        private void OpenFirst(CaromGame game) => Open(Mochi, game, FirstStep, _table.Hall.FirstSeedIn(game), CaromPlay.Me);

        private void OnSkipped() => FollowLesson();

        private static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks;

        // 진 쪽이 먼저 친다
        private void OnRepeated() => Open(_rival, _game, _step, NewSeed(), 1 - _table.Play.Match.Winner);

        private async void OnLeft()
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
