using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>의뢰 게시판. 고양이가 옆에 오면 게시판 창을 열어 달라고 요청한다. 진행은 Game 씬의 주인이 갖는다.</summary>
    public sealed class QuestBoard : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new BoardRequested());
        }
    }
}
