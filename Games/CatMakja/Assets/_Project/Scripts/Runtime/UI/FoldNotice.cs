using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 온라인 경기가 접혔을 때의 창 (M2 §3.8): 까닭을 한 줄로 보이고, 단추를 누르면 나간다. 조용히 타이틀로 돌아가지 않는다.
    /// 저절로 닫히지 않는다: 앱을 떠나 있다가 돌아온 사람도 왜 끝났는지 읽는다.
    /// </summary>
    public sealed class FoldNotice : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private LocalizeStringEvent _reason;

        // 까닭의 글 (FoldCause 의 차례)
        [SerializeField] private string[] _reasonKeys = Array.Empty<string>();
        [SerializeField] private Button _leaveButton;

        // 밀치기를 두드리던 손이 막 뜬 단추를 누르지 않게 한다
        [SerializeField] private float _settleSeconds = 0.4f;

        private EventBus _bus;
        private float _shownAt;
        private bool _isLeaving;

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
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFolded>(OnMatchFolded);
            _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
        }

        private void OnMatchFolded(MatchFolded folded)
        {
            _reason.SetEntry(_reasonKeys[(int)folded.Cause]);
            _content.SetActive(true);
            _shownAt = ScreenClock.Now;
            _isLeaving = false;
        }

        private void OnLeaveButtonClicked()
        {
            if (_isLeaving || !IsSettled) return;
            _isLeaving = true;
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
