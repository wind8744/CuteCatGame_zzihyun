using UnityEngine;
using UnityEngine.EventSystems;

namespace CatGames.CatGolf.UI
{
    /// <summary>넓은 단추가 눌린 동안 그 위의 글자를 그림과 함께 내린다.</summary>
    public sealed class PressSink : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _content;
        [SerializeField] private float _depth = 3.7f;

        private bool _isDown;

        private void OnDisable()
        {
            Set(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Set(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Set(false);
        }

        private void Set(bool isDown)
        {
            if (_isDown == isDown) return;
            _isDown = isDown;
            _content.anchoredPosition += new Vector2(0f, isDown ? -_depth : _depth);
        }
    }
}
