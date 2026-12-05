using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>책장. 고양이가 옆에 오면 도감 창을 열어 달라고 요청한다. 기록과 창의 내용은 Game 씬의 주인이 갖는다.</summary>
    public sealed class Bookshelf : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new BookshelfRequested());
        }
    }
}
