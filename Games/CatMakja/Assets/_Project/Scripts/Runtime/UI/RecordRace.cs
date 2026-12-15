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

        // 달리는 동안 카드의 가운데로 내려와 있는 것들. 다 달리면 제자리로 올라가 결과의 자리를 낸다.
        [SerializeField] private RectTransform[] _lowered;

        [Header("Feel")]
        [SerializeField] private float _delay = 0.35f;
        [SerializeField] private float _farSeconds = 1.3f;
        [SerializeField] private float _closeSeconds = 2.3f;

        // 두 기록의 차이가 이만큼이면 (긴 쪽의 몫) 먼 승부다
        [SerializeField] private float _farShare = 0.3f;

        // 내려와 있는 만큼과 올라가는 데 걸리는 시간
        [SerializeField] private float _drop = 170f;
        [SerializeField] private float _riseSeconds = 0.22f;

        // 1 보다 크면 끝으로 갈수록 느려진다
        [SerializeField] private float _slowdown = 1.7f;

        private float _age;
        private float _seconds;
        private float _longest;
        private bool _isRunning;
        private float _lowness;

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
            if (!_isRunning)
            {
                if (_lowness > 0f) Lower(Mathf.MoveTowards(_lowness, 0f, Time.unscaledDeltaTime / _riseSeconds));
                return;
            }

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
            Lower(1f);
            _isRunning = true;
        }

        // 0 이면 제자리, 1 이면 다 내려온 것
        private void Lower(float lowness)
        {
            float shift = Mathf.SmoothStep(0f, 1f, lowness) - Mathf.SmoothStep(0f, 1f, _lowness);
            _lowness = lowness;
            for (int i = 0; i < _lowered.Length; i++) _lowered[i].anchoredPosition += Vector2.down * (_drop * shift);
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
