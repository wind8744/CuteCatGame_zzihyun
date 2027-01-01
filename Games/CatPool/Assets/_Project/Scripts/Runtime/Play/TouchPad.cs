using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 화면을 덮는 누르는 판 (홀인냥의 AimPad 와 같은 짜임). 처음 닿은 손가락(또는 마우스 왼쪽 단추) 하나만 따라간다. 당구대와 띠가 이것 하나를 나눠 써서,
    /// 한 손가락이 겨누는 동안 다른 손가락이 띠를 당기지 못한다. 자리는 화면 픽셀이다. 앱이 뒤로 가거나 시스템이 터치를 거두면 뗀 것이 아니라 잃은 것이다.
    /// </summary>
    public sealed class TouchPad : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        private int _pointerId = NoPointer;

        public event Action<Vector2> Pressed;
        public event Action<Vector2> Moved;
        public event Action<Vector2> Released;
        public event Action Lost;

        public bool IsHeld => _pointerId != NoPointer;

        private void OnDisable()
        {
            Lose();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Lose();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Lose();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsHeld || eventData.button != PointerEventData.InputButton.Left) return;
            _pointerId = eventData.pointerId;
            Pressed?.Invoke(eventData.position);
        }

        /// <summary>끌기 문턱을 없앤다. 문턱은 당구대와 띠가 저마다 정한다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsMine(eventData)) Moved?.Invoke(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;
            if (IsCanceled(eventData))
            {
                Lose();
                return;
            }

            _pointerId = NoPointer;
            Released?.Invoke(eventData.position);
        }

        private void Lose()
        {
            if (!IsHeld) return;
            _pointerId = NoPointer;
            Lost?.Invoke();
        }

        private bool IsMine(PointerEventData eventData)
        {
            return IsHeld && eventData.pointerId == _pointerId && eventData.button == PointerEventData.InputButton.Left;
        }

        // UGUI 의 모듈은 시스템이 거둔 터치도 뗀 것으로 알린다. 알림이나 전화가 공을 치면 안 된다.
        private static bool IsCanceled(PointerEventData eventData)
        {
            if (!(eventData is ExtendedPointerEventData touched) || !(touched.device is Touchscreen screen)) return false;
            foreach (TouchControl touch in screen.touches)
            {
                if (touch.touchId.ReadValue() == touched.touchId) return touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled;
            }

            return false;
        }
    }
}
