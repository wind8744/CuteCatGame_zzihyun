using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 진행 (S1b): 아홉 홀을 단추와 키로 넘긴다. 저장도 메뉴도 없다. 정식 진행은 S3 과 S5 에서 만든다.</summary>
    public sealed class ProtoGame : MonoBehaviour
    {
        // 넣은 뒤 이만큼 지나야 누름이 다음 홀로 넘긴다 (허브 §4.1)
        private const float NextDelay = 1.2f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private ProtoHud _hud;
        [SerializeField] private ProtoHolesAsset _holes;

        private InputAction _restartKey;
        private InputAction _nextKey;
        private InputAction _previousKey;
        private InputAction _slowKey;
        private float _sinceHoled;

        /// <summary>열린 홀의 차례 (0부터).</summary>
        public int Index { get; private set; }
        public int HoleCount => _holes.Count;
        public int HoleNumber => _holes[Index].Number;

        private bool CanGoOn => _sinceHoled >= NextDelay;

        private void Awake()
        {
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
            Open(0);
        }

        private void Update()
        {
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
        }

        /// <summary>그 차례의 홀을 연다. 끝에서 넘기면 처음으로 돈다.</summary>
        public void Open(int index)
        {
            Index = (index + _holes.Count) % _holes.Count;
            ProtoHolesAsset.Entry hole = _holes[Index];
            _sinceHoled = 0f;
            _runner.Open(HoleText.Parse(hole.Text), hole.ShowsWholePath);
            _hud.ShowHole(hole.Number);
        }

        private void OnNextPressed()
        {
            Open(Index + 1);
        }

        private void OnPreviousPressed()
        {
            Open(Index - 1);
        }

        private void OnSlowPressed()
        {
            _runner.IsAutoSlowOn = !_runner.IsAutoSlowOn;
        }

        private void OnTouchedAfterHole()
        {
            if (CanGoOn) Open(Index + 1);
        }
    }
}
