using System;
using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "ranch" 의 주인. 의뢰를 완수한 동안 지금 지역의 목장 가는 길을 열고, 목장에서 동물과 산출물을 놓고, 돌봄과 줍기를 적는다.
    /// 산출물이 있는가는 날짜에서 나온다 (RanchLedger). 날이 바뀌어도 지우는 것이 없다: 날짜가 달라지면 그림만 다시 그린다. 지역 프리팹은 동물을 모른다.
    /// 지역 프리팹의 문은 닫힌 채이고, 지역이 뜰 때마다 그 인스턴스의 문을 여기서 연다. 이 주인이 없거나 의뢰가 완수되지 않았으면 문은 닫힌 쪽으로 남는다.
    /// </summary>
    public sealed class RanchController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "ranch";
        private const int SaveSectionVersion = 1;

        // 정산에서 Collected 줄의 순서 값. Fish caught(7) 아래, Barn restored!(9) 위다.
        private const int CollectedLineOrder = 8;

        // 한 번 주워 가방에 들어오는 산출물의 수.
        private const int CollectedPerTap = 1;

        [SerializeField] private RanchSettings _settings;
        [SerializeField] private WorldController _world;
        [SerializeField] private QuestController _quests;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private Animal[] _animals;
        [SerializeField] private AnimalProduct[] _products;

        private EventBus _bus;
        private SaveSystem _saves;
        private RanchLedger _ledger;

        // 마지막 ClockChanged 의 날짜. 오늘 돌봤는가와 산출물이 놓여 있는가가 쓴다.
        private int _day = GameClock.FirstDay;

        /// <summary>축사가 되살아났으면 true (의뢰의 완수).</summary>
        public bool IsOpen => _quests != null && _quests.IsComplete;

        /// <summary>동물의 수.</summary>
        public int AnimalCount => _ledger.AnimalCount;

        /// <summary>오늘 주운 산출물의 수.</summary>
        public int CollectedToday => _ledger.CountCollectedOn(_day);

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = new RanchLedger(_settings.AnimalCount);
            HideAll();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 장부를 바꿔 끼운다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayEnded>(OnDayEnded);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 동물을 오늘 돌봤으면 true. 범위 밖이면 false. 장부의 값이라 지역과 완수 여부를 보지 않는다.</summary>
        public bool IsTendedToday(int index)
        {
            return IsAnimal(index) && _ledger.IsTendedOn(index, _day);
        }

        /// <summary>그 동물의 산출물이 오늘 놓여 있으면 true. 범위 밖이면 false. 장부의 값이라 지역과 완수 여부를 보지 않는다.</summary>
        public bool HasProduct(int index)
        {
            return IsAnimal(index) && _ledger.HasProduct(index, _day);
        }

        /// <summary>그 동물을 오늘 돌본 것으로 적는다. 목장이 지금 지역이고 열려 있고 지역 전환 중이 아닐 때만 된다. 이미 돌봤으면 false. 거리는 보지 않는다.</summary>
        public bool Tend(int index)
        {
            if (!IsAnimal(index) || !InRanch())
            {
                return false;
            }

            if (!_ledger.Tend(index, _day))
            {
                return false;
            }

            Paint();
            return true;
        }

        /// <summary>그 동물의 산출물을 주워 가방에 넣는다. Tend 와 같은 때에만 된다. 가방에 안 들어가면 InventoryFull 을 내고 그대로다. 주웠으면 true. 거리는 보지 않는다.</summary>
        public bool Collect(int index)
        {
            if (!IsAnimal(index) || !InRanch() || !_ledger.HasProduct(index, _day))
            {
                return false;
            }

            ItemDefinition item = _settings.GetAnimal(index).Product;
            if (!_inventory.CanAdd(item, CollectedPerTap))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            // 장부부터 가방까지 await 가 없다. 주운 산출물과 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            _ledger.Collect(index, _day);
            _inventory.TryAdd(item, CollectedPerTap);
            Paint();
            return true;
        }

        /// <summary>
        /// 일꾼의 몫: 그날 그 동물의 놓인 산출물을 거둔다. 주운 날을 적지 않고 가방에 넣지도 않는다 (받는 쪽이 product 를 챙긴다). 지역을 보지 않는다.
        /// 축사가 닫혀 있거나 놓인 것이 없거나 번호가 범위 밖이면 false 이고 product 는 null 이다.
        /// </summary>
        public bool TakeProductOn(int index, int day, out ItemDefinition product)
        {
            product = null;
            if (!IsAnimal(index) || !IsOpen)
            {
                return false;
            }

            if (!_ledger.TakeProduct(index, day))
            {
                return false;
            }

            // 그림은 마지막으로 들은 날짜로 그린다. 날이 넘어가는 중이면 뒤따르는 ClockChanged 가 새 날짜로 다시 그린다.
            product = _settings.GetAnimal(index).Product;
            Paint();
            return true;
        }

        /// <summary>일꾼의 몫: 그 동물을 그날 돌본 것으로 적는다. 지역을 보지 않는다. 축사가 닫혀 있거나 이미 그날 돌봤거나 번호가 범위 밖이면 false.</summary>
        public bool TendOn(int index, int day)
        {
            if (!IsAnimal(index) || !IsOpen)
            {
                return false;
            }

            if (!_ledger.Tend(index, day))
            {
                return false;
            }

            Paint();
            return true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(RanchSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다 (빈 섹션도 코덱이 본다).
            RanchSaveData data = JsonUtility.FromJson<RanchSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            // 다시 그리지 않는다: 복원은 Awake 의 Register 안에서 일어나고 그때는 지역이 없다.
            var restored = new RanchLedger(_settings.AnimalCount);
            int skipped = RanchSaveCodec.Restore(data, restored);
            _ledger = restored;

            // 동물이 줄면 정상 저장도 남는다. 던지지 않고 건너뛴다.
            if (skipped > 0)
            {
                CatLog.Warn("[Ranch] RestoreAdjusted: 저장된 동물의 기록에서 지금 없는 동물의 것을 건너뛰었다: " + skipped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        private bool IsAnimal(int index)
        {
            return index >= 0 && index < _ledger.AnimalCount;
        }

        // 그리기용: 목장이 지금 지역이고 축사가 열려 있다. 지역 전환 여부를 보지 않는다
        // (걸어서 들어오면 RegionEntered 가 전환 도중에 오고, 그 뒤에는 다시 그릴 계기가 없다).
        private bool IsShown()
        {
            if (!IsOpen)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            return region != null && string.Equals(region.Id, _settings.RegionId, StringComparison.Ordinal);
        }

        // 동작용: 돌봄과 줍기만 쓴다. 지역 전환 중에는 막는다.
        private bool InRanch()
        {
            return IsShown() && !_world.IsTransitioning;
        }

        // 씬이 내려갈 때는 오브젝트가 먼저 파괴됐을 수 있어서 null 을 본다.
        private void HideAll()
        {
            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i] != null)
                {
                    _animals[i].Hide();
                }
            }

            for (int i = 0; i < _products.Length; i++)
            {
                if (_products[i] != null)
                {
                    _products[i].Hide();
                }
            }
        }

        // 동물과 산출물을 (장부, 오늘)대로 놓는다. 목장이 아니거나 닫혀 있으면 전부 끈다. 오브젝트가 동물보다 적으면 있는 만큼만 그린다.
        private void Paint()
        {
            if (!IsShown())
            {
                HideAll();
                return;
            }

            Region region = _world.CurrentRegion;
            int animalCount = _ledger.AnimalCount;
            for (int i = 0; i < animalCount; i++)
            {
                AnimalDefinition definition = _settings.GetAnimal(i);
                if (i < _animals.Length && _animals[i] != null)
                {
                    _animals[i].Show(
                        region.CellToWorld(_settings.GetAnimalCell(i)),
                        definition.Sprite,
                        definition.Scale,
                        _ledger.IsTendedOn(i, _day));
                }

                if (i >= _products.Length || _products[i] == null)
                {
                    continue;
                }

                if (_ledger.HasProduct(i, _day))
                {
                    _products[i].Show(
                        region.CellToWorld(_settings.GetProductCell(i)), definition.Product.Icon, definition.ProductScale);
                }
                else
                {
                    _products[i].Hide();
                }
            }
        }

        // 새 지역 인스턴스는 언제나 닫힌 프리팹에서 뜬다. 어느 지역이든 불러 본다: 목장으로 가는 포털이 없는 지역에서는 아무 일도 없다.
        // 걸어서 들어올 때 이 이벤트는 지역 전환 도중에 온다. 전환 여부를 보지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                HideAll();
                return;
            }

            if (IsOpen)
            {
                region.OpenPortalTo(_settings.RegionId);
            }

            if (!IsShown())
            {
                HideAll();
                return;
            }

            // 방문자는 지역 인스턴스가 파괴되면 잊힌다. 새 인스턴스마다 다시 알린다 (꺼진 오브젝트도 알린다. 켜져 있는 동안만 찾아진다).
            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i] != null)
                {
                    region.AddVisitor(_animals[i]);
                }
            }

            for (int i = 0; i < _products.Length; i++)
            {
                if (_products[i] != null)
                {
                    region.AddVisitor(_products[i]);
                }
            }

            Paint();
        }

        // 분마다 온다. 날짜가 같으면 첫 줄에서 돌아간다 (할당 없음). 날짜가 바뀌면 장부는 그대로 두고 그림만 다시 그린다.
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            Paint();
        }

        // DayCycle.EndDay 의 동기 구간 안, 저장 전에 불린다. 장부를 지우지 않는다: 주운 날짜가 남을 뿐이다.
        // 그동안 정산은 같은 정산 하나로 날 수만큼 오므로 넣지 않는다 (넣으면 수가 날 수 배가 된다).
        private void OnDayEnded(DayEnded message)
        {
            DaySummary summary = message.Summary;
            if (summary == null || summary.IsAway)
            {
                return;
            }

            int collected = _ledger.CountCollectedOn(summary.EndedDay);
            if (collected > 0)
            {
                summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineCollected), collected, CollectedLineOrder);
            }
        }
    }
}
