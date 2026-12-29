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
    /// 안내의 가리킴 하나 (M10f S4): 목표 판과 같은 그림이 든 물방울 핀. 대상이 화면 안이면 대상의 그림 위에 떠서 아래를, 밖이면 화면 가장자리에 서서 그쪽을 가리킨다.
    /// 위에 설 자리가 없거나 (화면 맨 위) 거기에 고양이가 있으면 대상의 아래나 옆에 서서 대상을 가리킨다 (M10f 고침 6). 자리를 옮길 때는 짧게 미끄러진다.
    /// 첫날의 목표에는 늘 보이고, 그 뒤에는 목표가 바뀌거나 지역에 들어오거나 아침이 오거나 막혔을 때(GuideHint), 그리고 목표 판을 눌렀을 때(GuideGoalPressed) 잠깐만 보인다.
    /// 실내에서는 카메라가 방의 틀에 멈춰 있어 화면 아랫변에 걸친 문이 끝내 올라오지 않는다 (M10g): 대상의 그림의 윗변이 보이면 화면 안으로 치고,
    /// 가리킴은 문의 바로 위까지 내려온다 (GuideSettings.RoomTargetFrame, RoomPointerFrame). 그 높이에 있는 조작 뭉치는 스스로 비킨다 (HudCornerChanged). 바깥은 전과 같다.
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

        // 설 자리의 차례. 앞의 것이 비어 있으면 그 자리다.
        private const int SideCount = 4;

        private enum Side
        {
            Above,
            Below,
            Right,
            Left,
        }

        [SerializeField] private GuideSettings _settings;
        [SerializeField] private GuideGoalPlate _plate;
        [Tooltip("The round part of the pin. Its centre is moved over the canvas; the pin turns around it.")]
        [SerializeField] private RectTransform _disc;
        [Tooltip("The pin's picture. Turned so that its right side (the tip) faces the target.")]
        [SerializeField] private RectTransform _tail;
        [SerializeField] private Image _icon;
        [SerializeField] private CanvasGroup _group;
        [Tooltip("From the disc's centre to the tip of the tail.")]
        [SerializeField, Min(1f)] private float _reach = 56f;
        [Tooltip("While the resting stick is shown, the pointer stays above it.")]
        [SerializeField] private StickRestHint _stickHint;
        [SerializeField] private RectTransform _stickDisc;
        [SerializeField] private Camera _worldCamera;
        [Tooltip("The player's cat (its feet). The pin never covers it.")]
        [SerializeField] private Transform _cat;
        [Tooltip("What the cat's picture covers around its feet (world units).")]
        [SerializeField] private Rect _catArea = new Rect(-0.32f, 0f, 0.64f, 0.76f);

        private EventBus _bus;
        private DeviceSettings _device;
        private SafeAreaFitter _safeArea;
        private RectTransform _area;
        private GuidePointerChanged _target;
        private int _goalCount;
        private float _remaining;
        private float _hopClock;
        private bool _isLocked;

        // 지금 지역이 실내인가와, HUD 가 알린 조작 뭉치의 자리 (뷰포트 비율). 실내에서만 쓴다.
        private bool _isRoom;
        private Rect _cluster;
        private bool _hasCluster;

        // 지난 프레임에 그린 자리와, 화면 안팎을 오갈 때의 어긋남 (짧게 줄어 없어진다).
        private bool _wasInside;
        private bool _wasShown;
        private Vector2 _lastPlace;
        private Vector2 _slide;

        // 대상의 어느 쪽에 서 있는가와 그때의 대상. 고양이가 경계에 서 있어도 자리를 오가지 않게 지금 쪽을 조금 봐준다.
        private Side _side;
        private Vector3 _drawnTarget;

        // 고양이의 곁에 설 자리가 없어 숨었다.
        private bool _isCrowded;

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
            _bus.Subscribe<HudCornerChanged>(OnHudCornerChanged);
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
            _bus.Unsubscribe<HudCornerChanged>(OnHudCornerChanged);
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

            // 가려진 동안에는 보이는 시간이 닳지 않는다 (설 자리가 없어 숨은 동안도 같다). 가려야 할 때는 서서히가 아니라 바로 숨는다: 크림 꺾쇠나 창과 겹쳐 보이지 않는다.
            _remaining -= canShow && !_isCrowded ? realSeconds : 0f;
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

            // 실내에서는 가리킴이 닿는 곳 (그림의 윗변) 이 보이는가로 본다: 화면 아랫변에 걸친 문 칸은 가운데가 Safe Area 밖이어도 윗변은 안이다.
            Vector2 seen = _isRoom ? new Vector2(target.x, ToCanvas(new Vector3(middle.x, _target.Top, middle.z), area).y) : target;

            // 가장자리에서 떨리지 않게, 안에 있던 것은 화면 끝까지 안으로 친다.
            Rect inside = Inset(safe, _isRoom ? _settings.RoomTargetFrame : _settings.TargetFrame, 0f);
            bool isInside = inside.Contains(seen) || (_wasShown && _wasInside && safe.Contains(seen));
            float angle;
            Rect frame = Inset(safe, _isRoom ? _settings.RoomPointerFrame : _settings.PointerFrame, _reach);
            Rect cat = CatRect(area);
            Side side = _wasShown ? _side : Side.Above;
            _isCrowded = false;
            Vector2 place = isInside ? PlaceBy(middle, area, frame, cat, ref side, out angle) : PlaceAtEdge(target, frame, cat, out angle);
            if (_isCrowded)
            {
                // 고양이의 곁에 설 자리가 하나도 없다. 대상이 바로 곁이라는 뜻이므로 꺾쇠에 맡긴다. 다시 나타날 때는 여유가 있어야 한다.
                _group.alpha = 0f;
                _wasShown = false;
                return;
            }

            // 대상이 조금씩 걸어도 (동물) 같은 대상이다.
            bool isTurned = isInside && side != _side && (middle - _drawnTarget).sqrMagnitude < HalfCell * HalfCell;
            _side = side;
            _drawnTarget = middle;

            if (_wasShown && (isInside != _wasInside || isTurned))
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

        // 대상의 네 쪽 가운데 화면에 들고 고양이를 덮지 않는 첫 자리. 지금 쪽은 비어 있기만 하면 되고, 다른 쪽은 여유가 있어야 옮긴다.
        // 다 막혔으면 대상의 위에 바짝 붙고, 그것도 고양이를 덮으면 숨는다. 그 자리도 거기 서 있던 것이 아니면 여유가 있어야 한다: 숨은 핀이 경계에서 깜박이지 않는다.
        private Vector2 PlaceBy(Vector3 middle, Rect area, Rect frame, Rect cat, ref Side side, out float angle)
        {
            for (int i = 0; i < SideCount; i++)
            {
                var candidate = (Side)i;
                Rect clear = _wasShown && candidate == side ? cat : Grow(cat, _settings.PointerGap);
                if (TryStand(candidate, middle, area, frame, out Vector2 spot, out angle) && !Covers(spot, angle, clear))
                {
                    side = candidate;
                    return spot;
                }
            }

            bool isStanding = _wasShown && side == Side.Above;
            side = Side.Above;
            TryStand(side, middle, area, frame, out Vector2 place, out angle);
            _isCrowded = Covers(place, angle, isStanding ? cat : Grow(cat, _settings.PointerGap));
            return place;
        }

        // 대상의 그 쪽에 선 자리와 대상을 보는 각도. 화면의 틀에 들지 않으면 false. 대상이 조작 버튼 뒤에 있으면 버튼 위까지 올라온다.
        private bool TryStand(Side side, Vector3 middle, Rect area, Rect frame, out Vector2 spot, out float angle)
        {
            float away = _settings.PointerGap + _reach;
            switch (side)
            {
                case Side.Above:
                    Vector2 above = ToCanvas(new Vector3(middle.x, _target.Top, middle.z), area) + Vector2.up * away;
                    angle = Down;
                    spot = ClearOfCorners(Clamp(above, frame));
                    return above.y + _settings.HopHeight <= frame.yMax;
                case Side.Below:
                    // 납작한 화면에서는 아래로 내려간 자리가 쉬는 스틱일 수 있다.
                    Vector2 below = ToCanvas(new Vector3(middle.x, middle.y - HalfCell, middle.z), area) + Vector2.down * away;
                    angle = Up;
                    spot = Clamp(below, frame);
                    return below.y >= frame.yMin && ClearOfCorners(spot) == spot;
                default:
                    float sign = side == Side.Right ? 1f : -1f;
                    Vector2 beside = ToCanvas(new Vector3(middle.x + sign * HalfCell, middle.y, middle.z), area) + Vector2.right * (sign * away);
                    spot = ClearOfCorners(Clamp(beside, frame));
                    angle = AngleTo(ToCanvas(middle, area) - spot);
                    return beside.x >= frame.xMin && beside.x <= frame.xMax;
            }
        }

        private Vector2 PlaceAtEdge(Vector2 target, Rect frame, Rect cat, out float angle)
        {
            Vector2 place = ClearOfCorners(Clamp(target, frame));
            angle = AngleTo(target - place);

            // 지역의 가장자리에서는 카메라가 멈춰 고양이가 화면 끝까지 간다. 겹치면 대상 쪽 옆으로 비킨다.
            if (Covers(place, angle, cat))
            {
                bool isRight = target.x >= cat.center.x;
                float right = cat.xMax + _reach;
                float left = cat.xMin - _reach;
                place.x = (isRight && right <= frame.xMax) || left < frame.xMin ? right : left;
                angle = AngleTo(target - place);
            }

            return place;
        }

        // 핀이 (튀어 오른 만큼 더해) 그 자리를 덮으면 true.
        private bool Covers(Vector2 place, float angle, Rect other)
        {
            var toTarget = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 tip = toTarget * _reach;
            Vector2 hop = toTarget * -_settings.HopHeight;
            Vector2 half = _disc.rect.size * 0.5f;
            return place.x + Mathf.Max(half.x + Mathf.Max(hop.x, 0f), tip.x) > other.xMin
                && place.x - Mathf.Max(half.x + Mathf.Max(-hop.x, 0f), -tip.x) < other.xMax
                && place.y + Mathf.Max(half.y + Mathf.Max(hop.y, 0f), tip.y) > other.yMin
                && place.y - Mathf.Max(half.y + Mathf.Max(-hop.y, 0f), -tip.y) < other.yMax;
        }

        // 고양이의 그림이 덮는 캔버스의 자리.
        private Rect CatRect(Rect area)
        {
            Vector3 feet = _cat.position;
            Vector2 low = ToCanvas(feet + new Vector3(_catArea.xMin, _catArea.yMin, 0f), area);
            Vector2 high = ToCanvas(feet + new Vector3(_catArea.xMax, _catArea.yMax, 0f), area);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private static float AngleTo(Vector2 direction)
        {
            return direction.sqrMagnitude > 0f ? Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg : Right;
        }

        private static Rect Grow(Rect rect, float by)
        {
            return Rect.MinMaxRect(rect.xMin - by, rect.yMin - by, rect.xMax + by, rect.yMax + by);
        }

        // 첫 걸음 전에는 쉬는 스틱 원판이 구석에 있다. 겹치면 그 위로 비킨다.
        // 실내에서는 틀의 아래 여백이 좁아 조작 뭉치의 높이까지 내려올 수 있다. 뭉치와 좌우로 겹치면 그 위로 비킨다 (바깥에서는 틀이 이미 그 위다).
        private Vector2 ClearOfCorners(Vector2 place)
        {
            if (_isRoom && _hasCluster)
            {
                Rect area = _area.rect;
                float left = area.xMin + _cluster.xMin * area.width;
                float right = area.xMin + _cluster.xMax * area.width;
                if (place.x + _reach > left && place.x - _reach < right)
                {
                    place.y = Mathf.Max(place.y, area.yMin + _cluster.yMax * area.height + _reach + _settings.PointerGap);
                }
            }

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
            _isRoom = message.IsIndoor;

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

        private void OnHudCornerChanged(HudCornerChanged message)
        {
            _cluster = message.Viewport;
            _hasCluster = true;
        }
    }
}
