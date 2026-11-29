using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>시계 줄의 작은 표시. 오늘 요리를 먹어 걷기가 빨라진 동안 켜진다. 이 컴포넌트는 늘 켜져 버스를 듣고 판만 켰다 끈다.</summary>
    public sealed class FedHud : MonoBehaviour
    {
        [SerializeField] private GameObject _plate;

        private EventBus _bus;

        /// <summary>표시가 켜져 있으면 true.</summary>
        public bool IsShown => _plate.activeSelf;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<FedChanged>(OnFedChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<FedChanged>(OnFedChanged);
        }

        private void OnFedChanged(FedChanged message)
        {
            _plate.SetActive(message.IsFed);
        }
    }
}
