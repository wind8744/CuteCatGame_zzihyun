using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 떠 있는 조이스틱 (M10d). 이 구역(왼쪽 아래, HUD 형제 순서에서 날씨 덮개 바로 위라 다른 UI 가 먼저 맞는다) 어디든 손가락을 대면 그 자리가 중심이 되고,
    /// 끄는 동안 모양 계산(StickShape)을 지난 값을 가상 게임패드의 왼쪽 스틱에 쓴다. 플레이어는 그 스틱이 묶인 Move 액션만 읽는다.
    /// 손가락 하나만 따라가고, 원 밖으로 끌면 중심이 따라오며, 떼면 0 을 쓰고 그림을 숨긴다. 꺼질 때도 0 이다.
    /// 조작이 잠긴 동안(ControlsLockChanged, 창·대사·지도) 쥔 손가락을 놓은 것으로 치고(값 0) 누름을 받지 않는다 (구역이 탭을 가리지 않는다).
    /// 잠금이 풀릴 때 그 손가락이 아직 닿아 있으면 그 자리를 새 중심으로 다시 잡는다: 값 0 에서 시작해 조금만 끌면 걷는다 (창 뒤에서 걷지는 않는다, M10d R1).
    /// 누르는 판(이 구역)은 화면 끝까지라 노치·홈 막대 쪽 가장자리에서도 잡힌다. 원판 그림의 중심만 Safe Area 안으로 죈다 (값은 손가락이 댄 자리 기준).
    /// 가상 스틱에는 장치의 데드존이 늘 걸리므로 그 역을 씌워 쓴다 (실효 데드존 = ControlSettings.StickDeadZone 하나).
    /// 앱이 포커스를 잃거나 멈추면 쥔 손가락을 놓는다 (떼는 이벤트가 오지 않아 다음 손가락을 무시하지 않게).
    /// 조작 손을 바꾸면(HandednessChanged) 쥔 손가락과 잠금 때문에 놓아 둔 손가락을 놓는다: 구역이 반대쪽으로 옮겨 가 기억한 자리가 맞지 않는다 (M10d R5).
    /// 원판이 고양이를 덮으면 원판을 더 흐리게 한다 (M10d R3, ControlSettings.StickCoverAlpha). 손잡이는 엄지 밑이라 그대로다.
    /// </summary>
    public sealed class FloatingStick : OnScreenControl, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [SerializeField] private ControlSettings _settings;
        [SerializeField] private RectTransform _base;
        [SerializeField] private RectTransform _knob;
        [InputControl(layout = "Vector2")]
        [SerializeField] private string _controlPath = "<Gamepad>/leftStick";
        [Tooltip("The transparent zone that receives touches. It stops receiving them while the controls are locked.")]
        [SerializeField] private Graphic _zoneGraphic;
        [Tooltip("Fades the base disc while it covers the watched transform (the player cat).")]
        [SerializeField] private CanvasGroup _baseGroup;
        [SerializeField] private Transform _watched;
        [SerializeField] private Camera _worldCamera;

        private RectTransform _zone;
        private RectTransform _root;
        private SafeAreaFitter _safeArea;
        private EventBus _bus;
        private Canvas _canvas;
        private int _pointerId = NoPointer;
        private Vector2 _center;

        // 쥔 손가락이 마지막으로 있던 자리 (구역의 로컬).
        private Vector2 _knobLocal;

        // 잠금 때문에 놓은 손가락과 그 손가락이 마지막으로 있던 자리 (구역의 로컬). 떼기 전에 잠금이 풀리면 그 자리에서 다시 잡는다.
        private int _suspendedPointerId = NoPointer;
        private Vector2 _suspendedLocal;

        // 쥔 손가락이 닿은 때와, 그동안 스틱을 민 적이 있는지 (짧은 누름을 가른다). 창이 닫혀 다시 잡은 손가락은 민 것으로 친다.
        private float _grabbedAt;
        private bool _hasPushed;

        /// <summary>손가락이 스틱을 밀지 않고 짧게 닿았다 떨어졌다: 걸으려던 것이 아니라 그 자리의 월드를 누른 것이다.</summary>
        public event Action Tapped;

        /// <summary>손가락 하나가 이 조이스틱을 쥐고 있으면 true.</summary>
        public bool IsHeld => _pointerId != NoPointer;

        /// <summary>마지막으로 쓴 스틱 값 (길이 0..1). 실측과 테스트가 읽는다.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>조작이 잠겨 누름을 받지 않으면 true.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>쥔 동안 원판이 고양이를 덮어 흐리게 그리고 있으면 true.</summary>
        public bool IsCoveringWatched { get; private set; }

        /// <summary>원판 그림의 중심 (구역의 로컬, 왼쪽 아래가 0). 손가락이 댄 자리를 Safe Area 안으로 죈 것이다.</summary>
        public Vector2 ShownCenter => _base.anchoredPosition;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        private void Awake()
        {
            _zone = (RectTransform)transform;
            _bus = Services.Get<EventBus>();
            _safeArea = GetComponentInParent<SafeAreaFitter>();
            Canvas canvas = GetComponentInParent<Canvas>();
            _root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : _zone;
            _canvas = canvas != null ? canvas.rootCanvas : null;
            SetVisible(false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<HandednessChanged>(OnHandednessChanged);
        }

        protected override void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<HandednessChanged>(OnHandednessChanged);
            // 쥔 손가락을 놓은 것으로 친다. 스틱 값은 기반 클래스가 기본값(0)으로 돌린다.
            _pointerId = NoPointer;
            _suspendedPointerId = NoPointer;
            Value = Vector2.zero;
            SetVisible(false);
            base.OnDisable();
        }

        // 쥔 동안 원판이 고양이를 덮으면 흐리게 (월드 카메라가 따라간 뒤에 본다).
        private void LateUpdate()
        {
            bool isCovering = IsHeld && StickCover.Covers(_base, StickCover.EventCamera(_canvas), _watched, _worldCamera, _settings.StickCoverHeight);
            IsCoveringWatched = isCovering;
            if (_baseGroup != null)
            {
                _baseGroup.alpha = isCovering ? _settings.StickCoverAlpha : 1f;
            }
        }

        // 앱을 떠나는 동안 뗀 손가락의 떼는 이벤트는 오지 않는다. 쥔 손가락을 놓아 다음 손가락을 받게 한다.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseHeld();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                ReleaseHeld();
            }
        }

        /// <summary>손가락이 닿은 자리를 중심으로 잡는다. 이미 다른 손가락이 쥐고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsLocked || IsHeld || !TryToLocal(eventData, out Vector2 local))
            {
                return;
            }

            Grab(eventData.pointerId, local);
        }

        /// <summary>끌기 문턱을 없앤다. 엄지가 조금 움직여도 바로 걷는다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        /// <summary>쥔 손가락이 끌리면 값을 다시 쓴다. 원 밖이면 중심이 따라온다.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            // 잠금 때문에 놓은 손가락은 값을 쓰지 않고 자리만 따라간다 (풀릴 때 그 자리를 중심으로 다시 잡는다).
            if (eventData.pointerId == _suspendedPointerId && TryToLocal(eventData, out Vector2 suspended))
            {
                _suspendedLocal = suspended;
                return;
            }

            if (eventData.pointerId != _pointerId || !TryToLocal(eventData, out Vector2 local))
            {
                return;
            }

            float radius = _settings.StickRadius;
            _center = StickShape.FollowCenter(_center, local, radius);
            Draw(local);
            Send(StickShape.Shape(local - _center, radius, _settings.StickDeadZone));
            _hasPushed |= Value != Vector2.zero;
        }

        /// <summary>쥔 손가락을 떼면 0 을 쓰고 숨긴다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _suspendedPointerId)
            {
                _suspendedPointerId = NoPointer;
            }

            if (eventData.pointerId != _pointerId)
            {
                return;
            }

            bool isTap = !_hasPushed && Time.unscaledTime - _grabbedAt <= _settings.StickTapSeconds;
            ReleaseHeld();
            if (isTap)
            {
                Tapped?.Invoke();
            }
        }

        /// <summary>
        /// 쥔 손가락을 놓은 것으로 친다: 값 0 을 쓰고 숨긴다. 다음에 닿는 손가락이 새로 잡는다.
        /// 앱이 포커스를 잃거나 멈출 때 부른다 (그동안 뗀 손가락의 떼는 이벤트가 오지 않을 수 있다). 시험도 이것을 직접 부른다.
        /// </summary>
        public void ReleaseHeld()
        {
            // 쥔 손가락이 없으면 아무것도 쓰지 않는다 (포커스가 오갈 때마다 가상 게임패드에 쓸 까닭이 없다).
            if (!IsHeld && _suspendedPointerId == NoPointer)
            {
                return;
            }

            _pointerId = NoPointer;
            _suspendedPointerId = NoPointer;
            SetVisible(false);
            Send(Vector2.zero);
        }

        private void OnControlsLockChanged(ControlsLockChanged changed)
        {
            IsLocked = changed.IsLocked;
            if (_zoneGraphic != null)
            {
                _zoneGraphic.raycastTarget = !changed.IsLocked;
            }

            if (changed.IsLocked)
            {
                if (IsHeld)
                {
                    // 값은 0 으로 놓되 손가락은 기억한다. 창 뒤에서는 걷지 않는다.
                    _suspendedPointerId = _pointerId;
                    _suspendedLocal = _knobLocal;
                    _pointerId = NoPointer;
                    SetVisible(false);
                    Send(Vector2.zero);
                }

                return;
            }

            // 풀렸다. 놓았던 손가락이 아직 닿아 있으면 그 자리가 새 중심이고 값 0 에서 시작한다 (조금만 끌면 걷는다).
            if (_suspendedPointerId != NoPointer && !IsHeld)
            {
                int pointerId = _suspendedPointerId;
                _suspendedPointerId = NoPointer;
                Grab(pointerId, _suspendedLocal);

                // 창이 뜨기 전부터 닿아 있던 손가락이다. 곧 떼어도 월드를 짧게 누른 것이 아니다.
                _hasPushed = true;
            }
        }

        // 구역이 화면 반대쪽으로 옮겨 간다 (HudMirror). 기억한 자리(_suspendedLocal, 중심)는 옛 구역의 것이라 버린다.
        // 설정 창이 닫힌 뒤 그 손가락은 떼었다 다시 대야 잡힌다 (엉뚱한 자리의 중심에서 다시 잡혀 걷지 않게).
        private void OnHandednessChanged(HandednessChanged changed)
        {
            ReleaseHeld();
        }

        // 손가락 하나를 그 자리(구역의 로컬)에서 잡는다: 그 자리가 중심이고 값은 0 이다.
        private void Grab(int pointerId, Vector2 local)
        {
            _pointerId = pointerId;
            _grabbedAt = Time.unscaledTime;
            _hasPushed = false;
            _center = local;
            Draw(local);
            SetVisible(true);
            Send(Vector2.zero);
        }

        // 원판은 중심을 Safe Area 안으로 죈 자리에, 손잡이는 그 원판에서 손가락이 중심에서 떨어진 만큼에 그린다 (값과 그림의 방향·거리가 같다).
        private void Draw(Vector2 finger)
        {
            Vector2 shown = ClampToSafeArea(_center);
            _base.anchoredPosition = shown;
            _knob.anchoredPosition = shown + (finger - _center);
            _knobLocal = finger;
        }

        // 구역의 로컬 점을 Safe Area(노치·홈 막대를 뺀 곳) 안으로 죈다. Safe Area 여백은 SafeAreaFitter 가 마지막으로 맞춘 것이다 (시험은 노치 값을 넣는다).
        private Vector2 ClampToSafeArea(Vector2 local)
        {
            if (_safeArea == null)
            {
                return local;
            }

            // 루트 캔버스의 Safe Area 사각형을 구역의 로컬(왼쪽 아래가 0)로 옮긴다.
            Rect root = _root.rect;
            Vector4 insets = _safeArea.AppliedInsets;
            Vector2 min = ToZoneLocal(new Vector2(root.xMin + insets.x, root.yMin + insets.y));
            Vector2 max = ToZoneLocal(new Vector2(root.xMax - insets.z, root.yMax - insets.w));
            return new Vector2(Mathf.Clamp(local.x, min.x, Mathf.Max(min.x, max.x)), Mathf.Clamp(local.y, min.y, Mathf.Max(min.y, max.y)));
        }

        private Vector2 ToZoneLocal(Vector2 rootPoint)
        {
            Vector3 point = _zone.InverseTransformPoint(_root.TransformPoint(rootPoint));
            return new Vector2(point.x, point.y) - _zone.rect.min;
        }

        // 화면 조이스틱의 값을 가상 게임패드 스틱에 쓴다. 장치 데드존의 역을 씌워 Move 가 value 를 그대로 읽는다.
        private void Send(Vector2 value)
        {
            Value = value;
            InputSettings input = InputSystem.settings;
            SendValueToControl(StickShape.ToStickControl(value, input.defaultDeadzoneMin, input.defaultDeadzoneMax));
        }

        // 화면 좌표를 구역의 로컬 좌표로. 원판과 손잡이는 구역의 왼쪽 아래에 앵커를 두므로 로컬에서 왼쪽 아래를 뺀다.
        private bool TryToLocal(PointerEventData eventData, out Vector2 local)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _zone, eventData.position, eventData.pressEventCamera, out Vector2 point))
            {
                local = default;
                return false;
            }

            local = point - _zone.rect.min;
            return true;
        }

        private void SetVisible(bool isVisible)
        {
            _base.gameObject.SetActive(isVisible);
            _knob.gameObject.SetActive(isVisible);
        }
    }
}
