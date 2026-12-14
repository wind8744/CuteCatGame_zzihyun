using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>침대. 고양이가 옆에 오면 잠자기를 요청한다.</summary>
    public sealed class Bed : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Sleep;

        public override void Interact()
        {
            _bus.Publish(new SleepRequested(false));
        }
    }
}
