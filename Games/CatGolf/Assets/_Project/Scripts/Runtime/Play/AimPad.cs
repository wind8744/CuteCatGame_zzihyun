using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 화면을 덮는 누르는 판. 처음 닿은 손가락(또는 마우스 왼쪽 단추) 하나만 따라간다. 그 위에 놓인 단추의 누름은 UGUI 가 가른다.
    /// 자리는 화면 픽셀이다. 앱이 뒤로 가거나 시스템이 터치를 거두면 뗀 것이 아니라 잃은 것이다: 치지 않는다.
    /// </summary>
    public sealed class AimPad : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        private int _pointerId = NoPointer;

        public event Action<Vector2> Pressed;
        public event Action<Vector2> Moved;
        public event Action<Vector2> Released;
        public event Action Lost;

        public bool IsHeld => _pointerId != NoPointer;

        /// <summary>쥔 손가락의 마지막 자리 (픽셀).</summary>
        public Vector2 Point { get; private set; }

        /// <summary>쥔 손가락이 처음 닿은 자리 (픽셀).</summary>
        public Vector2 Origin { get; private set; }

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

        /// <summary>쥔 손가락을 더 듣지 않는다. 떼었다 다시 대야 듣는다.</summary>
        public void Forget()
        {
            _pointerId = NoPointer;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsHeld || eventData.button != PointerEventData.InputButton.Left) return;
            _pointerId = eventData.pointerId;
            Point = eventData.position;
            Origin = Point;
            Pressed?.Invoke(Point);
        }

        /// <summary>끌기 문턱을 없앤다. 문턱의 크기만큼 겨눔이 튀지 않게 한다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;
            Point = eventData.position;
            Moved?.Invoke(Point);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;
            if (IsCanceled(eventData))
            {
                Lose();
                return;
            }

            Point = eventData.position;
            _pointerId = NoPointer;
            Released?.Invoke(Point);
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
