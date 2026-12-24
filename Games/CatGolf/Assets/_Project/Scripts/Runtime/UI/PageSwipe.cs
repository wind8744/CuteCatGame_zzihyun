using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatGames.CatGolf.UI
{
    /// <summary>책장을 옆으로 밀어 넘긴다. 책장 위의 단추에서 시작해도 듣고, 그때 그 단추는 눌리지 않는다.</summary>
    public sealed class PageSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        // 누르다 조금 밀린 손가락은 누른 것이다
        private const float SlackPoints = 10f;
        private const float TurnPoints = 36f;

        private Canvas _canvas;
        private int _previousThreshold;
        private Vector2 _from;

        /// <summary>1 이면 뒷장으로, -1 이면 앞장으로.</summary>
        public event Action<int> Swiped;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        private void OnEnable()
        {
            if (EventSystem.current == null) return;
            _previousThreshold = EventSystem.current.pixelDragThreshold;
            EventSystem.current.pixelDragThreshold = Mathf.Max(_previousThreshold, Mathf.RoundToInt(SlackPoints * _canvas.scaleFactor));
        }

        private void OnDisable()
        {
            if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = _previousThreshold;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _from = eventData.pressPosition;
        }

        // 이것이 있어야 시작과 끝이 불린다
        public void OnDrag(PointerEventData eventData)
        {
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Vector2 moved = (eventData.position - _from) / _canvas.scaleFactor;
            if (Mathf.Abs(moved.x) < TurnPoints || Mathf.Abs(moved.x) < Mathf.Abs(moved.y)) return;
            Swiped?.Invoke(moved.x < 0f ? 1 : -1);
        }
    }
}
