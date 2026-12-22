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

        // 칸의 너비를 1 로 센 길이. 끄는 손가락은 칸의 경계를 이만큼 더 넘어야 옆 칸이 된다 (경계에서 떨지 않는다)
        private const float Slack = 0.25f;

        // 0 은 첫 칸의 왼쪽 끝에서 이만큼 (여유까지 반 칸) 나가야 된다: 첫 칸을 누르다 조금 밀린 엄지가 소리를 끄지 않는다
        private const float MuteAt = -0.25f;

        private RectTransform _rect;
        private Action<int> _picked;
        private int _steps;
        private int _pointerId = NoPointer;
        private int _level;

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

        // 전화나 알림이 끼어들면 뗀 신호가 오지 않을 수 있다. 쥔 채로 남으면 다음 손가락을 받지 못한다 (TouchStick 과 같다)
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) _pointerId = NoPointer;
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) _pointerId = NoPointer;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer) return;
            _pointerId = eventData.pointerId;

            // 첫 칸의 가장자리를 눌러도 한 칸이다. 0 은 끌어내렸을 때만 된다
            if (TryGetPlace(eventData, out float place)) Pick(LevelAt(Mathf.Max(0f, place)));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) _pointerId = NoPointer;
        }

        // 작은 끌기도 바로 따른다. 누르다 밀린 만큼은 Slack 이 거른다
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || !TryGetPlace(eventData, out float place)) return;
            float left = _level == 0 ? float.NegativeInfinity : _level == 1 ? MuteAt : _level - 1;
            float right = _level == 0 ? MuteAt : _level == _steps ? float.PositiveInfinity : _level;
            if (place < left - Slack || place > right + Slack) Pick(LevelAt(place));
        }

        private void Pick(int level)
        {
            _level = level;
            _picked(level);
        }

        // 자리의 왼쪽 끝에서 잰 손가락의 자리 (칸의 너비가 1)
        private bool TryGetPlace(PointerEventData eventData, out float place)
        {
            bool isFound = RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out Vector2 point);
            place = (point.x - _rect.rect.xMin) / _rect.rect.width * _steps;
            return isFound;
        }

        private int LevelAt(float place)
        {
            return place < MuteAt ? 0 : Mathf.Clamp(Mathf.FloorToInt(place) + 1, 1, _steps);
        }
    }
}
