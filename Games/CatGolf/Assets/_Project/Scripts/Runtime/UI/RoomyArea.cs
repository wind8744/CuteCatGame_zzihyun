using UnityEngine;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 창에 든 것을 남는 자리만큼 키운다. 캔버스는 390×844 가 다 들어가게 줄어드므로, 짧고 넓은 옛 화면에서는 옆이 남는데도 줄과 단추가 엄지보다 작아진다.
    /// 화면의 크기가 바뀔 때만 다시 맞춘다.
    /// </summary>
    public sealed class RoomyArea : MonoBehaviour
    {
        // 넓은 화면에서 끝없이 벌어지지 않는다
        private const float Widest = 1.08f;

        [SerializeField] private RectTransform _room;
        [Tooltip("Everything inside fits in this size, in points.")]
        [SerializeField] private Vector2 _need = new Vector2(390f, 844f);

        /// <summary>안에 든 것이 커진 배율. 1 보다 작아지지 않는다.</summary>
        public float Grow { get; private set; } = 1f;

        private void OnEnable()
        {
            Fit();
        }

        private void OnRectTransformDimensionsChange()
        {
            Fit();
        }

        private void Fit()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (_room == null || size.x <= 0f || size.y <= 0f) return;
            Grow = Mathf.Max(1f, Mathf.Min(size.x / _need.x, size.y / _need.y));
            _room.localScale = new Vector3(Grow, Grow, 1f);
            _room.sizeDelta = new Vector2(Mathf.Min(size.x / Grow, _need.x * Widest), size.y / Grow);
        }
    }
}
