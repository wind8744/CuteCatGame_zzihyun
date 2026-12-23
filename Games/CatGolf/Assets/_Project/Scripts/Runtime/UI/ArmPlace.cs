using UnityEngine;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.UI
{
    /// <summary>아래 띠의 앞발이 홀 그림을 넘지 않게, 띠가 좁은 화면에서는 그만큼 화면 아래로 내린다. 화면의 크기가 바뀔 때만 돈다.</summary>
    public sealed class ArmPlace : MonoBehaviour
    {
        private const float Gap = 3f;

        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _arm;
        [Tooltip("The height of the raised paw, in canvas units.")]
        [SerializeField] private float _height;

        private void OnEnable()
        {
            Place();
        }

        private void OnRectTransformDimensionsChange()
        {
            Place();
        }

        private void Place()
        {
            if (_canvas == null || _arm == null) return;
            Rect screen = _canvas.rect;
            if (screen.width <= 0f || screen.height <= 0f) return;
            float band = HoleFraming.BandShareOf(screen.width / screen.height) * screen.height;
            _arm.anchoredPosition = new Vector2(0f, Mathf.Min(0f, band - Gap - _height));
        }
    }
}
