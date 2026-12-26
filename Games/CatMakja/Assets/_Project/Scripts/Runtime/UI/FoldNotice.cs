using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 온라인 경기가 접혔을 때의 창 (M2 §3.8): 까닭을 한 줄로 보이고, 단추를 누르면 나간다. 조용히 타이틀로 돌아가지 않는다.
    /// 단추의 글은 하는 일을 말한다: 방이 살아 있으면 "방으로", 아니면 "나가기" (S6c).
    /// 그 판이 방에서도 이긴 팀 없이 끝났으면 (방장 쪽이 접혔다) "다시 하기" 가 그 위에 선다 (S7c): 고른 사람이 모두 누르면 같은 판을 다시 한다.
    /// 저절로 닫히지 않는다: 앱을 떠나 있다가 돌아온 사람도 왜 끝났는지 읽는다.
    /// </summary>
    public sealed class FoldNotice : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private LocalizeStringEvent _reason;

        // 까닭의 글 (FoldCause 의 차례)
        [SerializeField] private string[] _reasonKeys = Array.Empty<string>();
        [SerializeField] private Button _leaveButton;

        // 단추의 글 둘: 방 밖으로 나갈 때와 방으로 돌아갈 때
        [SerializeField] private GameObject _leaveLabel;
        [SerializeField] private GameObject _roomLabel;

        // "다시 하기" 와, 고른 뒤 남들을 기다리는 동안의 글
        [SerializeField] private Button _retryButton;
        [SerializeField] private GameObject _retryLabel;
        [SerializeField] private GameObject _waitingLabel;

        // 단추가 둘이면 카드가 키만 큰다 (글은 위에, 단추는 아래에 매달려 있다). 그때 나가는 단추는 둘째 단추의 모습이다 (보통, 눌림).
        [SerializeField] private RectTransform _card;
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private float _height = 700f;
        [SerializeField] private float _retryHeight = 900f;
        [SerializeField] private Image _leaveSkin;
        [SerializeField] private Sprite[] _onlySkins = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _secondSkins = Array.Empty<Sprite>();

        // 밀치기를 두드리던 손이 막 뜬 단추를 누르지 않게 한다
        [SerializeField] private float _settleSeconds = 0.4f;

        private EventBus _bus;
        private float _shownAt;
        private bool _isLeaving;
        private bool _canRetry;
        private Action _onRebasing;

        /// <summary>창이 떠 있는가.</summary>
        public bool IsShown => _content.activeSelf;

        /// <summary>창이 뜬 지 조금 지나 나가기를 듣는가.</summary>
        public bool IsSettled => ScreenClock.Now - _shownAt >= _settleSeconds;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFolded>(OnMatchFolded);
            _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
            _retryButton.onClick.AddListener(OnRetryButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFolded>(OnMatchFolded);
            _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
            _retryButton.onClick.RemoveListener(OnRetryButtonClicked);
        }

        private void OnMatchFolded(MatchFolded folded)
        {
            _reason.SetEntry(_reasonKeys[(int)folded.Cause]);
            _leaveLabel.SetActive(!folded.GoesToRoom);
            _roomLabel.SetActive(folded.GoesToRoom);
            _retryLabel.SetActive(!folded.IsRetryWaiting);
            _waitingLabel.SetActive(folded.IsRetryWaiting);
            bool isShown = _content.activeSelf;
            bool isMoved = !isShown || folded.CanRetry != _canRetry;
            if (isMoved) Arrange(folded.CanRetry);

            // 떠 있는 창에 갈 곳만 바뀌어 다시 왔다 (방이 닫혔다): 단추가 듣기 시작한 때는 그대로다.
            // 단추의 자리가 바뀌었으면 (다시 하기가 섰거나 사라졌다) 다시 굳는다: 누르려던 손이 옮겨 온 다른 단추를 누르지 않게.
            if (isShown && !isMoved) return;
            _content.SetActive(true);
            _shownAt = ScreenClock.Now;
            if (!isShown) _isLeaving = false;
        }

        private void Arrange(bool canRetry)
        {
            _canRetry = canRetry;
            _retryButton.gameObject.SetActive(canRetry);

            // 카드는 Safe Area 를 따르는 요소다: 키를 그 밖에서 바꾸면 화면이 바뀔 때 (돌리기, 창 크기) 처음 키로 돌아가 단추가 글을 덮는다
            _fitter.Rebase(_onRebasing ??= OnRebasing);
            Sprite[] skins = canRetry ? _secondSkins : _onlySkins;
            _leaveSkin.sprite = skins[0];
            SpriteState state = _leaveButton.spriteState;
            state.pressedSprite = skins[1];
            _leaveButton.spriteState = state;
        }

        private void OnRebasing()
        {
            _card.sizeDelta = new Vector2(_card.sizeDelta.x, _canRetry ? _retryHeight : _height);
        }

        // 고른 뒤에 다시 눌러도 같은 뜻이다 (듣는 쪽이 한 번만 낸다)
        private void OnRetryButtonClicked()
        {
            if (_isLeaving || !IsSettled) return;
            _bus.Publish(new RematchRequested());
        }

        private void OnLeaveButtonClicked()
        {
            if (_isLeaving || !IsSettled) return;
            _isLeaving = true;
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
