using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>일시정지 창: 계속, 다시 하기, 타이틀로. 경기가 멈추면 뜨고, 이어지거나 새 경기가 시작하면 사라진다.</summary>
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _titleButton;

        private EventBus _bus;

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
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            _restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
        }

        private void OnPauseChanged(PauseChanged change)
        {
            _content.SetActive(change.IsPaused);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _content.SetActive(false);
        }

        private void OnResumeButtonClicked()
        {
            _bus.Publish(new ResumeRequested());
        }

        private void OnRestartButtonClicked()
        {
            _bus.Publish(new RematchRequested());
        }

        private void OnTitleButtonClicked()
        {
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
