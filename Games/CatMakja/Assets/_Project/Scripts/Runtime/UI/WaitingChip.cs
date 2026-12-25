using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 온라인 경기가 남을 기다리느라 서 있을 때의 표시 (M2 §3.8). 짧은 멈칫에는 뜨지 않는다: 기다림이 _waitSeconds 를 넘겨 이어져야 뜨고,
    /// 한 번 뜨면 읽을 만큼 (_minShowSeconds) 은 떠 있다. 켜고 끄는 것은 투명도다. 글은 씬의 라벨이 표에서 읽는다.
    /// </summary>
    public sealed class WaitingChip : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;

        // 글의 라벨. 씬에서는 꺼져 있고 사람과 하는 경기의 대진 카드에서 깨운다: 혼자 하는 경기에서는 글꼴에 글자를 청하지도 않는다.
        [SerializeField] private GameObject _label;

        // 카드가 뜬 구간에는 카드 아래 (화면 아래에서 _cardY) 에, 조작 단추가 화면에 있는 구간 (달리는 동안) 에는 자막 바로 밑
        // (화면 위에서 _fieldDrop) 에 선다: 아래쪽은 조작 단추가, 가운데는 달리는 고양이가 쓴다.
        // 자리는 Safe Area 를 맞추는 쪽이 쥐고 있어, 옮길 때는 그쪽을 거친다.
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private RectTransform _body;
        [SerializeField] private float _cardY = 330f;
        [SerializeField] private float _fieldDrop = 388f;

        // 이보다 짧은 기다림은 알리지 않는다 (지연이 흔들릴 때마다 깜빡이지 않게)
        [SerializeField] private float _waitSeconds = 0.6f;
        [SerializeField] private float _minShowSeconds = 0.8f;
        [SerializeField] private float _fadeSeconds = 0.15f;

        private EventBus _bus;
        private Action _place;
        private bool _isWaiting;
        private bool _isShown;
        private bool _isOverField;
        private float _waited;
        private float _shownFor;
        private float _alpha;

        /// <summary>표시가 떠 있는가 (옅어지는 중이 아니라 띄우기로 한 상태).</summary>
        public bool IsShown => _isShown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _group.alpha = 0f;
            _place = Place;
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<LineupReady>(OnLineupReady);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
        }

        private void Update()
        {
            float delta = ScreenClock.Delta;
            _waited = _isWaiting ? _waited + delta : 0f;
            if (_isShown) _shownFor += delta;
            if (!_isShown && _waited >= _waitSeconds)
            {
                _isShown = true;
                _shownFor = 0f;
            }
            else if (_isShown && !_isWaiting && _shownFor >= _minShowSeconds)
            {
                _isShown = false;
            }

            float target = _isShown ? 1f : 0f;
            if (_alpha == target) return;
            _alpha = Mathf.MoveTowards(_alpha, target, delta / _fadeSeconds);
            _group.alpha = _alpha;
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            _isWaiting = frame.IsWaiting;
            bool isOverField = MatchControls.ShowsControls(frame.Stage);

            // 떠 있는 동안에는 옮기지 않는다 (카드 끝의 기다림이 풀리며 남은 표시가 자막 밑으로 튀지 않게)
            if (isOverField == _isOverField || _isShown || _alpha > 0f) return;
            _isOverField = isOverField;
            _fitter.Rebase(_place);
        }

        private void Place()
        {
            var anchor = new Vector2(_body.anchorMin.x, _isOverField ? 1f : 0f);
            _body.anchorMin = anchor;
            _body.anchorMax = anchor;
            _body.anchoredPosition = new Vector2(_body.anchoredPosition.x, _isOverField ? -_fieldDrop : _cardY);
        }

        // 상대의 이름이 따로 왔다 = 사람과 하는 경기다
        private void OnLineupReady(LineupReady lineup)
        {
            if (lineup.EnemyNameKey != null && !_label.activeSelf) _label.SetActive(true);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _isWaiting = false;
            _isShown = false;
            _waited = 0f;
        }
    }
}
