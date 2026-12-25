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
    /// 단추의 글은 하는 일을 말한다: 방이 살아 있으면 "방으로", 아니면 "나가기" (S6c).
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
            _leaveLabel.SetActive(!folded.GoesToRoom);
            _roomLabel.SetActive(folded.GoesToRoom);

            // 떠 있는 창에 갈 곳만 바뀌어 다시 왔다 (방이 닫혔다): 단추가 듣기 시작한 때는 그대로다
            if (_content.activeSelf) return;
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
