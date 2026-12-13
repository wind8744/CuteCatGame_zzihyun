using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>화덕. 고양이가 옆에 오면 요리 창을 열어 달라고 요청한다. 레시피와 가방은 Game 씬의 주인이 갖는다.</summary>
    public sealed class Stove : Interactable
    {
        private EventBus _bus;

        /// <summary>창을 연다. 탭한 프레임에 열고, 고양이는 창 뒤에서 걸어온다.</summary>
        public override bool OpensOnTap => true;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new KitchenRequested());
        }
    }
}
