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
    /// 열린 흙의 둥근 테두리도 단계를 따른다 (M10g): 지역에 들어올 때와 밭이 넓어진 때에 지역에게 지금 단계를 알린다 (Region.ShowSoilRim).
    /// 테두리의 계절은 여기서 고르지 않는다. 풀과 같은 그림 줄이라 SeasonScenery 가 풀을 바꾸는 호출에 함께 바뀐다.
    /// 밭이 넓어진 순간에는 방금 걷은 덮개의 그림을 ExpansionCues 에 넘겨 표지판에서 가까운 칸부터 걷히게 한다 (M11 S8, R1. 보여 주기만 한다):
    /// 바탕은 제자리에서 흙으로 바뀌고 풀만 떠오른다. 고양이가 넓어진 쪽을 보고 기뻐하고, 반짝임 몇이 여운으로 뒤따르고, 다 넓혔으면 표지판이 줄어들며 퇴장한다.
    /// </summary>
    public sealed class FarmExpansionScenery : MonoBehaviour
    {
        // 덮개의 변형을 칸마다 고르는 두 걸음: 옆 칸은 다음 변형, 위 칸은 둘 건너의 변형이다. 변형이 다섯이면 여덟 이웃이 모두 다른 그림이라
        // 같은 그림이 줄지어 서지 않는다 (M11 S8. 전의 곱하고 XOR 하는 식은 아랫줄에 같은 변형이 넷 이어졌다).
        private const int CoverStepX = 1;
        private const int CoverStepY = 2;

        // 걷히는 덮개 몇 칸마다 하나에 반짝임이 뒤따른다.
        private const int SparkEvery = 3;

        // 걷힌 뒤의 여운: 열린 칸 가운데 이만큼을 골라 (고르게 건너뛰며) 반짝임이 하나씩 더 뜬다. 첫 반짝임은 물결과 걷힘이 끝난 뒤에 시작한다.
        private const int TailSparks = 4;

        [SerializeField] private FarmController _farm;
        [SerializeField] private WorldController _world;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private ExpansionSettings _expansion;
        [Tooltip("The sign that sells the field expansion. Lives in the Game scene, off until the farm region shows it.")]
        [SerializeField] private ExpansionSign _sign;
        [Tooltip("Weed cover tiles for locked soil: Season (Spring, Summer, Autumn, Winter) times the same number of variants, season first.")]
        [SerializeField] private TileBase[] _weedTiles = new TileBase[0];
        [Tooltip("The same covers with the ground cut out (weeds only), in the same order as the weed tiles. These rise when a cover lifts.")]
        [SerializeField] private Sprite[] _weedTufts = new Sprite[0];
        [Tooltip("Plays the lifting covers when the field grows. Optional: without it the covers just vanish.")]
        [SerializeField] private ExpansionCues _cues;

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

        // 새 지역 인스턴스에는 덮개도 표지판도 없고 테두리는 처음의 밭의 것이다. 지금 단계의 모습을 처음부터 입힌다.
        private void OnRegionEntered(RegionEntered message)
        {
            PaintCovers();
            ShowSoilRim();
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

        // 밭이 넓어진 그 호출 안에서 온다. 열린 칸의 덮개를 걷고, 다 넓혔으면 표지판을 치운다 (보이는 표지판은 줄어들며 퇴장한다).
        private void OnExpansionLevelRaised(ExpansionLevelRaised message)
        {
            if (message.Kind != ExpansionKind.Farm)
            {
                return;
            }

            LiftOpenedCovers(message.Level);
            PaintCovers();
            ShowSoilRim();
            if (_cues != null && _sign.isActiveAndEnabled && _farm.Level >= _farm.MaxLevel)
            {
                _cues.Retire(_sign.Picture, _sign.Badge);
            }

            PlaceSign();
        }

        // 방금 열린 칸마다, 걷히기 전의 덮개 그림을 그 자리에 올려 두었다가 표지판에서 가까운 칸부터 차례로 걷는다. 타일은 PaintCovers 가 바로 걷는다.
        // 고양이는 열린 칸들의 가운데 쪽을 보고 기뻐하고, 걷힘이 끝난 뒤 반짝임 몇이 여운으로 뜬다.
        // 그 단계에 열린 칸이 지금 지역에 없으면 (다른 지역에 있다) 아무 일도 없다.
        private void LiftOpenedCovers(int level)
        {
            Region region = _world.CurrentRegion;
            if (_cues == null || region == null || !_worldDefinition.TryGetRegion(region.Id, out RegionDefinition definition))
            {
                return;
            }

            int variants = _weedTiles.Length / GameCalendar.SeasonCount;
            if (level <= RegionDefinition.BaseSoilLevel || level > definition.MaxSoilLevel
                || variants < 1 || variants * GameCalendar.SeasonCount != _weedTiles.Length)
            {
                return;
            }

            int season = (int)_seasons.GetSeason(_day);
            Vector2Int sign = _expansion.FarmSignCell;
            int first = definition.GetSoilCellCount(level - 1);
            int end = definition.GetSoilCellCount(level);
            if (end <= first)
            {
                return;
            }

            Vector3 middle = Vector3.zero;
            float longest = 0f;
            for (int i = first; i < end; i++)
            {
                Vector2Int cell = definition.GetSoilCell(i);
                int picture = season * variants + CoverVariant(cell, variants);
                var tile = _weedTiles[picture] as Tile;
                Sprite tufts = picture < _weedTufts.Length ? _weedTufts[picture] : null;
                int distance = Mathf.Abs(cell.x - sign.x) + Mathf.Abs(cell.y - sign.y);
                float delay = Mathf.Min(_expansion.RevealSpread, _expansion.RevealStagger * distance);
                Vector3 position = region.CellToWorld(cell);
                _cues.Lift(position, tile != null ? tile.sprite : null, tufts, delay, (i - first) % SparkEvery == 0);
                middle += position;
                longest = Mathf.Max(longest, delay);
            }

            int count = end - first;
            _cues.Celebrate(middle / count);

            // 여운: 걷힘이 끝난 때부터 SparkleTailSeconds 까지 고르게 나눠, 열린 칸을 건너뛰며 하나씩.
            float tailStart = longest + _expansion.RevealSeconds;
            float tailEnd = _expansion.SparkleTailSeconds - _expansion.RevealSeconds;
            if (tailEnd <= tailStart)
            {
                return;
            }

            for (int i = 0; i < TailSparks; i++)
            {
                // 가운데 칸부터 고르게 건너뛴다 (걸음이 칸 수의 반 남짓이라 이웃한 반짝임이 서로 멀다).
                int index = first + (count / 2 + i * (count / 2 + 1)) % count;
                float delay = Mathf.Lerp(tailStart, tailEnd, TailSparks > 1 ? (float)i / (TailSparks - 1) : 0f);
                _cues.Sparkle(region.CellToWorld(definition.GetSoilCell(index)), delay);
            }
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

        // 열린 흙의 둥근 테두리를 지금 단계의 것으로. 덮개를 걷는 것과 같은 호출이라 넓힌 프레임에 새 둘레가 선다.
        // 넓어지지 않는 밭 (마을) 과 밭이 없는 지역은 지역이 알아서 답한다 (끝 단계의 층, 아무 일 없음).
        private void ShowSoilRim()
        {
            Region region = _world.CurrentRegion;
            if (region != null)
            {
                region.ShowSoilRim(_farm.Level);
            }
        }

        // 칸마다 늘 같은 변형. 같은 그림이 줄 맞춰 놓이면 심어 둔 작물처럼 보인다.
        private static int CoverVariant(Vector2Int cell, int variants)
        {
            // 음수 좌표의 칸에서도 0 이상이다 (C# 의 나머지는 음수일 수 있다).
            int step = (cell.x * CoverStepX + cell.y * CoverStepY) % variants;
            return step < 0 ? step + variants : step;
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
            _sign.Show(region.CellToWorld(cell), _farm);
        }
    }
}
