using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using TMPro;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 화면 오른쪽 아래의 접는 핫바 (M10c S5). 접혀 있으면 지금 든 것 한 칸(Toggle)만 보이고, 누르면 조작 뭉치 위에 4 × 3 칸의 판(Panel)이 펼쳐진다 (M10d R2, 오른손 엄지가 닿게).
    /// 칸을 고르거나 핫바 밖을 누르면 접힌다. 바깥 누름은 막지 않으므로 그 자리의 UI(조이스틱 구역, 동작 버튼)도 그대로 받는다. 조이스틱을 밀거나 동작을 눌러도 접힌다. 언제나 접힌 채 시작한다 (저장하지 않는다).
    /// 칸이 눌리면 HotbarSlotTapped 를 낸다. 가방의 값은 버스 이벤트로만 받는다 (가방을 직접 알지 못한다). 수량 글자는 값이 바뀔 때만 다시 만든다.
    /// 심을 씨앗이나 상자에 팔 것을 고르라고 하면 (SeedChoiceRequested, ShipChoiceRequested, M10f S1) 판을 펼치고 고를 칸만 또렷하게 두고 나머지는 옅게 그린다. 옅은 칸도 고를 수 있다 (막지 않는다). 접으면 풀린다.
    /// 고른 것이 없으면 접힌 칸에 가방 그림과 "찬 칸/칸 수" 를 보인다. 가방에 무엇이 들면(ItemAdded) 접힌 칸 위에 그 그림과 "+N" 을 잠깐 띄우고 칸을 한 번 튀게 한다 (M10c R2).
    /// 같은 것이 떠 있는 동안 또 들면 수를 더한다. 펼친 동안은 띄우지 않는다.
    /// 동작 버튼이 확인 없이 가방의 것을 썼을 때 (ItemSpent: 공방의 설비에 넣기, M11b S18) 는 같은 자리에 그 그림과 "-N" 을 띄운다. 같은 것을 이어 쓰면 수를 더한다. 표시와 튐은 미리 만든 오브젝트를 다시 쓰고 Update 는 할당하지 않는다.
    /// </summary>
    public sealed class HotbarHud : MonoBehaviour
    {
        // 수량 글자가 없는 칸(빈 칸, 쌓이지 않는 도구)의 기억해 둔 수.
        private const int NoCountShown = -1;

        // 아직 한 번도 그리지 않은 칸의 기억해 둔 수. 첫 이벤트가 씬에 들어 있던 글자를 반드시 덮어쓴다.
        private const int NothingDrawn = -2;

        // 고른 칸이 없을 때의 번호 (가방의 NoSelection 과 같은 값).
        private const int NoSelection = -1;

        // 핫바 안에서 누른 채인 손가락을 기억하는 수. 두 엄지와 마우스면 넉넉하다.
        private const int MaxInsidePresses = 4;

        // 모든 칸이 또렷하다 (씨앗을 고르는 중이 아니다).
        private const int AllSlots = ~0;

        // 접힌 칸의 가방 글자와 든 것의 수 (숫자뿐이라 표를 지나지 않는다).
        private const string BagCountFormat = "{0}/{1}";
        private const string GainCountFormat = "+{0}";
        private const string SpentCountFormat = "-{0}";

        // 꺾쇠는 접혀 있으면 위(펼침)를, 펼쳐 있으면 아래(접음)를 가리킨다.
        private const float ChevronCollapsedAngle = 0f;
        private const float ChevronExpandedAngle = 180f;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private InputActionReference _pressAction;
        [Tooltip("Walking (Move) and the action button (Act). Starting either folds the open panel, so the keyboard and gamepad fold it too.")]
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _actAction;
        [SerializeField] private Button _toggleButton;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _chevron;
        [SerializeField] private Image _heldIcon;
        [SerializeField] private TMP_Text _heldCount;
        [SerializeField] private Image _heldSelection;
        [SerializeField] private Button[] _slotButtons;
        [SerializeField] private Image[] _slotIcons;
        [SerializeField] private TMP_Text[] _slotCounts;
        [SerializeField] private Image[] _slotSelections;
        [SerializeField] private GameSettings _settings;
        [Tooltip("The bag picture and the filled/total label shown in the collapsed slot when nothing is held.")]
        [SerializeField] private GameObject _bag;
        [SerializeField] private TMP_Text _bagCount;
        [Tooltip("The pop-up above the collapsed slot that shows what just went into the bag.")]
        [SerializeField] private GameObject _gain;
        [SerializeField] private Image _gainIcon;
        [SerializeField] private TMP_Text _gainCount;
        [Tooltip("The collapsed slot picture that bounces when something goes into the bag.")]
        [SerializeField] private RectTransform _bounce;
        [Tooltip("The touch area of the action button. While something is being picked, pressing it again does not fold the bag.")]
        [SerializeField] private Graphic _actionArea;

        private EventBus _bus;
        private UnityAction[] _slotClickActions;
        private string[] _shownItemIds;
        private int[] _shownCounts;
        private int _selectedIndex = NoSelection;
        private RectTransform _toggleRect;
        private Canvas _canvas;

        // 또렷하게 그린 칸들 (i 번째 비트가 칸 i). 씨앗을 고르는 동안만 AllSlots 가 아니다.
        private int _brightSlots = AllSlots;

        // 고르라고 펼친 판이 떠 있다 (심을 씨앗, 상자에 팔 것). 그동안 고를 칸의 그림이 숨 쉬듯 커진다.
        private bool _isChoosing;
        private float _pulseClock;

        // 고르는 사이에 할 일이 달라졌는데 손가락이 칸에 있어 두었다. _isReleaseSeen: 그 손가락을 떼었다 (칸을 고른 누름은 같은 프레임의 늦은 때에 온다).
        private bool _isChoiceStale;
        private bool _isReleaseSeen;
        private DeviceSettings _device;

        // 찬 칸의 수 (빈 칸이 아닌 칸). 접힌 칸의 가방 글자가 이것을 보인다. 바뀔 때만 글자를 다시 만든다.
        private int _filledCount;
        private int _shownFilledCount = NothingDrawn;

        // 떠 있는 "+N" 의 아이템과 합한 수 (나간 것 "-N" 이면 음수), 남은 시간 (실제 시간). 튐의 남은 시간. 저장하지 않는다.
        private string _gainItemId;
        private int _gainTotal;
        private float _gainRemaining;

        // 정산 판이 떠 있어 HUD 가 통째로 꺼져 있다. "+N" 의 시간을 흘리지 않는다.
        private bool _isHudHidden;
        private float _bounceRemaining;

        // 핫바를 보는 누름 액션. 플레이어의 액션과 같은 바인딩의 사본이라 서로의 켜고 끄기에 끼어들지 않는다.
        private InputAction _press;
        private InputAction _move;
        private InputAction _act;
        private ButtonControl[] _insidePresses;

        /// <summary>핫바의 칸 수.</summary>
        public int SlotCount => _slotButtons.Length;

        /// <summary>고른 칸의 번호. 고른 것이 없으면 -1.</summary>
        public int SelectedIndex => _selectedIndex;

        /// <summary>칸의 판이 펼쳐져 있으면 true.</summary>
        public bool IsExpanded { get; private set; }

        /// <summary>고르라고 펼친 판이 떠 있으면 true (심을 씨앗, 상자에 팔 것).</summary>
        public bool IsChoosing => _isChoosing;

        /// <summary>접힌 칸(지금 든 것)에 보이는 아이콘. 든 것이 없으면 null.</summary>
        public Sprite HeldIcon => _heldIcon.enabled ? _heldIcon.sprite : null;

        /// <summary>접힌 칸(지금 든 것)의 수량 글자.</summary>
        public string HeldCountText => _heldCount.text;

        /// <summary>고른 것이 없거나 고른 칸이 비어 접힌 칸에 가방 그림이 보이면 true.</summary>
        public bool IsBagShown => _bag.activeSelf;

        /// <summary>접힌 칸의 가방 글자 ("찬 칸/칸 수").</summary>
        public string BagCountText => _bagCount.text;

        /// <summary>가방에 든 것의 "+N" (나간 것의 "-N") 표시가 떠 있으면 true.</summary>
        public bool IsGainShown => _gain.activeSelf;

        /// <summary>떠 있는 "+N" 의 그림.</summary>
        public Sprite GainIcon => _gainIcon.sprite;

        /// <summary>떠 있는 "+N" 의 글자.</summary>
        public string GainCountText => _gainCount.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            Services.TryGet(out _device);
            _toggleRect = (RectTransform)_toggleButton.transform;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _press = _pressAction.action.Clone();
            _move = _moveAction.action.Clone();
            _act = _actAction.action.Clone();
            _insidePresses = new ButtonControl[MaxInsidePresses];

            int slotCount = _slotButtons.Length;
            _slotClickActions = new UnityAction[slotCount];
            _shownItemIds = new string[slotCount];
            _shownCounts = new int[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 칸의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _slotClickActions[i] = () => OnSlotClicked(index);
                _shownItemIds[i] = string.Empty;
                _shownCounts[i] = NothingDrawn;
            }

            HideGain();
            SetExpanded(false);
            RefreshHeld();
        }

        private void OnEnable()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                _slotButtons[i].onClick.AddListener(_slotClickActions[i]);
            }

            _toggleButton.onClick.AddListener(OnToggleClicked);
            _press.performed += OnPressPerformed;
            _press.Enable();
            _move.started += OnControlStarted;
            _move.Enable();
            _act.started += OnActStarted;
            _act.Enable();
            _bus.Subscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Subscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Subscribe<ItemAdded>(OnItemAdded);
            _bus.Subscribe<ItemSpent>(OnItemSpent);
            _bus.Subscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Subscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Subscribe<HudShownChanged>(OnHudShownChanged);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                _slotButtons[i].onClick.RemoveListener(_slotClickActions[i]);
            }

            _toggleButton.onClick.RemoveListener(OnToggleClicked);
            _press.performed -= OnPressPerformed;
            _press.Disable();
            _move.started -= OnControlStarted;
            _move.Disable();
            _act.started -= OnActStarted;
            _act.Disable();
            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Unsubscribe<ItemAdded>(OnItemAdded);
            _bus.Unsubscribe<ItemSpent>(OnItemSpent);
            _bus.Unsubscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Unsubscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Unsubscribe<HudShownChanged>(OnHudShownChanged);
            HideGain();
        }

        // 고를 칸의 숨쉬기와, 떠 있는 "+N" 과 튐만 흘린다. 셋 다 없으면 비교 세 번으로 끝난다. 할당하지 않는다.
        private void Update()
        {
            if (_isChoosing)
            {
                Pulse(Time.unscaledDeltaTime);
                DropStaleChoice();
            }

            if (_isHudHidden || (_gainRemaining <= 0f && _bounceRemaining <= 0f))
            {
                return;
            }

            float delta = Time.unscaledDeltaTime;
            if (_bounceRemaining > 0f)
            {
                _bounceRemaining = Mathf.Max(0f, _bounceRemaining - delta);
                float progress = 1f - _bounceRemaining / _settings.GainBounceSeconds;
                float scale = 1f + (_settings.GainBounceScale - 1f) * Mathf.Sin(progress * Mathf.PI);
                _bounce.localScale = new Vector3(scale, scale, 1f);
            }

            if (_gainRemaining > 0f)
            {
                _gainRemaining -= delta;
                if (_gainRemaining <= 0f)
                {
                    HideGain();
                }
            }
        }

        private void OnDestroy()
        {
            _press?.Dispose();
            _move?.Dispose();
            _act?.Dispose();
        }

        /// <summary>칸의 판을 펼친다. 손가락으로는 Toggle 을 누른 것과 같다.</summary>
        public void Expand()
        {
            SetExpanded(true);
        }

        /// <summary>칸의 판을 접는다.</summary>
        public void Collapse()
        {
            SetExpanded(false);
        }

        /// <summary>판을 펼쳤으면 접고 접혔으면 펼친다. 손가락으로는 Toggle 을 누른 것과 같다 (키보드 I).</summary>
        public void ToggleExpanded()
        {
            SetExpanded(!IsExpanded);
        }

        /// <summary>그 칸을 누른 것과 같다: 고르기를 알리고(HotbarSlotTapped) 판을 접는다 (키보드의 숫자·Q·E). 번호가 칸 밖이면 아무것도 하지 않는다.</summary>
        public void Choose(int index)
        {
            if (index < 0 || index >= _slotButtons.Length)
            {
                return;
            }

            OnSlotClicked(index);
        }

        /// <summary>지금 그 칸에 보이는 아이템 id. 빈 칸은 빈 문자열.</summary>
        public string GetItemId(int index)
        {
            return _shownItemIds[index];
        }

        /// <summary>그 칸의 아이콘이 보이면 true.</summary>
        public bool HasIcon(int index)
        {
            return _slotIcons[index].enabled;
        }

        /// <summary>그 칸의 수량 글자. 빈 칸과 도구는 빈 문자열.</summary>
        public string GetCountText(int index)
        {
            return _slotCounts[index].text;
        }

        /// <summary>그 칸에 선택 표시가 보이면 true.</summary>
        public bool IsSelected(int index)
        {
            return _slotSelections[index].enabled;
        }

        /// <summary>씨앗을 고르는 중이라 그 칸이 옅게 그려져 있으면 true.</summary>
        public bool IsDimmed(int index)
        {
            return (_brightSlots & (1 << index)) == 0;
        }

        /// <summary>그 칸의 그림이 지금 커진 배율. 고르는 동안이 아니면 1.</summary>
        public float GetIconScale(int index)
        {
            return _slotIcons[index].rectTransform.localScale.x;
        }

        private void SetExpanded(bool expanded)
        {
            EndChoice();
            SetBrightSlots(AllSlots);
            if (expanded)
            {
                HideGain();
            }

            IsExpanded = expanded;
            _panel.gameObject.SetActive(expanded);
            _chevron.localEulerAngles = new Vector3(0f, 0f, expanded ? ChevronExpandedAngle : ChevronCollapsedAngle);
            if (!expanded)
            {
                for (int i = 0; i < _insidePresses.Length; i++)
                {
                    _insidePresses[i] = null;
                }
            }
        }

        private void OnToggleClicked()
        {
            SetExpanded(!IsExpanded);
        }

        private void OnSlotClicked(int index)
        {
            _bus.Publish(new HotbarSlotTapped(index));
            SetExpanded(false);
        }

        // 손가락이 닿거나 버튼이 눌린 순간마다 불린다 (IA_Gameplay 의 Tap, 이것만 쓴다). 펼친 동안 핫바 밖의 누름이면 접는다.
        // 누름을 막지 않으므로 그 누름은 그 자리의 UI(조이스틱 구역, 동작 버튼)로 그대로 처리된다. 월드는 누름을 받지 않는다 (M10d).
        private void OnPressPerformed(InputAction.CallbackContext context)
        {
            if (!IsExpanded)
            {
                return;
            }

            Vector2 screenPosition;
            ButtonControl button;
            if (context.control.parent is TouchControl touch)
            {
                if (touch.phase.ReadValue() != TouchPhase.Began)
                {
                    return;
                }

                screenPosition = touch.position.ReadValue();
                button = touch.press;
            }
            else if (context.control.device is Pointer pointer)
            {
                // 마우스 버튼과 펜촉은 떼는 순간에도 불린다.
                if (!context.ReadValueAsButton())
                {
                    return;
                }

                screenPosition = pointer.position.ReadValue();
                button = context.control as ButtonControl;
            }
            else
            {
                return;
            }

            Camera eventCamera = StickCover.EventCamera(_canvas);
            if (RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPosition, eventCamera)
                || RectTransformUtility.RectangleContainsScreenPoint(_toggleRect, screenPosition, eventCamera))
            {
                RememberInsidePress(button);
                return;
            }

            // 고르라고 펼친 판은 동작 버튼을 다시 눌러도 그대로다: 접었다가 다음 프레임에 다시 펼치면 깜빡이기만 한다.
            if (_isChoosing && _actionArea != null && RectTransformUtility.RectangleContainsScreenPoint(
                    _actionArea.rectTransform, screenPosition, eventCamera, _actionArea.raycastPadding))
            {
                return;
            }

            // 다른 손가락이 아직 칸을 누르고 있으면 그 손가락이 떼어 고를 수 있게 접지 않는다 (두 엄지로 번갈아 누를 때).
            if (IsHoldingInside())
            {
                return;
            }

            SetExpanded(false);
        }

        // 동작이 시작됐다: 걷기와 같되, 고르라고 펼친 판은 접지 않는다 (그 누름은 다시 고르라는 말이 된다).
        private void OnActStarted(InputAction.CallbackContext context)
        {
            if (!_isChoosing)
            {
                OnControlStarted(context);
            }
        }

        // 걷기(Move)나 동작(Act)이 시작됐다: 키보드·게임패드도 화면 조이스틱·동작 버튼처럼 펼친 판을 접는다.
        // 다른 손가락이 아직 칸을 누르고 있으면 접지 않는다 (화면 조이스틱을 민 엄지와 칸을 고르는 엄지가 함께일 때).
        private void OnControlStarted(InputAction.CallbackContext context)
        {
            if (IsExpanded && !IsHoldingInside())
            {
                SetExpanded(false);
            }
        }

        private void RememberInsidePress(ButtonControl button)
        {
            if (button == null)
            {
                return;
            }

            for (int i = 0; i < _insidePresses.Length; i++)
            {
                if (_insidePresses[i] == null || !_insidePresses[i].isPressed || _insidePresses[i] == button)
                {
                    _insidePresses[i] = button;
                    return;
                }
            }
        }

        private bool IsHoldingInside()
        {
            for (int i = 0; i < _insidePresses.Length; i++)
            {
                if (_insidePresses[i] != null && _insidePresses[i].isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnHotbarSlotChanged(HotbarSlotChanged message)
        {
            int index = message.Index;
            if (index < 0 || index >= _slotButtons.Length)
            {
                return;
            }

            // 가방이 바뀔 때마다 모든 칸의 값이 다시 온다. 같은 그림과 같은 켜짐을 다시 넣는 것은 아무 일도 하지 않는다.
            bool wasFilled = _shownItemIds[index].Length > 0;
            Image icon = _slotIcons[index];
            int count = NoCountShown;
            if (_catalog.TryGetItem(message.ItemId, out ItemDefinition item))
            {
                _shownItemIds[index] = item.Id;
                icon.sprite = item.Icon;
                icon.enabled = true;

                // 쌓이는 아이템만 수량을 보인다 (1개여도). 도구는 글자가 없다.
                if (item.MaxStack > 1)
                {
                    count = message.Count;
                }
            }
            else
            {
                // 빈 칸이거나 목록에 없는 아이템이다. 빈 칸으로 그린다.
                _shownItemIds[index] = string.Empty;
                icon.sprite = null;
                icon.enabled = false;
            }

            if (count != _shownCounts[index])
            {
                _shownCounts[index] = count;
                _slotCounts[index].text = count == NoCountShown ? string.Empty : count.ToString(CultureInfo.InvariantCulture);
            }

            bool isFilled = _shownItemIds[index].Length > 0;
            if (isFilled != wasFilled)
            {
                _filledCount += isFilled ? 1 : -1;
            }

            if (index == _selectedIndex)
            {
                RefreshHeld();
            }
            else if (_bag.activeSelf)
            {
                RefreshBagCount();
            }
        }

        private void OnHotbarSelectionChanged(HotbarSelectionChanged message)
        {
            for (int i = 0; i < _slotSelections.Length; i++)
            {
                _slotSelections[i].enabled = i == message.SelectedIndex;
            }

            _selectedIndex = message.SelectedIndex;
            RefreshHeld();
        }

        // 접힌 칸은 고른 칸을 그대로 비춘다: 같은 그림, 같은 수량 글자(같은 문자열을 다시 쓰므로 새로 만들지 않는다), 고른 테.
        private void RefreshHeld()
        {
            // 고른 칸이 비면 (다 심었다) 든 것이 없는 것과 같다: 가방을 보인다. 고른 칸은 그대로라 다시 차면 다시 그것을 보인다.
            bool isHolding = _selectedIndex >= 0 && _selectedIndex < _slotIcons.Length && _shownItemIds[_selectedIndex].Length > 0;
            _heldSelection.enabled = isHolding;
            _bag.SetActive(!isHolding);
            if (!isHolding)
            {
                _heldIcon.sprite = null;
                _heldIcon.enabled = false;
                _heldCount.text = string.Empty;
                RefreshBagCount();
                return;
            }

            Image slotIcon = _slotIcons[_selectedIndex];
            _heldIcon.sprite = slotIcon.sprite;
            _heldIcon.enabled = slotIcon.enabled;
            _heldCount.text = _slotCounts[_selectedIndex].text;
        }

        // 가방 글자 "찬 칸/칸 수" (숫자와 N/M 이라 표를 지나지 않는다). 찬 칸의 수가 바뀔 때만 다시 만든다 (SetText 는 할당하지 않는다).
        private void RefreshBagCount()
        {
            if (_filledCount == _shownFilledCount)
            {
                return;
            }

            _shownFilledCount = _filledCount;
            _bagCount.SetText(BagCountFormat, (float)_filledCount, (float)_slotButtons.Length);
        }

        // 가방에 든 것: 접혀 있으면 그 그림과 "+N" 을 띄우고 칸을 튀게 한다. 같은 것이 떠 있으면 수를 더하고 시간을 다시 잰다.
        private void OnItemAdded(ItemAdded message)
        {
            ShowChange(message.ItemId, message.Count, 1);
        }

        // 동작 버튼이 확인 없이 쓴 것: 접혀 있으면 그 그림과 "-N" 을 띄운다. 같은 것을 이어 쓰면 수를 더하고 시간을 다시 잰다.
        private void OnItemSpent(ItemSpent message)
        {
            ShowChange(message.ItemId, message.Count, -1);
        }

        // sign 은 든 것이면 1, 나간 것이면 -1. 떠 있는 것과 아이템도 방향도 같을 때만 수를 더한다.
        private void ShowChange(string itemId, int count, int sign)
        {
            if (IsExpanded || count <= 0 || !_catalog.TryGetItem(itemId, out ItemDefinition item))
            {
                return;
            }

            bool sameAsShown = _gain.activeSelf && _gainItemId == item.Id && _gainTotal * sign > 0;
            _gainTotal = (sameAsShown ? _gainTotal : 0) + count * sign;
            _gainItemId = item.Id;
            _gainIcon.sprite = item.Icon;
            _gainCount.SetText(sign > 0 ? GainCountFormat : SpentCountFormat, (float)Mathf.Abs(_gainTotal));
            _gain.SetActive(true);
            _gainRemaining = _settings.GainShowSeconds;
            _bounceRemaining = _settings.GainBounceSeconds;
        }

        // 정산 판이 뜨면 (HUD 가 꺼지면) 떠 있던 것은 내린다. 그 뒤 밤사이 가방에 든 것은 기다렸다가 HUD 가 돌아온 뒤에 튀어 오른다.
        private void OnHudShownChanged(HudShownChanged message)
        {
            _isHudHidden = !message.IsShown;
            if (_isHudHidden)
            {
                HideGain();
            }
        }

        private void OnSeedChoiceRequested(SeedChoiceRequested message)
        {
            OpenToChoose(message.SlotMask);
        }

        private void OnShipChoiceRequested(ShipChoiceRequested message)
        {
            OpenToChoose(message.SlotMask);
        }

        // 심을 씨앗이나 상자에 팔 것을 고르라고 한다: 판을 펼치고 고를 칸만 또렷하게 둔다. 소리는 손가락으로 펼친 것과 같다.
        // 이미 그렇게 펼쳐져 있으면 (버튼을 또 눌렀다) 판은 그대로 두고 고를 칸을 처음부터 다시 키운다.
        private void OpenToChoose(int slotMask)
        {
            if (!_isChoosing || !IsExpanded)
            {
                // 고르기가 끝났다는 알림이 방금 뜬 고르라는 글을 내리지 않게, 앞의 고르기는 조용히 잇는다.
                _isChoosing = false;
                SetExpanded(true);
            }

            ScaleBrightIcons(1f);
            SetBrightSlots(slotMask);
            _isChoosing = true;
            _pulseClock = 0f;
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
        }

        // 고를 칸의 그림이 커졌다 돌아온다. 흔들림을 줄이는 설정이면 옅은 칸들 사이의 또렷함만으로 알린다.
        private void Pulse(float seconds)
        {
            if (_device != null && _device.IsReduceShakeOn)
            {
                return;
            }

            _pulseClock = Mathf.Repeat(_pulseClock + seconds, _settings.SlotPulseSeconds);
            ScaleBrightIcons(Mathf.Lerp(1f, _settings.SlotPulseScale, Mathf.Sin(_pulseClock / _settings.SlotPulseSeconds * Mathf.PI)));
        }

        private void ScaleBrightIcons(float scale)
        {
            var size = new Vector3(scale, scale, 1f);
            for (int i = 0; i < _slotIcons.Length; i++)
            {
                if (!IsDimmed(i))
                {
                    _slotIcons[i].rectTransform.localScale = size;
                }
            }
        }

        // 판이 접히거나 새로 펼쳐진다. 고르는 중이었으면 끝났다고 알린다 (고르라는 글이 내려간다).
        private void EndChoice()
        {
            ScaleBrightIcons(1f);
            _isChoiceStale = false;
            _isReleaseSeen = false;
            if (_isChoosing)
            {
                _isChoosing = false;
                _bus.Publish(new BagChoiceEnded());
            }
        }

        // 창이나 잠이 끼어들면 고르기는 끝난 것이다 (하룻밤 뒤에는 계절이 바뀌어 옅은 칸이 틀릴 수 있다). 창 뒤에 고르라는 판을 남기지 않는다.
        private void OnControlsLockChanged(ControlsLockChanged changed)
        {
            if (changed.IsLocked && _isChoosing)
            {
                SetExpanded(false);
            }
        }

        // 고르는 사이에 할 일이 달라졌다 (이웃이 앞에 왔다). 버튼을 눌러도 접히지 않으므로 여기서 접는다. 고르는 손가락이 칸에 있으면 두고, 떼면 고르기로 끝난다. 칸 밖에서 떼었으면 그때 접는다 (DropStaleChoice).
        private void OnActionOfferChanged(ActionOfferChanged changed)
        {
            _isChoiceStale = _isChoosing && changed.Detail != ActionDetail.OpensBag;
            _isReleaseSeen = false;
            if (_isChoiceStale && !IsHoldingInside())
            {
                SetExpanded(false);
            }
        }

        // 칸에 있던 손가락이 칸 밖에서 떨어졌다: 고른 것이 없으니 아무도 판을 접지 않는다. 뗀 다음 프레임에 접는다 (그 프레임에 칸의 누름이 먼저 처리된다).
        private void DropStaleChoice()
        {
            if (!_isChoiceStale || IsHoldingInside())
            {
                return;
            }

            if (_isReleaseSeen)
            {
                SetExpanded(false);
                return;
            }

            _isReleaseSeen = true;
        }

        // 바뀐 때에만 색을 쓴다.
        private void SetBrightSlots(int slotMask)
        {
            if (_brightSlots == slotMask)
            {
                return;
            }

            _brightSlots = slotMask;
            for (int i = 0; i < _slotIcons.Length; i++)
            {
                float alpha = IsDimmed(i) ? _settings.SlotDimAlpha : 1f;
                Color color = _slotIcons[i].color;
                color.a = alpha;
                _slotIcons[i].color = color;
                _slotCounts[i].alpha = alpha;
            }
        }

        private void HideGain()
        {
            _gain.SetActive(false);
            _gainItemId = null;
            _gainTotal = 0;
            _gainRemaining = 0f;
            _bounceRemaining = 0f;
            _bounce.localScale = Vector3.one;
        }
    }
}
