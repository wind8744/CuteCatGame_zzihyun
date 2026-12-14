using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>축제 부스. 동작 버튼으로 쓰면 요청 하나를 낸다. 열렸는지는 모른다.</summary>
    public sealed class FestivalBooth : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new FestivalBoothRequested());
        }
    }
}
