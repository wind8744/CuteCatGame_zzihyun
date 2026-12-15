using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 다시 보기의 틀 (허브 §12.3): 위아래의 어두운 띠가 시계와 조작을 덮어, 지금은 손을 놓고 봐도 된다는 것을 알린다.
    /// 화면 어디든 누르면 넘어간다. 켜고 끄는 것은 투명도다.
    /// </summary>
    public sealed class ReplayOverlay : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        // 세이프에어리어에 맞춘 자리의 아이들이라 제자리가 0 이다
        [SerializeField] private RectTransform _top;
        [SerializeField] private RectTransform _bottom;
        [SerializeField] private CanvasGroup _skipHint;
        [SerializeField] private CanvasGroup _mark;
        [SerializeField] private Button _skipArea;

        [Header("Feel")]
        [SerializeField] private float _inSeconds = 0.14f;
        [SerializeField] private float _slide = 480f;

        // 되감기 표시가 깜빡이는 빠르기. 작은 그림 하나뿐이고 1초에 한 번이다.
        [SerializeField] private float _blinksPerSecond = 1f;
        [SerializeField] private float _blinkLow = 0.35f;

        private EventBus _bus;
        private bool _isShown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _skipArea.onClick.AddListener(OnSkipAreaClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _skipArea.onClick.RemoveListener(OnSkipAreaClicked);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            bool isShown = frame.Stage == MatchStage.Replay;
            if (isShown != _isShown)
            {
                _isShown = isShown;
                _group.alpha = isShown ? 1f : 0f;
                _group.blocksRaycasts = isShown;
            }

            if (!isShown) return;

            // 띠가 화면 밖에서 닫히듯 들어온다
            float left = 1f - Mathf.SmoothStep(0f, 1f, frame.StageTime / _inSeconds);
            _top.anchoredPosition = new Vector2(0f, _slide * left);
            _bottom.anchoredPosition = new Vector2(0f, -_slide * left);
            _skipHint.alpha = frame.CanSkip ? 1f : 0f;
            _mark.alpha = Mathf.Lerp(_blinkLow, 1f, 0.5f + 0.5f * Mathf.Cos(frame.StageTime * _blinksPerSecond * 2f * Mathf.PI));
        }

        private void OnSkipAreaClicked()
        {
            _bus.Publish(new SkipRequested());
        }
    }
}
