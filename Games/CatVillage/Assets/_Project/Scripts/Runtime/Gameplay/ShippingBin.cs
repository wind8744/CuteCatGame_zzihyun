using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>출하 상자. 고양이가 옆에 오면 가방의 것을 상자에 넣어 달라고 요청한다 (무엇을 넣고 무엇을 먼저 묻는지는 주인이 정한다). 상자에 든 것은 Game 씬의 주인이 갖는다.</summary>
    public sealed class ShippingBin : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Ship;

        public override void Interact()
        {
            _bus.Publish(new ShipRequested());
        }
    }
}
