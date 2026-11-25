using System.Globalization;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "farm" 의 주인. 탭 한 번의 밭일을 실행하고, 하루가 끝나면 작물을 키워 정산 줄을 더하고,
    /// 지금 떠 있는 지역의 기록을 그 지역의 밭 그림 층에 칠한다. 규칙은 FarmField 가, 복원 검증은 FarmSaveCodec 이 갖는다.
    /// 모든 지역의 기록이 한 모델에 있으므로 고양이가 어디 있든 똑같이 자란다.
    /// </summary>
    public sealed class FarmController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "farm";
        private const int SaveSectionVersion = 1;
        private const string HarvestedLabel = "Harvested";
        private const string GrewLabel = "Crops grew";

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private TileBase _tilledTile;
        [SerializeField] private TileBase _wateredTile;

        private EventBus _bus;
        private SaveSystem _saves;
        private FarmField _field;

        /// <summary>기록이 있는 칸의 수 (모든 지역).</summary>
        public int PlotCount => _field.Count;

        /// <summary>오늘 수확한 아이템 수. 하루가 끝나면 0 이 된다.</summary>
        public int HarvestedToday => _field.HarvestedToday;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 농사가 생기기 전의 저장) 이 빈 밭이 그대로 쓰인다.
            _field = CreateField();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그릴 지역은 아직 없다. 그림은 첫 RegionEntered 가 그린다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>모든 지역의 밭 기록에서 찾는다 (떠 있지 않은 지역도).</summary>
        public bool TryGetPlot(string regionId, Vector2Int cell, out FarmPlot plot)
        {
            return _field.TryGet(regionId, cell, out plot);
        }

        /// <summary>작물이 다 자라 수확할 수 있으면 true.</summary>
        public bool IsMature(FarmPlot plot)
        {
            return _field.IsMature(plot);
        }

        /// <summary>지금 지역의 그 칸에, 지금 고른 것으로 할 일이 있으면 true. 아무것도 바꾸지 않는다.</summary>
        public bool CanUseAt(Vector2Int cell)
        {
            // 가방이 가득 차도 다 자란 칸은 true 다. 가서 시도하고 안내가 뜬다.
            return GetActionAt(cell, out _, out _) != FarmAction.None;
        }

        /// <summary>지금 고른 것을 지금 지역의 그 칸에 쓴다. 거리는 보지 않는다. 밭이 바뀌었으면 true.</summary>
        public bool UseAt(Vector2Int cell)
        {
            // 판정부터 그리기까지 await 가 없다. 밭과 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            FarmAction action = GetActionAt(cell, out Region region, out ItemDefinition held);
            bool changed;
            switch (action)
            {
                case FarmAction.Till:
                    changed = _field.Till(region.Id, cell);
                    break;
                case FarmAction.Plant:
                    // 심긴 뒤에만 씨앗을 뺀다.
                    changed = _field.Plant(region.Id, cell, held.Crop.Id);
                    if (changed)
                    {
                        _inventory.TryConsumeSelected();
                    }

                    break;
                case FarmAction.Water:
                    changed = _field.Water(region.Id, cell);
                    break;
                case FarmAction.Harvest:
                    changed = Harvest(region.Id, cell);
                    break;
                default:
                    return false;
            }

            // 바뀐 칸 하나만 다시 그린다. 가방이 바뀌었으면 가방의 주인이 스스로 핫바 이벤트를 냈다.
            if (changed && _field.TryGet(region.Id, cell, out FarmPlot plot))
            {
                PaintPlot(region, plot);
            }

            return changed;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(FarmSaveCodec.Capture(_field));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 밭은 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다.
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(json);

            // 새 밭에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 넣는 도중에 던져도 지금 밭은 건드려지지 않는다.
            FarmField restored = CreateField();
            int adjusted = FarmSaveCodec.Restore(data, restored);
            _field = restored;

            // 지도나 작물이 바뀌면 정상 저장도 벗어난다. 던지지 않고 건너뛰거나 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Farm] RestoreAdjusted: 저장된 밭에서 쓸 수 없는 기록을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 흙인지와 작물의 일수를 에셋에 묻는 빈 밭. 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
        private FarmField CreateField()
        {
            return new FarmField(_worldDefinition.IsSoil, _catalog.GetDaysToGrow);
        }

        // 지금 지역의 그 칸에 지금 고른 것으로 할 일을 고른다. 지역이 없거나 전환 중이면 None 이다.
        // 아무것도 바꾸지 않고 할당이 없다. CanUseAt 과 UseAt 이 같은 판정을 쓴다.
        private FarmAction GetActionAt(Vector2Int cell, out Region region, out ItemDefinition held)
        {
            held = null;
            region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return FarmAction.None;
            }

            held = _inventory.SelectedItem;
            ItemKind kind = held == null ? ItemKind.None : held.Kind;
            bool isSeedWithCrop = held != null && held.Kind == ItemKind.Seed && held.Crop != null;
            string cropId = isSeedWithCrop ? held.Crop.Id : string.Empty;
            return _field.GetAction(region.Id, cell, kind, cropId);
        }

        // 수확물이 가방에 전부 들어갈 때만 거둔다. 안 들어가면 밭도 가방도 그대로 두고 알리기만 한다.
        private bool Harvest(string regionId, Vector2Int cell)
        {
            if (!_field.TryGet(regionId, cell, out FarmPlot plot))
            {
                return false;
            }

            if (!_catalog.TryGetCrop(plot.CropId, out CropDefinition crop) || crop.Produce == null)
            {
                CatLog.Error("[Farm] ProduceMissing: 작물의 수확물이 정해져 있지 않다: " + plot.CropId, this);
                return false;
            }

            if (!_inventory.CanAdd(crop.Produce, crop.HarvestCount))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            if (!_field.Harvest(regionId, cell, crop.HarvestCount))
            {
                return false;
            }

            _inventory.TryAdd(crop.Produce, crop.HarvestCount);
            return true;
        }

        // 지우는 호출이 없다. 기록은 생기면 사라지지 않고, 새로 띄운 지역의 두 층은 비어 있다.
        private void PaintPlot(Region region, FarmPlot plot)
        {
            TileBase soil = plot.IsWatered ? _wateredTile : _tilledTile;
            TileBase crop = null;
            if (plot.HasCrop && _catalog.TryGetCrop(plot.CropId, out CropDefinition definition))
            {
                crop = definition.GetStageTile(plot.GrowthDays);
            }

            region.SetFarmTiles(plot.Cell, soil, crop);
        }

        // 지금 떠 있는 지역의 기록만 그 지역에 그린다. 다른 지역의 기록을 같은 좌표에 칠하지 않는다.
        private void PaintCurrentRegion()
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            string regionId = region.Id;
            int count = _field.Count;
            for (int i = 0; i < count; i++)
            {
                FarmPlot plot = _field.GetPlot(i);
                if (plot.RegionId == regionId)
                {
                    PaintPlot(region, plot);
                }
            }
        }

        // DayCycle.EndDay 의 동기 구간 안, 저장 전에 불린다. 성장과 정산 줄이 같은 저장에 실린다.
        private void OnDayEnded(DayEnded message)
        {
            int harvested = _field.HarvestedToday;
            int grown = _field.EndDay();

            // 0 이면 그 줄을 내지 않는다. 순서는 수확 다음 성장이다.
            DaySummary summary = message.Summary;
            if (summary != null)
            {
                if (harvested > 0 && !summary.IsAway)
                {
                    summary.AddCount(HarvestedLabel, harvested, DaySummary.DefaultLineOrder);
                }

                if (grown > 0)
                {
                    summary.AddCount(GrewLabel, grown, DaySummary.DefaultLineOrder);
                }
            }

            PaintCurrentRegion();
        }

        // WorldController 는 새 지역을 띄우고 고양이를 놓은 뒤에 발행한다.
        private void OnRegionEntered(RegionEntered message)
        {
            PaintCurrentRegion();
        }
    }
}
