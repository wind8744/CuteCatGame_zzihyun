using UnityEngine;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>책장을 넘기는 짧은 움직임: 새 장이 넘긴 쪽에서 조금 밀려오며 짙어진다. 흔들림 줄이기를 켜면 짙어지기만 한다. 눌리는 것은 막지 않는다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BookPageTurn : MonoBehaviour
    {
        private const float Seconds = 0.16f;
        private const float Slide = 30f;

        private CanvasGroup _group;
        private DeviceSettings _settings;
        private RectTransform _rect;
        private float _side;
        private float _shown = 1f;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            _settings = Services.Get<DeviceSettings>();
        }

        private void Update()
        {
            if (_shown >= 1f) return;
            _shown = Mathf.Min(1f, _shown + Time.unscaledDeltaTime / Seconds);
            Draw();
        }

        /// <param name="side">1 이면 뒷장으로 (오른쪽에서 온다), -1 이면 앞장으로 넘긴다.</param>
        public void Turn(int side)
        {
            _side = side;
            _shown = 0f;
            Draw();
        }

        private void Draw()
        {
            float left = 1f - _shown;
            _group.alpha = 1f - left * left;
            _rect.anchoredPosition = new Vector2(_settings.IsReduceShakeOn ? 0f : _side * Slide * left * left, _rect.anchoredPosition.y);
        }
    }
}
