using UnityEngine;
using UnityEngine.Rendering.Universal;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 시간과 지역에 맞춰 씬의 Global Light 2D 색과 카메라 배경색을 바꾼다. 시계나 지역이 바뀔 때만 계산한다.
    /// 비나 눈이 오는 날의 바깥은 조금 어둡다.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class DayNightLight : MonoBehaviour
    {
        // 세기는 고정하고 밝기까지 색 하나로 표현한다.
        private const float LightIntensity = 1f;

        [SerializeField] private DaySettings _settings;
        [SerializeField] private Camera _camera;
        [SerializeField] private SeasonSettings _seasons;

        private Light2D _light;
        private EventBus _bus;
        private int _minuteOfDay;
        private int _day = GameCalendar.FirstDay;
        private bool _isIndoor;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _bus = Services.Get<EventBus>();
            _minuteOfDay = _settings.WakeMinute;
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnClockChanged(ClockChanged message)
        {
            _minuteOfDay = message.MinuteOfDay;
            _day = message.Day;
            Apply();
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _isIndoor = message.IsIndoor;
            Apply();
        }

        private void Apply()
        {
            Color lightColor = _isIndoor ? _settings.IndoorLight : _settings.EvaluateOutdoorLight(_minuteOfDay);
            if (!_isIndoor)
            {
                Weather weather = _seasons.GetWeather(_day);
                if (weather != Weather.Clear)
                {
                    // 맑은 날은 곱하지 않는다 (흰색을 곱해도 값이 같다는 데 기대지 않는다).
                    lightColor *= _seasons.GetWeatherLight(weather);
                }
            }

            Color baseBackground = _isIndoor ? _settings.IndoorBackground : _settings.OutdoorBackground;

            _light.color = lightColor;
            _light.intensity = LightIntensity;

            // 2D 조명은 카메라 배경색을 어둡게 하지 않는다. 조명은 선형 공간에서 스프라이트에 곱해지고
            // camera.backgroundColor 는 sRGB 값으로 해석되므로, 선형 공간에서 곱한 뒤 sRGB 로 되돌려 넣는다.
            Color background = (baseBackground.linear * lightColor * LightIntensity).gamma;
            background.a = 1f;
            _camera.backgroundColor = background;
        }
    }
}
