using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>시계 옆의 동전 그림과 가진 재화의 숫자. 재화가 바뀔 때만 글자를 다시 만든다.</summary>
    public sealed class CoinsHud : MonoBehaviour
    {
        // 아직 한 번도 쓰지 않았다는 표시. 재화는 음수가 아니라서 첫 이벤트가 0 이어도 글자를 쓴다.
        private const int NothingShown = -1;

        [SerializeField] private TMP_Text _label;

        private EventBus _bus;
        private int _shownCoins = NothingShown;

        /// <summary>지금 보이는 글자.</summary>
        public string Text => _label.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<CoinsChanged>(OnCoinsChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
        }

        private void OnCoinsChanged(CoinsChanged message)
        {
            if (message.Coins == _shownCoins)
            {
                return;
            }

            _shownCoins = message.Coins;
            _label.text = message.Coins.ToString(CultureInfo.InvariantCulture);
        }
    }
}
