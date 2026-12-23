using System;
using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.View;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// Game 씬의 진입점: 홀을 하나씩 읽어 열고, 넣으면 결과 띠를 올리고, 다음 홀로 넘긴다. 일시정지도 여기서 여닫는다.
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

        private HoleShelf _shelf;
        private GameFlow _flow;
        private ISceneFlow _sceneFlow;
        private InputAction _restartKey;
        private InputAction _nextKey;
        private InputAction _previousKey;
        private InputAction _slowKey;
        private float _sinceHoled;

        /// <summary>열린 홀의 번호.</summary>
        public int HoleNumber => _flow.HoleNumber;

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
            _pause.NextPressed += OnNextPressed;
            _pause.PreviousPressed += OnPreviousPressed;
            _pause.SlowPressed += OnSlowPressed;
            _runner.TouchedAfterHole += OnTouchedAfterHole;
            _restartKey.Enable();
            _nextKey.Enable();
            _previousKey.Enable();
            _slowKey.Enable();
        }

        private void Start()
        {
            Open(_flow.HoleNumber);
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
            _pause.NextPressed -= OnNextPressed;
            _pause.PreviousPressed -= OnPreviousPressed;
            _pause.SlowPressed -= OnSlowPressed;
            _runner.TouchedAfterHole -= OnTouchedAfterHole;
            _restartKey.Disable();
            _nextKey.Disable();
            _previousKey.Disable();
            _slowKey.Disable();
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

        /// <summary>그 번호의 홀을 연다. 읽지 못하면 지금 홀에 머문다.</summary>
        public void Open(int number)
        {
            HoleAsset hole = _shelf.Take(number);
            if (hole == null) return;
            Resume();
            _flow.HoleNumber = number;
            ClearResult();
            _runner.Open(hole.ToHole(), hole.ShowsWholePath);
            _view.Show(number, hole.Picture);
            _hud.ShowHole(number);
            _card.Show(number, _runner.Play);
        }

        private void ReadToolKeys()
        {
            if (_nextKey.WasPressedThisFrame()) OnNextPressed();
            if (_previousKey.WasPressedThisFrame()) OnPreviousPressed();
            if (_slowKey.WasPressedThisFrame()) OnSlowPressed();
        }

        private void UpdateResult()
        {
            if (!_runner.Play.Session.IsHoled)
            {
                ClearResult();
                return;
            }

            _sinceHoled += Time.deltaTime;
            _result.SetCanGoOn(CanGoOn);
            if (_result.IsShown || _sinceHoled < ResultDelay) return;
            _hud.ShowBottom(false);
            _result.Show(new HoleResult(HoleNumber, _runner.Play.Field.Hole.Par, _runner.Play.Session.Strokes));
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
            _runner.Restart();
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

        private async void OnTitlePressed()
        {
            if (_sceneFlow.IsLoading) return;
            try
            {
                Resume();
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }

        private void OnNextPressed()
        {
            Open(HoleNumbers.Step(HoleNumber, 1));
        }

        private void OnPreviousPressed()
        {
            Open(HoleNumbers.Step(HoleNumber, -1));
        }

        private void OnSlowPressed()
        {
            _runner.IsAutoSlowOn = !_runner.IsAutoSlowOn;
            _pause.ShowSlow(_runner.IsAutoSlowOn);
        }

        private void OnTouchedAfterHole()
        {
            if (CanGoOn) OnNextPressed();
        }
    }
}
