using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// Game 의 HUD 와 창의 키보드·게임패드 단축 (M10d S6b, 설계 2.9). 걷기·동작(Move·Act)은 플레이어가 읽고, 여기는 그 밖의 것만 본다.
    /// 창이 떠 있으면 맨 위 창의 버튼만 누른다: 확인(스페이스·엔터)은 그 창의 으뜸 버튼, 취소(Esc)는 닫기, 주기(F)는 대사 창의 주기. 으뜸 버튼이 없는 창은 확인을 받지 않는다.
    /// 창이 뜬 뒤 그 창의 WindowTapGuard 와 같은 시간이 지나고 세 키가 모두 한 번 떼어져야 받는다 (창을 연 누름, 누른 채였던 스페이스가 답이 되지 않게, 설계 2.7).
    /// 막이 없는 창은 GameSettings.WindowTapGuardSeconds 다. 재화를 쓰는 확인 창은 막이 더 길어 키도 그만큼 기다린다 (M11 R2).
    /// 창이 없고 조작이 풀려 있으면 핫바(숫자 1–9·0, Q·E 넘기기, I 펼치기), 지도(M), Esc(펼친 판 접기, 아니면 설정)를 받는다.
    /// 지도·설정은 요청만 싣는다 (흐름 중이면 받는 쪽이 버린다). 게임플레이를 직접 모르고 버스의 잠금(ControlsLockChanged)만 듣는다. Update 는 할당하지 않는다.
    /// </summary>
    public sealed class HudKeys : MonoBehaviour
    {
        private const int NoWindow = -1;
        private const int NoSelection = -1;

        [SerializeField] private InputActionReference _submitAction;
        [SerializeField] private InputActionReference _cancelAction;
        [SerializeField] private InputActionReference _giveAction;
        [Tooltip("Number keys (pass-through). Each binding scales the press to its slot number (1..10), so every key is judged on its own.")]
        [SerializeField] private InputActionReference _slotAction;
        [SerializeField] private InputActionReference _slotPreviousAction;
        [SerializeField] private InputActionReference _slotNextAction;
        [SerializeField] private InputActionReference _bagAction;
        [SerializeField] private InputActionReference _mapAction;
        [SerializeField] private HotbarHud _hotbar;
        [SerializeField] private GameSettings _settings;
        [Tooltip("Objects that are active exactly while a window is shown, in draw order (the last active one is on top).")]
        [SerializeField] private GameObject[] _windows = new GameObject[0];
        [Tooltip("Per window: the button the submit key presses. Empty when the window has no single primary button.")]
        [SerializeField] private Button[] _submitButtons = new Button[0];
        [Tooltip("Per window: the button the cancel key presses (close, no, or the only button).")]
        [SerializeField] private Button[] _cancelButtons = new Button[0];
        [Tooltip("Per window: the button the give key presses. Empty except the dialogue.")]
        [SerializeField] private Button[] _giveButtons = new Button[0];

        private EventBus _bus;
        private InputAction _submit;
        private InputAction _cancel;
        private InputAction _give;
        private InputAction _slot;
        private InputAction _slotPrevious;
        private InputAction _slotNext;
        private InputAction _bag;
        private InputAction _map;

        // 창마다의 막 (_windows 의 순서). 막이 없는 창은 null 이다.
        private WindowTapGuard[] _guards;

        private bool _isLocked;

        // 이번 프레임에 눌린 숫자 키의 칸 번호 (0 부터). 없으면 -1. 키마다 따로 받는다 (다른 숫자 키를 누른 채여도 새 키가 고른다).
        private int _pressedSlot = NoSelection;
        private int _shownWindow = NoWindow;
        private float _windowShownAt;
        private bool _isArmed;

        /// <summary>맨 위에 떠 있는 창의 번호 (_windows 의 순서). 없으면 -1.</summary>
        public int TopWindow => FindTopWindow();

        /// <summary>떠 있는 창이 키를 받을 준비가 되었으면 true (창이 뜬 뒤 키가 한 번 떼어졌고 막는 시간이 지났다).</summary>
        public bool IsWindowArmed => _shownWindow != NoWindow && _isArmed
            && Time.unscaledTime - _windowShownAt >= GuardSeconds(_shownWindow);

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _submit = _submitAction.action;
            _cancel = _cancelAction.action;
            _give = _giveAction.action;
            _slot = _slotAction.action;
            _slotPrevious = _slotPreviousAction.action;
            _slotNext = _slotNextAction.action;
            _bag = _bagAction.action;
            _map = _mapAction.action;
            _guards = new WindowTapGuard[_windows.Length];
            for (int i = 0; i < _windows.Length; i++)
            {
                if (_windows[i] != null)
                {
                    _windows[i].TryGetComponent(out _guards[i]);
                }
            }
        }

        private void OnEnable()
        {
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _slot.performed += OnSlotPerformed;
            SetActionsEnabled(true);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _slot.performed -= OnSlotPerformed;
            SetActionsEnabled(false);
            _pressedSlot = NoSelection;
        }

        // LateUpdate: 그 프레임의 Update 에서 뜬 창을 같은 프레임(같은 시각)에 알아본다. 창의 WindowTapGuard 와 막는 시간의 시작이 같다.
        private void LateUpdate()
        {
            // 숫자 키는 이번 프레임의 것만 받는다 (창·잠금 중에 눌린 것은 버린다).
            int pressedSlot = _pressedSlot;
            _pressedSlot = NoSelection;
            int top = FindTopWindow();
            if (top != _shownWindow)
            {
                _shownWindow = top;
                _windowShownAt = Time.unscaledTime;
                _isArmed = false;
            }

            if (top != NoWindow)
            {
                UpdateWindow(top);
                return;
            }

            if (!_isLocked)
            {
                UpdateHud(pressedSlot);
            }
        }

        private void UpdateWindow(int window)
        {
            // 창이 뜬 뒤 확인·취소·주기가 모두 한 번 떼어져야 받는다 (창을 열게 한 키를 누른 채로는 답하지 않는다).
            // 떼어진 것은 막는 시간 안에도 센다. 막는 시간이 지난 뒤의 새 누름만 받는다.
            if (!_isArmed)
            {
                _isArmed = !_submit.IsPressed() && !_cancel.IsPressed() && !_give.IsPressed();
                return;
            }

            if (Time.unscaledTime - _windowShownAt < GuardSeconds(window))
            {
                return;
            }

            if (_submit.WasPressedThisFrame())
            {
                Press(_submitButtons, window);
            }
            else if (_cancel.WasPressedThisFrame())
            {
                Press(_cancelButtons, window);
            }
            else if (_give.WasPressedThisFrame())
            {
                Press(_giveButtons, window);
            }
        }

        private void UpdateHud(int pressedSlot)
        {
            if (pressedSlot != NoSelection)
            {
                // 이미 든 칸이면 그대로 둔다 (누름이 내려놓기가 되지 않게).
                if (pressedSlot != _hotbar.SelectedIndex)
                {
                    _hotbar.Choose(pressedSlot);
                }
            }
            else if (_slotPrevious.WasPressedThisFrame())
            {
                Step(-1);
            }
            else if (_slotNext.WasPressedThisFrame())
            {
                Step(1);
            }
            else if (_bag.WasPressedThisFrame())
            {
                // 손가락으로 누른 꺾쇠와 같은 소리가 난다 (ButtonSound 는 단추의 것이다)
                _hotbar.ToggleExpanded();
                _bus.Publish(new ButtonPressed(ButtonKind.Tap));
            }
            else if (_map.WasPressedThisFrame())
            {
                _hotbar.Collapse();
                _bus.Publish(new MapRequested());
            }
            else if (_cancel.WasPressedThisFrame())
            {
                if (_hotbar.IsExpanded)
                {
                    _hotbar.Collapse();
                }
                else
                {
                    _bus.Publish(new SettingsRequested());
                }
            }
        }

        // 고른 칸에서 한 칸 넘긴다 (끝에서 돌아온다). 고른 것이 없으면 다음은 첫 칸, 앞은 마지막 칸이다.
        private void Step(int direction)
        {
            int count = _hotbar.SlotCount;
            int selected = _hotbar.SelectedIndex;
            int next = selected == NoSelection
                ? (direction > 0 ? 0 : count - 1)
                : (selected + direction + count) % count;
            _hotbar.Choose(next);
        }

        // 그 창이 뜬 뒤 키를 받지 않는 시간: 창의 막과 같다. 막이 없는 창은 기본값이다.
        private float GuardSeconds(int window)
        {
            WindowTapGuard guard = _guards[window];
            return guard != null ? guard.Seconds : _settings.WindowTapGuardSeconds;
        }

        private int FindTopWindow()
        {
            for (int i = _windows.Length - 1; i >= 0; i--)
            {
                if (_windows[i] != null && _windows[i].activeInHierarchy)
                {
                    return i;
                }
            }

            return NoWindow;
        }

        // 그 창의 그 버튼이 보이고 눌릴 수 있으면 손가락으로 누른 것처럼 onClick 을 부른다.
        private static void Press(Button[] buttons, int window)
        {
            if (window >= buttons.Length)
            {
                return;
            }

            Button button = buttons[window];
            if (button != null && button.isActiveAndEnabled && button.IsInteractable())
            {
                button.onClick.Invoke();
            }
        }

        // 숫자 키 하나가 바뀔 때마다 불린다 (PassThrough: 다른 키를 누른 채여도 키마다 온다). 값은 그 키의 칸 번호(1..10)로 늘린 것이고 뗄 때는 0 이다.
        private void OnSlotPerformed(InputAction.CallbackContext context)
        {
            int number = Mathf.RoundToInt(context.ReadValue<float>());
            if (number >= 1)
            {
                _pressedSlot = number - 1;
            }
        }

        private void OnControlsLockChanged(ControlsLockChanged changed)
        {
            _isLocked = changed.IsLocked;
        }

        private void SetActionsEnabled(bool isEnabled)
        {
            SetEnabled(_submit, isEnabled);
            SetEnabled(_cancel, isEnabled);
            SetEnabled(_give, isEnabled);
            SetEnabled(_slot, isEnabled);
            SetEnabled(_slotPrevious, isEnabled);
            SetEnabled(_slotNext, isEnabled);
            SetEnabled(_bag, isEnabled);
            SetEnabled(_map, isEnabled);
        }

        private static void SetEnabled(InputAction action, bool isEnabled)
        {
            if (isEnabled)
            {
                action.Enable();
            }
            else
            {
                action.Disable();
            }
        }
    }
}
