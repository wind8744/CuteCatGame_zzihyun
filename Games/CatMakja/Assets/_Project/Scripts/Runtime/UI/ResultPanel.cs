using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 경기가 끝나면 뜨는 단추 둘: 다시 하기와 타이틀로. 누른 것은 EventBus 로 청하고, 새 경기가 시작하면 사라진다.
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _rematchButton;
        [SerializeField] private Button _titleButton;

        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<MatchEnded>(OnMatchEnded);
            _rematchButton.onClick.AddListener(OnRematchButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<MatchEnded>(OnMatchEnded);
            _rematchButton.onClick.RemoveListener(OnRematchButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _content.SetActive(false);
        }

        private void OnMatchEnded(MatchEnded message)
        {
            _content.SetActive(true);
        }

        private void OnRematchButtonClicked()
        {
            _bus.Publish(new RematchRequested());
        }

        private void OnTitleButtonClicked()
        {
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
