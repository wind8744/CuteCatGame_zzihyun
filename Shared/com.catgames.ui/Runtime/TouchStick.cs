using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;

namespace CatGames.UI
{
    /// <summary>
    /// 떠 있는 스틱: 이 구역 어디든 손가락을 대면 그 자리가 중심이 되고, 끄는 만큼을 가상 게임패드의 스틱에 쓴다. 게임을 모른다.
    /// 씬이 열리기 전부터 쥐고 있던 손가락은 이미 끌린 자리에서 닿았다고 오므로, 처음 댄 자리를 중심으로 잡고 곧바로 기운다.
    /// 손가락 하나만 따라간다. 원 밖으로 끌면 중심이 따라오고, 떼면 0 을 쓰고 그림을 숨긴다.
    /// 구역은 화면 끝까지여도 된다 (가장자리에서도 잡힌다). 원판 그림만 SafeAreaFitter 의 여백 안으로 죈다.
    /// 앱이 포커스를 잃거나 멈추면 쥔 손가락을 놓는다: 그동안 뗀 손가락의 떼는 이벤트는 오지 않는다.
    /// 원판과 손잡이는 구역의 자식이고 앵커가 구역의 왼쪽 아래여야 한다.
    /// </summary>
    public sealed class TouchStick : OnScreenControl, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [SerializeField] private RectTransform _base;
        [SerializeField] private RectTransform _knob;
        [InputControl(layout = "Vector2")]
        [SerializeField] private string _controlPath = "<Gamepad>/leftStick";
        [Tooltip("Finger travel for full tilt, in canvas units.")]
        [SerializeField] private float _radius = 150f;
        [Tooltip("Share of the radius that counts as zero.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _deadZone = 0.12f;

        private RectTransform _zone;
        private RectTransform _root;
        private SafeAreaFitter _safeArea;
        private int _pointerId = NoPointer;
        private Vector2 _center;
        private bool _hasTilted;

        /// <summary>쥔 손가락을 한 번도 기울이지 않고 떼었다. 스틱의 구역이 화면의 다른 누름(카드 넘기기 등)을 가릴 때 쓴다.</summary>
        public event Action Tapped;

        /// <summary>손가락 하나가 쥐고 있으면 true.</summary>
        public bool IsHeld => _pointerId != NoPointer;

        /// <summary>마지막으로 쓴 값 (길이 0..1).</summary>
        public Vector2 Value { get; private set; }

        /// <summary>잠겨 있으면 손가락을 받지 않는다.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>끝까지 기울이는 데 드는 손가락의 거리 (캔버스 단위).</summary>
        public float Radius => _radius;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        private void Awake()
        {
            _zone = (RectTransform)transform;
            _safeArea = GetComponentInParent<SafeAreaFitter>();
            Canvas canvas = GetComponentInParent<Canvas>();
            _root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : _zone;
            SetVisible(false);
        }

        protected override void OnDisable()
        {
            // 스틱 값은 기반 클래스가 0 으로 돌린다
            _pointerId = NoPointer;
            Value = Vector2.zero;
            SetVisible(false);
            base.OnDisable();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseHeld();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) ReleaseHeld();
        }

        /// <summary>손가락이 처음 닿은 자리를 중심으로 잡는다. 이미 다른 손가락이 쥐고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsLocked || IsHeld || !TryToLocal(eventData, out Vector2 local)) return;
            _pointerId = eventData.pointerId;
            _center = TouchStickShape.FollowCenter(FindStart(eventData, local), local, _radius);
            _hasTilted = false;
            Draw(local);
            SetVisible(true);
            Send(TouchStickShape.Shape(local - _center, _radius, _deadZone));
        }

