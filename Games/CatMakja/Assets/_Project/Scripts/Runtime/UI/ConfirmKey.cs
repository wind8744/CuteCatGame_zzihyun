using System;
using UnityEngine.InputSystem;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 키보드의 확인 (Enter, 허브 §6.1). UI 의 액션 에셋(IA_UI)에는 키보드를 넣지 않으므로 화면이 따로 듣는다
    /// (넣으면 키보드 설정이 바뀔 때 쥔 손가락이 풀린다, HeldTouchTests).
    /// </summary>
    internal sealed class ConfirmKey : IDisposable
    {
        private const string ActionName = "Confirm";

        private readonly InputAction _action;

        public ConfirmKey()
        {
            _action = new InputAction(ActionName, InputActionType.Button, "<Keyboard>/enter");
            _action.AddBinding("<Keyboard>/numpadEnter");
            _action.performed += OnPerformed;
        }

        public event Action Pressed;

        public void Enable()
        {
            _action.Enable();
        }

        public void Disable()
        {
            _action.Disable();
        }

        public void Dispose()
        {
            _action.Dispose();
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            Pressed?.Invoke();
        }
    }
}
