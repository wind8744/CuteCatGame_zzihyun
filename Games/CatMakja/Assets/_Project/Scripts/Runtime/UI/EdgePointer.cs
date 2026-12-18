using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 막는 턴에 깃발 고양이가 화면 밖이면 그쪽 가장자리에서 방향과 거리를 가리킨다 (허브 §6.3). 위와 아래에 하나씩 둔다.
    /// 나를 지나 사라진 순간에는 크게 튀며 "쫓아가라" 는 말을 잠깐 붙인다: 막는 일이 쫓는 일로 바뀌는 때다.
    /// 경기 중이라 켜고 끄는 것은 투명도로 한다.
    /// </summary>
    public sealed class EdgePointer : MonoBehaviour
    {
        private const float HalfOf = 0.5f;
        private const int Unset = -1;

        [SerializeField] private bool _isAbove = true;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _canvas;

        // 가로로 움직이는 묶음과, 그 안에서 까딱이는 화살
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _arrow;
        [SerializeField] private TMP_Text _distance;

        // 위에만 있다
        [SerializeField] private CanvasGroup _chase;

        // 화면의 아래 끝이 0, 위 끝이 1. 드나드는 자리가 달라 경계에서 깜빡이지 않는다.
        [Header("Edge")]
        [SerializeField] private float _showAt = 0.93f;
        [SerializeField] private float _hideAt = 0.88f;

        [Header("Feel")]
        [SerializeField] private float _sideMargin = 270f;

        // 말의 판은 넓어서 왼쪽의 진행 막대를 덮지 않게 더 안쪽에 선다
        [SerializeField] private float _chaseMargin = 410f;
        [SerializeField] private float _bob = 12f;
        [SerializeField] private float _bobsPerSecond = 2f;
        [SerializeField] private float _popSeconds = 0.25f;
        [SerializeField] private float _popFrom = 1.8f;
        [SerializeField] private float _chaseSeconds = 1.4f;

        // 화면 끝에서 들락거려도 말은 이만큼 쉰 뒤에만 다시 나온다
        [SerializeField] private float _chaseRestSeconds = 3f;

        // 중계 자막이 떠 있으면 그 아래로 비켜선다 (위의 화살만)
        [SerializeField] private float _captionDrop = 150f;
        [SerializeField] private float _captionSpeed = 900f;

        private EventBus _bus;
        private bool _isShown;
        private float _age;
        private float _sinceChase;
        private bool _isChasing;
        private float _lastStageTime;
        private int _shownDistance = Unset;
        private float _restY;
        private float _drop;
        private bool _hasCaption;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _restY = _body.anchoredPosition.y;
        }

        private void OnEnable()
        {
            _sinceChase = _chaseRestSeconds;
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            if (!_isAbove) return;
            _bus.Subscribe<CommentaryShown>(OnCommentaryShown);
            _bus.Subscribe<CommentaryCleared>(OnCommentaryCleared);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            if (!_isAbove) return;
            _bus.Unsubscribe<CommentaryShown>(OnCommentaryShown);
            _bus.Unsubscribe<CommentaryCleared>(OnCommentaryCleared);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            bool isPlaying = !frame.PlayerRuns && (frame.Stage == MatchStage.Prep || frame.Stage == MatchStage.Run);
            bool wasShown = _isShown;
            _isShown = isPlaying && IsOutside(frame.RunnerView.y);

            // 경기의 시계를 따른다: 멈춘 동안에는 말도 멈춘다
            float delta = Mathf.Max(0f, frame.StageTime - _lastStageTime);
            _lastStageTime = frame.StageTime;
            _age += delta;
            _sinceChase += delta;
            _drop = Mathf.MoveTowards(_drop, _hasCaption ? _captionDrop : 0f, _captionSpeed * delta);
            if (_isShown && !wasShown)
            {
                _age = 0f;
                _isChasing = _chase != null && frame.RunnerAway.y > 0f && _sinceChase >= _chaseRestSeconds;
                if (_isChasing) _sinceChase = 0f;
            }

            Show(_group, _isShown);
            if (!_isShown) return;

            float half = _canvas.rect.width * HalfOf - _sideMargin;
            _body.anchoredPosition = new Vector2(Mathf.Clamp((frame.RunnerView.x - HalfOf) * _canvas.rect.width, -half, half), _restY - _drop);
            _body.localScale = Vector3.one * Mathf.SmoothStep(_popFrom, 1f, _age / _popSeconds);
            _arrow.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(_age * _bobsPerSecond * Mathf.PI)) * (_isAbove ? _bob : -_bob));

            int distance = Mathf.RoundToInt(frame.RunnerAway.magnitude);
            if (distance != _shownDistance)
            {
                _shownDistance = distance;
                _distance.text = NumberText.Whole(distance);
            }

            if (_chase == null) return;
            bool isChasing = _isChasing && _age < _chaseSeconds;
            Show(_chase, isChasing);
            if (!isChasing) return;
            float chaseHalf = _canvas.rect.width * HalfOf - _chaseMargin;
            float x = _body.anchoredPosition.x;
            var chase = (RectTransform)_chase.transform;
            chase.anchoredPosition = new Vector2(Mathf.Clamp(x, -chaseHalf, chaseHalf) - x, chase.anchoredPosition.y);
        }

        private void OnCommentaryShown(CommentaryShown line)
        {
            _hasCaption = true;
        }

        private void OnCommentaryCleared(CommentaryCleared message)
        {
            _hasCaption = false;
        }

        private bool IsOutside(float y)
        {
            float edge = _isShown ? _hideAt : _showAt;
            return _isAbove ? y > edge : y < edge;
        }

        private static void Show(CanvasGroup group, bool isShown)
        {
            float alpha = isShown ? 1f : 0f;
            if (group.alpha != alpha) group.alpha = alpha;
        }
    }
}
