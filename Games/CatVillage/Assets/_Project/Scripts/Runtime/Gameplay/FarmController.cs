using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "farm" 의 주인. 동작 한 번의 밭일을 실행하고, 하루가 끝나면 작물을 키워 정산 줄을 더하고,
    /// 지금 떠 있는 지역의 기록을 그 지역의 밭 그림 층에 칠한다. 규칙은 FarmField 가, 복원 검증은 FarmSaveCodec 이 갖는다.
    /// 모든 지역의 기록이 한 모델에 있으므로 고양이가 어디 있든 똑같이 자란다.
    /// 새 날이 시작되면 계절이 바뀐 날의 정리(깨어서 맞은 날에만)와 비 오는 날의 물을 적용한다. 지금 계절에 심을 수 없는 씨앗은 심지 않고 알린다.
    /// 비 오는 날에 새로 간 밭은 젖는다. 맡긴 일꾼이 아침에 물을 준다 (비와 같은 규칙).
    /// 밭의 단계 (0 부터, 넓히면 오른다) 도 이 섹션에 있다. 지금 단계까지 열린 칸만 흙이고, 아직 열리지 않은 칸은 걷는 풀밭이라 밭일이 제안되지 않는다.
    /// 기록은 열린 흙에만 생기므로 마른 칸의 수, 비, 일꾼의 물은 따로 단계를 보지 않아도 열린 칸만 센다.
    /// 넓히기는 그 자리의 표지판에서 산다: 값을 치르면 그 호출 안에서 재화, 단계, 덤, 그림, 알림, 저장이 함께 끝난다.
    /// 덤 (§9 176): 열린 칸 수만큼, 그 계절에 가게가 파는 가장 싼 씨앗을 가방에 넣어 준다 (갓 모은 재화를 다 쓰고도 새 칸을 바로 심게).
    /// 덤이 가방에 전부 들어가지 않으면 사지 않는다 (수확·가게와 같은 "전부 아니면 하나도". 확인 창이 미리 알리고 첫 버튼을 끈다).
    /// 잠긴 칸의 잡초 덮개와 표지판의 모습은 FarmExpansionScenery 가 이 주인의 단계를 읽어 입힌다 (단계가 오르면 ExpansionLevelRaised 로 알린다).
    /// </summary>
    public sealed class FarmController : MonoBehaviour, ISaveable, IExpansionOwner
    {
        private const string SaveSectionId = "farm";
        private const int SaveSectionVersion = FarmSaveCodec.CurrentVersion;

        // 정산에서 Out of season 줄의 순서 값. 농사의 수 줄(DaySummary.DefaultLineOrder = 0)보다 크고 출하·수입의 줄(EconomyLineOrder = 10)보다 작다.
        // 같은 순서 값이면 처음 더해진 순서라, 여러 날의 정산에서 Crops grew 보다 위에 놓일 수 있다.
        private const int OutOfSeasonLineOrder = 5;

        // FindPlantableSeeds 의 비트로 담을 수 있는 칸의 수. 가방은 열두 칸이다.
        private const int MaxMaskedSlots = 31;

        // 계절 안의 날은 1 부터 센다. 깨어서 맞은 이 날의 DayStarted 에서만 밭을 정리한다.
        private const int FirstDayOfSeason = 1;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private NewGameSettings _newGame;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private TileBase _tilledTile;
        [SerializeField] private TileBase _wateredTile;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private ExpansionSettings _expansion;
        [SerializeField] private EconomyController _economy;
        [Tooltip("The confirm panel shared by every expansion sign.")]
        [SerializeField] private ModalPanel _expandConfirm;

        private EventBus _bus;
        private SaveSystem _saves;
        private FarmField _field;

        // 마지막 ClockChanged 의 날짜. 심기 판정과 갈 때의 비 판정이 쓴다.
        private int _day = GameClock.FirstDay;

        /// <summary>기록이 있는 칸의 수 (모든 지역).</summary>
        public int PlotCount => _field.Count;

        /// <summary>밭의 단계. 0 에서 시작하고 넓히면 오른다. 줄지 않는다.</summary>
        public int Level => _field.Level;

        /// <summary>밭의 끝 단계 (넓히기 수치의 밭 줄의 길이).</summary>
        public int MaxLevel => _field.MaxLevel;

        /// <summary>다음 단계로 넓히는 값. 이미 끝 단계면 0.</summary>
        public int NextExpansionPrice => _field.Level < _field.MaxLevel ? _expansion.GetFarmPrice(_field.Level + 1) : 0;

        /// <summary>오늘 수확한 아이템 수. 하루가 끝나면 0 이 된다.</summary>
        public int HarvestedToday => _field.HarvestedToday;

        /// <summary>오늘 물을 주지 않았고 다 자라지 않은 칸의 수 (모든 지역, 빈 갈린 흙 포함). 아무것도 바꾸지 않는다.</summary>
        public int DryPlotCount => _field.CountDry();

        /// <summary>
        /// 그 새 날의 아침에 물을 주면 자랄 작물의 수: 심겼고, 오늘 마르고, 다 자라지 않았고, 그날의 정리 (깨어서 맞은 계절의 첫날) 에 지워지지 않는 칸.
        /// 빈 갈린 흙은 세지 않는다. 그날의 정리를 할지는 밭의 규칙이라 여기서 그 날의 시작으로 판단한다: 묻는 쪽은 받은 DayStarted 를 그대로 넘긴다.
        /// 밭이 그 DayStarted 를 먼저 받았든 뒤에 받았든 값이 같다 (비는 세지 않으므로 날씨는 묻는 쪽이 날짜로 본다). 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public int CountCropsToWater(DayStarted started)
        {
            int day = started.Day;
            return ClearsOutOfSeasonOn(day, started.WhileAway) ? _field.CountDryCrops(_seasons.GetSeason(day)) : _field.CountDryCrops();
        }

        /// <summary>지금 고른 칸에 든 아이템의 수. 고른 칸이 없으면 0. 밭 끌기가 심기의 예약을 든 씨앗 수까지로 줄이는 데 쓴다.</summary>
        public int SelectedCount
        {
            get
            {
                int index = _inventory.SelectedIndex;
                return index < 0 ? 0 : _inventory.GetCount(index);
            }
        }

        /// <summary>지금 고른 것이 작물이 있는 씨앗이면 true. 씨앗을 든 채 맨흙을 끈 밭 끌기가 갈고 바로 심는지 정하는 데 쓴다.</summary>
        public bool HoldsSeed
        {
            get
            {
                ItemDefinition held = _inventory.SelectedItem;
                return held != null && held.Kind == ItemKind.Seed && held.Crop != null;
            }
        }

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 농사가 생기기 전의 저장) 이 빈 밭이 그대로 쓰인다.
            _field = CreateField();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그릴 지역은 아직 없다. 그림은 첫 RegionEntered 가 그린다.
            bool restored = _saves.Register(this);

            // 타이틀에서 온 새 게임의 밭에는 전에 살던 고양이가 남긴 작물이 있다 (M10f S2).
            if (!restored && Services.IsRegistered<NewGameChoice>())
            {
                AddLeftoverCrops();
            }
        }

        private void OnEnable()
        {
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayStarted>(OnDayStarted);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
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

        /// <summary>만들어진 순서로 index 번째 기록 (0 부터 PlotCount 앞까지, 모든 지역). 할당이 없다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public FarmPlot GetPlot(int index)
        {
            return _field.GetPlot(index);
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

        /// <summary>지금 지역의 그 칸에 지금 고른 것으로 할 일. 지역이 없거나 전환 중이면 None 이다. 아무것도 바꾸지 않고 할당이 없다.</summary>
        public FarmAction GetAction(Vector2Int cell)
        {
            return GetActionAt(cell, out _, out _);
        }

        /// <summary>
        /// 그 칸이 갈린 빈 흙이고, 지금 고른 것으로는 할 일이 없는데 지금 계절에 심을 수 있는 씨앗이 가방에 있으면 true (동작 버튼의 씨앗 고르기, M10f S1).
        /// 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool CanPickSeedAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            return region != null && !_world.IsTransitioning
                && _field.TryGet(region.Id, cell, out FarmPlot plot) && !plot.HasCrop
                && GetAction(cell) == FarmAction.None
                && FindPlantableSeeds(out _, out _) > 0;
        }

        /// <summary>
        /// 지금 계절에 심을 수 있는 가방의 씨앗이 몇 종류인지. firstSlot 은 그런 첫 칸 (없으면 Inventory.NoSelection), slotMask 는 그런 칸들의 비트다.
        /// 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public int FindPlantableSeeds(out int firstSlot, out int slotMask)
        {
            firstSlot = Inventory.NoSelection;
            slotMask = 0;
            int kinds = 0;
            Season season = _seasons.GetSeason(_day);
            int slotCount = Mathf.Min(_inventory.SlotCount, MaxMaskedSlots);
            for (int i = 0; i < slotCount; i++)
            {
                if (!_catalog.TryGetItem(_inventory.GetItemId(i), out ItemDefinition item)
                    || item.Kind != ItemKind.Seed || item.Crop == null || !_field.CanGrowIn(item.Crop.Id, season))
                {
                    continue;
                }

                if (firstSlot == Inventory.NoSelection)
                {
                    firstSlot = i;
                }

                kinds += HoldsInSlots(slotMask, item.Id) ? 0 : 1;
                slotMask |= 1 << i;
            }

            return kinds;
        }

        /// <summary>
        /// 씨앗 고르기 한 번 (M10f S1): 심을 수 있는 씨앗이 한 종류면 그 칸을 고르고, 둘 이상이면 고르라고 알린다 (SeedChoiceRequested, 핫바가 판을 펼친다).
        /// 밭도 가방의 내용도 그대로다. 그런 씨앗이 없으면 false.
        /// </summary>
        public bool PickSeed()
        {
            int kinds = FindPlantableSeeds(out int firstSlot, out int slotMask);
            if (kinds == 0)
            {
                return false;
            }

            if (kinds > 1)
            {
                _bus.Publish(new SeedChoiceRequested(slotMask));
            }
            else if (_inventory.SelectedIndex != firstSlot)
            {
                _inventory.ToggleSelection(firstSlot);
            }

            return true;
        }

        /// <summary>씨앗 고르기의 버튼 그림이 될 씨앗의 id (심을 수 있는 첫 칸의 것, 없으면 null)와, 누르면 바로 드는지 가방이 펼쳐지는지.</summary>
        public ActionDetail GetPickSeedDetail(out string itemId)
        {
            int kinds = FindPlantableSeeds(out int firstSlot, out _);
            itemId = kinds > 0 ? _inventory.GetItemId(firstSlot) : null;
            return kinds > 1 ? ActionDetail.OpensBag : ActionDetail.None;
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

                    // 비가 내리는 중이다. 새로 간 흙도 젖는다. 눈은 적시지 않는다. 아래에서 젖은 흙으로 그려진다.
                    if (changed && _seasons.GetWeather(_day) == Weather.Rain)
                    {
                        _field.Water(region.Id, cell);
                    }

                    break;
                case FarmAction.Plant:
                    if (!_field.CanGrowIn(held.Crop.Id, _seasons.GetSeason(_day)))
                    {
                        // 씨앗도 밭도 그대로다. 받아들인 동작이므로 안내만 낸다.
                        _bus.Publish(new SeedOutOfSeason());
                        changed = false;
                        break;
                    }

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

            // 손이 닿은 칸의 작은 반응 (M10d R2). 거둔 칸은 흙이 사라졌을 수 있어 그 뒤에 알린다.
            if (changed)
            {
                _bus.Publish(new FieldWorked(KindOf(action), region.CellToWorld(cell)));
            }

            return changed;
        }

        /// <summary>
        /// 밭을 한 단계 넓힌다. 그 단계에 열리는 칸이 그 자리에서 흙이 된다 (갈아야 기록이 생긴다).
        /// ExpansionLevelRaised 를 낸다 (그 안에서 덮개가 걷히고 알림이 뜬다). 카메라는 그대로다 (초점이 처음부터 끝 단계의 밭이다). 이미 끝 단계면 아무것도 바꾸지 않고 false.
        /// 값을 치르지 않고, 덤을 주지 않고, 저장하지 않는다 (단계는 다음 저장에 실린다). 값을 치르는 길은 BuyExpansion 이다.
        /// </summary>
        public bool Expand()
        {
            if (!_field.Expand())
            {
                return false;
            }

            _bus.Publish(new ExpansionLevelRaised(ExpansionKind.Farm, _field.Level));
            return true;
        }

        /// <summary>
        /// 다음 단계를 사면 덤으로 받는 씨앗과 그 수 (열리는 칸 수). 지금 계절에 가게가 파는 가장 싼 씨앗이다.
        /// 이미 끝 단계거나 그 계절에 파는 씨앗이 없으면 false (덤 없이 산다). 아무것도 바꾸지 않는다.
        /// </summary>
        public bool TryGetExpansionGift(out ItemDefinition seed, out int count)
        {
            seed = null;
            count = 0;
            if (_field.Level >= _field.MaxLevel)
            {
                return false;
            }

            count = _worldDefinition.GetSoilCellCount(_field.Level + 1) - _worldDefinition.GetSoilCellCount(_field.Level);
            seed = _catalog.FindCheapestSeedSoldIn(_seasons.GetSeason(_day));
            return seed != null && count > 0;
        }

        /// <summary>
        /// 지금 BuyExpansion 을 부르면 살 수 있을 때 true: 끝 단계가 아니고, 재화가 값에 닿고, 덤이 있으면 가방에 전부 들어간다. 표지판의 딱지가 이것을 본다.
        /// 아무것도 바꾸지 않고 할당하지 않는다.
        /// </summary>
        public bool CanBuyExpansion()
        {
            if (_field.Level >= _field.MaxLevel || !ExpansionOffer.CanAfford(_expansion.GetFarmPrice(_field.Level + 1), _economy.Coins))
            {
                return false;
            }

            return !TryGetExpansionGift(out ItemDefinition seed, out int seedCount) || _inventory.CanAdd(seed, seedCount);
        }

        /// <summary>
        /// 값을 치르고 밭을 한 단계 넓힌다. 재화 차감, 단계, 덤 (TryGetExpansionGift 의 씨앗), 그림과 알림 (ExpansionLevelRaised), 저장이 이 호출 안에서 끝난다.
        /// 이미 끝 단계거나 재화가 모자라면 아무것도 바꾸지 않고 false (안내도 없다).
        /// 덤이 가방에 전부 들어가지 않으면 아무것도 바꾸지 않고 InventoryFull 을 내고 false (재화도 단계도 그대로다). 창이 닫혀 있어도 된다.
        /// </summary>
        public bool BuyExpansion()
        {
            if (_field.Level >= _field.MaxLevel)
            {
                return false;
            }

            int price = _expansion.GetFarmPrice(_field.Level + 1);
            if (!ExpansionOffer.CanAfford(price, _economy.Coins))
            {
                return false;
            }

            // 덤은 사는 것의 일부다. 들어갈 자리가 없으면 값을 치르기 전에 물러난다 (수확·가게와 같은 규칙: 전부 아니면 하나도).
            bool hasGift = TryGetExpansionGift(out ItemDefinition seed, out int seedCount);
            if (hasGift && !_inventory.CanAdd(seed, seedCount))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재화만 줄고 밭이 그대로인 채로, 또는 덤 없이 저장될 틈이 없다.
            // 위에서 재화와 자리를 확인했으므로 아래는 전부 성공한다.
            _economy.TrySpend(price);
            _field.Expand();
            if (hasGift)
            {
                _inventory.TryAdd(seed, seedCount);
            }

            // 덮개 걷기, 표지판, 알림은 덤이 가방에 든 뒤에 뜬다.
            _bus.Publish(new ExpansionLevelRaised(ExpansionKind.Farm, _field.Level));

            // 산 그 자리에서 쓴다. 바로 뒤에 앱이 꺼져도 줄어든 재화, 넓어진 밭, 덤으로 받은 씨앗이 같은 파일에 있다.
            _saves.Save();
            return true;
        }

        /// <summary>
        /// 밭 넓히기 확인 창을 다음 단계의 값과 지금 재화로 채워 띄우고 닫힐 때까지 기다린다. "넓히기"가 눌렸으면 그 자리에서 산다 (BuyExpansion).
        /// 본문은 열리는 칸 수 한 줄과 덤 한 줄이다. 덤이 가방에 들어가지 않으면 값 아래에 그 까닭을 적고 "넓히기"를 끈다.
        /// 이미 끝 단계면 띄우지 않고 끝난다. DayCycle 의 넓히기 흐름만 부른다 (잠근 뒤에).
        /// </summary>
        public async Awaitable ShowExpandAsync(CancellationToken cancellationToken)
        {
            if (_field.Level >= _field.MaxLevel)
            {
                return;
            }

            int next = _field.Level + 1;
            int opened = _worldDefinition.GetSoilCellCount(next) - _worldDefinition.GetSoilCellCount(_field.Level);
            StringTable table = GameText.CurrentTable();
            string opens = GameText.Format(table, TextKeys.ExpandFarmOpens, opened.ToString(CultureInfo.InvariantCulture));
            string blocked = string.Empty;
            if (TryGetExpansionGift(out ItemDefinition seed, out int seedCount))
            {
                opens += "\n" + GameText.Format(
                    table, TextKeys.ExpandFarmBonus, GameText.Get(table, TextKeys.ItemName(seed.Id)),
                    seedCount.ToString(CultureInfo.InvariantCulture));
                if (!_inventory.CanAdd(seed, seedCount))
                {
                    blocked = GameText.Get(table, TextKeys.ExpandBagFull);
                }
            }

            bool isBuying = await ExpansionOffer.ShowAsync(
                _expandConfirm, GameText.Get(table, TextKeys.ExpandFarmTitle), opens, _expansion.GetFarmPrice(next), _economy.Coins, blocked,
                cancellationToken);
            if (isBuying)
            {
                BuyExpansion();
            }
        }

        /// <summary>
        /// 비와 같은 규칙으로 모든 지역의 밭에 물을 준다: 오늘 물을 주지 않았고 다 자라지 않은 칸이 젖는다 (빈 갈린 흙 포함).
        /// 고른 것과 지역을 보지 않는다. 젖은 칸의 수를 돌려주고, 하나라도 젖었으면 지금 지역을 다시 그린다.
        /// </summary>
        public int WaterAll()
        {
            int watered = _field.WaterAll();
            if (watered > 0)
            {
                PaintCurrentRegion();
            }

            return watered;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(FarmSaveCodec.Capture(_field));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 밭은 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 빈 섹션이나 음수 단계면 코덱이 던진다. 기록 하나가 잘못된 것은 던지지 않고 그 기록만 뺀다.
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(json);

            // 새 밭에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 밭은 건드려지지 않는다.
            FarmField restored = CreateField();
            int adjusted = FarmSaveCodec.Restore(version, data, restored, _worldDefinition.TryGetMovedSoil);
            _field = restored;

            // 끝 단계를 넘는 값은 잘라 읽고, 저장된 단계보다 높은 칸에 기록이 있으면 그 칸까지 넓힌 것으로 읽는다 (기록을 버리지 않는다).
            if (restored.Level != data.Level)
            {
                CatLog.Warn(
                    "[Farm] LevelAdjusted: 저장된 밭의 단계를 고쳐 읽었다: " + data.Level.ToString(CultureInfo.InvariantCulture)
                    + " -> " + restored.Level.ToString(CultureInfo.InvariantCulture),
                    this);
            }

            // 지도나 작물이 바뀌면 정상 저장도 벗어난다. 값이 잘못된 기록도 그 기록만 뺀다 (던지면 넓힌 단계까지 잃는다).
            if (adjusted > 0)
            {
                CatLog.Warn("[Farm] RestoreAdjusted: 저장된 밭에서 쓸 수 없는 기록을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 흙이 열리는 단계, 끝 단계, 작물의 일수, 작물의 계절을 에셋에 묻는 빈 밭 (0 단계). 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
        private FarmField CreateField()
        {
            return new FarmField(
                _worldDefinition.GetSoilLevel, _expansion.FarmLevelCount, _catalog.GetDaysToGrow, _catalog.CanGrowIn);
        }

        // 새 게임의 남은 작물을 다 자란 보통 밭 기록으로 더한다. 저장은 여느 기록과 같다.
        // 다 자란 작물은 물을 받지 않으므로 마른 칸이다. 거두면 갈린 마른 흙으로 남아 심기와 물 주기로 이어진다.
        private void AddLeftoverCrops()
        {
            RegionDefinition region = _newGame.CropRegion;
            CropDefinition crop = _newGame.Crop;
            if (region == null || crop == null)
            {
                return;
            }

            for (int i = 0; i < _newGame.CropCellCount; i++)
            {
                Vector2Int cell = _newGame.GetCropCell(i);
                if (!_field.Add(new FarmPlot(region.Id, cell, crop.Id, crop.DaysToGrow, false)))
                {
                    CatLog.Warn("[Farm] LeftoverSkipped: 새 게임의 남은 작물을 놓을 수 없는 칸이다: " + region.Id + " " + cell, this);
                }
            }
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

        // 비트가 켜진 칸 가운데 그 아이템이 든 칸이 있는가.
        private bool HoldsInSlots(int slotMask, string itemId)
        {
            for (int i = 0; slotMask >> i != 0; i++)
            {
                if ((slotMask & (1 << i)) != 0 && _inventory.GetItemId(i) == itemId)
                {
                    return true;
                }
            }

            return false;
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
                    summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineHarvested), harvested, DaySummary.DefaultLineOrder);
                }

                if (grown > 0)
                {
                    summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineGrew), grown, DaySummary.DefaultLineOrder);
                }
            }

            PaintCurrentRegion();
        }

        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
        }

        // DayCycle 이 날짜를 넘긴 직후, 저장 전에 부른다. 정리와 비가 날짜와 같은 저장에 실린다.
        private void OnDayStarted(DayStarted message)
        {
            int day = message.Day;

            // 깨어서 맞은 계절의 첫날에만 정리한다. 새 계절에 못 자라고 덜 자란 작물이 갈린 빈 흙으로 남는다.
            // 자리를 비운 사이에 넘어간 계절의 작물은 남아 계속 자라고, 다음에 깨어서 맞는 계절의 첫날에 규칙대로 정리된다.
            if (ClearsOutOfSeasonOn(day, message.WhileAway))
            {
                int cleared = _field.ClearOutOfSeason(_seasons.GetSeason(day));
                if (cleared > 0 && message.Summary != null)
                {
                    message.Summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineOutOfSeason), cleared, OutOfSeasonLineOrder);
                }
            }

            // 비는 그날이 시작될 때 한 번 물을 준다. 눈은 주지 않는다.
            if (_seasons.GetWeather(day) == Weather.Rain)
            {
                _field.WaterAll();
            }

            PaintCurrentRegion();
        }

        // 그날의 DayStarted 가 계절에 못 자라는 작물을 지우는가. 정리와 CountCropsToWater 가 같은 판정을 쓴다.
        private bool ClearsOutOfSeasonOn(int day, bool whileAway)
        {
            return !whileAway && _seasons.GetDayOfSeason(day) == FirstDayOfSeason;
        }

        // WorldController 는 새 지역을 띄우고 고양이를 놓은 뒤에 발행한다.
        private void OnRegionEntered(RegionEntered message)
        {
            PaintCurrentRegion();
        }

        private static ActionKind KindOf(FarmAction action)
        {
            switch (action)
            {
                case FarmAction.Till:
                    return ActionKind.Till;
                case FarmAction.Plant:
                    return ActionKind.Plant;
                case FarmAction.Water:
                    return ActionKind.Water;
                default:
                    return ActionKind.Harvest;
            }
        }
    }
}
