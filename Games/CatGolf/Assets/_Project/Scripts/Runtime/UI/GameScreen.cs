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
    /// Game 씬의 진입점: GameFlow 가 가리키는 단계를 보인다. 홀을 읽어 열고, 넣은 순간 기록하고, 결과 띠를 올리고, 다음으로 넘긴다. 일시정지도 여기서 여닫는다.
    /// 앞뒤 홀과 느린 시간의 단추, 화살표와 T 키는 해 보는 동안의 도구라 개발 빌드에서만 듣는다.
    /// </summary>
    public sealed class GameScreen : MonoBehaviour
    {
        // 넣은 뒤 이만큼 지나야 누름이 다음 홀로 넘긴다 (허브 §4.1)
        private const float NextDelay = 1.2f;

        // 컵 소리와 고양이가 먼저다. 띠는 그 뒤에 올라온다.
        private const float ResultDelay = 0.45f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private HoleView _view;
        [SerializeField] private HoleAudio _audio;
        [SerializeField] private HoleHud _hud;
        [SerializeField] private HoleCard _card;
        [SerializeField] private ResultBand _result;
        [SerializeField] private PausePanel _pause;
        [SerializeField] private DailySetAsset _daily;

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

        /// <summary>열린 홀의 번호. 오늘의 홀이면 바탕이 된 홀의 것이다.</summary>
        public int HoleNumber { get; private set; }

        /// <summary>방금 끝낸 홀(또는 엔딩)에서 새로 얻은 것. 다음에 끝낼 때까지 남고, 아직 끝낸 것이 없으면 null 이다.</summary>
        public HoleNews News { get; private set; }

        /// <summary>"이 홀은 나중에" 를 보일 때인가.</summary>
        public bool CanSkip => _flow.Step == FlowStep.Hole && !_runner.Play.Session.IsHoled && _flow.CanSkip(_runner.Play.Session.Strokes);

        /// <summary>일시정지 판이 떠 있다.</summary>
        public bool IsPaused => _pause.IsShown;

        /// <summary>해 보는 동안의 도구를 보인다. 테스트가 출시 빌드의 모습으로 바꿔 끼운다.</summary>
        internal bool HasTools { get; set; }

        private bool CanGoOn => _sinceHoled >= NextDelay;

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
            _result.RestartPressed += OnRestartPressed;
            _result.NextPressed += OnNextPressed;
            _pause.ResumePressed += Resume;
            _pause.RestartPressed += OnRestartPressed;
            _pause.TitlePressed += OnTitlePressed;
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
            if (_runner.Play == null) return;
            if (_restartKey.WasPressedThisFrame()) OnRestartPressed();
            if (HasTools) ReadToolKeys();
            _hud.Show(_runner.Play);
            UpdateResult();
        }

        private void OnDisable()
        {
            _hud.RestartPressed -= OnRestartPressed;
            _hud.PausePressed -= OnPausePressed;
            _result.RestartPressed -= OnRestartPressed;
            _result.NextPressed -= OnNextPressed;
            _pause.ResumePressed -= Resume;
            _pause.RestartPressed -= OnRestartPressed;
            _pause.TitlePressed -= OnTitlePressed;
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
            News = _flow.Skip(_runner.Play.Session.Strokes);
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
            switch (_flow.Step)
            {
                case FlowStep.Hole:
                    OpenHole();
                    break;
                case FlowStep.Story:
                    ShowStory();
                    break;
                case FlowStep.Ending:
                    ShowEnding();
                    break;
                default:
                    GoToTitle();
                    break;
            }
        }

        private void OpenHole()
        {
            HoleVariant variant = _flow.IsDaily ? _daily.VariantOf(_flow.DailyDay) : null;
            int number = variant?.Number ?? _flow.HoleNumber;
            HoleAsset hole = _shelf.Take(number);
            if (hole == null)
            {
                // 못 읽은 홀 앞에 세워 두지 않는다: 타이틀에서 다른 홀로 갈 수 있다
                _flow.GoToTitle();
                GoToTitle();
                return;
            }

            HoleNumber = number;
            _stamp = hole.Stamp;
            _isSettled = false;
            HoleData room = hole.ToHole();
            ClearResult();
            _runner.Open(variant == null ? room : variant.Apply(room), hole.ShowsWholePath);
            FollowYesterday();
            _view.Show(number, hole.Picture, variant != null && variant.IsFlipped);
            _hud.ShowHole(number);
            _card.Show(number, _runner.Play);
        }

        // 코스 사이의 그림의 자리 (_flow.Story). 그릴 것이 아직 없어 바로 넘긴다.
        private void ShowStory()
        {
            _flow.EndStory();
            ShowStep();
        }

        // 엔딩의 자리. 그릴 것이 아직 없어 본 것으로 친다.
        private void ShowEnding()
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

        // 넣은 판을 한 번 기록하고 저장한다. 판을 떠나거나 되돌리는 길은 모두 여기를 먼저 지난다.
        private void Settle()
        {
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
            _runner.IsPullForward = _settings.IsPullForward;
        }

        private void OnHappened(GolfMoment moment)
        {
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
            if (_result.IsShown || _sinceHoled < ResultDelay) return;
            _hud.ShowBottom(false);
            _result.Show(ResultOf(_runner.Play));
        }

        private void ClearResult()
        {
            _sinceHoled = 0f;
            _result.Hide();
            _hud.ShowBottom(true);
        }

        private void OnRestartPressed()
        {
            Resume();
            Settle();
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
            _pause.Show(HoleNumber, HasTools, _runner.IsAutoSlowOn);
        }

        private void Resume()
        {
            if (!IsPaused) return;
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

        private void OnNextPressed()
        {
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
            if (CanGoOn) OnNextPressed();
        }
    }
}
