using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 안내의 가리킴 하나 (M10f S4): 목표 판과 같은 그림이 든 작은 원판과 방향 꼬리. 대상이 화면 안이면 대상의 그림 위에 떠서 아래를, 밖이면 화면 가장자리에 서서 그쪽을 가리킨다.
    /// 대상이 화면 맨 위에 붙어 있어 위에 설 자리가 없으면 대상의 아래에 서서 위를 가리킨다. 안과 밖을 오갈 때는 짧게 미끄러진다.
    /// 첫날의 목표에는 늘 보이고, 그 뒤에는 목표가 바뀌거나 지역에 들어오거나 아침이 오거나 막혔을 때(GuideHint), 그리고 목표 판을 눌렀을 때(GuideGoalPressed) 잠깐만 보인다.
    /// 버튼이 이미 그 일을 하겠다고 하거나 낚시 중이면(IsMuted), 조작이 잠겼으면, 목표 판에 도장이 찍혀 있으면 숨는다.
    /// 게임플레이를 모른다: 버스가 준 월드 자리를 카메라로 옮기기만 한다. 탭을 받지 않고 프레임마다 할당하지 않는다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GuidePointer : MonoBehaviour
    {
        // 카메라가 그 프레임의 자리로 옮긴 뒤에 그린다 (CameraFollow 도 LateUpdate 다).
        private const int ExecutionOrder = 50;

        private const float HalfCell = 0.5f;
        private const float Right = 0f;
        private const float Down = -90f;
        private const float Up = 90f;

        [SerializeField] private GuideSettings _settings;
        [SerializeField] private GuideGoalPlate _plate;
        [Tooltip("The disc. Its centre is moved over the canvas; the tail turns around it.")]
        [SerializeField] private RectTransform _disc;
        [Tooltip("Turned so that its right side faces the target.")]
        [SerializeField] private RectTransform _tail;
        [SerializeField] private Image _icon;
        [SerializeField] private CanvasGroup _group;
        [Tooltip("From the disc's centre to the tip of the tail.")]
        [SerializeField, Min(1f)] private float _reach = 56f;
        [Tooltip("While the resting stick is shown, the pointer stays above it.")]
        [SerializeField] private StickRestHint _stickHint;
        [SerializeField] private RectTransform _stickDisc;
        [SerializeField] private Camera _worldCamera;

        private EventBus _bus;
        private DeviceSettings _device;
        private SafeAreaFitter _safeArea;
        private RectTransform _area;
        private GuidePointerChanged _target;
        private int _goalCount;
        private float _remaining;
        private float _hopClock;
        private bool _isLocked;

        // 지난 프레임에 그린 자리와, 화면 안팎을 오갈 때의 어긋남 (짧게 줄어 없어진다).
        private bool _wasInside;
        private bool _wasShown;
        private Vector2 _lastPlace;
        private Vector2 _slide;

        /// <summary>가리킴이 보이면 true (나타나고 사라지는 중도 든다).</summary>
        public bool IsShown => _group.alpha > 0f;

        /// <summary>대상 곁에 떠 있으면 true, 화면 가장자리에 서 있으면 false.</summary>
        public bool IsInside => _wasInside;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            Services.TryGet(out _device);
            _area = (RectTransform)transform;
            _safeArea = GetComponentInParent<SafeAreaFitter>();
            _group.alpha = 0f;
        }

        private void OnEnable()
        {
            _bus.Subscribe<GuidePointerChanged>(OnGuidePointerChanged);
            _bus.Subscribe<GuideHint>(OnGuideHint);
            _bus.Subscribe<GuideGoalPressed>(OnGuideGoalPressed);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        private void LateUpdate()
        {
            Advance(Mathf.Min(Time.unscaledDeltaTime, _settings.LongFrameSeconds));
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<GuidePointerChanged>(OnGuidePointerChanged);
            _bus.Unsubscribe<GuideHint>(OnGuideHint);
            _bus.Unsubscribe<GuideGoalPressed>(OnGuideGoalPressed);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        /// <summary>실제 시간을 흘리고 지금 자리에 그린다. LateUpdate 와 같은 경로이고 시험이 시간을 넘길 때도 쓴다. 할당이 없다.</summary>
        public void Advance(float realSeconds)
        {
            if (_plate.GoalCount != _goalCount)
            {
                _goalCount = _plate.GoalCount;
                _remaining = _settings.PointerSeconds;
            }

            bool canShow = _target.HasTarget && !_target.IsMuted && !_isLocked && _plate.IsVisible && !_plate.IsStamping;
            bool isWanted = canShow && (_remaining > 0f || _settings.IsSteady(_plate.Goal));

            // 가려진 동안에는 보이는 시간이 닳지 않는다. 가려야 할 때는 서서히가 아니라 바로 숨는다: 크림 꺾쇠나 창과 겹쳐 보이지 않는다.
            _remaining -= canShow ? realSeconds : 0f;
            float step = realSeconds / _settings.PointerFadeSeconds;
            _group.alpha = canShow ? Mathf.MoveTowards(_group.alpha, isWanted ? 1f : 0f, step) : 0f;
            if (_group.alpha <= 0f)
            {
                _wasShown = false;
                return;
            }

            if (_icon.sprite != _plate.Picture)
            {
                _icon.sprite = _plate.Picture;
            }

            _hopClock += realSeconds;
            Draw(step);
        }

        private void Draw(float slideStep)
        {
            Vector4 insets = _safeArea != null ? _safeArea.AppliedInsets : Vector4.zero;
            Rect area = _area.rect;
            Rect safe = Rect.MinMaxRect(area.xMin + insets.x, area.yMin + insets.y, area.xMax - insets.z, area.yMax - insets.w);
            Vector3 middle = _target.Position;
            Vector2 target = ToCanvas(middle, area);

            // 가장자리에서 떨리지 않게, 안에 있던 것은 화면 끝까지 안으로 친다.
            Rect inside = Inset(safe, _settings.TargetFrame, 0f);
            bool isInside = inside.Contains(target) || (_wasShown && _wasInside && safe.Contains(target));
            float angle;
            Rect frame = Inset(safe, _settings.PointerFrame, _reach);
            Vector2 place = isInside ? PlaceBy(middle, area, frame, out angle) : PlaceAtEdge(target, frame, out angle);
            if (_wasShown && isInside != _wasInside)
            {
                _slide = _lastPlace - place;
            }
            else if (!_wasShown)
            {
                _slide = Vector2.zero;
            }

            _slide = Vector2.Lerp(_slide, Vector2.zero, slideStep);
            _lastPlace = place + _slide;
            _wasInside = isInside;
            _wasShown = true;

            // 튐은 대상에서 멀어지는 쪽이다. 다가가는 쪽이면 대상을 덮는다.
            var away = -new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            _disc.anchoredPosition = _lastPlace - area.min + away * Hop();
            _tail.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // 대상의 그림 위. 위 띠나 목표 판에 닿으면 대상의 아래로 내려가 위를 가리킨다. 대상이 조작 버튼 뒤에 있으면 버튼 위까지 올라온다.
        private Vector2 PlaceBy(Vector3 middle, Rect area, Rect frame, out float angle)
        {
            Vector2 above = ToCanvas(new Vector3(middle.x, _target.Top, middle.z), area) + Vector2.up * (_settings.PointerGap + _reach);
            Vector2 below = ToCanvas(new Vector3(middle.x, middle.y - HalfCell, middle.z), area) + Vector2.down * (_settings.PointerGap + _reach);
            below = Clamp(below, frame);

            // 납작한 화면에서는 아래로 내려간 자리가 쉬는 스틱일 수 있다. 그때는 위에 바짝 붙는다.
            if (above.y + _settings.HopHeight > frame.yMax && AboveStick(below) == below)
            {
                angle = Up;
                return below;
            }

            angle = Down;
            return AboveStick(Clamp(above, frame));
        }

        private Vector2 PlaceAtEdge(Vector2 target, Rect frame, out float angle)
        {
            Vector2 place = AboveStick(Clamp(target, frame));
            Vector2 toTarget = target - place;
            angle = toTarget.sqrMagnitude > 0f ? Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg : Right;
            return place;
        }

        // 첫 걸음 전에는 쉬는 스틱 원판이 구석에 있다. 겹치면 그 위로 비킨다.
        private Vector2 AboveStick(Vector2 place)
        {
            if (_stickHint == null || !_stickHint.IsShown)
            {
                return place;
            }

            Rect stick = _stickDisc.rect;
            Vector2 low = _area.InverseTransformPoint(_stickDisc.TransformPoint(stick.min));
            Vector2 high = _area.InverseTransformPoint(_stickDisc.TransformPoint(stick.max));
            if (place.x + _reach > low.x && place.x - _reach < high.x)
            {
                place.y = Mathf.Max(place.y, high.y + _reach + _settings.PointerGap);
            }

            return place;
        }

        private static Vector2 Clamp(Vector2 place, Rect frame)
        {
            return new Vector2(Mathf.Clamp(place.x, frame.xMin, frame.xMax), Mathf.Clamp(place.y, frame.yMin, frame.yMax));
        }

        // 표지판의 딱지와 같은 통 튐. 흔들림을 줄이는 설정이면 가만히 있는다.
        private float Hop()
        {
            if (_device != null && _device.IsReduceShakeOn)
            {
                return 0f;
            }

            float phase = Mathf.Repeat(_hopClock, _settings.HopPeriod) / _settings.HopSeconds;
            return phase < 1f ? _settings.HopHeight * Mathf.Sin(phase * Mathf.PI) : 0f;
        }

        private Vector2 ToCanvas(Vector3 world, Rect area)
        {
            Vector3 viewport = _worldCamera.WorldToViewportPoint(world);
            return new Vector2(area.xMin + viewport.x * area.width, area.yMin + viewport.y * area.height);
        }

        // 좌우 x, 아래 y, 위 z 만큼 안쪽으로, 거기서 다시 extra 만큼.
        private static Rect Inset(Rect rect, Vector3 margins, float extra)
        {
            return Rect.MinMaxRect(
                rect.xMin + margins.x + extra, rect.yMin + margins.y + extra, rect.xMax - margins.x - extra, rect.yMax - margins.z - extra);
        }

        private void OnGuidePointerChanged(GuidePointerChanged message)
        {
            if (message.Step != _target.Step)
            {
                _remaining = _settings.PointerSeconds;
            }

            _target = message;
        }

        private void OnGuideHint(GuideHint message)
        {
            if (message.IsGiven)
            {
                _remaining = _settings.PointerSeconds;
            }
        }

        private void OnGuideGoalPressed(GuideGoalPressed message)
        {
            _remaining = _settings.PointerSeconds;
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _remaining = _settings.PointerSeconds;

            // 앞 지역의 자리에서 미끄러져 오지 않는다.
            _wasShown = false;
        }

        // 정산이 닫힌 아침과, 자리를 비웠다 돌아온 때.
        private void OnDayShown(DayShown message)
        {
            _remaining = _settings.PointerSeconds;
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }
    }
}
