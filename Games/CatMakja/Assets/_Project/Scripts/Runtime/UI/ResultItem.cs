using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 결과 카드의 소품 칩 (허브 §8): 진 뒤에 대진표로 나갔다 오지 않고 다음 판에 들 소품을 바꾼다. 누를 때마다 가진 소품의 다음 것으로 넘어간다.
    /// 같은 경기를 다시 하는 결과에서만, 고를 것이 둘 이상일 때만 선다. 칩이 서면 큰 단추가 그만큼 자리를 내준다.
    /// 고른 것은 경기가 기억하고(ItemPicked), 여기서는 프레임의 값을 그린다. 아이콘의 자리는 ItemKind 의 번호 − 1 이다.
    /// </summary>
    public sealed class ResultItem : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        // 칩이 서면 좁아지는 큰 단추와, 그때의 자리와 너비
        [SerializeField] private RectTransform _rematch;
        [SerializeField] private float _sharedX = -88f;
        [SerializeField] private float _sharedWidth = 524f;

        private EventBus _bus;
        private float _aloneX;
        private float _aloneWidth;
        private int _locked;
        private bool _isOffered;
        private bool _isShown;
        private ItemKind _shown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _aloneX = _rematch.anchoredPosition.x;
            _aloneWidth = _rematch.sizeDelta.x;
            Show(false);
        }

        private void OnEnable()
        {
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _bus.Subscribe<ResultReady>(OnResultReady);
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _bus.Unsubscribe<ResultReady>(OnResultReady);
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _button.onClick.RemoveListener(OnButtonClicked);
        }

        /// <summary>from 다음의, 잠기지 않은 소품. 한 바퀴를 돌아도 없으면 from 그대로다. locked 는 ItemKind 의 번호가 비트의 자리다.</summary>
        public static ItemKind NextOf(ItemKind from, int locked, int count)
        {
            for (int step = 1; step <= count; step++)
            {
                var kind = (ItemKind)(((int)from - 1 + step) % count + 1);
                if ((locked & (1 << (int)kind)) == 0) return kind;
            }

            return from;
        }

        private void Show(bool isShown)
        {
            _isShown = isShown;
            _button.gameObject.SetActive(isShown);
            _rematch.anchoredPosition = new Vector2(isShown ? _sharedX : _aloneX, _rematch.anchoredPosition.y);
            _rematch.sizeDelta = new Vector2(isShown ? _sharedWidth : _aloneWidth, _rematch.sizeDelta.y);
        }

        private void OnLineupReady(LineupReady lineup)
        {
            _locked = lineup.LockedItems;
        }

        private void OnResultReady(ResultReady ready)
        {
            _isOffered = ready.Next == ResultNext.Again;
            if (!_isOffered && _isShown) Show(false);
        }

        // 소품을 들지 않는 경기의 프레임에는 소품이 없다
        private void OnMatchFrame(MatchFrame frame)
        {
            bool isShown = _isOffered && frame.Stage == MatchStage.Result && frame.Item != ItemKind.None
                && NextOf(frame.Item, _locked, _icons.Length) != frame.Item;
            if (isShown != _isShown) Show(isShown);
            if (!isShown || frame.Item == _shown) return;
            _shown = frame.Item;
            _icon.sprite = _icons[(int)frame.Item - 1];
        }

        private void OnButtonClicked()
        {
            if (_shown == ItemKind.None) return;
            _bus.Publish(new ItemPicked(NextOf(_shown, _locked, _icons.Length)));
        }
    }
}
