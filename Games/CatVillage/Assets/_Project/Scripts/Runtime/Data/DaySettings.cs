using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>하루의 길이, 시계 표시 단위, 낮밤 조명 값. 하루와 관련된 모든 수치가 여기에 있다.</summary>
    [CreateAssetMenu(fileName = "SO_DaySettings_New", menuName = "CatGames/CatVillage/Day Settings")]
    public sealed class DaySettings : ScriptableObject
    {
        [Header("Clock")]
        [SerializeField, Min(0)] private int _wakeMinute = 360;
        [SerializeField, Min(1)] private int _bedtimeMinute = 1440;
        [SerializeField, Min(0.01f)] private float _secondsPerGameMinute = 0.5f;
        [SerializeField, Min(1)] private int _clockStepMinutes = 10;
        [SerializeField, Min(0f)] private float _sleepFadeSeconds = 0.6f;
        // 이 수를 바꾸면 "clock" 버전 2 의 _awayAnchorUnix 에 접혀 있던 기다리던 날이 달리 세어진다. 바꿀 때는 clock 을 버전 3 으로 올린다 (ADR 0002).
        [SerializeField, Min(1)] private int _awayDaySeconds = 1800;
        [SerializeField, Min(0)] private int _maxAwayDays = 3;

        [Header("Light")]
        [Tooltip("Outdoor Global Light 2D colour. Left end = wake time, right end = bedtime. Values multiply sprites in linear space.")]
        [SerializeField] private Gradient _outdoorLight = new Gradient();
        [Tooltip("Outdoor camera background before lighting (sRGB).")]
        [SerializeField] private Color _outdoorBackground = Color.black;
        [Tooltip("Indoor Global Light 2D colour. Does not change with time.")]
        [SerializeField] private Color _indoorLight = Color.white;
        [Tooltip("Indoor camera background before lighting (sRGB).")]
        [SerializeField] private Color _indoorBackground = Color.black;

        /// <summary>일어나는 시각 (자정부터 센 분).</summary>
        public int WakeMinute => _wakeMinute;

        /// <summary>강제로 잠드는 시각 (자정부터 센 분).</summary>
        public int BedtimeMinute => _bedtimeMinute;

        /// <summary>게임 1분의 실제 길이 (초).</summary>
        public float SecondsPerGameMinute => _secondsPerGameMinute;

        /// <summary>시계 표시 단위 (분).</summary>
        public int ClockStepMinutes => _clockStepMinutes;

        /// <summary>잠들 때와 깰 때의 페이드 길이 (초).</summary>
        public float SleepFadeSeconds => _sleepFadeSeconds;

        /// <summary>앱을 꺼 둔 동안 하루가 넘어가는 데 걸리는 실제 시간 (초). 깨어 있는 하루보다 길게 둔다.</summary>
        public int AwayDaySeconds => _awayDaySeconds;

        /// <summary>앱을 꺼 둔 동안 한 번에 넘어가는 날의 상한. 0 이면 넘어가지 않는다.</summary>
        public int MaxAwayDays => _maxAwayDays;

        /// <summary>바깥 지역의 카메라 배경색 원색. 조명을 곱해서 쓴다.</summary>
        public Color OutdoorBackground => _outdoorBackground;

        /// <summary>실내 지역의 고정 조명 색.</summary>
        public Color IndoorLight => _indoorLight;

        /// <summary>실내 지역의 카메라 배경색 원색. 조명을 곱해서 쓴다.</summary>
        public Color IndoorBackground => _indoorBackground;

        /// <summary>바깥 지역의 조명 색. 일어나는 시각 이전은 왼쪽 끝, 잠드는 시각 이후는 오른쪽 끝 색이다.</summary>
        public Color EvaluateOutdoorLight(int minuteOfDay)
        {
            return _outdoorLight.Evaluate(Mathf.InverseLerp(_wakeMinute, _bedtimeMinute, minuteOfDay));
        }
    }
}
