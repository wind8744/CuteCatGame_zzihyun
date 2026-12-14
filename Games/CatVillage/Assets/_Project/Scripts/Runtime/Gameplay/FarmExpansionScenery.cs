using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 밭의 단계에 맞춰 지금 떠 있는 지역의 모습을 입힌다 (M11). 지역 프리팹에는 넓히면 열리는 칸도 흙으로 그려져 있다:
    /// 아직 잠긴 칸에 그 계절의 잡초 덮개를 꾸미기 층에 놓고 (걸을 수 있다), 넓힐 단계가 남은 동안 사는 곳인 표지판을 그 자리에 세운다.
    /// 지역에 들어올 때, 밭이 넓어진 때, 날짜가 바뀐 때에만 일하고 상태를 저장하지 않는다. 단계는 FarmController 에게 묻는다.
    /// 꾸미기 층은 계절 그림 바꾸기(SeasonScenery)가 닿지 않는 층이라 여기서 그 날의 계절의 타일을 고른다 (구독 순서에 기대지 않는다).
    /// </summary>
    public sealed class FarmExpansionScenery : MonoBehaviour
    {
        // 덮개의 변형을 칸마다 고르는 두 수 (서로소인 작은 홀수. 가로·세로로 같은 변형이 줄지어 서지 않는다).
        private const int CoverHashX = 7;
        private const int CoverHashY = 13;

        [SerializeField] private FarmController _farm;
        [SerializeField] private WorldController _world;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private ExpansionSettings _expansion;
        [Tooltip("The sign that sells the field expansion. Lives in the Game scene, off until the farm region shows it.")]
        [SerializeField] private ExpansionSign _sign;
        [Tooltip("Weed cover tiles for locked soil: Season (Spring, Summer, Autumn, Winter) times the same number of variants, season first.")]
        [SerializeField] private TileBase[] _weedTiles = new TileBase[0];

        private EventBus _bus;

        // 마지막 ClockChanged 의 날짜. 덮개의 계절을 정한다.
        private int _day = GameCalendar.FirstDay;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
        }

        // 새 지역 인스턴스에는 덮개도 표지판도 없다. 지금 단계의 모습을 처음부터 입힌다.
        private void OnRegionEntered(RegionEntered message)
        {
            PaintCovers();
            PlaceSign();
        }

        // 분마다 온다. 날짜가 바뀐 때에만 덮개를 그 날의 계절로 다시 입힌다 (지역이 먼저 뜨고 날짜가 뒤에 와도 맞는다).
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            PaintCovers();
        }

        // 밭이 넓어진 그 호출 안에서 온다. 열린 칸의 덮개를 걷고, 다 넓혔으면 표지판을 치운다.
        private void OnExpansionLevelRaised(ExpansionLevelRaised message)
        {
            if (message.Kind != ExpansionKind.Farm)
            {
                return;
            }

            PaintCovers();
            PlaceSign();
        }

        // 넓히면 열리는 칸 가운데 아직 잠긴 칸에 그 계절의 덮개를 놓고, 열린 칸에서는 걷는다. 덮개는 걸을 수 있다 (걷기 판정은 지형 그대로다).
        // 처음의 흙은 건드리지 않는다. 넓어지는 흙이 없는 지역(마을, 실내)에서는 아무 일도 없다.
        private void PaintCovers()
        {
            Region region = _world.CurrentRegion;
            if (region == null || !_worldDefinition.TryGetRegion(region.Id, out RegionDefinition definition))
            {
                return;
            }

            // 배열이 계절마다 같은 수가 아니면 덮개가 없다.
            int variants = _weedTiles.Length / GameCalendar.SeasonCount;
            if (variants < 1 || variants * GameCalendar.SeasonCount != _weedTiles.Length)
            {
                return;
            }

            // 흙 칸은 열리는 단계의 오름차순이다: 처음의 흙, 지금 단계까지 열린 칸, 아직 잠긴 칸.
            int season = (int)_seasons.GetSeason(_day);
            int open = definition.GetSoilCellCount(_farm.Level);
            int count = definition.GetSoilCellCount(definition.MaxSoilLevel);
            for (int i = definition.GetSoilCellCount(RegionDefinition.BaseSoilLevel); i < count; i++)
            {
                Vector2Int cell = definition.GetSoilCell(i);
                TileBase cover = i < open ? null : _weedTiles[season * variants + CoverVariant(cell, variants)];
                region.SetDecorTile(cell, cover, false);
            }
        }

        // 칸마다 늘 같은 변형. 같은 그림이 줄 맞춰 놓이면 심어 둔 작물처럼 보인다.
        private static int CoverVariant(Vector2Int cell, int variants)
        {
            return ((cell.x * CoverHashX) ^ (cell.y * CoverHashY)) % variants;
        }

        // 표지판은 넓힐 단계가 남은 동안 그 지역의 그 칸에 서고, 서 있는 동안 그 칸은 지나갈 수 없다. 다 넓히면 사라지고 칸은 지형대로 돌아간다.
        private void PlaceSign()
        {
            Region region = _world.CurrentRegion;
            if (region == null || region.Id != _expansion.FarmSignRegionId)
            {
                _sign.Hide();
                return;
            }

            Vector2Int cell = _expansion.FarmSignCell;
            bool isStanding = _farm.Level < _farm.MaxLevel;
            region.SetDecorTile(cell, null, isStanding);
            if (!isStanding)
            {
                _sign.Hide();
                return;
            }

            // 방문자는 지역 인스턴스가 파괴되면 잊힌다. 새 인스턴스마다 다시 알린다 (같은 인스턴스에 다시 알려도 한 번만 든다).
            region.AddVisitor(_sign);
            _sign.Show(region.CellToWorld(cell));
        }
    }
}
