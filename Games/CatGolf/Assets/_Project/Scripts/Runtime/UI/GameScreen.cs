using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// Game 씬의 진입점: 홀을 하나씩 읽어 열고 다음 홀로 넘긴다. 앞뒤 홀과 느린 시간의 단추, 키보드는 해 보는 동안의 도구다.
    /// 결과 띠와 일시정지는 S3 과 S5 에서 붙는다.
    /// </summary>
    public sealed class GameScreen : MonoBehaviour
    {
        // 넣은 뒤 이만큼 지나야 누름이 다음 홀로 넘긴다 (허브 §4.1)
        private const float NextDelay = 1.2f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private HoleHud _hud;

        private HoleShelf _shelf;
        private GameFlow _flow;
        private InputAction _restartKey;
        private InputAction _nextKey;
        private InputAction _previousKey;
        private InputAction _slowKey;
        private float _sinceHoled;

        /// <summary>열린 홀의 번호.</summary>
        public int HoleNumber => _flow.HoleNumber;

        private bool CanGoOn => _sinceHoled >= NextDelay;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _shelf = Services.Get<HoleShelf>();
            _flow = Services.Get<GameFlow>();

            // 화면의 손가락(IA_UI)과 다른 액션이다: 키보드가 다시 묶여도 쥔 손가락은 풀리지 않는다
            _restartKey = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _nextKey = new InputAction("Next", InputActionType.Button, "<Keyboard>/rightArrow");
            _previousKey = new InputAction("Previous", InputActionType.Button, "<Keyboard>/leftArrow");
            _slowKey = new InputAction("Slow", InputActionType.Button, "<Keyboard>/t");
        }

        private void OnEnable()
        {
            _hud.RestartPressed += _runner.Restart;
            _hud.NextPressed += OnNextPressed;
            _hud.PreviousPressed += OnPreviousPressed;
            _hud.SlowPressed += OnSlowPressed;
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
            if (_restartKey.WasPressedThisFrame()) _runner.Restart();
            if (_nextKey.WasPressedThisFrame()) OnNextPressed();
            if (_previousKey.WasPressedThisFrame()) OnPreviousPressed();
            if (_slowKey.WasPressedThisFrame()) OnSlowPressed();
            _sinceHoled = _runner.Play.Session.IsHoled ? _sinceHoled + Time.deltaTime : 0f;
            _hud.Show(_runner.Play, CanGoOn);
        }

        private void OnDisable()
        {
            _hud.RestartPressed -= _runner.Restart;
            _hud.NextPressed -= OnNextPressed;
            _hud.PreviousPressed -= OnPreviousPressed;
            _hud.SlowPressed -= OnSlowPressed;
            _runner.TouchedAfterHole -= OnTouchedAfterHole;
            _restartKey.Disable();
            _nextKey.Disable();
            _previousKey.Disable();
            _slowKey.Disable();
        }

        private void OnDestroy()
        {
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
            _flow.HoleNumber = number;
            _sinceHoled = 0f;
            _runner.Open(hole.ToHole(), hole.ShowsWholePath);
            _hud.ShowHole(number);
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
        }

        private void OnTouchedAfterHole()
        {
            if (CanGoOn) OnNextPressed();
        }
    }
}
