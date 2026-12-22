using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatGames.UI
{
    /// <summary>
    /// 음량 칸들 위의 보이지 않는 누르는 자리. 칸은 손가락보다 좁아 칸마다 단추를 두지 않고, 눌렀거나 끌고 있는 자리의 x 에서 단계를 읽는다.
    /// SettingVolume 이 실행 중에 만든다. 줄에 바로 달지 않는 까닭: 끌기를 받는 부모가 있으면 작게·크게 단추를 누르다 조금 움직인 손가락의 누름이 취소된다.
    /// </summary>
    internal sealed class PipTouchArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        private const int NoPointer = int.MinValue;

        private RectTransform _rect;
        private Action<int> _picked;
        private int _steps;
        private int _pointerId = NoPointer;

        /// <summary>칸들을 덮는 자리를 만든다. 칸이 둘보다 적거나 한곳에 겹쳐 있으면 만들지 않는다. 단추들보다 뒤에 놓여 겹친 곳은 단추가 받는다.</summary>
        internal static void Create(Image[] pips, float height, Action<int> picked)
        {
            if (pips.Length < 2) return;
            Vector3 first = pips[0].transform.localPosition;
            float pitch = (pips[pips.Length - 1].transform.localPosition.x - first.x) / (pips.Length - 1);
            if (pitch <= 0f) return;

            var area = new GameObject("PipTouchArea", typeof(RectTransform)).AddComponent<PipTouchArea>();
            area._rect = (RectTransform)area.transform;
            area._rect.SetParent(pips[0].transform.parent, false);
            area._rect.SetAsFirstSibling();
            area._rect.sizeDelta = new Vector2(pitch * pips.Length, height);
            area._rect.localPosition = new Vector3(first.x + pitch * (pips.Length - 1) * 0.5f, first.y, 0f);
            area._steps = pips.Length;
            area._picked = picked;

            var image = area.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.canvasRenderer.cullTransparentMesh = true;
        }

        private void OnDisable()
        {
            _pointerId = NoPointer;
        }

        /// <summary>자리의 왼쪽 끝에서 잰 x 의 단계. 왼쪽 밖이면 0, 오른쪽 밖이면 끝 칸이다.</summary>
        internal static int LevelAt(float x, float width, int steps)
        {
            return Mathf.Clamp(Mathf.FloorToInt(x / width * steps) + 1, 0, steps);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer) return;
            _pointerId = eventData.pointerId;

            // 첫 칸의 가장자리를 눌러도 한 칸이다. 0 은 끌어내렸을 때만 된다
            Pick(eventData, 1);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) _pointerId = NoPointer;
        }

        // 칸은 좁다. 끌기로 칠 만큼 움직이기를 기다리면 한 칸을 건너뛴다
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) Pick(eventData, 0);
        }

        private void Pick(PointerEventData eventData, int lowest)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out Vector2 point)) return;
            Rect rect = _rect.rect;
            _picked(Mathf.Max(lowest, LevelAt(point.x - rect.xMin, rect.width, _steps)));
        }
    }
}
