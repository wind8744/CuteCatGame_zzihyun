using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>일시정지 창: 계속, 다시 하기, 설정, 나가기. 경기가 멈추면 뜨고, 이어지거나 새 경기가 시작하면 사라진다.</summary>
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _titleButton;
        [SerializeField] private SettingsPanel _settings;

        private EventBus _bus;
        private bool _isPaused;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _resumeButton.onClick.AddListener(OnResumeButtonClicked);
            _restartButton.onClick.AddListener(OnRestartButtonClicked);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
            _settings.Closed += OnSettingsClosed;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            _restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            _settings.Closed -= OnSettingsClosed;
        }

        // 설정이 떠 있는 채로 Esc 로 이어 하면 둘 다 닫는다. 이어질 때는 설정이 닫히며 창을 다시 켜지 않게 먼저 적어 둔다.
        private void Show(bool isPaused)
        {
            _isPaused = isPaused;
            _settings.Close();
            _content.SetActive(isPaused);
        }

        private void OnPauseChanged(PauseChanged change)
        {
            Show(change.IsPaused);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            Show(false);
        }

        private void OnResumeButtonClicked()
        {
            _bus.Publish(new ResumeRequested());
        }

        private void OnRestartButtonClicked()
        {
            _bus.Publish(new RematchRequested());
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
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
