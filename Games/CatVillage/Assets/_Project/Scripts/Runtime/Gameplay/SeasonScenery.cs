using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 계절에 맞춰 지금 떠 있는 바깥 지역의 풀과 나무 타일을 바꾼다. 지역 프리팹은 봄의 그림으로 저장돼 있다.
    /// 지역에 들어올 때와 날짜가 바뀔 때만 일하고, 상태를 저장하지 않는다. 실내 지역은 건드리지 않는다.
    /// </summary>
    public sealed class SeasonScenery : MonoBehaviour
    {
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private WorldController _world;
        [Tooltip("Grass tile per Season (Spring, Summer, Autumn, Winter). The first one is the tile the region prefabs are built with.")]
        [SerializeField] private TileBase[] _grassTiles = new TileBase[0];
        [Tooltip("Tree tile per Season. The first one is the tile the region prefabs are built with.")]
        [SerializeField] private TileBase[] _treeTiles = new TileBase[0];

        private EventBus _bus;
        private int _day = GameCalendar.FirstDay;
        private bool _isIndoor;

        // 지금 지역 인스턴스에 칠해진 계절. 새 인스턴스는 언제나 봄의 그림이다.
        private Season _applied = Season.Spring;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _isIndoor = message.IsIndoor;
            _applied = Season.Spring;
            Apply();
        }

        private void OnClockChanged(ClockChanged message)
        {
            // 분마다 오는 이벤트다. 날짜가 그대로면 할 일이 없다.
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            Apply();
        }

        private void Apply()
        {
            Region region = _world.CurrentRegion;
            if (region == null || _isIndoor)
            {
                return;
            }

            Season target = _seasons.GetSeason(_day);
            if (target == _applied)
            {
                return;
            }

            Swap(region, _grassTiles, _applied, target);
            Swap(region, _treeTiles, _applied, target);
            _applied = target;
        }

        private static void Swap(Region region, TileBase[] tiles, Season from, Season to)
        {
            // 배열이 계절마다 한 자리가 아니면 아무 일도 없다.
            if (tiles.Length == GameCalendar.SeasonCount)
            {
                region.SwapTerrainTile(tiles[(int)from], tiles[(int)to]);
            }
        }
    }
}
