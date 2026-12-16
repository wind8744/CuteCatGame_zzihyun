using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 두 기록이 나란히 다시 달린다 (허브 §12.2). 전반과 후반에 실제로 달린 길을 같은 출발선에 세워, 어디서 앞서고 어디서 뒤집혔는지가 보인다.
    /// 가까운 승부일수록 오래, 끝으로 갈수록 천천히 달린다. 화면을 누르면 바로 끝으로 간다.
    /// </summary>
    public sealed class RecordRace : MonoBehaviour
    {
        [SerializeField] private RecordLane _ours;
        [SerializeField] private RecordLane _theirs;
        [SerializeField] private Button _skipArea;

        [Header("Feel")]
        [SerializeField] private float _delay = 0.35f;
        [SerializeField] private float _farSeconds = 1.3f;
        [SerializeField] private float _closeSeconds = 2.3f;

        // 두 기록의 차이가 이만큼이면 (긴 쪽의 몫) 먼 승부다
        [SerializeField] private float _farShare = 0.3f;

        // 1 보다 크면 끝으로 갈수록 느려진다
        [SerializeField] private float _slowdown = 1.7f;

        private float _age;
        private float _seconds;
        private float _longest;
        private bool _isRunning;

        /// <summary>둘 다 달렸거나 눌러 넘겼다.</summary>
        public event Action Finished;

        public bool IsRunning => _isRunning;

        private void OnEnable()
        {
            _skipArea.onClick.AddListener(OnSkipAreaClicked);
        }

        private void OnDisable()
        {
            _skipArea.onClick.RemoveListener(OnSkipAreaClicked);
            _isRunning = false;
        }

        private void Update()
        {
            if (!_isRunning) return;

            _age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((_age - _delay) / _seconds);
            float now = _longest * (1f - Mathf.Pow(1f - k, _slowdown));
            float steps = Mathf.Max(0f, _age - _delay);
            _ours.Run(now, steps);
            _theirs.Run(now, steps);
            if (k >= 1f) End();
        }

        public void Begin(in MatchEnded result)
        {
            _age = 0f;
            _longest = Mathf.Max(result.Ours.Seconds, result.Theirs.Seconds);
            float apart = result.Ours.IsFinished && result.Theirs.IsFinished
                ? Mathf.Abs(result.Ours.Seconds - result.Theirs.Seconds) / _longest
                : Mathf.Abs(result.Ours.Progress - result.Theirs.Progress);
            _seconds = Mathf.Lerp(_closeSeconds, _farSeconds, apart / _farShare);
            _ours.Begin(result.Ours, result.Theirs, result.OurTrack);
            _theirs.Begin(result.Theirs, result.Ours, result.TheirTrack);
            _skipArea.gameObject.SetActive(true);
            _isRunning = true;
        }

        private void End()
        {
            _isRunning = false;
            _skipArea.gameObject.SetActive(false);
            if (!_ours.IsDone) _ours.Finish();
            if (!_theirs.IsDone) _theirs.Finish();
            Finished?.Invoke();
        }

        private void OnSkipAreaClicked()
        {
            if (_isRunning) End();
        }
    }
}
