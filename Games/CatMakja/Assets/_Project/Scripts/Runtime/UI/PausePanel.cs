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
    /// </summary>
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _titleButton;
        [SerializeField] private SettingsPanel _settings;

        // 확인 창. 두 물음이 카드 하나를 나눠 쓴다.
        [Header("Confirm")]
        [SerializeField] private GameObject _confirm;
        [SerializeField] private GameObject _askRestart;
        [SerializeField] private GameObject _askLeave;
        [SerializeField] private Button _confirmRestartButton;
        [SerializeField] private Button _confirmLeaveButton;
        [SerializeField] private Button _backButton;

        private EventBus _bus;
        private bool _isPaused;
        private bool _isDecided;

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
            _resumeButton.onClick.AddListener(OnResumeButtonClicked);
            _restartButton.onClick.AddListener(OnRestartButtonClicked);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
            _confirmRestartButton.onClick.AddListener(Restart);
            _confirmLeaveButton.onClick.AddListener(Leave);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            _settings.Closed += OnSettingsClosed;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<RestartAsked>(OnRestartAsked);
            _resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            _restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            _confirmRestartButton.onClick.RemoveListener(Restart);
            _confirmLeaveButton.onClick.RemoveListener(Leave);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
            _settings.Closed -= OnSettingsClosed;
        }

        // 설정이나 확인 창이 떠 있는 채로 Esc 로 이어 하면 다 닫는다. 이어질 때는 설정이 닫히며 창을 다시 켜지 않게 먼저 적어 둔다.
        private void Show(bool isPaused)
        {
            _isPaused = isPaused;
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

        private void OnBackButtonClicked()
        {
            _confirm.SetActive(false);
            _content.SetActive(true);
        }
    }
}
