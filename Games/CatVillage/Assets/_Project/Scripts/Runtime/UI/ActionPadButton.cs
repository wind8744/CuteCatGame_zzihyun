using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 화면의 동작 버튼 (M10d). 누르는 동안 가상 게임패드의 버튼에 1 을 쓰고 그림을 조금 줄인다 (눌림 빛). 플레이어는 그 버튼이 묶인 Act 액션만 읽는다.
    /// 누른 손가락 하나만 따라간다: 다른 손가락(걷는 엄지)이 떼어져도 눌림이 풀리지 않는다.
    /// 그림은 지금 누르면 할 일(ActionOfferChanged)의 아이콘이다 (M10d S2). 할 일이 없으면 숨지 않고 흐린 발바닥이다 (엄지의 기준점).
    /// 게임플레이를 모른다: 버스의 값만 듣고, 켜질 때 지금 값을 묻는다 (ActionOfferRequested).
    /// 조작이 잠긴 동안(ControlsLockChanged, 창·대사·지도) 숨고 누름을 받지 않는다 (설계 2.7). 누르고 있던 손가락은 놓은 것으로 친다.
    /// 앱이 포커스를 잃거나 멈추면 누르던 손가락을 놓는다 (떼는 이벤트가 오지 않아 버튼이 눌린 채 굳지 않게, M10d R5. FloatingStick 과 같다).
    /// 눌린 동안 그림 테두리 밖에 고리가 켜진다 (엄지에 가려도 가장자리로 보인다, M10d R2). 할 일이 없으면 원판이 불투명한 베이지 원판(옅은 테)으로 바뀐다 (M10d R3: 비치는 원판은 배경 선이 비쳐 얼룩졌다).
    /// </summary>
    public sealed class ActionPadButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [SerializeField] private RectTransform _picture;
        [SerializeField, Range(0.5f, 1f)] private float _pressedScale = 0.9f;
        [InputControl(layout = "Button")]
        [SerializeField] private string _controlPath = "<Gamepad>/buttonSouth";
        [Tooltip("The icon drawn on the button. Its sprite follows the offered action.")]
        [SerializeField] private Image _icon;
        [Tooltip("Icon per ActionKind, indexed by the enum value. Index 0 (None) is the empty paw.")]
        [SerializeField] private Sprite[] _kindIcons = new Sprite[0];
        [SerializeField] private Color _iconColor = Color.white;
        [Tooltip("Icon tint while there is nothing to do: a faint paw, never hidden.")]
        [SerializeField] private Color _emptyColor = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Hides the button and stops it from receiving touches while the controls are locked.")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("The ring outside the button's rim, shown while a finger holds the button.")]
        [SerializeField] private Graphic _pressRing;
        [Tooltip("The button disc. It switches to a muted opaque disc while there is nothing to do.")]
        [SerializeField] private Image _disc;
        [SerializeField] private Sprite _discSprite;
        [SerializeField] private Sprite _emptyDiscSprite;

        private int _pointerId = NoPointer;
        private EventBus _bus;
        private ActionKind _kind;

        /// <summary>손가락 하나가 누르고 있으면 true.</summary>
        public bool IsPressed => _pointerId != NoPointer;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        /// <summary>지금 그린 할 일의 종류 (그림이 이것의 아이콘이다).</summary>
        public ActionKind ShownKind => _kind;

        /// <summary>눌림 고리가 보이면 true.</summary>
        public bool IsRingShown => _pressRing != null && _pressRing.enabled;

        /// <summary>조작이 잠겨 숨어 있으면 true.</summary>
        public bool IsLocked { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ShowKind(ActionKind.None);
            _bus.Subscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Publish(new ActionOfferRequested());
        }

        protected override void OnDisable()
        {
            _bus.Unsubscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _pointerId = NoPointer;
            _picture.localScale = Vector3.one;
            ShowRing(false);
            base.OnDisable();
        }

        // 앱을 떠나는 동안 뗀 손가락의 떼는 이벤트는 오지 않는다. 누르던 손가락을 놓아 Act 가 눌린 채 남지 않고 다음 손가락을 받게 한다.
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

        /// <summary>누름을 쓴다. 이미 다른 손가락이 누르고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsPressed || IsLocked)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _picture.localScale = Vector3.one * _pressedScale;
            ShowRing(true);
            SendValueToControl(1f);
        }

        /// <summary>누른 손가락을 떼면 놓는다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
            {
                return;
            }

            ReleaseHeld();
        }

        /// <summary>
        /// 누르던 손가락을 놓은 것으로 친다: 값 0 을 쓰고 그림 크기와 고리를 되돌린다. 다음에 닿는 손가락이 새로 누른다.
        /// 앱이 포커스를 잃거나 멈출 때 부른다 (그동안 뗀 손가락의 떼는 이벤트가 오지 않을 수 있다). 시험도 이것을 직접 부른다.
        /// </summary>
        public void ReleaseHeld()
        {
            // 누른 손가락이 없으면 아무것도 쓰지 않는다 (포커스가 오갈 때마다 가상 게임패드에 쓸 까닭이 없다).
            if (!IsPressed)
            {
                return;
            }

            _pointerId = NoPointer;
            _picture.localScale = Vector3.one;
            ShowRing(false);
            SendValueToControl(0f);
        }

        private void OnActionOfferChanged(ActionOfferChanged changed)
        {
            ShowKind(changed.Kind);
        }

        private void OnControlsLockChanged(ControlsLockChanged changed)
        {
            IsLocked = changed.IsLocked;
            if (_group != null)
            {
                _group.alpha = changed.IsLocked ? 0f : 1f;
                _group.blocksRaycasts = !changed.IsLocked;
            }

            if (changed.IsLocked)
            {
                ReleaseHeld();
            }
        }

        private void ShowRing(bool isShown)
        {
            if (_pressRing != null)
            {
                _pressRing.enabled = isShown;
            }
        }

        // 그 종류의 아이콘으로 바꾼다. 표에 없는 종류는 발바닥(0 번)이다.
        private void ShowKind(ActionKind kind)
        {
            _kind = kind;
            Sprite disc = kind == ActionKind.None ? _emptyDiscSprite : _discSprite;
            if (_disc != null && disc != null && _disc.sprite != disc)
            {
                _disc.sprite = disc;
            }

            int index = (int)kind;
            if (_icon == null || _kindIcons.Length == 0)
            {
                return;
            }

            _icon.sprite = index >= 0 && index < _kindIcons.Length && _kindIcons[index] != null ? _kindIcons[index] : _kindIcons[0];
            _icon.color = kind == ActionKind.None ? _emptyColor : _iconColor;
        }
    }
}
