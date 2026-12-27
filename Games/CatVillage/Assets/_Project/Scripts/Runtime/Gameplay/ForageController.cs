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
    /// 세이브 섹션 "forage" 의 주인. 채집 자리의 것을 주워 가방에 넣고, 지금 지역의 자리에 오늘 난 것을 그린다.
    /// 오늘 무엇이 났는지는 날짜와 자리의 번호에서 나온다 (WildSettings). 주웠는가는 자리마다 마지막으로 주운 날짜 하나다 (ForageLedger).
    /// 날이 바뀌어도 지우는 것이 없다: 날짜가 달라지면 그림만 다시 그린다. 지역 프리팹은 채집물을 모른다.
    /// </summary>
    public sealed class ForageController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "forage";
        private const int SaveSectionVersion = 1;

        // 정산에서 Foraged 줄의 순서 값. Out of season(5) 아래, Fish caught(7) 위다.
        private const int ForagedLineOrder = 6;

        // 한 번 주워 가방에 들어오는 채집물의 수.
        private const int PickedPerTap = 1;

        [SerializeField] private WildSettings _settings;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private SpriteRenderer[] _spotRenderers;
        [Tooltip("Scale of a bag icon lying on the ground. Pictures drawn for the ground are placed as they are.")]
        [SerializeField, Min(0.1f)] private float _iconScale = 0.5f;

        private EventBus _bus;
        private SaveSystem _saves;
        private ForageLedger _ledger;

        // 저장된 기록의 자리가 지금도 채집 자리인지 묻는 함수. 한 번만 만든다.
        private Func<string, Vector2Int, bool> _isSpot;

        // 마지막 ClockChanged 의 날짜. 오늘 난 것과 오늘 주웠는가가 쓴다.
        private int _day = GameClock.FirstDay;

        /// <summary>오늘 주운 자리의 수.</summary>
        public int ForagedToday => _ledger.CountPickedOn(_day);

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = new ForageLedger();
            _isSpot = IsSpot;
            HideAll();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 _isSpot 을 쓴다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<DayEnded>(OnDayEnded);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>지금 지역의 그 칸에 오늘 나 있고 아직 줍지 않은 것. 없으면 null. 아무것도 바꾸지 않는다.</summary>
        public ItemDefinition GetItemAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return null;
            }

            return GetItemAt(region, cell);
        }

        /// <summary>
        /// 그 번호의 채집 자리(WildSettings 의 순서)에 오늘 나 있고 아직 줍지 않은 것. 없으면 null. 떠 있지 않은 지역의 자리도 안다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public ItemDefinition GetItemAtSpot(int spotIndex)
        {
            string regionId = _settings.GetForageRegionId(spotIndex);
            return _ledger.IsPicked(regionId, _settings.GetForageCell(spotIndex), _day)
                ? null
                : _settings.GetForageItem(spotIndex, _day, _seasons.GetSeason(_day));
        }

        /// <summary>지금 지역의 그 칸에 주울 것이 있으면 true. 거리는 보지 않는다. 지역 전환 중이면 false.</summary>
        public bool CanPickAt(Vector2Int cell)
        {
            return !_world.IsTransitioning && GetItemAt(cell) != null;
        }

        /// <summary>
        /// 지금 지역의 그 칸에 난 것을 주워 가방에 넣는다. 거리는 보지 않는다.
        /// 가방에 안 들어가면 InventoryFull 을 내고 자리는 그대로다. 주웠으면 ForagePicked 를 내고 true.
        /// </summary>
        public bool PickAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            ItemDefinition item = GetItemAt(region, cell);
            if (item == null)
            {
                return false;
            }

            if (!_inventory.CanAdd(item, PickedPerTap))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            // 장부부터 가방까지 await 가 없다. 주운 자리와 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            _ledger.MarkPicked(region.Id, cell, _day);
            _inventory.TryAdd(item, PickedPerTap);
            Paint();
            _bus.Publish(new ForagePicked(item.Id, region.CellToWorld(cell)));
            return true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(ForageSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다 (빈 섹션도 코덱이 본다).
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            var restored = new ForageLedger();
            int skipped = ForageSaveCodec.Restore(data, restored, _isSpot, _settings.TryGetMovedForageSpot);
            _ledger = restored;

            // 지도가 바뀌면 정상 저장도 벗어난다. 던지지 않고 옮기거나 건너뛴다.
            if (skipped > 0)
            {
                CatLog.Warn("[Forage] RestoreAdjusted: 저장된 채집 기록에서 지금 없는 자리를 옮기거나 건너뛰었다: " + skipped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        private bool IsSpot(string regionId, Vector2Int cell)
        {
            return _settings.TryFindForageSpot(regionId, cell, out _);
        }

        // 그 지역의 그 칸에 오늘 나 있고 아직 줍지 않은 것. 할당이 없다.
        private ItemDefinition GetItemAt(Region region, Vector2Int cell)
        {
            WildItemDefinition wild = GetWildAt(region, cell);
            return wild != null ? wild.Item : null;
        }

        private WildItemDefinition GetWildAt(Region region, Vector2Int cell)
        {
            string regionId = region.Id;
            if (!_settings.TryFindForageSpot(regionId, cell, out int index))
            {
                return null;
            }

            if (_ledger.IsPicked(regionId, cell, _day))
            {
                return null;
            }

            return _settings.GetForage(index, _day, _seasons.GetSeason(_day));
        }

        // 땅에 난 모습이 따로 있으면 줄이지 않고 그 보이는 가운데를 칸의 가운데에 놓는다 (발이 피벗인 그림이다). 없으면 가방 아이콘을 줄여 놓는다.
        private void PlaceSpot(SpriteRenderer spot, WildItemDefinition wild, Vector3 center)
        {
            Sprite ground = wild.GroundSprite;
            bool hasGround = ground != null;
            float scale = hasGround ? 1f : _iconScale;
            spot.sprite = hasGround ? ground : wild.Item.Icon;
            spot.transform.localScale = new Vector3(scale, scale, 1f);
            spot.transform.position = hasGround ? center - new Vector3(ground.bounds.center.x, ground.bounds.center.y, 0f) : center;
        }

        // 지금 지역의 자리를 번호 순서로 스프라이트에 하나씩 맡긴다. 주웠거나 나지 않은 자리의 것은 끈다.
        // 날씨와 실내 여부를 보지 않는다 (실내에는 자리가 없다). 스프라이트가 모자라면 넘치는 자리는 그리지 않는다.
        private void Paint()
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                HideAll();
                return;
            }

            string regionId = region.Id;
            int used = 0;
            int spotCount = _settings.ForageSpotCount;
            for (int i = 0; i < spotCount && used < _spotRenderers.Length; i++)
            {
                if (!string.Equals(_settings.GetForageRegionId(i), regionId, StringComparison.Ordinal))
                {
                    continue;
                }

                SpriteRenderer spot = _spotRenderers[used];
                used++;
                if (spot == null)
                {
                    continue;
                }

                Vector2Int cell = _settings.GetForageCell(i);
                WildItemDefinition wild = GetWildAt(region, cell);
                if (wild == null)
                {
                    spot.gameObject.SetActive(false);
                    continue;
                }

                PlaceSpot(spot, wild, region.CellToWorld(cell));
                spot.gameObject.SetActive(true);
            }

            for (int i = used; i < _spotRenderers.Length; i++)
            {
                if (_spotRenderers[i] != null)
                {
                    _spotRenderers[i].gameObject.SetActive(false);
                }
            }
        }

        // 씬이 내려갈 때는 스프라이트가 먼저 파괴됐을 수 있어서 null 을 본다.
        private void HideAll()
        {
            for (int i = 0; i < _spotRenderers.Length; i++)
            {
                if (_spotRenderers[i] != null)
                {
                    _spotRenderers[i].gameObject.SetActive(false);
                }
            }
        }

        // 분마다 온다. 날짜가 같으면 첫 줄에서 돌아간다 (할당 없음). 날짜가 바뀌면 상태는 그대로 두고 그림만 다시 그린다.
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            Paint();
        }

        private void OnRegionEntered(RegionEntered message)
        {
            Paint();
        }

        // DayCycle.EndDay 의 동기 구간 안, 저장 전에 불린다. 장부를 지우지 않는다: 어제의 날짜가 남을 뿐이다.
        private void OnDayEnded(DayEnded message)
        {
            DaySummary summary = message.Summary;
            if (summary == null || summary.IsAway)
            {
                return;
            }

            int foraged = _ledger.CountPickedOn(summary.EndedDay);
            if (foraged > 0)
            {
                summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineForaged), foraged, ForagedLineOrder);
            }
        }
    }
}
