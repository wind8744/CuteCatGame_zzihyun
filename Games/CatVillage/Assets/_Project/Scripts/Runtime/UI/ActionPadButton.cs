using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 화면의 동작 버튼 (M10d). 누르는 동안 가상 게임패드의 버튼에 1 을 쓰고 그림을 조금 줄인다 (눌림 빛). 플레이어는 그 버튼이 묶인 Act 액션만 읽는다.
    /// 누른 손가락 하나만 따라간다: 다른 손가락(걷는 엄지)이 떼어져도 눌림이 풀리지 않는다.
    /// </summary>
    public sealed class ActionPadButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [SerializeField] private RectTransform _picture;
        [SerializeField, Range(0.5f, 1f)] private float _pressedScale = 0.9f;
        [InputControl(layout = "Button")]
        [SerializeField] private string _controlPath = "<Gamepad>/buttonSouth";

        private int _pointerId = NoPointer;

        /// <summary>손가락 하나가 누르고 있으면 true.</summary>
        public bool IsPressed => _pointerId != NoPointer;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        protected override void OnDisable()
        {
            _pointerId = NoPointer;
            _picture.localScale = Vector3.one;
            base.OnDisable();
        }

        /// <summary>누름을 쓴다. 이미 다른 손가락이 누르고 있으면 무시한다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsPressed)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _picture.localScale = Vector3.one * _pressedScale;
            SendValueToControl(1f);
        }

        /// <summary>누른 손가락을 떼면 놓는다.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
            {
                return;
            }

            _pointerId = NoPointer;
            _picture.localScale = Vector3.one;
            SendValueToControl(0f);
        }
    }
}
