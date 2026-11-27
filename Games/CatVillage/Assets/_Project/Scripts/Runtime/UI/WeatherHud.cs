using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// HUD 의 오늘 날씨 그림과, 비나 눈이 오는 날 바깥 지역에서 화면에 떨어지는 무늬.
    /// 날짜나 지역이 바뀔 때만 다시 정하고, 무늬가 보이는 동안만 프레임마다 민다. 실내에서는 그림만 보인다.
    /// </summary>
    public sealed class WeatherHud : MonoBehaviour
    {
        private const int NothingShown = -1;

        // 무늬의 위치는 한 번의 반복 안에서 돈다.
        private const float UvWrap = 1f;

        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private Image _icon;
        [SerializeField] private Sprite _clearIcon;
        [SerializeField] private Sprite _rainIcon;
        [SerializeField] private Sprite _snowIcon;
        [SerializeField] private RawImage _overlay;
        [SerializeField] private Texture _rainOverlay;
        [SerializeField] private Texture _snowOverlay;

        private EventBus _bus;
        private int _shownDay = NothingShown;
        private Weather _weather = Weather.Clear;

        // 첫 RegionEntered 가 오기 전에는 무늬를 보이지 않는다.
        private bool _isIndoor = true;
        private Vector2 _offset;

        /// <summary>지금 그림이 보이는 날씨.</summary>
        public Weather ShownWeather => _weather;

        /// <summary>떨어지는 무늬가 보이면 true (비나 눈이 오는 날의 바깥 지역).</summary>
        public bool IsOverlayVisible => _overlay.gameObject.activeSelf;

        /// <summary>무늬의 uvRect. 위치가 밀린 정도이고 크기가 화면을 덮는 반복 수다.</summary>
        public Rect OverlayUvRect => _overlay.uvRect;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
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

        private void Update()
        {
            // 무늬가 보이지 않으면 (맑은 날, 실내) 여기서 끝난다.
            if (!_overlay.gameObject.activeSelf) return;
            Advance(Time.deltaTime);
        }

        /// <summary>
        /// 게임 시간을 흘려 무늬를 민다. 무늬가 보이지 않으면 아무 일도 없다. seconds 가 0, 음수, NaN 이면 위치는 그대로 두고
        /// 반복 수만 지금의 화면 크기에 맞춘다. Update 가 Time.deltaTime 으로 부르는 것과 같은 경로이고 테스트가 시간을 넘길 때도 쓴다. 할당이 없다.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!_overlay.gameObject.activeSelf)
            {
                return;
            }

            // NaN 은 이 비교가 거짓이라 위치를 더럽히지 않는다.
            if (seconds > 0f)
            {
                Vector2 scroll = _seasons.GetOverlayScroll(_weather);
                _offset.x = Mathf.Repeat(_offset.x + scroll.x * seconds, UvWrap);
                _offset.y = Mathf.Repeat(_offset.y + scroll.y * seconds, UvWrap);
            }

            ApplyUv();
        }

        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _shownDay)
            {
                return;
            }

            _shownDay = message.Day;
            _weather = _seasons.GetWeather(message.Day);
            switch (_weather)
            {
                case Weather.Rain:
                    _icon.sprite = _rainIcon;
                    break;
                case Weather.Snow:
                    _icon.sprite = _snowIcon;
                    break;
                default:
                    _icon.sprite = _clearIcon;
                    break;
            }

            RefreshOverlay();
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _isIndoor = message.IsIndoor;
            RefreshOverlay();
        }

        private void RefreshOverlay()
        {
            bool show = !_isIndoor && _weather != Weather.Clear;
            if (show)
            {
                _overlay.texture = _weather == Weather.Snow ? _snowOverlay : _rainOverlay;
            }

            _overlay.gameObject.SetActive(show);
            if (show)
            {
                // 켠 첫 프레임에 무늬가 한 장으로 늘어나 보이지 않게 한다.
                ApplyUv();
            }
        }

        private void ApplyUv()
        {
            Rect rect = _overlay.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                // 크기가 아직 정해지지 않았다. 다음 Update 가 맞춘다.
                return;
            }

            float tile = _seasons.OverlayTileUnits;
            _overlay.uvRect = new Rect(_offset.x, _offset.y, rect.width / tile, rect.height / tile);
        }
    }
}
