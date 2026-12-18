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

        // 완주하지 못한 기록의 작은 줄: 큰 숫자가 거리면 그때까지의 시간, 시간이면 거리다. 둘이 다 보여야 왜 갈렸는지 안다.
        [SerializeField] private TMP_Text _aside;
        [SerializeField] private float _liftWithAside = 18f;

        [Header("Feel")]
        [SerializeField] private float _stepsPerSecond = 7f;
        [SerializeField] private float _stepHeight = 12f;
        [SerializeField] private float _stepTilt = 7f;
        [SerializeField] private float _stampSeconds = 0.22f;
        [SerializeField] private float _stampScale = 0.35f;

        private readonly char[] _clockText = new char[NumberText.SecondsLength];
        private int _shownHundredths = -1;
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
            _shownHundredths = -1;
            _clock.enabled = true;
            _score.gameObject.SetActive(false);
            _aside.enabled = false;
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


            // 프레임마다 오르는 시계다: 새 문자열을 만들지 않고, 보이는 값이 바뀔 때만 적는다
            int hundredths = NumberText.ToHundredths(seconds);
            if (hundredths != _shownHundredths)
            {
                _shownHundredths = hundredths;
                _clock.SetCharArray(_clockText, 0, NumberText.WriteSeconds(hundredths, _clockText));
            }

            float progress = _track != null ? Mathf.Min(_track.At(seconds), _result.Progress) : _result.Progress * seconds / _result.Seconds;
            Place(progress, age);
        }

        /// <summary>끝의 모습으로 바로 간다.</summary>
        public void Finish()
        {
            _isDone = true;
            _clock.enabled = false;
            _score.gameObject.SetActive(true);
            ShowScore();
            Place(_result.IsFinished ? 1f : _result.Progress, 0f);
        }

        // 큰 숫자는 승패를 가른 쪽이다. 앞의 기록을 넘어 끝난 판은 거리가 언제나 거의 같으니 걸린 시간을 크게 적는다.
        private void ShowScore()
        {
            bool isTimed = MatchMargin.Between(_result, _rival, false).Kind == MarginKind.TimeLeft;
            if (isTimed) _score.ShowSeconds(_result.Seconds);
            else _score.Show(_result, _rival, true);

            bool hasAside = !_result.IsFinished && _result.Seconds > 0f;
            _aside.enabled = hasAside;
            if (hasAside)
            {
                _aside.text = isTimed
                    ? NumberText.PercentOf(NumberText.ToPercent(_result.Progress))
                    : NumberText.Seconds(NumberText.ToHundredths(_result.Seconds));
            }

            var score = (RectTransform)_score.transform;
            score.anchoredPosition = new Vector2(score.anchoredPosition.x, hasAside ? _liftWithAside : 0f);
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
