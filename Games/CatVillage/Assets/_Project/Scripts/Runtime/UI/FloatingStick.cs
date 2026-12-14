using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 떠 있는 조이스틱 (M10d). 이 구역(왼쪽 아래, HUD 형제 순서에서 날씨 덮개 바로 위라 다른 UI 가 먼저 맞는다) 어디든 손가락을 대면 그 자리가 중심이 되고,
    /// 끄는 동안 모양 계산(StickShape)을 지난 값을 가상 게임패드의 왼쪽 스틱에 쓴다. 플레이어는 그 스틱이 묶인 Move 액션만 읽는다.
    /// 손가락 하나만 따라가고, 원 밖으로 끌면 중심이 따라오며, 떼면 0 을 쓰고 그림을 숨긴다. 꺼질 때도 0 이다.
    /// 조작이 잠긴 동안(ControlsLockChanged, 창·대사·지도) 쥔 손가락을 놓은 것으로 치고 누름을 받지 않는다 (구역이 탭을 가리지 않는다).
    /// 그 손가락은 풀린 뒤에도 떼었다 다시 대야 잡힌다 (설계 2.2).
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

        private RectTransform _zone;
        private EventBus _bus;
        private int _pointerId = NoPointer;
        private Vector2 _center;

        /// <summary>손가락 하나가 이 조이스틱을 쥐고 있으면 true.</summary>
        public bool IsHeld => _pointerId != NoPointer;

        /// <summary>마지막으로 쓴 스틱 값 (길이 0..1). 실측과 테스트가 읽는다.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>조작이 잠겨 누름을 받지 않으면 true.</summary>
        public bool IsLocked { get; private set; }

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        private void Awake()
        {
            _zone = (RectTransform)transform;
            _bus = Services.Get<EventBus>();
            SetVisible(false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        protected override void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            // 쥔 손가락을 놓은 것으로 친다. 스틱 값은 기반 클래스가 기본값(0)으로 돌린다.
            _pointerId = NoPointer;
            Value = Vector2.zero;
            SetVisible(false);
            base.OnDisable();
        }

        /// <summary>손가락이 닿은 자리를 중심으로 잡는다. 이미 다른 손가락이 쥐고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsLocked || IsHeld || !TryToLocal(eventData, out Vector2 local))
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _center = local;
            _base.anchoredPosition = local;
            _knob.anchoredPosition = local;
            SetVisible(true);
            Send(Vector2.zero);
        }

        /// <summary>끌기 문턱을 없앤다. 엄지가 조금 움직여도 바로 걷는다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        /// <summary>쥔 손가락이 끌리면 값을 다시 쓴다. 원 밖이면 중심이 따라온다.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || !TryToLocal(eventData, out Vector2 local))
            {
                return;
            }

            float radius = _settings.StickRadius;
            _center = StickShape.FollowCenter(_center, local, radius);
            _base.anchoredPosition = _center;
            _knob.anchoredPosition = local;
            Send(StickShape.Shape(local - _center, radius, _settings.StickDeadZone));
        }

        /// <summary>쥔 손가락을 떼면 0 을 쓰고 숨긴다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
            {
                return;
            }

            _pointerId = NoPointer;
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

            if (changed.IsLocked && IsHeld)
            {
                _pointerId = NoPointer;
                SetVisible(false);
                Send(Vector2.zero);
            }
        }

        private void Send(Vector2 value)
        {
            Value = value;
            SendValueToControl(value);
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
