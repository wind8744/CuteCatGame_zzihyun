using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 방에서 온 경기가 다른 기기를 기다릴 때의 창 (M2 S6b): 판은 차려졌는데 친구의 기기가 아직 경기를 열고 있다.
    /// 보통은 눈 깜짝할 사이라 뜨지 않는다: 기다림이 _waitSeconds 를 넘겨야 뜬다. 기다림에는 늘 나가기가 있다. 경기가 시작하면 사라진다.
    /// </summary>
    public sealed class HoldNotice : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private float _waitSeconds = 1f;

        private EventBus _bus;
        private bool _isHeld;
        private bool _isLeaving;
        private float _held;

        /// <summary>창이 떠 있는가.</summary>
        public bool IsShown => _content.activeSelf;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchHeld>(OnMatchHeld);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchHeld>(OnMatchHeld);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
        }

        private void Update()
        {
            if (!_isHeld || _content.activeSelf) return;
            _held += ScreenClock.Delta;
            if (_held >= _waitSeconds) _content.SetActive(true);
        }

        private void OnMatchHeld(MatchHeld held)
        {
            _isHeld = true;
            _isLeaving = false;
            _held = 0f;
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _isHeld = false;
            _content.SetActive(false);
        }

        private void OnLeaveButtonClicked()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