        /// <summary>끌기 문턱을 없앤다. 엄지가 조금 움직여도 바로 듣는다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        /// <summary>쥔 손가락이 끌리면 값을 다시 쓴다.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || !TryToLocal(eventData, out Vector2 local)) return;
            _center = TouchStickShape.FollowCenter(_center, local, _radius);
            Draw(local);
            Send(TouchStickShape.Shape(local - _center, _radius, _deadZone));
        }

        /// <summary>쥔 손가락을 떼면 0 을 쓰고 숨긴다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            bool isTap = !_hasTilted;
            ReleaseHeld();
            if (isTap) Tapped?.Invoke();
        }

        /// <summary>쥔 손가락을 놓은 것으로 친다. 그 손가락은 떼었다 다시 대야 잡힌다. 앱이 멈출 때와 배치를 바꿀 때 부른다.</summary>
        public void ReleaseHeld()
        {
            if (!IsHeld) return;
            _pointerId = NoPointer;
            SetVisible(false);
            Send(Vector2.zero);
        }

        /// <summary>
        /// 끝까지 기울이는 거리를 바꾼다 (캔버스 단위, 0 보다 커야 한다). 큰 화면에서 엄지의 길이에 맞출 때 쓴다.
        /// 쥐고 있던 손가락은 놓는다: 같은 자리가 갑자기 다른 기울기가 되지 않게.
        /// </summary>
        public void SetRadius(float radius)
        {
            if (!(radius > 0f)) throw new ArgumentOutOfRangeException(nameof(radius), radius, "반지름은 0 보다 커야 한다");
            if (Mathf.Approximately(radius, _radius)) return;
            ReleaseHeld();
            _radius = radius;
        }

        /// <summary>창이 떠 있는 동안처럼 조작을 받지 않게 한다. 잠글 때 쥔 손가락을 놓는다.</summary>
        public void SetLocked(bool isLocked)
        {
            IsLocked = isLocked;
            if (isLocked) ReleaseHeld();
        }

        private void Draw(Vector2 finger)
        {
            Vector2 shown = ClampToSafeArea(_center);
            _base.anchoredPosition = shown;
            _knob.anchoredPosition = shown + (finger - _center);
        }

        private Vector2 ClampToSafeArea(Vector2 local)
        {
            if (_safeArea == null) return local;
            Rect root = _root.rect;
            Vector4 insets = _safeArea.AppliedInsets;
            Vector2 half = _base.rect.size * _base.localScale * 0.5f;
            Vector2 min = ToZoneLocal(new Vector2(root.xMin + insets.x, root.yMin + insets.y)) + half;
            Vector2 max = ToZoneLocal(new Vector2(root.xMax - insets.z, root.yMax - insets.w)) - half;
            return new Vector2(Mathf.Clamp(local.x, min.x, Mathf.Max(min.x, max.x)), Mathf.Clamp(local.y, min.y, Mathf.Max(min.y, max.y)));
        }

        private Vector2 ToZoneLocal(Vector2 rootPoint)
        {
            Vector3 point = _zone.InverseTransformPoint(_root.TransformPoint(rootPoint));
            return new Vector2(point.x, point.y) - _zone.rect.min;
        }

        private void Send(Vector2 value)
        {
            Value = value;
            _hasTilted |= value != Vector2.zero;
            InputSettings input = InputSystem.settings;
            SendValueToControl(TouchStickShape.ToStickControl(value, input.defaultDeadzoneMin, input.defaultDeadzoneMax));
        }

        // 그 손가락이 화면에 처음 닿은 자리. 터치가 아니거나 구역 밖에서 시작했으면 지금 자리다.
        private Vector2 FindStart(PointerEventData eventData, Vector2 now)
        {
            if (!(eventData is ExtendedPointerEventData touched) || !(touched.device is Touchscreen screen)) return now;
            foreach (TouchControl touch in screen.touches)
            {
                if (touch.touchId.ReadValue() != touched.touchId) continue;
                Vector2 start = touch.startPosition.ReadValue();
                bool isInside = RectTransformUtility.ScreenPointToLocalPointInRectangle(_zone, start, eventData.pressEventCamera, out Vector2 point)
                    && _zone.rect.Contains(point);
                return isInside ? point - _zone.rect.min : now;
            }

            return now;
        }

        // 원판과 손잡이의 앵커가 구역의 왼쪽 아래라 로컬에서 그 점을 뺀다
        private bool TryToLocal(PointerEventData eventData, out Vector2 local)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_zone, eventData.position, eventData.pressEventCamera, out Vector2 point))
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
