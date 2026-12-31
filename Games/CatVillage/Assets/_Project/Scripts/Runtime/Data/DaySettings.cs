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

        [Header("Bed")]
        [Tooltip("Seconds the sleeping cat takes to drop into the bed after choosing to sleep. Runs alongside the fade, never before it.")]
        [SerializeField, Min(0f)] private float _bedSettleSeconds = 0.18f;
        [Tooltip("How far above its resting spot the sleeping cat starts that drop (units).")]
        [SerializeField, Min(0f)] private float _bedSettleDrop = 0.12f;
        [Tooltip("How much taller the bed cover puffs once while the cat settles (fraction of its height).")]
        [SerializeField, Range(0f, 0.3f)] private float _bedCoverPuff = 0.08f;
        [Tooltip("How high the cat hops on the spot when it wakes (cat body units, like the work bump).")]
        [SerializeField, Range(0f, 0.5f)] private float _wakeHopHeight = 0.25f;
        [SerializeField, Min(0.05f)] private float _wakeHopSeconds = 0.26f;

        [Header("Summary")]
        [Tooltip("Multiplied into the room while the day summary is open (sRGB; the multiply runs in linear space). Alpha is not used.")]
        [SerializeField] private Color _nightColor = new Color(0.44f, 0.51f, 0.8f, 1f);
        [Tooltip("The same multiply right by the bed: a pool of moonlight, so the sleeping cat stays readable. Alpha is not used.")]
        [SerializeField] private Color _moonColor = new Color(0.66f, 0.71f, 0.92f, 1f);
        [Tooltip("Cells from the centre of the bed cell that get the full moonlight.")]
        [SerializeField, Min(0f)] private float _moonInnerCells = 0.5f;
        [Tooltip("Cells from the centre of the bed cell where the moonlight has faded into the night. Not less than the inner radius.")]
        [SerializeField, Min(0f)] private float _moonOuterCells = 2.9f;
        [Tooltip("Seconds from full black to the night room, before the summary appears.")]
        [SerializeField, Min(0f)] private float _nightRevealSeconds = 0.3f;
        [Tooltip("Seconds the night takes to lift after the summary is closed.")]
        [SerializeField, Min(0f)] private float _morningSeconds = 0.4f;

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

        /// <summary>잠들 때와 타이틀로 나갈 때 화면이 검어지는 길이 (초).</summary>
        public float SleepFadeSeconds => _sleepFadeSeconds;

        /// <summary>앱을 꺼 둔 동안 하루가 넘어가는 데 걸리는 실제 시간 (초). 깨어 있는 하루보다 길게 둔다.</summary>
        public int AwayDaySeconds => _awayDaySeconds;

        /// <summary>앱을 꺼 둔 동안 한 번에 넘어가는 날의 상한. 0 이면 넘어가지 않는다.</summary>
        public int MaxAwayDays => _maxAwayDays;

        /// <summary>스스로 누운 고양이가 침대에 내려앉는 시간 (초). 어두워지는 것과 함께 돈다. 0 이면 곧바로 누워 있다.</summary>
        public float BedSettleSeconds => _bedSettleSeconds;

        /// <summary>내려앉기 시작할 때 자는 그림이 제자리보다 떠 있는 높이 (유닛).</summary>
        public float BedSettleDrop => _bedSettleDrop;

        /// <summary>내려앉는 동안 침대의 덮개가 한 번 부푸는 만큼 (키에 대한 비율).</summary>
        public float BedCoverPuff => _bedCoverPuff;

        /// <summary>깨어난 고양이가 제자리에서 통 튀는 높이 (고양이 몸의 단위. 밭일의 통 튐과 같은 단위다).</summary>
        public float WakeHopHeight => _wakeHopHeight;

        /// <summary>깨어난 고양이가 통 튀는 시간 (초).</summary>
        public float WakeHopSeconds => _wakeHopSeconds;

        /// <summary>정산 판이 떠 있는 동안 방에 곱하는 밤의 색 (sRGB). 침대에서 먼 곳의 색이다. 알파는 쓰지 않는다.</summary>
        public Color NightColor => _nightColor;

        /// <summary>침대 곁에 곱하는 달빛의 색 (sRGB). 밤의 색보다 밝아 자는 고양이가 침대와 갈린다. 알파는 쓰지 않는다.</summary>
        public Color MoonColor => _moonColor;

        /// <summary>달빛이 다 비치는 반지름 (침대 칸의 가운데에서, 칸).</summary>
        public float MoonInnerCells => _moonInnerCells;

        /// <summary>달빛이 밤의 색으로 다 번지는 반지름 (침대 칸의 가운데에서, 칸). 안쪽 반지름보다 작지 않다.</summary>
        public float MoonOuterCells => Mathf.Max(_moonOuterCells, _moonInnerCells);

        /// <summary>날을 넘긴 뒤 검은 막이 걷혀 밤의 방이 보이기까지의 시간 (초). 그 뒤에 정산 판이 뜬다.</summary>
        public float NightRevealSeconds => _nightRevealSeconds;

        /// <summary>정산 판을 닫은 뒤 밤이 걷히는 시간 (초). 그 끝에 고양이가 깬다.</summary>
        public float MorningSeconds => _morningSeconds;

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
