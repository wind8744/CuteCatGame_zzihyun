using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatPool.UI
{
    /// <summary>목록의 한 수를 푼 뒤 쉬는 세기 띠의 자리에 서는 두 단추: 다음 안 푼 문제와 목록.</summary>
    public sealed class SolvedBar : MonoBehaviour
    {
        [SerializeField] private Button _next;
        [SerializeField] private Button _list;

        public event Action NextAsked;
        public event Action ListAsked;

        private void OnEnable()
        {
            _next.onClick.AddListener(OnNextClicked);
            _list.onClick.AddListener(OnListClicked);
        }

        private void OnDisable()
        {
            _next.onClick.RemoveListener(OnNextClicked);
            _list.onClick.RemoveListener(OnListClicked);
        }

        /// <param name="hasNext">열린 것 가운데 안 푼 문제가 남았다.</param>
        public void Show(bool hasNext)
        {
            _next.gameObject.SetActive(hasNext);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void OnNextClicked() => NextAsked?.Invoke();

        private void OnListClicked() => ListAsked?.Invoke();
    }
}
