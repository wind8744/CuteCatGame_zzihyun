using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace CatGames.UI
{
    /// <summary>
    /// 누르고 있을 수 있는 화면 단추: 누르는 동안 가상 게임패드의 단추를 1 로 둔다. 짧게 누름과 길게 누름은 읽는 쪽이 가른다. 게임을 모른다.
    /// 손가락 하나만 따라가고, 그 손가락이 밖으로 미끄러져도 뗄 때까지 눌린 것이다. 누르는 판은 그림보다 넓어도 된다.
    /// 가상 게임패드의 값은 다음 입력 갱신에 들어온다. 같은 프레임에 들어야 하면 Pressed 를 듣는다.
    /// 앱이 포커스를 잃거나 멈추면 누르던 손가락을 놓는다.
    /// </summary>
    public sealed class TouchButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [InputControl(layout = "Button")]
        [SerializeField] private string _controlPath = "<Gamepad>/buttonSouth";

        private int _pointerId = NoPointer;

        /// <summary>손가락이 막 닿았다. 포인터 이벤트를 처리하는 그 프레임에 온다.</summary>
        public event Action Pressed;

        /// <summary>손가락 하나가 누르고 있으면 true.</summary>
        public bool IsPressed => _pointerId != NoPointer;

        /// <summary>잠겨 있으면 손가락을 받지 않는다.</summary>
        public bool IsLocked { get; private set; }

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        protected override void OnDisable()
        {
            // 단추 값은 기반 클래스가 0 으로 돌린다
            _pointerId = NoPointer;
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

        /// <summary>누른다. 이미 다른 손가락이 누르고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsLocked || IsPressed) return;
            _pointerId = eventData.pointerId;
            SendValueToControl(1f);
            Pressed?.Invoke();
        }

        /// <summary>누른 손가락을 떼면 놓는다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) ReleaseHeld();
        }

        /// <summary>누르던 손가락을 놓은 것으로 친다. 앱이 멈출 때와 배치를 바꿀 때 부른다.</summary>
        public void ReleaseHeld()
        {
            if (!IsPressed) return;
            _pointerId = NoPointer;
            SendValueToControl(0f);
        }

        /// <summary>창이 떠 있는 동안처럼 조작을 받지 않게 한다. 잠글 때 누르던 손가락을 놓는다.</summary>
        public void SetLocked(bool isLocked)
        {
            IsLocked = isLocked;
            if (isLocked) ReleaseHeld();
        }
    }
}
