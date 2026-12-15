using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>결과 카드의 한 줄: 한 팀의 고양이가 제 기록만큼 달려가고, 옆에서 시간이 올라간다. 다 달리면 기록이 찍힌다.</summary>
    public sealed class RecordLane : MonoBehaviour
    {
        [SerializeField] private RectTransform _lane;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _runner;
        [SerializeField] private ScoreLabel _score;
        [SerializeField] private TMP_Text _clock;

        [Header("Feel")]
        [SerializeField] private float _stepsPerSecond = 7f;
        [SerializeField] private float _stepHeight = 12f;
        [SerializeField] private float _stepTilt = 7f;
        [SerializeField] private float _stampSeconds = 0.22f;
        [SerializeField] private float _stampScale = 0.35f;

        private TeamScore _result;
        private TeamScore _rival;
        private RunTrack _track;
        private float _sinceStamp;
        private bool _isDone;

        /// <summary>이 줄이 다 달렸는가.</summary>
        public bool IsDone => _isDone;

        /// <summary>달릴 길을 받고 출발선에 세운다. track 이 없으면 (시험) 기록만큼 고르게 달린다.</summary>
        public void Begin(in TeamScore result, in TeamScore rival, RunTrack track)
        {
            _result = result;
            _rival = rival;
            _track = track;
            _isDone = false;
            _sinceStamp = 0f;
            _clock.enabled = true;
            _score.gameObject.SetActive(false);
            Place(0f, 0f);
        }

        /// <summary>경기의 그 시각의 모습. seconds 는 경기의 시간, age 는 화면의 시간이다.</summary>
        public void Run(float seconds, float age)
        {
            if (_isDone) return;
            if (seconds >= _result.Seconds)
            {
                Finish();
                return;
            }

            _clock.text = NumberText.Seconds(NumberText.ToHundredths(seconds));
            float progress = _track != null ? Mathf.Min(_track.At(seconds), _result.Progress) : _result.Progress * seconds / _result.Seconds;
            Place(progress, age);
        }

        /// <summary>끝의 모습으로 바로 간다.</summary>
        public void Finish()
        {
            _isDone = true;
            _clock.enabled = false;
            _score.gameObject.SetActive(true);
            _score.Show(_result, _rival, true);
            Place(_result.IsFinished ? 1f : _result.Progress, 0f);
        }

        private void Update()
        {
            if (!_isDone || _sinceStamp >= _stampSeconds) return;
            _sinceStamp += Time.unscaledDeltaTime;
            float left = 1f - Mathf.Clamp01(_sinceStamp / _stampSeconds);
            _score.transform.localScale = Vector3.one * (1f + _stampScale * left * left);
        }

        private void Place(float progress, float age)
        {
            float width = _lane.rect.width;
            _fill.sizeDelta = new Vector2(width * progress, _fill.sizeDelta.y);
            float step = age * _stepsPerSecond * Mathf.PI;
            _runner.anchoredPosition = new Vector2(width * progress, Mathf.Abs(Mathf.Sin(step)) * _stepHeight);
            _runner.localRotation = Quaternion.Euler(0f, 0f, age > 0f ? Mathf.Cos(step) * _stepTilt : 0f);
        }
    }
}
