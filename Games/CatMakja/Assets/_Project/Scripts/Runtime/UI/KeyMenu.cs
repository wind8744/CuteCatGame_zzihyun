using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 화면 하나의 키보드: 방향키로 단추 사이를 옮기고, Enter 로 누르고, Esc 로 나간다 (허브 §6.1). 방향키를 쓰기 전의 Enter 는 큰 단추다.
    /// UI 의 액션 에셋(IA_UI)에는 키보드를 넣지 않으므로 화면이 따로 듣는다 (넣으면 키보드 설정이 바뀔 때 쥔 손가락이 풀린다, HeldTouchTests).
    /// 켜져 있는 화면이 하나뿐이므로 듣는 것도 하나뿐이다.
    /// </summary>
    public sealed class KeyMenu : MonoBehaviour
    {
        private const string MoveName = "MenuMove";
        private const string ConfirmName = "MenuConfirm";
        private const string CancelName = "MenuCancel";

        // 옆으로 벗어난 단추는 그만큼 멀게 친다: 아래를 눌렀을 때 바로 아래의 것이 먼저다
        private const float AsideCost = 2f;

        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private Button _default;
        [SerializeField] private Button _cancel;

        // 고른 단추를 두르는 테. 방향키를 쓰기 전에는 보이지 않는다 (손가락으로 하는 사람에게는 잡음이다).
        [SerializeField] private RectTransform _cursor;
        [SerializeField] private float _cursorMargin = 18f;

        private InputAction _move;
        private InputAction _confirm;
        private InputAction _cancelAction;
        private Button _picked;

        /// <summary>방향키로 고른 단추 (없으면 null).</summary>
        public Button Picked => _picked;

        private void Awake()
        {
            _move = new InputAction(MoveName, InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _confirm = new InputAction(ConfirmName, InputActionType.Button, "<Keyboard>/enter");
            _confirm.AddBinding("<Keyboard>/numpadEnter");
            _cancelAction = new InputAction(CancelName, InputActionType.Button, "<Keyboard>/escape");
            _move.performed += OnMovePerformed;
            _confirm.performed += OnConfirmPerformed;
            _cancelAction.performed += OnCancelPerformed;
        }

        private void OnEnable()
        {
            Pick(null);
            _move.Enable();
            _confirm.Enable();
            _cancelAction.Enable();
        }

        private void OnDisable()
        {
            _move.Disable();
            _confirm.Disable();
            _cancelAction.Disable();
        }

        private void OnDestroy()
        {
            _move?.Dispose();
            _confirm?.Dispose();
            _cancelAction?.Dispose();
        }

        private static bool IsUsable(Button button)
        {
            return button != null && button.isActiveAndEnabled && button.IsInteractable();
        }

        // 고른 단추가 눌러서 꺼졌어도 (음량이 끝에 닿았다) 고른 것은 그대로다: 거기서 옮겨 가고, Enter 가 큰 단추(닫기)로 새지 않는다
        private bool IsStillPicked()
        {
            return _picked != null && _picked.isActiveAndEnabled;
        }

        // 화면에 놓인 자리로 다음 단추를 찾는다: 씬마다 이웃을 손으로 잇지 않는다
        private Button FindNext(Vector2 direction)
        {
            Vector2 from = Center(_picked);
            Button best = null;
            float bestCost = float.MaxValue;
            foreach (Button button in _buttons)
            {
                if (button == _picked || !IsUsable(button)) continue;
                Vector2 to = Center(button) - from;
                float along = Vector2.Dot(to, direction);
                if (along <= 1f) continue;
                float cost = along + (to - direction * along).magnitude * AsideCost;
                if (cost >= bestCost) continue;
                bestCost = cost;
                best = button;
            }

            return best;
        }

        private static Vector2 Center(Button button)
        {
            var rect = (RectTransform)button.transform;
            return rect.TransformPoint(rect.rect.center);
        }

        private void Pick(Button button)
        {
            _picked = button;
            if (_cursor == null) return;
            _cursor.gameObject.SetActive(button != null);
            if (button == null) return;

            // 단추의 자식으로 두어 단추가 움직이거나 커져도 함께 간다
            _cursor.SetParent(button.transform, false);
            _cursor.anchorMin = Vector2.zero;
            _cursor.anchorMax = Vector2.one;
            _cursor.offsetMin = new Vector2(-_cursorMargin, -_cursorMargin);
            _cursor.offsetMax = new Vector2(_cursorMargin, _cursorMargin);
        }

        private static void Press(Button button)
        {
            if (IsUsable(button)) button.onClick.Invoke();
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            Vector2 move = context.ReadValue<Vector2>();
            if (move == Vector2.zero) return;

            // 처음 누른 방향키는 큰 단추를 짚기만 한다
            if (!IsStillPicked())
            {
                Button first = IsUsable(_default) ? _default : Array.Find(_buttons, IsUsable);
                if (first != null) Pick(first);
                return;
            }

            Vector2 direction = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) : new Vector2(0f, Mathf.Sign(move.y));
            Button next = FindNext(direction);
            if (next != null) Pick(next);
        }

        private void OnConfirmPerformed(InputAction.CallbackContext context)
        {
            Press(IsStillPicked() ? _picked : _default);
        }

        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            Press(_cancel);
        }
    }
}
