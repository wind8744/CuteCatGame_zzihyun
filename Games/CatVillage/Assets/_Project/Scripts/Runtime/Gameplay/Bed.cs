using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>침대. 고양이가 옆에 오면 잠자기를 요청한다. 자는 고양이를 그리는 자는 자리를 자식으로 갖는다 (M10h).</summary>
    public sealed class Bed : Interactable
    {
        [Tooltip("Draws the sleeping cat inside this bed. Empty on beds drawn without one: the cat then sleeps where it stands.")]
        [SerializeField] private BedSleepSpot _sleepSpot;

        private EventBus _bus;

        /// <summary>이 침대 안에 자는 고양이를 그리는 자리. 없는 침대면 null 이다.</summary>
        public BedSleepSpot SleepSpot => _sleepSpot;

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
