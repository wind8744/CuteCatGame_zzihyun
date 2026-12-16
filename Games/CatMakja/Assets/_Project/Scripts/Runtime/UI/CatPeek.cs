using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 판을 덮는 것(자막의 바탕, 밀치기와 소품 단추) 뒤로 고양이가 들어오면 옅어져 비쳐 보이게 한다: 앞길을 읽는 것이 이 게임의 핵심이다.
    /// 자리는 MatchFrame 이 알려 주는 화면 안의 발밑이고, 고양이의 키만큼 위까지를 몸으로 본다.
    /// </summary>
    public sealed class CatPeek : MonoBehaviour
    {
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _area;
        [SerializeField] private CanvasGroup _group;

        [Header("Feel")]
        [SerializeField] private float _behindAlpha = 0.4f;
        [SerializeField] private float _fadePerSecond = 6f;

        // 고양이의 몸: 발밑에서 좌우로 이만큼, 위로 이만큼 (캔버스의 단위)
        [SerializeField] private float _catHalfWidth = 80f;
        [SerializeField] private float _catHeight = 190f;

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
            Rect area = _area.rect;
            Vector2 at = _canvas.InverseTransformPoint(_area.position);
            area.position += at;
            Rect canvas = _canvas.rect;
            bool isPlaying = frame.Stage == MatchStage.Prep || frame.Stage == MatchStage.Run;
            bool isBehind = isPlaying
                && (Covers(area, canvas, frame.RunnerView) || Covers(area, canvas, frame.BlockerViewA) || Covers(area, canvas, frame.BlockerViewB));
            float target = isBehind ? _behindAlpha : 1f;
            if (_group.alpha != target) _group.alpha = Mathf.MoveTowards(_group.alpha, target, _fadePerSecond * Time.unscaledDeltaTime);
        }

        private bool Covers(Rect area, Rect canvas, Vector2 view)
        {
            float x = canvas.xMin + view.x * canvas.width;
            float feet = canvas.yMin + view.y * canvas.height;
            return x + _catHalfWidth > area.xMin && x - _catHalfWidth < area.xMax && feet + _catHeight > area.yMin && feet < area.yMax;
        }
    }
}
