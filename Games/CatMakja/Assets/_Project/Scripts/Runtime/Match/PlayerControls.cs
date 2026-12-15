using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 입력: 이동, 밀치기, 일시정지, 다시 하기, 그리고 임시 판의 시험용 키 (허브 §6.1).
    /// 화면의 스틱과 단추는 가상 게임패드로 값을 넣으므로 같은 액션이 받는다.
    ///
    /// 키보드의 ConfigurationChanged (맥의 한/영 전환, 하드웨어 키보드 연결)가 오면 Input System 은 키보드 바인딩이 든 액션을 다시 묶고 진행 중이던 값을 잊는다 (실측).
    /// 그래서 화면 스틱은 키보드와 다른 액션으로 받고, 밀치기를 쥐었는지는 액션이 아니라 묶인 단추의 값으로 본다. HeldTouchTests 가 지킨다.
    /// </summary>
    public sealed class PlayerControls : IDisposable
    {
        private const string MoveKeysName = "MoveKeys";
        private const string MoveStickName = "MoveStick";
        private const string ShoveName = "Shove";
        private const string RestartName = "Restart";
        private const string PauseName = "Pause";
        private const string SwapName = "Swap";
        private const string LevelName = "Level";
        private const int LevelCount = 3;

        private readonly InputAction _moveKeys;
        private readonly InputAction _moveStick;
        private readonly InputAction _shove;
        private readonly InputAction _restart;
        private readonly InputAction _pause;
        private readonly InputAction _swap;
        private readonly InputAction[] _levels = new InputAction[LevelCount];

        public PlayerControls()
        {
            _moveKeys = new InputAction(MoveKeysName, InputActionType.Value, expectedControlType: "Vector2");
            _moveKeys.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _moveKeys.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _moveStick = new InputAction(MoveStickName, InputActionType.Value, "<Gamepad>/leftStick", expectedControlType: "Vector2");

            _shove = new InputAction(ShoveName, InputActionType.Button);
            _shove.AddBinding("<Keyboard>/space");
            _shove.AddBinding("<Keyboard>/j");
            _shove.AddBinding("<Gamepad>/buttonSouth");

            _restart = new InputAction(RestartName, InputActionType.Button, "<Keyboard>/r");
            _pause = new InputAction(PauseName, InputActionType.Button, "<Keyboard>/escape");
            _pause.AddBinding("<Keyboard>/p");
            _swap = new InputAction(SwapName, InputActionType.Button, "<Keyboard>/tab");

            for (int i = 0; i < LevelCount; i++)
            {
                _levels[i] = new InputAction(LevelName + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
            }
        }

        /// <summary>이동 방향 (길이 1 이하). 스틱을 밀고 있으면 스틱, 아니면 키.</summary>
        public Vector2 Move
        {
            get
            {
                Vector2 stick = _moveStick.ReadValue<Vector2>();
                return Vector2.ClampMagnitude(stick != Vector2.zero ? stick : _moveKeys.ReadValue<Vector2>(), 1f);
            }
        }

        /// <summary>밀치기 단추를 누르고 있는가 (오래 누르면 모아 치기). 할당이 없다.</summary>
        public bool ShoveHeld
        {
            get
            {
                ReadOnlyArray<InputControl> controls = _shove.controls;
                for (int i = 0; i < controls.Count; i++)
                {
                    if (controls[i].IsPressed()) return true;
                }

                return false;
            }
        }

        public bool ShovePressedThisFrame => _shove.WasPressedThisFrame();
        public bool RestartPressedThisFrame => _restart.WasPressedThisFrame();
        public bool PausePressedThisFrame => _pause.WasPressedThisFrame();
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
            _moveKeys.Enable();
            _moveStick.Enable();
            _shove.Enable();
            _restart.Enable();
            _pause.Enable();
            _swap.Enable();
            for (int i = 0; i < LevelCount; i++) _levels[i].Enable();
        }

        public void Disable()
        {
            _moveKeys.Disable();
            _moveStick.Disable();
            _shove.Disable();
            _restart.Disable();
            _pause.Disable();
            _swap.Disable();
            for (int i = 0; i < LevelCount; i++) _levels[i].Disable();
        }

        public void Dispose()
        {
            _moveKeys.Dispose();
            _moveStick.Dispose();
            _shove.Dispose();
            _restart.Dispose();
            _pause.Dispose();
            _swap.Dispose();
            for (int i = 0; i < LevelCount; i++) _levels[i].Dispose();
        }
    }
}
