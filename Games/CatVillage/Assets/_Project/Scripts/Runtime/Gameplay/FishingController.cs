using System.Globalization;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "fishing" 의 주인. 낚싯대를 물 칸에 드리우고, 게임의 초로 기다림과 입질을 흘리고, 당기면 물고기를 가방에 넣는다.
    /// 낚시는 흐름이 아니다: 시계는 흐르고 DayCycle 은 낚시를 모른다. 무엇이 잡히는지와 기다림은 던지는 순간의 날짜와 분에서 나온다.
    /// 상태 기계는 FishingLine, 그날 잡은 수는 FishingTally 가 갖는다. 낚시 중이라는 것은 저장하지 않는다.
    /// </summary>
    public sealed class FishingController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "fishing";
        private const int SaveSectionVersion = 1;

        // 정산에서 Fish caught 줄의 순서 값. Foraged(6) 아래, 출하·수입의 줄(10) 위다.
        private const int CaughtLineOrder = 7;

        // 한 번 당겨 가방에 들어오는 물고기의 수.
        private const int CaughtPerPull = 1;

        [SerializeField] private WildSettings _settings;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private SpriteRenderer _bobber;
        [SerializeField] private SpriteRenderer _alert;

        private EventBus _bus;
        private SaveSystem _saves;
        private FishingLine _line;
        private FishingTally _tally;
        private ItemDefinition _hookedFish;
        private Vector2Int _targetCell;

        // 마지막 ClockChanged 의 값. 던지는 순간의 주사위와 그날 잡은 수가 쓴다.
        private int _day = GameClock.FirstDay;
        private int _minute;

        /// <summary>낚시의 단계.</summary>
        public FishingPhase Phase => _line.Phase;

        /// <summary>줄을 드리운 중이면 true (기다리는 중이거나 입질 중).</summary>
        public bool IsActive => _line.Phase != FishingPhase.Idle;

        /// <summary>지금 단계의 남은 초. 드리우지 않았으면 0.</summary>
        public float SecondsLeft => _line.SecondsLeft;

        /// <summary>찌가 놓인 칸. 드리우지 않았으면 뜻이 없다.</summary>
        public Vector2Int TargetCell => _targetCell;

        /// <summary>이번에 걸릴 물고기. 드리우지 않았으면 null.</summary>
        public ItemDefinition HookedFish => _hookedFish;

        /// <summary>오늘 잡은 물고기의 수.</summary>
        public int CaughtToday => _tally.CountOn(_day);

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _line = new FishingLine();
            _tally = new FishingTally();
            HideBobber();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 _tally 를 쓴다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        // Update 가 아니다. 그 프레임의 동작 버튼(PlayerController.Update)이 먼저 당기고, 초는 그 뒤에 흐른다.
        // 그래서 입질이 끝나는 프레임의 누름은 잡은 것이다.
        private void LateUpdate()
        {
            if (_line.Phase == FishingPhase.Idle)
            {
                return;
            }

            Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            Cancel();
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>
        /// 지금 지역의 그 칸에 낚싯대를 드리울 수 있으면 true: 드리우지 않았고, 고른 것이 낚싯대이고, 그 칸이 물이다.
        /// 거리는 보지 않는다. 아무것도 바꾸지 않는다.
        /// </summary>
        public bool CanCastAt(Vector2Int cell)
        {
            if (_line.Phase != FishingPhase.Idle)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            return HoldsRod() && _worldDefinition.IsWater(region.Id, cell);
        }

        /// <summary>
        /// 그 칸이 지금 지역의 물이고, 낚싯대를 들지 않았는데 가방에 있으면 true (M10f). 거리는 보지 않는다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool CanHoldRodAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            return _line.Phase == FishingPhase.Idle && region != null && !_world.IsTransitioning && !HoldsRod()
                && _worldDefinition.IsWater(region.Id, cell) && FindRod(out _) != Inventory.NoSelection;
        }

        /// <summary>가방의 낚싯대를 든다 (그 칸을 고른다). 이미 들었거나 없으면 false.</summary>
        public bool HoldRod()
        {
            int slot = FindRod(out _);
            if (slot == Inventory.NoSelection || HoldsRod())
            {
                return false;
            }

            _inventory.ToggleSelection(slot);
            return true;
        }

        /// <summary>가방의 첫 낚싯대의 칸과 id. 없으면 Inventory.NoSelection 과 null.</summary>
        public int FindRod(out string itemId)
        {
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_catalog.TryGetItem(_inventory.GetItemId(i), out ItemDefinition item) && item.Kind == ItemKind.FishingRod)
                {
                    itemId = item.Id;
                    return i;
                }
            }

            itemId = null;
            return Inventory.NoSelection;
        }

        /// <summary>
        /// 지금 지역의 그 물 칸에 드리운다. 거리는 보지 않는다. 걸릴 물고기는 이 순간의 날짜와 분으로 정해지고,
        /// 그 한 마리가 가방에 들어갈 때만 드리운다 (안 들어가면 InventoryFull 을 낸다). 드리웠으면 true.
        /// </summary>
        public bool CastAt(Vector2Int cell)
        {
            if (!CanCastAt(cell))
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            ItemDefinition fish = _settings.PickFish(region.Id, _seasons.GetSeason(_day), _day, _minute);
            if (fish == null)
            {
                return false;
            }

            // 기다리게 한 뒤에 놓치게 하지 않는다. 자리가 없으면 던지기 전에 알린다.
            if (!_inventory.CanAdd(fish, CaughtPerPull))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            float waitSeconds = _settings.GetWaitSeconds(_day, _minute, _seasons.GetWeather(_day));
            if (!_line.Cast(waitSeconds, _settings.BiteSeconds))
            {
                return false;
            }

            _hookedFish = fish;
            _targetCell = cell;
            _bobber.transform.position = region.CellToWorld(cell);
            _bobber.gameObject.SetActive(true);
            _alert.gameObject.SetActive(false);
            _bus.Publish(new FishingCast(_bobber.transform.position));
            return true;
        }

        /// <summary>
        /// 줄을 당긴다. 입질 중이면 걸린 물고기가 가방에 들어오고 FishCaught 를 낸다. 기다리는 중이면 조용히 거두고 FishingReeled 를 낸다 (안내는 없다).
        /// 드리우지 않았으면 아무 일도 없다.
        /// </summary>
        public void Pull()
        {
            if (_line.Phase == FishingPhase.Idle)
            {
                return;
            }

            // 판정부터 가방까지 await 가 없다. 줄과 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            // 찌의 자리는 끄기 전에 읽는다 (입질 전에 거둔 소리가 그 자리에서 난다).
            ItemDefinition fish = _hookedFish;
            Vector3 bobberPosition = _bobber.transform.position;
            bool caught = _line.Pull();
            HideBobber();
            if (!caught)
            {
                _bus.Publish(new FishingReeled(bobberPosition));
                return;
            }

            if (_inventory.TryAdd(fish, CaughtPerPull))
            {
                _tally.Record(_day);
                _bus.Publish(new FishCaught());
            }
            else
            {
                // 던질 때 자리를 확인했으므로 오지 않는 길이다.
                _bus.Publish(new InventoryFull());
            }
        }

        /// <summary>어느 단계에서든 줄을 거둔다. 가방은 그대로고 이벤트를 내지 않는다. 드리우지 않았어도 된다.</summary>
        public void Cancel()
        {
            _line.Clear();
            HideBobber();
        }

        /// <summary>
        /// 게임의 초를 흘린다. 기다림이 다 되면 입질이 시작되고, 입질이 다 되면 놓쳐서 FishEscaped 를 낸다.
        /// LateUpdate 와 같은 경로이고 테스트가 초를 넘길 때도 쓴다. 0, 음수, NaN 은 무시한다.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!_line.Tick(seconds))
            {
                return;
            }

            if (_line.Phase == FishingPhase.Biting)
            {
                _alert.gameObject.SetActive(true);
                _bus.Publish(new FishBiting(_bobber.transform.position));
                return;
            }

            // 입질이 끝났다. 가방은 그대로다.
            HideBobber();
            _bus.Publish(new FishEscaped());
        }

        public string CaptureState()
        {
            // 낚시 중이라는 것은 싣지 않는다. 이어 하면 드리우지 않은 상태다.
            return JsonUtility.ToJson(new FishingSaveData(_tally.Day, _tally.Count));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 잡은 수는 0 으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            FishingSaveData data = JsonUtility.FromJson<FishingSaveData>(json);
            if (data == null)
            {
                throw new InvalidDataException("fishing 섹션이 비어 있다");
            }

            if (data.Day < 0 || data.Count < 0 || (data.Day == FishingTally.NoDay) != (data.Count == 0))
            {
                string values = data.Day.ToString(CultureInfo.InvariantCulture)
                    + ", " + data.Count.ToString(CultureInfo.InvariantCulture);
                throw new InvalidDataException("fishing 섹션의 날짜와 잡은 수가 맞지 않는다: " + values);
            }

            _tally.Set(data.Day, data.Count);
        }

        private bool HoldsRod()
        {
            ItemDefinition held = _inventory.SelectedItem;
            return held != null && held.Kind == ItemKind.FishingRod;
        }

        // 찌와 느낌표를 끄고 물고기를 잊는다. 씬이 내려갈 때는 찌가 먼저 파괴됐을 수 있어서 null 을 본다.
        // 느낌표는 찌의 자식이지만 따로 끈다. 다음에 찌를 켤 때 따라 켜지지 않는다.
        private void HideBobber()
        {
            if (_bobber != null)
            {
                _bobber.gameObject.SetActive(false);
            }

            if (_alert != null)
            {
                _alert.gameObject.SetActive(false);
            }

            _hookedFish = null;
        }

        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
            _minute = message.MinuteOfDay;
        }

        // DayCycle.EndDay 의 동기 구간 안, 저장 전에 불린다. 수를 지우지 않는다: 다음 날의 첫 물고기가 새로 센다.
        private void OnDayEnded(DayEnded message)
        {
            DaySummary summary = message.Summary;
            if (summary == null || summary.IsAway)
            {
                return;
            }

            int caught = _tally.CountOn(summary.EndedDay);
            if (caught > 0)
            {
                summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineCaught), caught, CaughtLineOrder);
            }
        }

        // 지역이 바뀌면 찌가 놓인 물이 사라진다.
        private void OnRegionEntered(RegionEntered message)
        {
            Cancel();
        }
    }
}
