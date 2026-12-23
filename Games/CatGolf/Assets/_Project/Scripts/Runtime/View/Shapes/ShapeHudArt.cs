using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatGolf.View
{
    /// <summary>홀 화면의 단추와 아이콘을 도형으로 그린다. 씬에는 자리만 있고 그림은 켜질 때 붙는다. 정식 그림이 들어오면 지운다.</summary>
    public sealed class ShapeHudArt : MonoBehaviour
    {
        [SerializeField] private RectTransform _holeIcon;
        [SerializeField] private RectTransform _strokeIcon;
        [SerializeField] private RectTransform _previous;
        [SerializeField] private RectTransform _next;
        [SerializeField] private RectTransform _slow;
        [SerializeField] private RectTransform _restart;
        [SerializeField] private RectTransform _pounceLeft;
        [SerializeField] private RectTransform _suspended;

        private ShapeSprites _shapes;

        private void Awake()
        {
            _shapes = new ShapeSprites();
            Picture(_holeIcon, _shapes.Square, Color.white, new Vector2(-5f, 0f), new Vector2(3f, 30f), 0f);
            Picture(_holeIcon, _shapes.Triangle, ShapePalette.Flag, new Vector2(5f, 7f), new Vector2(16f, 18f), -90f);
            Picture(_strokeIcon, _shapes.Disc, Color.white, Vector2.zero, Vector2.one * 22f, 0f);

            foreach (RectTransform button in new[] { _previous, _next, _slow, _restart }) button.GetComponent<Image>().sprite = _shapes.Disc;
            Picture(_previous, _shapes.Triangle, Color.white, Vector2.zero, new Vector2(26f, 22f), 90f);
            Picture(_next, _shapes.Triangle, Color.white, Vector2.zero, new Vector2(26f, 22f), -90f);
            Picture(_slow, _shapes.Triangle, Color.white, new Vector2(0f, 7f), new Vector2(22f, 14f), 180f);
            Picture(_slow, _shapes.Triangle, Color.white, new Vector2(0f, -7f), new Vector2(22f, 14f), 0f);
            Picture(_restart, _shapes.Arc, Color.white, Vector2.zero, Vector2.one * 36f, 0f);
            Picture(_restart, _shapes.Triangle, Color.white, new Vector2(13f, 3f), new Vector2(16f, 13f), 180f);

            var toe = new Vector2(9f, 12f);
            Picture(_pounceLeft, _shapes.Disc, ShapePalette.Pink, new Vector2(0f, -7f), new Vector2(24f, 19f), 0f);
            Picture(_pounceLeft, _shapes.Disc, ShapePalette.Pink, new Vector2(-15f, 4f), toe, 24f);
            Picture(_pounceLeft, _shapes.Disc, ShapePalette.Pink, new Vector2(-5.5f, 12f), toe, 8f);
            Picture(_pounceLeft, _shapes.Disc, ShapePalette.Pink, new Vector2(5.5f, 12f), toe, -8f);
            Picture(_pounceLeft, _shapes.Disc, ShapePalette.Pink, new Vector2(15f, 4f), toe, -24f);

            var bar = new Vector2(18f, 70f);
            Picture(_suspended, _shapes.Square, Color.white, new Vector2(-17f, 0f), bar, 0f);
            Picture(_suspended, _shapes.Square, Color.white, new Vector2(17f, 0f), bar, 0f);
        }

        private void OnDestroy()
        {
            _shapes.Dispose();
        }

        private static void Picture(Transform parent, Sprite shape, Color color, Vector2 position, Vector2 size, float degrees)
        {
            var rect = (RectTransform)new GameObject("Picture", typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0f, 0f, degrees);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = shape;
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
