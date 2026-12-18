using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>엔딩을 본 뒤 한 번: 무엇이 열렸는지 네 줄로 알리는 카드. 메뉴 위에 뜬다.</summary>
    public sealed class OpeningCard : MonoBehaviour
    {
        [SerializeField] private Button _closeButton;

        public event Action Closed;

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
        }

        private void OnCloseButtonClicked()
        {
            Closed?.Invoke();
        }
    }
}
