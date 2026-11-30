using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>일꾼 게시판. 고양이가 옆에 오면 일꾼 창을 열어 달라고 요청한다. 배정과 상자는 Game 씬의 주인이 갖는다.</summary>
    public sealed class WorkBoard : Interactable
    {
        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new WorkBoardRequested());
        }
    }
}
