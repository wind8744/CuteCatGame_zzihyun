using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 임시 판의 입력 (S1): 이동과 밀치기, 그리고 다시 하기 같은 시험용 키.
    /// 화면의 스틱과 단추는 Input System 의 OnScreenControl 이 가상 게임패드로 넣으므로 같은 액션이 받는다.
    /// 정식 입력 에셋(`IA_Gameplay`)은 S2 에서 만든다.
    /// </summary>
    public sealed class PlayerControls : IDisposable
    {
        private const string MoveName = "Move";
        private const string ShoveName = "Shove";
        private const string RestartName = "Restart";
        private const string SwapName = "Swap";
        private const string LevelName = "Level";
        private const int LevelCount = 3;

        private readonly InputAction _move;
        private readonly InputAction _shove;
        private readonly InputAction _restart;
        private readonly InputAction _swap;
        private readonly InputAction[] _levels = new InputAction[LevelCount];

        public PlayerControls()
        {
            _move = new InputAction(MoveName, InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _shove = new InputAction(ShoveName, InputActionType.Button);
            _shove.AddBinding("<Keyboard>/space");
            _shove.AddBinding("<Keyboard>/j");
            _shove.AddBinding("<Gamepad>/buttonSouth");

            _restart = new InputAction(RestartName, InputActionType.Button, "<Keyboard>/r");
            _swap = new InputAction(SwapName, InputActionType.Button, "<Keyboard>/tab");

            for (int i = 0; i < LevelCount; i++)
            {
                _levels[i] = new InputAction(LevelName + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
            }
        }

        /// <summary>스틱 방향 (길이 1 이하).</summary>
        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);

        /// <summary>밀치기 단추를 누르고 있는가 (오래 누르면 모아 치기).</summary>
        public bool ShoveHeld => _shove.IsPressed();

        public bool ShovePressedThisFrame => _shove.WasPressedThisFrame();
        public bool RestartPressedThisFrame => _restart.WasPressedThisFrame();
        public bool SwapPressedThisFrame => _swap.WasPressedThisFrame();

        /// <summary>이번 프레임에 눌린 난이도 키 (1–3). 없으면 0.</summary>
        public int LevelPressedThisFrame
        {
            get
            {
                for (int i = 0; i < LevelCount; i++)
                {
                    if (_levels[i].WasPressedThisFrame()) return i + 1;
                }

                return 0;
            }
        }

        public void Enable()
        {
            _move.Enable();
            _shove.Enable();
            _restart.Enable();
            _swap.Enable();
            for (int i = 0; i < LevelCount; i++) _levels[i].Enable();
        }

        public void Disable()
        {
            _move.Disable();
            _shove.Disable();
            _restart.Disable();
            _swap.Disable();
            for (int i = 0; i < LevelCount; i++) _levels[i].Disable();
        }

        public void Dispose()
        {
            _move.Dispose();
            _shove.Dispose();
            _restart.Dispose();
            _swap.Dispose();
            for (int i = 0; i < LevelCount; i++) _levels[i].Dispose();
        }
    }
}
