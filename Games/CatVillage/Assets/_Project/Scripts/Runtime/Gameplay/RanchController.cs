using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 의뢰를 완수한 동안 지금 지역의 목장 가는 길을 연다. 지역 프리팹의 문은 닫힌 채이고, 지역이 뜰 때마다 그 인스턴스의 문을 여기서 연다.
    /// 이 주인이 없거나 의뢰가 완수되지 않았으면 문은 닫힌 쪽으로 남는다.
    /// </summary>
    public sealed class RanchController : MonoBehaviour
    {
        [SerializeField] private RanchSettings _settings;
        [SerializeField] private WorldController _world;
        [SerializeField] private QuestController _quests;

        private EventBus _bus;

        /// <summary>축사가 되살아났으면 true (의뢰의 완수).</summary>
        public bool IsOpen => _quests != null && _quests.IsComplete;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        // 새 지역 인스턴스는 언제나 닫힌 프리팹에서 뜬다. 어느 지역이든 불러 본다: 목장으로 가는 포털이 없는 지역에서는 아무 일도 없다.
        // 걸어서 들어올 때 이 이벤트는 지역 전환 도중에 온다. 전환 여부를 보지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            if (IsOpen)
            {
                region.OpenPortalTo(_settings.RegionId);
            }
        }
    }
}
