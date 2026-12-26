using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 일시정지 창: 계속, 다시 하기, 설정, 나가기. 경기가 멈추면 뜨고, 이어지거나 새 경기가 시작하면 사라진다.
    /// 다시 하기와 나가기는 하던 경기를 버리므로 한 번 더 묻는다. 이미 승패가 나서 적힌 뒤면 버릴 것이 없어 묻지 않는다.
    /// 온라인 경기에서는 같은 단추가 나가기 창을 연다 (OnlineMenuChanged): 경기는 멈추지 않고 뒤에서 계속 돈다. 계속하기, 나가기, 상대의 이모트 끄기뿐이다.
    /// </summary>
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _titleButton;
        [SerializeField] private SettingsPanel _settings;

        // 멈춰 있는 동안만 켠다
        [SerializeField] private RestPacer _pacer;

        // 확인 창. 두 물음이 카드 하나를 나눠 쓴다.
        [Header("Confirm")]
        [SerializeField] private GameObject _confirm;
        [SerializeField] private GameObject _askRestart;
        [SerializeField] private GameObject _askLeave;
        [SerializeField] private Button _confirmRestartButton;
        [SerializeField] private Button _confirmLeaveButton;
        [SerializeField] private Button _backButton;

        // 온라인 경기의 나가기 창. 멈춤 창과 같은 바탕과 단추를 쓴다.
        [Header("Online")]
        [SerializeField] private GameObject _online;
        [SerializeField] private Button _onlineResumeButton;
        [SerializeField] private Button _onlineLeaveButton;
        [SerializeField] private Button _muteButton;

        // 같은 단추의 두 글: 끄기 (지금 켜져 있다) 와 켜기
        // 나가면 누가 남는가의 한 줄 둘: 상대만 남을 때와, 같은 편에도 사람이 있을 때
        [SerializeField] private GameObject _onlineNote;
        [SerializeField] private GameObject _onlineTeamNote;
        [SerializeField] private GameObject _muteLabel;
        [SerializeField] private GameObject _unmuteLabel;

        // 물음을 띄운 단추를 두 번 두드린 둘째 손이, 같은 자리의 확인을 누르지 않게 한다
        [SerializeField] private float _settleSeconds = 0.3f;

        private EventBus _bus;
        private bool _isPaused;
        private bool _isDecided;
        private float _askedAt;

        /// <summary>확인 창이 뜨고 조금 지났다. 그 전의 확인은 듣지 않는다.</summary>
        public bool IsSettled => ScreenClock.Now - _askedAt >= _settleSeconds;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<RestartAsked>(OnRestartAsked);
            _bus.Subscribe<OnlineMenuChanged>(OnOnlineMenuChanged);
            _bus.Subscribe<EmoteMuteChanged>(OnEmoteMuteChanged);
            _onlineResumeButton.onClick.AddListener(OnResumeButtonClicked);
            _onlineLeaveButton.onClick.AddListener(OnConfirmLeaveButtonClicked);
            _muteButton.onClick.AddListener(OnMuteButtonClicked);
            _resumeButton.onClick.AddListener(OnResumeButtonClicked);
            _restartButton.onClick.AddListener(OnRestartButtonClicked);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
            _confirmRestartButton.onClick.AddListener(OnConfirmRestartButtonClicked);
            _confirmLeaveButton.onClick.AddListener(OnConfirmLeaveButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            _settings.Closed += OnSettingsClosed;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<RestartAsked>(OnRestartAsked);
            _bus.Unsubscribe<OnlineMenuChanged>(OnOnlineMenuChanged);
            _bus.Unsubscribe<EmoteMuteChanged>(OnEmoteMuteChanged);
            _onlineResumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            _onlineLeaveButton.onClick.RemoveListener(OnConfirmLeaveButtonClicked);
            _muteButton.onClick.RemoveListener(OnMuteButtonClicked);
            _resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            _restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            _confirmRestartButton.onClick.RemoveListener(OnConfirmRestartButtonClicked);
            _confirmLeaveButton.onClick.RemoveListener(OnConfirmLeaveButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
            _settings.Closed -= OnSettingsClosed;
        }

        // 설정이나 확인 창이 떠 있는 채로 Esc 로 이어 하면 다 닫는다. 이어질 때는 설정이 닫히며 창을 다시 켜지 않게 먼저 적어 둔다.
        private void Show(bool isPaused)
        {
            _isPaused = isPaused;
            _pacer.enabled = isPaused;
            _settings.Close();
            _confirm.SetActive(false);
            _content.SetActive(isPaused);
        }

        private void Ask(bool isLeaving)
        {
            _askRestart.SetActive(!isLeaving);
            _confirmRestartButton.gameObject.SetActive(!isLeaving);
            _askLeave.SetActive(isLeaving);
            _confirmLeaveButton.gameObject.SetActive(isLeaving);
            _settings.Close();
            _content.SetActive(false);
            _confirm.SetActive(true);
            _askedAt = ScreenClock.Now;
        }

        private void Restart()
        {
            _bus.Publish(new RematchRequested());
        }

        private void Leave()
        {
            _bus.Publish(new LeaveMatchRequested());
        }

        private void OnPauseChanged(PauseChanged change)
        {
            Show(change.IsPaused);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            Show(false);
            _online.SetActive(false);
        }

        // 멈춤 단추를 두 번 두드린 둘째 손이 나가기를 누르지 않게, 뜬 직후의 나가기는 듣지 않는다 (IsSettled)
        private void OnOnlineMenuChanged(OnlineMenuChanged change)
        {
            _online.SetActive(change.IsOpen);
            _askedAt = ScreenClock.Now;
            if (!change.IsOpen) return;
            _onlineNote.SetActive(!change.HasMate);
            _onlineTeamNote.SetActive(change.HasMate);
        }

        private void OnEmoteMuteChanged(EmoteMuteChanged change)
        {
            _muteLabel.SetActive(!change.IsMuted);
            _unmuteLabel.SetActive(change.IsMuted);
        }

        private void OnMuteButtonClicked()
        {
            _bus.Publish(new EmoteMuteRequested());
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            _isDecided = frame.Verdict != RecordVerdict.None;
        }

        private void OnRestartAsked(RestartAsked message)
        {
            Ask(false);
        }

        private void OnResumeButtonClicked()
        {
            _bus.Publish(new ResumeRequested());
        }

        private void OnRestartButtonClicked()
        {
            if (_isDecided) Restart();
            else Ask(false);
        }

        private void OnSettingsButtonClicked()
        {
            _content.SetActive(false);
            _settings.Open();
        }

        private void OnSettingsClosed()
        {
            _content.SetActive(_isPaused);
        }

        private void OnTitleButtonClicked()
        {
            if (_isDecided) Leave();
            else Ask(true);
        }

        private void OnConfirmRestartButtonClicked()
        {
            if (IsSettled) Restart();
        }

        private void OnConfirmLeaveButtonClicked()
        {
            if (IsSettled) Leave();
        }

        private void OnBackButtonClicked()
        {
            _confirm.SetActive(false);
            _content.SetActive(true);
        }
    }
}
