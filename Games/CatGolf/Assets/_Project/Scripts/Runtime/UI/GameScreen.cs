using System;
using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// Game 씬의 진입점: GameFlow 가 가리키는 단계를 보인다. 홀을 읽어 열고, 넣은 순간 기록하고, 결과 띠를 올리고, 다음으로 넘긴다. 일시정지와 그 위의 규칙서와 설정도 여기서 여닫는다. 코스 사이의 그림과 엔딩은 홀 위에 덮인다.
    /// 앞뒤 홀과 느린 시간의 단추, 화살표와 T 키는 해 보는 동안의 도구라 개발 빌드에서만 듣는다.
    /// </summary>
    public sealed class GameScreen : MonoBehaviour
    {
        // 덮치던 손가락이 결과까지 넘기지 않게 잠깐 듣지 않는다 (허브 §4.1)
        private const float DeafTime = 0.3f;

        // 컵 소리와 고양이가 먼저다. 띠는 그 뒤에 올라온다.
        private const float ResultDelay = 0.45f;

        // 도장이 남았어도 이때부터는 한 번에 넘어간다. 그 앞에서는 첫 누름이 남은 도장을 찍고 다음 누름이 넘긴다.
        private const float NextDelay = 1.2f;

        private const int NoHole = 0;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private HoleView _view;
        [SerializeField] private HoleAudio _audio;
        [SerializeField] private HoleHud _hud;
        [SerializeField] private HoleCard _card;
        [SerializeField] private ResultBand _result;
        [SerializeField] private PausePanel _pause;
        [SerializeField] private DailySetAsset _daily;
        [SerializeField] private StoryScreen _story;
        [SerializeField] private EndingScreen _ending;
        [SerializeField] private RulebookPanel _book;
        [SerializeField] private SettingsPanel _settingsPanel;

        private HoleShelf _shelf;
        private GameFlow _flow;
        private ISceneFlow _sceneFlow;
        private GolfSettings _settings;
        private GhostBook _ghosts;
        private SaveSystem _saves;
        private string _stamp;
        private bool _isSettled;
        private InputAction _restartKey;
        private InputAction _nextKey;
        private InputAction _previousKey;
        private InputAction _slowKey;
        private float _sinceHoled;
        private int _nextNumber = NoHole;

        /// <summary>열린 홀의 번호. 오늘의 홀이면 바탕이 된 홀의 것이다.</summary>
        public int HoleNumber { get; private set; }

        /// <summary>방금 끝낸 홀(또는 엔딩)에서 새로 얻은 것. 다음에 끝낼 때까지 남고, 아직 끝낸 것이 없으면 null 이다.</summary>
        public HoleNews News { get; private set; }

        /// <summary>"이 홀은 나중에" 를 보일 때인가. 공이 구르는 동안은 아니다: 덮치려는 손가락 밑에 단추가 나타나거나, 떠난 홀의 공이 다음 홀에서 들어가면 안 된다.</summary>
        public bool CanSkip => _flow.Step == FlowStep.Hole && _runner.Play != null && _runner.Play.Session.CanTap && _flow.CanSkip(SkipStrokes);

        /// <summary>일시정지 판이 떠 있다.</summary>
        public bool IsPaused => _pause.IsShown;

        /// <summary>일시정지 위에 규칙서나 설정이 떠 있다.</summary>
        public bool IsWindowOpen => _book.Window.IsOpen || _settingsPanel.Window.IsOpen;

        /// <summary>해 보는 동안의 도구를 보인다. 테스트가 출시 빌드의 모습으로 바꿔 끼운다.</summary>
        internal bool HasTools { get; set; }

        // 아직 못 넘은 홀에서는 다시 하기로 되돌린 판의 타수도 센다: 바로 다시 하는 사람도 막힌 사람이다
        private int SkipStrokes => Services.Get<CourseProgress>().MarkOf(HoleNumber).IsPassed ? _runner.Play.Session.Strokes : _runner.Play.TotalStrokes;

        private bool CanGoOn => _result.IsSettled || (_result.IsShown && _sinceHoled >= NextDelay);

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            HasTools = Debug.isDebugBuild;
            _shelf = Services.Get<HoleShelf>();
            _flow = Services.Get<GameFlow>();
            _sceneFlow = Services.Get<ISceneFlow>();
            _settings = Services.Get<GolfSettings>();
            _ghosts = Services.Get<GhostBook>();
            _saves = Services.Get<SaveSystem>();
            ApplySettings();

            // 화면의 손가락(IA_UI)과 다른 액션이다: 키보드가 다시 묶여도 쥔 손가락은 풀리지 않는다
            _restartKey = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _nextKey = new InputAction("Next", InputActionType.Button, "<Keyboard>/rightArrow");
            _previousKey = new InputAction("Previous", InputActionType.Button, "<Keyboard>/leftArrow");
            _slowKey = new InputAction("Slow", InputActionType.Button, "<Keyboard>/t");
        }

        private void OnEnable()
        {
            _hud.RestartPressed += OnRestartPressed;
            _hud.PausePressed += OnPausePressed;
            _hud.LaterPressed += OnLaterPressed;
            _result.RestartPressed += OnRestartPressed;
            _result.NextPressed += OnNextPressed;
            _pause.ResumePressed += Resume;
            _pause.RestartPressed += OnRestartPressed;
            _pause.TitlePressed += OnTitlePressed;
            _pause.BookPressed += OnBookPressed;
            _pause.SettingsPressed += _settingsPanel.Window.Open;
            _book.Closed += _book.Window.Close;
            _book.HolePicked += OnHolePicked;
            _book.EndingPicked += OnEndingPicked;
            _book.BallChosen += OnBallChosen;
            _settingsPanel.Closed += _settingsPanel.Window.Close;
            _story.Finished += OnStoryFinished;
            _ending.CreditsOpened += _flow.SeeEnding;
            _ending.Finished += OnEndingFinished;
            _pause.NextPressed += OnToolNextPressed;
            _pause.PreviousPressed += OnPreviousPressed;
            _pause.SlowPressed += OnSlowPressed;
            _runner.TouchedAfterHole += OnTouchedAfterHole;
            _runner.Happened += OnHappened;
            _settings.Changed += ApplySettings;
            _restartKey.Enable();
            _nextKey.Enable();
            _previousKey.Enable();
            _slowKey.Enable();
        }

        private void Start()
        {
            // 타이틀을 거치지 않고 이 씬을 바로 열었다 (에디터)
            if (_flow.Step == FlowStep.Title) _flow.Continue();
            ShowStep();
        }

        private void Update()
        {
            PrepareRoom();

            // 그림이나 엔딩이 덮고 있으면 밑의 홀은 끝난 판이다
            if (_runner.Play == null || _flow.Step != FlowStep.Hole) return;
            if (_restartKey.WasPressedThisFrame()) OnRestartPressed();
            if (HasTools) ReadToolKeys();
            _hud.Show(_runner.Play);
            _hud.ShowLater(CanSkip);
            UpdateResult();
        }

        private void OnDisable()
        {
            _hud.RestartPressed -= OnRestartPressed;
            _hud.PausePressed -= OnPausePressed;
            _hud.LaterPressed -= OnLaterPressed;
            _result.RestartPressed -= OnRestartPressed;
            _result.NextPressed -= OnNextPressed;
            _pause.ResumePressed -= Resume;
            _pause.RestartPressed -= OnRestartPressed;
            _pause.TitlePressed -= OnTitlePressed;
            _pause.BookPressed -= OnBookPressed;
            _pause.SettingsPressed -= _settingsPanel.Window.Open;
            _book.Closed -= _book.Window.Close;
            _book.HolePicked -= OnHolePicked;
            _book.EndingPicked -= OnEndingPicked;
            _book.BallChosen -= OnBallChosen;
            _settingsPanel.Closed -= _settingsPanel.Window.Close;
            _story.Finished -= OnStoryFinished;
            _ending.CreditsOpened -= _flow.SeeEnding;
            _ending.Finished -= OnEndingFinished;
            _pause.NextPressed -= OnToolNextPressed;
            _pause.PreviousPressed -= OnPreviousPressed;
            _pause.SlowPressed -= OnSlowPressed;
            _runner.TouchedAfterHole -= OnTouchedAfterHole;
            _runner.Happened -= OnHappened;
            _settings.Changed -= ApplySettings;
            _restartKey.Disable();
            _nextKey.Disable();
            _previousKey.Disable();
            _slowKey.Disable();
        }

        // 앱이 뒤로 갔다. 다시 돌아오지 못할 수 있으니 지금까지를 남긴다.
        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused) return;
            Settle();
            _saves.Save();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            _restartKey.Dispose();
            _nextKey.Dispose();
            _previousKey.Dispose();
            _slowKey.Dispose();
            _shelf.Release();
        }

        /// <summary>못 넣은 홀을 두고 다음으로 간다. CanSkip 일 때만 부른다.</summary>
        public void Skip()
        {
            News = _flow.Skip(SkipStrokes);
            _flow.Next();
            ShowStep();
        }

        /// <summary>잠겼어도 그 번호의 홀을 연다 (개발 도구와 테스트).</summary>
        internal void Open(int number)
        {
            _flow.GoTo(number);
            ShowStep();
        }

        private void ShowStep()
        {
            Resume();
            if (_flow.Step != FlowStep.Hole) StopRound();
            switch (_flow.Step)
            {
                case FlowStep.Hole:
                    OpenHole();
                    break;
                case FlowStep.Story:
                    Prepare(_flow.HoleNumber);
                    _story.Show(_flow.Story);
                    break;
                case FlowStep.Ending:
                    _ending.Show(_flow.IsEndingSeen);
                    break;
                default:
                    GoToTitle();
                    break;
            }
        }

        // 홀을 떠난다. 구르던 공이 그림이나 타이틀로 가는 사이에 들어가거나 소리를 남기지 않게 되돌리고, 쥔 손가락은 놓는다.
        private void StopRound()
        {
            _audio.Close();
            if (_runner.Play == null) return;
            _runner.Drop();
            if (_runner.Play.Session.IsRolling) _runner.Restart();
        }

        // 다음 홀을 미리 읽고 방을 뒤에서 만든다. 결과 띠와 이야기의 그림이 떠 있는 동안이다.
        private void Prepare(int number)
        {
            _nextNumber = number;
            _shelf.Prepare(number);
        }

        private void PrepareRoom()
        {
            if (_nextNumber == NoHole || !_shelf.TryPeekNext(_nextNumber, out HoleAsset next)) return;
            _nextNumber = NoHole;
            _runner.Prepare(next.Text);
        }

        private void ForgetNext()
        {
            _nextNumber = NoHole;
            _shelf.ForgetNext();
            _runner.ForgetPrepared();
        }

        private void OpenHole()
        {
            HoleVariant variant = _flow.IsDaily ? _daily.VariantOf(_flow.DailyDay) : null;
            int number = variant?.Number ?? _flow.HoleNumber;
            HoleAsset hole = _shelf.Take(number);
            if (hole == null || Services.Get<HeroWardrobe>().Take(Services.Get<BallChoice>().Fur) == null)
            {
                // 홀이나 고양이를 못 읽었으면 그 앞에 세워 두지 않는다: 타이틀에서 다른 홀로 갈 수 있다
                _flow.GoToTitle();
                ShowStep();
                return;
            }

            HoleNumber = number;
            _stamp = hole.Stamp;
            _isSettled = false;
            _nextNumber = NoHole;
            ClearResult();
            if (variant == null) _runner.Open(hole.Text, hole.ShowsWholePath);
            else _runner.Open(variant.Apply(hole.ToHole()), hole.ShowsWholePath);
            FollowYesterday();
            _view.Show(number, hole.Picture, variant != null && variant.IsFlipped);
            _audio.Open(number);
            _hud.ShowHole(number);
            _card.Show(number, _flow.RuleKeyOf(number), HasTrick(variant), _runner.Play);
        }

        // 오늘의 홀에는 발바닥 도장이 없다. 그날의 가장 적은 타수로 안다.
        private bool HasTrick(HoleVariant variant)
        {
            if (variant == null) return _flow.HasTrick(HoleNumber);
            return Services.Get<DailyDiary>().TryGet(_flow.DailyDay, out DailyMark mark) && HoleNumbers.IsBest(HoleNumber, mark.BestStrokes);
        }

        // 홀이 먼저 열리고 그림은 그 위에서 옅어진다
        private void OnStoryFinished()
        {
            _flow.EndStory();
            ShowStep();
        }

        // 엔딩의 화면은 타이틀의 씬이 올 때까지 그대로 덮고 있다
        private void OnEndingFinished()
        {
            News = _flow.EndEnding();
            ShowStep();
        }

        // 오늘의 홀에는 어제의 나가 없다: 날마다 다른 홀이다
        private void FollowYesterday()
        {
            if (_flow.IsDaily) return;
            if (!_runner.TryFollow(_ghosts.Find(HoleNumber, _stamp))) _ghosts.Discard(HoleNumber);
        }

        // 넣은 판을 한 번 기록하고 저장한다. 판을 떠나거나 되돌리는 길은 모두 여기를 먼저 지난다. 이미 떠난 판은 적지 않는다.
        private void Settle()
        {
            if (_flow.Step != FlowStep.Hole) return;
            HolePlay play = _runner.Play;
            if (_isSettled || play == null || !play.Session.IsHoled) return;
            _isSettled = true;
            News = _flow.Finish(ResultOf(play), _stamp, play.Session.Records);
        }

        private HoleResult ResultOf(HolePlay play)
        {
            return new HoleResult(HoleNumber, play.Field.Hole.Par, play.Session.Strokes);
        }

        private void ApplySettings()
        {
            _runner.IsAutoSlowOn = _settings.IsAutoSlowOn;
            _runner.IsSlowerOn = _settings.IsSlowerOn;
            _runner.IsPullForward = _settings.IsPullForward;
        }

        private void OnHappened(GolfMoment moment)
        {
            if (_flow.Step != FlowStep.Hole) return;
            if (moment.Kind == MomentKind.Tapped) _flow.CountTap(_runner.Play.Session.Strokes);
            else if (moment.Kind == MomentKind.Splashed) _flow.CountSplash();
        }

        private void ReadToolKeys()
        {
            if (_nextKey.WasPressedThisFrame()) OnToolNextPressed();
            if (_previousKey.WasPressedThisFrame()) OnPreviousPressed();
            if (_slowKey.WasPressedThisFrame()) OnSlowPressed();
        }

        private void UpdateResult()
        {
            if (!_runner.Play.Session.IsHoled)
            {
                _isSettled = false;
                ClearResult();
                return;
            }

            Settle();
            _sinceHoled += Time.deltaTime;
            _result.SetCanGoOn(CanGoOn);
            if (!_result.IsShown && _sinceHoled >= ResultDelay) ShowResult();
        }

        private void ShowResult()
        {
            _hud.ShowBottom(false);

            // 새 소식이 카드의 자리에 뜬다
            _card.Hide();
            if (!_flow.IsDaily && HoleNumber < HoleNumbers.Last) Prepare(HoleNumber + 1);
            _result.Show(ResultOf(_runner.Play), Services.Get<CourseProgress>().MarkOf(HoleNumber), News, HoleNumbers.BestStrokesOf(HoleNumber), _flow.IsDaily, !_flow.IsDaily && HoleNumbers.IsCourseEnd(HoleNumber));
        }

        private void ClearResult()
        {
            _sinceHoled = 0f;
            _result.Hide();
            _hud.ShowBottom(true);
        }

        private void OnRestartPressed()
        {
            // 두 손가락이 "다음" 과 "다시" 를 함께 눌렀다. 떠난 판은 되돌릴 것이 없다.
            if (_flow.Step != FlowStep.Hole) return;
            Resume();
            Settle();
            ForgetNext();
            _runner.Restart();
            if (_isSettled) FollowYesterday();
            _isSettled = false;
            ClearResult();
        }

        // 화면의 시간이 서므로 공도 고양이도 그 자리에 있다. 쥐고 있던 손가락은 놓은 것으로 친다.
        private void OnPausePressed()
        {
            _runner.Drop();
            Time.timeScale = 0f;
            _audio.SetPaused(true);
            _card.Hide();
            _pause.Show(HoleNumber, _flow.RuleKeyOf(HoleNumber), HasTools, _runner.IsAutoSlowOn);
        }

        private void Resume()
        {
            if (!IsPaused) return;
            _book.Window.CloseNow();
            _settingsPanel.Window.CloseNow();
            _pause.Hide();
            _audio.SetPaused(false);
            Time.timeScale = 1f;
        }

        private void OnTitlePressed()
        {
            Settle();
            _flow.GoToTitle();
            ShowStep();
        }

        private void OnBookPressed()
        {
            _book.Open(HoleNumber);
        }

        private void OnHolePicked(int number)
        {
            Settle();
            if (_flow.Step == FlowStep.Hole && _flow.TryPick(number)) ShowStep();
        }

        private void OnEndingPicked()
        {
            Settle();
            if (_flow.Step == FlowStep.Hole && _flow.TryReplayEnding()) ShowStep();
        }

        private void OnBallChosen()
        {
            _view.BallKind = Services.Get<BallChoice>().Ball;
        }

        private void OnLaterPressed()
        {
            if (CanSkip) Skip();
        }

        private async void GoToTitle()
        {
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

        // 두 손가락이 한 프레임에 눌러도 한 홀만 넘어간다
        private void OnNextPressed()
        {
            if (_flow.Step != FlowStep.Hole || !_runner.Play.Session.IsHoled) return;
            Settle();
            _flow.Next();
            ShowStep();
        }

        private void OnToolNextPressed()
        {
            Open(HoleNumbers.Step(HoleNumber, 1));
        }

        private void OnPreviousPressed()
        {
            Open(HoleNumbers.Step(HoleNumber, -1));
        }

        private void OnSlowPressed()
        {
            _settings.SetAutoSlow(!_settings.IsAutoSlowOn);
            _pause.ShowSlow(_settings.IsAutoSlowOn);
        }

        private void OnTouchedAfterHole()
        {
            if (_flow.Step != FlowStep.Hole || _sinceHoled < DeafTime) return;
            if (CanGoOn)
            {
                OnNextPressed();
                return;
            }

            // 첫 누름은 남은 것을 곧장 보이고, 다음 누름이 넘긴다
            if (!_result.IsShown) ShowResult();
            _result.Hurry();
        }
    }
}
