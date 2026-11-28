using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 계절과 날씨의 수치: 계절의 길이, 날씨의 씨앗과 계절별 확률, 날씨의 조명 색, 떨어지는 무늬의 속도와 크기.
    /// 날짜를 받아 계절, 계절 안의 날, 해, 날씨를 답한다 (GameCalendar 에 이 에셋의 수치를 넘긴다). 저장되는 값이 없다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_SeasonSettings_New", menuName = "CatGames/CatVillage/Season Settings")]
    public sealed class SeasonSettings : ScriptableObject
    {
        [Header("Calendar")]
        [SerializeField, Min(1)] private int _daysPerSeason = 28;

        [Header("Weather")]
        [Tooltip("Changing the seed or the chances changes the weather of every day, past and future.")]
        [SerializeField] private int _weatherSeed;
        [Tooltip("Chance of rain per day in percent, indexed by Season (Spring, Summer, Autumn, Winter).")]
        [SerializeField] private int[] _rainPercent = new int[GameCalendar.SeasonCount];
        [Tooltip("Chance of snow per day in percent, indexed by Season.")]
        [SerializeField] private int[] _snowPercent = new int[GameCalendar.SeasonCount];

        [Header("Weather look")]
        [Tooltip("Multiplies the outdoor Global Light 2D colour on rainy days (linear, alpha 1).")]
        [SerializeField] private Color _rainLight = Color.white;
        [Tooltip("Multiplies the outdoor Global Light 2D colour on snowy days (linear, alpha 1).")]
        [SerializeField] private Color _snowLight = Color.white;
        [Tooltip("How fast the falling pattern scrolls on rainy days, in pattern repeats per second (x = sideways, y = down).")]
        [SerializeField] private Vector2 _rainScroll;
        [SerializeField] private Vector2 _snowScroll;
        [Tooltip("Canvas units covered by one repeat of the falling pattern.")]
        [SerializeField, Min(1f)] private float _overlayTileUnits = 384f;

        /// <summary>한 계절의 날 수.</summary>
        public int DaysPerSeason => _daysPerSeason;

        /// <summary>무늬 한 번이 덮는 캔버스 단위.</summary>
        public float OverlayTileUnits => _overlayTileUnits;

        /// <summary>그날의 계절.</summary>
        public Season GetSeason(int day)
        {
            return GameCalendar.GetSeason(day, _daysPerSeason);
        }

        /// <summary>계절 안의 날 (1 부터).</summary>
        public int GetDayOfSeason(int day)
        {
            return GameCalendar.GetDayOfSeason(day, _daysPerSeason);
        }

        /// <summary>해 (1 부터).</summary>
        public int GetYear(int day)
        {
            return GameCalendar.GetYear(day, _daysPerSeason);
        }

        /// <summary>그 계절의 하루에 비가 올 확률 (퍼센트). 배열에 그 자리가 없으면 0.</summary>
        public int GetRainPercent(Season season)
        {
            return GetPercent(_rainPercent, season);
        }

        /// <summary>그 계절의 하루에 눈이 올 확률 (퍼센트). 배열에 그 자리가 없으면 0.</summary>
        public int GetSnowPercent(Season season)
        {
            return GetPercent(_snowPercent, season);
        }

        /// <summary>그날의 날씨. 날짜와 이 에셋의 수치만으로 정해진다. 첫날은 맑다. 할당이 없다.</summary>
        public Weather GetWeather(int day)
        {
            Season season = GetSeason(day);
            return GameCalendar.PickWeather(
                day, GameCalendar.RollWeather(day, _weatherSeed), GetRainPercent(season), GetSnowPercent(season));
        }

        /// <summary>그 날씨에 바깥 조명에 곱하는 색. 맑은 날은 흰색이다.</summary>
        public Color GetWeatherLight(Weather weather)
        {
            switch (weather)
            {
                case Weather.Rain:
                    return _rainLight;
                case Weather.Snow:
                    return _snowLight;
                default:
                    return Color.white;
            }
        }

        /// <summary>그 날씨의 떨어지는 무늬가 1초에 미는 거리 (무늬의 반복 수). 맑은 날은 0 이다.</summary>
        public Vector2 GetOverlayScroll(Weather weather)
        {
            switch (weather)
            {
                case Weather.Rain:
                    return _rainScroll;
                case Weather.Snow:
                    return _snowScroll;
                default:
                    return Vector2.zero;
            }
        }

        private static int GetPercent(int[] percents, Season season)
        {
            int index = (int)season;
            if (percents == null || index < 0 || index >= percents.Length)
            {
                return 0;
            }

            return percents[index];
        }
    }
}
