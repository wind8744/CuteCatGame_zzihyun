using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 화면의 동작 버튼 (M10d). 누르는 동안 가상 게임패드의 버튼에 1 을 쓰고 그림을 조금 줄인다 (눌림 빛). 플레이어는 그 버튼이 묶인 Act 액션만 읽는다.
    /// 누른 손가락 하나만 따라간다: 다른 손가락(걷는 엄지)이 떼어져도 눌림이 풀리지 않는다.
    /// 그림은 지금 누르면 할 일(ActionOfferChanged)의 아이콘이다 (M10d S2). 할 일이 없으면 숨지 않고 흐린 발바닥이다 (엄지의 기준점).
    /// 애완동물의 하트가 하는 일은 그림으로 갈린다 (M11b S18): 먹이 주기면 하트 곁에 먹일 아이템의 그림이 붙고, 집에 두기와 데려가기는 하트 대신 제 그림이다.
    /// 배고프거나 삐친 애완동물이면 같은 딱지 자리에 빈 밥그릇이 붙고, 든 것을 먹지 않으면 하트가 옅다 (M11c S22b).
    /// 씨앗 고르기는 그 씨앗의 그림이고, 고를 것이 둘 이상이라 가방이 펼쳐지면 딱지에 가방이 붙는다 (M10f S1).
    /// 출하 상자가 씨앗이나 가구를 팔지 물은 뒤에는, 한 번 더 누르면 팔리는 동안만 딱지에 그 아이템이 붙는다 (M10f S1 나).
    /// 옅은 제안 (멈춰 서 있어 뜬 곁의 동반, 곁의 설비로 돌아서기, 물 앞에서 낚싯대 들기, 넣을 수확물이 없는 상자) 은 그림이 ControlSettings.SoftOfferAlpha 만큼 옅다.
    /// 게임플레이를 모른다: 버스의 값만 듣고, 켜질 때 지금 값을 묻는다 (ActionOfferRequested).
    /// 조작이 잠긴 동안(ControlsLockChanged, 창·대사·지도) 숨고 누름을 받지 않는다 (설계 2.7). 누르고 있던 손가락은 놓은 것으로 친다.
    /// 앱이 포커스를 잃거나 멈추면 누르던 손가락을 놓는다 (떼는 이벤트가 오지 않아 버튼이 눌린 채 굳지 않게, M10d R5. FloatingStick 과 같다).
    /// 첫 누름을 하기 전에는 안내가 그림을 두 번 튀게 할 수 있다 (GuideNudge, M10f S4). 누르면 그 자리에서 멈춘다.
    /// 눌린 동안 그림 테두리 밖에 고리가 켜진다 (엄지에 가려도 가장자리로 보인다, M10d R2). 할 일이 없으면 원판이 불투명한 베이지 원판(옅은 테)으로 바뀐다 (M10d R3: 비치는 원판은 배경 선이 비쳐 얼룩졌다).
    /// </summary>
    public sealed class ActionPadButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;
        private const float NoNudge = -1f;

        // 한 번 알릴 때 두 번 튄다. 한 번은 눈의 가장자리에서 놓친다.
        private const float NudgeBeats = 2f;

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
        [Tooltip("Icon shown instead of the heart when the press leaves the companion at home.")]
        [SerializeField] private Sprite _keepHomeIcon;
        [Tooltip("Icon shown instead of the heart when the press takes a friend along.")]
        [SerializeField] private Sprite _takeAlongIcon;
        [Tooltip("Small plate at the button's rim: the item the press would spend (feeding), or the empty bowl of a pet that wants food.")]
        [SerializeField] private GameObject _itemBadge;
        [Tooltip("The picture of the item the press would spend, on the badge.")]
        [SerializeField] private Image _itemIcon;
        [Tooltip("Empty bowl for the badge while the pet is hungry or sulking and no food is held.")]
        [SerializeField] private Sprite _emptyBowlIcon;
        [Tooltip("Bag for the badge while the press opens the bag to choose a seed.")]
        [SerializeField] private Sprite _bagIcon;
        [SerializeField] private ItemCatalog _catalog;
        [Tooltip("Where the faintness of a soft offer comes from.")]
        [SerializeField] private ControlSettings _controls;

        private int _pointerId = NoPointer;
        private EventBus _bus;
        private ActionKind _kind;
        private ActionDetail _detail;
        private bool _isSoft;
        private DeviceSettings _device;

        // 첫 누름 전에 튀기 시작한 뒤로 흐른 실제 시간 (초). 튀고 있지 않으면 음수다.
        private float _nudgeSeconds = NoNudge;

        /// <summary>안내가 버튼을 튀게 한 횟수 (시험이 본다).</summary>
        public int NudgeCount { get; private set; }

        /// <summary>손가락 하나가 누르고 있으면 true.</summary>
        public bool IsPressed => _pointerId != NoPointer;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        /// <summary>지금 그린 할 일의 종류 (그림이 이것의 아이콘이다).</summary>
        public ActionKind ShownKind => _kind;

        /// <summary>지금 그린 그 종류 안의 갈래 (애완동물의 하트가 하는 일).</summary>
        public ActionDetail ShownDetail => _detail;

        /// <summary>그림이 옅게 그려져 있으면 true (옅은 제안, 또는 든 것을 먹지 않는 애완동물).</summary>
        public bool IsSoftShown => _isSoft;

        /// <summary>지금 그린 아이콘.</summary>
        public Sprite ShownIcon => _icon.sprite;

        /// <summary>아이콘의 지금 색 (옅은 제안이면 비침이 낮다).</summary>
        public Color ShownIconColor => _icon.color;

        /// <summary>딱지가 보이면 true (쓸 아이템, 빈 밥그릇, 또는 가방).</summary>
        public bool IsItemBadgeShown => _itemBadge != null && _itemBadge.activeSelf;

        /// <summary>딱지에 그린 그림 (쓸 아이템, 빈 밥그릇, 또는 가방). 딱지가 없으면 null.</summary>
        public Sprite ItemBadgeIcon => _itemIcon != null ? _itemIcon.sprite : null;

        /// <summary>눌림 고리가 보이면 true.</summary>
        public bool IsRingShown => _pressRing != null && _pressRing.enabled;

        /// <summary>조작이 잠겨 숨어 있으면 true.</summary>
        public bool IsLocked { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            Services.TryGet(out _device);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Show(new ActionOfferChanged(ActionKind.None));
            _bus.Subscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<GuideNudge>(OnGuideNudge);
            _bus.Publish(new ActionOfferRequested());
        }

        protected override void OnDisable()
        {
            _bus.Unsubscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<GuideNudge>(OnGuideNudge);
            _pointerId = NoPointer;
            _nudgeSeconds = NoNudge;
            _picture.localScale = Vector3.one;
            ShowRing(false);
            base.OnDisable();
        }

        private void Update()
        {
            if (_nudgeSeconds < 0f)
            {
                return;
            }

            _nudgeSeconds += Time.unscaledDeltaTime;
            float progress = _nudgeSeconds / _controls.NudgePopSeconds;
            if (progress >= 1f)
            {
                StopNudge();
                return;
            }

            // 흔들림을 줄이는 설정이면 크기는 그대로 두고 눌림 고리만 잠깐 켠다.
            if (_device == null || !_device.IsReduceShakeOn)
            {
                float wave = Mathf.Abs(Mathf.Sin(progress * NudgeBeats * Mathf.PI));
                _picture.localScale = Vector3.one * Mathf.Lerp(1f, _controls.NudgePopScale, wave);
            }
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

            StopNudge();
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
            Show(changed);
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
                StopNudge();
                ReleaseHeld();
            }
        }

        // 할 일이 버튼에 떠 있는데 아직 한 번도 누르지 않았다 (M10f S4). 그림이 두 번 튀고 고리가 켜진다. 쥐고 있거나 숨어 있으면 하지 않는다.
        private void OnGuideNudge(GuideNudge nudge)
        {
            if (nudge.Kind != GuideNudgeKind.Press || IsPressed || IsLocked)
            {
                return;
            }

            NudgeCount++;
            _nudgeSeconds = 0f;
            ShowRing(true);
        }

        private void StopNudge()
        {
            if (_nudgeSeconds < 0f)
            {
                return;
            }

            _nudgeSeconds = NoNudge;
            _picture.localScale = Vector3.one;
            ShowRing(false);
        }

        private void ShowRing(bool isShown)
        {
            if (_pressRing != null)
            {
                _pressRing.enabled = isShown;
            }
        }

        // 그 종류의 아이콘으로 바꾼다. 표에 없는 종류는 발바닥(0 번)이다. 제안이 바뀐 때에만 온다 (프레임마다가 아니다).
        private void Show(ActionOfferChanged changed)
        {
            ActionKind kind = changed.Kind;
            _kind = kind;
            _detail = changed.Detail;
            _isSoft = (changed.IsSoft || changed.Detail == ActionDetail.NotFood) && kind != ActionKind.None;
            ShowBadge(BadgePictureOf(changed));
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

            Sprite icon = index >= 0 && index < _kindIcons.Length && _kindIcons[index] != null ? _kindIcons[index] : _kindIcons[0];
            if (changed.Detail == ActionDetail.KeepHome && _keepHomeIcon != null)
            {
                icon = _keepHomeIcon;
            }
            else if (changed.Detail == ActionDetail.TakeAlong && _takeAlongIcon != null)
            {
                icon = _takeAlongIcon;
            }
            else if ((kind == ActionKind.PickSeed || kind == ActionKind.HoldRod) && TryGetPicture(changed.ItemId, out Sprite held))
            {
                icon = held;
            }

            Color color = kind == ActionKind.None ? _emptyColor : _iconColor;
            if (_isSoft && _controls != null)
            {
                color.a *= _controls.SoftOfferAlpha;
            }

            _icon.sprite = icon;
            _icon.color = color;
        }

        // 딱지에 그릴 그림: 먹이 주기와 상자에 팔기면 그 아이템, 배고프거나 삐쳤으면 빈 밥그릇, 가방이 펼쳐지면 가방. 없거나 모르는 아이템이면 null.
        private Sprite BadgePictureOf(ActionOfferChanged changed)
        {
            if (changed.Detail == ActionDetail.WantsFood)
            {
                return _emptyBowlIcon;
            }

            if (changed.Detail == ActionDetail.OpensBag)
            {
                return _bagIcon;
            }

            return (changed.Detail == ActionDetail.Feed || changed.Detail == ActionDetail.Sell) && TryGetPicture(changed.ItemId, out Sprite picture) ? picture : null;
        }

        // 그 아이템의 그림. 없거나 모르는 아이템이면 false.
        private bool TryGetPicture(string itemId, out Sprite picture)
        {
            picture = _catalog != null && _catalog.TryGetItem(itemId, out ItemDefinition item) ? item.Icon : null;
            return picture != null;
        }

        // 그림을 딱지에 그리고 켠다. null 이면 끈다.
        private void ShowBadge(Sprite picture)
        {
            if (_itemBadge == null || _itemIcon == null)
            {
                return;
            }

            if (picture != null)
            {
                _itemIcon.sprite = picture;
            }

            _itemBadge.SetActive(picture != null);
        }
    }
}
