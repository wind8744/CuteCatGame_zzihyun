using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>화면 밖에서 다가오는 장치(순찰 청소기, 거대 털실)를 가장자리의 느낌표로 알린다 (허브 §6.2). 경기 중이라 켜고 끄는 것은 투명도로 한다.</summary>
    public sealed class HazardPointer : MonoBehaviour
    {
        private const float HalfOf = 0.5f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _body;

        // 위와 아래에서 서는 높이 (화면의 아래 끝이 0, 위 끝이 1)
        [SerializeField] private float _topPlace = 0.8f;
        [SerializeField] private float _bottomPlace = 0.2f;
        [SerializeField] private float _sideMargin = 200f;

        [Header("Feel")]
        [SerializeField] private float _pulse = 0.18f;
        [SerializeField] private float _pulsesPerSecond = 3f;

        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            bool isShown = frame.HasHazard && frame.Stage == MatchStage.Run;
            float alpha = isShown ? 1f : 0f;
            if (_group.alpha != alpha) _group.alpha = alpha;
            if (!isShown) return;
            Rect canvas = _canvas.rect;
            float half = canvas.width * HalfOf - _sideMargin;
            float x = Mathf.Clamp((frame.HazardView.x - HalfOf) * canvas.width, -half, half);
            float place = frame.HazardView.y > HalfOf ? _topPlace : _bottomPlace;
            _body.anchoredPosition = new Vector2(x, (place - HalfOf) * canvas.height);
            _body.localScale = Vector3.one * (1f + _pulse * Mathf.Abs(Mathf.Sin(frame.StageTime * _pulsesPerSecond * Mathf.PI)));
        }
    }
}
