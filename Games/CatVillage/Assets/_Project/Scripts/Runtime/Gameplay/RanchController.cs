using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "ranch" 의 주인. 의뢰를 완수한 동안 지금 지역의 목장 가는 길을 열고, 목장에서 동물과 산출물을 놓고, 돌봄과 줍기를 적는다.
    /// 산출물이 있는가는 날짜에서 나온다 (RanchLedger). 날이 바뀌어도 지우는 것이 없다: 날짜가 달라지면 그림만 다시 그린다. 지역 프리팹은 동물을 모른다.
    /// 지역 프리팹의 문은 닫힌 채이고, 지역이 뜰 때마다 그 인스턴스의 문을 여기서 연다. 이 주인이 없거나 의뢰가 완수되지 않았으면 문은 닫힌 쪽으로 남는다.
    /// 축사의 단계도 이 섹션에 있다 (M11): 동물마다 오는 단계가 있고, 아직 오지 않은 동물은 꺼 두고 어디에서도 세지 않는다
    /// (AnimalCount 가 지금 있는 동물의 수이고, 돌봄·줍기·일꾼의 몫이 전부 그 번호 아래만 받는다). 넓히기를 사는 표지판도 여기서 목장에 세운다.
    /// </summary>
    public sealed class RanchController : MonoBehaviour, ISaveable, IExpansionOwner
    {
        private const string SaveSectionId = "ranch";
        private const int SaveSectionVersion = RanchSaveCodec.CurrentVersion;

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
        [SerializeField] private EconomyController _economy;
        [SerializeField] private ExpansionSettings _expansion;
        [Tooltip("The shared expand confirmation window. Shown with the barn's next price.")]
        [SerializeField] private ModalPanel _expandConfirm;
        [Tooltip("The sign that sells the barn expansion. Lives in the Game scene, off until the open ranch shows it.")]
        [SerializeField] private ExpansionSign _sign;
        [Tooltip("Plays the newly arrived animals hopping out of the barn door. Optional: without it the animals just appear.")]
        [SerializeField] private ExpansionCues _cues;

        private EventBus _bus;
        private SaveSystem _saves;
        private RanchLedger _ledger;

        // 마지막 ClockChanged 의 날짜. 오늘 돌봤는가와 산출물이 놓여 있는가가 쓴다.
        private int _day = GameClock.FirstDay;

        // 동물마다 고양이가 마지막으로 손을 댄 날 (0 이면 아직 없다). 일꾼이 먼저 돌본 날에도 첫 손길에 온전히 기뻐하려고 센다.
        // 저장하지 않는다: 장부의 돌봄과 다른, 이번에 켠 동안의 반응일 뿐이다.
        private int[] _touchedDays;

        /// <summary>축사가 되살아났으면 true (의뢰의 완수).</summary>
        public bool IsOpen => _quests != null && _quests.IsComplete;

        /// <summary>지금 있는 동물의 수: 축사의 단계까지 온 동물이고, 그 번호 아래가 있는 동물이다. 아직 오지 않은 동물은 세지 않는다.</summary>
        public int AnimalCount => _ledger.ActiveCount;

        /// <summary>축사의 단계 (0 이 넓히지 않은 축사).</summary>
        public int Level => _ledger.Level;

        /// <summary>축사의 끝 단계.</summary>
        public int MaxLevel => _ledger.MaxLevel;

        /// <summary>다음 단계로 넓히는 값. 이미 끝 단계면 0.</summary>
        public int NextExpansionPrice => _ledger.Level < _ledger.MaxLevel ? _expansion.GetRanchPrice(_ledger.Level + 1) : 0;

        /// <summary>오늘 주운 산출물의 수.</summary>
        public int CollectedToday => _ledger.CountCollectedOn(_day);

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = CreateLedger();
            _touchedDays = new int[_settings.AnimalCount];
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

        /// <summary>동물을 한 번이라도 돌본 적이 있으면 true (일꾼이 돌본 것도). 장부의 값이라 지역과 완수 여부를 보지 않는다. 할당이 없다.</summary>
        public bool HasEverTended()
        {
            for (int i = 0; i < _ledger.ActiveCount; i++)
            {
                if (_ledger.GetTendedDay(i) != RanchLedger.NoDay)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 동물의 산출물이 오늘 놓여 있으면 true. 범위 밖이면 false. 장부의 값이라 지역과 완수 여부를 보지 않는다.</summary>
        public bool HasProduct(int index)
        {
            return IsAnimal(index) && _ledger.HasProduct(index, _day);
        }

        /// <summary>
        /// 그 동물을 오늘 돌본 것으로 적는다. 목장이 지금 지역이고 열려 있고 지역 전환 중이 아닐 때만 된다. 이미 돌봤으면 false. 거리는 보지 않는다.
        /// 돌봤으면 AnimalTouched (돌봄, 첫 손길 아님) 를 낸다.
        /// </summary>
        public bool Tend(int index)
        {
            if (!IsAnimal(index) || !InRanch() || !TendNow(index))
            {
                return false;
            }

            PublishTouched(index, true, false);
            return true;
        }

        /// <summary>오늘 고양이가 그 동물에 이미 손을 댔으면 true (Touch). 범위 밖이면 false. 할당이 없다.</summary>
        public bool IsTouchedToday(int index)
        {
            return IsAnimal(index) && _touchedDays[index] == _day;
        }

        /// <summary>
        /// 고양이의 손길: 오늘 안 돌봤으면 돌보고 (Tend), 고양이의 오늘 첫 손길이면 true 다 (일꾼이 먼저 돌봤어도). Tend 와 같은 때에만 된다. 장부에는 돌봄만 적는다.
        /// 된 손길마다 AnimalTouched 를 하나 낸다 (돌봄과 첫 손길을 함께 싣는다).
        /// </summary>
        public bool Touch(int index)
        {
            if (!IsAnimal(index) || !InRanch())
            {
                return false;
            }

            bool isTendedNow = TendNow(index);
            bool isFirst = _touchedDays[index] != _day;
            _touchedDays[index] = _day;
            PublishTouched(index, isTendedNow, isFirst);
            return isFirst;
        }

        /// <summary>그 동물의 산출물을 주워 가방에 넣는다. Tend 와 같은 때에만 된다. 가방에 안 들어가면 InventoryFull 을 내고 그대로다. 주웠으면 AnimalProductCollected 를 내고 true. 거리는 보지 않는다.</summary>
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
            _bus.Publish(new AnimalProductCollected(
                _settings.GetAnimal(index).Id, item.Id, _world.CurrentRegion.CellToWorld(_settings.GetProductCell(index))));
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

        /// <summary>
        /// 축사를 한 단계 넓힌다. 그 단계에 오는 동물이 그 자리에서 있는 동물이 되고 (목장에 있으면 축사 문에서 나와 제 자리까지 뛰어간다),
        /// ExpansionLevelRaised 를 낸다 (알림이 뜬다). 다 넓혔으면 표지판이 사라진다 (보이던 표지판은 줄어들며 퇴장한다). 이미 끝 단계면 아무것도 바꾸지 않고 false.
        /// 값을 치르지 않고 저장하지 않는다 (단계는 다음 저장에 실린다). 값을 치르는 길은 BuyExpansion 이다.
        /// </summary>
        public bool Expand()
        {
            int before = AnimalCount;
            if (!_ledger.Expand())
            {
                return false;
            }

            Paint();
            ShowArrivals(before);
            if (_cues != null && _sign != null && _sign.isActiveAndEnabled && _ledger.Level >= _ledger.MaxLevel)
            {
                _cues.Retire(_sign.Picture, _sign.Badge);
            }

            PlaceSign();
            _bus.Publish(new ExpansionLevelRaised(ExpansionKind.Ranch, _ledger.Level));
            return true;
        }

        /// <summary>
        /// 지금 BuyExpansion 을 부르면 살 수 있을 때 true: 축사가 열렸고, 끝 단계가 아니고, 재화가 값에 닿는다 (덤이 없다). 표지판의 딱지가 이것을 본다.
        /// 아무것도 바꾸지 않고 할당하지 않는다.
        /// </summary>
        public bool CanBuyExpansion()
        {
            return IsOpen && _ledger.Level < _ledger.MaxLevel
                && ExpansionOffer.CanAfford(_expansion.GetRanchPrice(_ledger.Level + 1), _economy.Coins);
        }

        /// <summary>
        /// 값을 치르고 축사를 한 단계 넓힌다. 재화 차감, 단계, 그림과 알림 (Expand 가 내는 ExpansionLevelRaised), 저장이 이 호출 안에서 끝난다.
        /// 축사가 닫혀 있거나 이미 끝 단계거나 재화가 모자라면 아무것도 바꾸지 않고 false (안내도 없다). 창이 닫혀 있어도 된다.
        /// </summary>
        public bool BuyExpansion()
        {
            if (!IsOpen || _ledger.Level >= _ledger.MaxLevel)
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재화만 줄고 축사가 그대로인 채로, 또는 그 반대로 저장될 틈이 없다.
            if (!_economy.TrySpend(_expansion.GetRanchPrice(_ledger.Level + 1)))
            {
                return false;
            }

            Expand();

            // 산 그 자리에서 쓴다. 바로 뒤에 앱이 꺼져도 줄어든 재화와 넓어진 축사가 같은 파일에 있다.
            _saves.Save();
            return true;
        }

        /// <summary>
        /// 축사 넓히기 확인 창을 다음 단계의 값과 지금 재화로 채워 띄우고 닫힐 때까지 기다린다. "넓히기"가 눌렸으면 그 자리에서 산다 (BuyExpansion).
        /// 축사가 닫혀 있거나 이미 끝 단계면 띄우지 않고 끝난다. DayCycle 의 넓히기 흐름만 부른다 (잠근 뒤에).
        /// </summary>
        public async Awaitable ShowExpandAsync(CancellationToken cancellationToken)
        {
            if (!IsOpen || _ledger.Level >= _ledger.MaxLevel)
            {
                return;
            }

            int next = _ledger.Level + 1;
            StringTable table = GameText.CurrentTable();
            string opens = FormatArrivals(table, _settings, _ledger.ActiveCount, _ledger.CountAt(next));
            bool isBuying = await ExpansionOffer.ShowAsync(
                _expandConfirm, GameText.Get(table, TextKeys.ExpandRanchTitle), opens, _expansion.GetRanchPrice(next), _economy.Coins,
                cancellationToken);
            if (isBuying)
            {
                BuyExpansion();
            }
        }

        /// <summary>
        /// 확인 창의 본문: 번호 first 부터 end 앞까지의 동물을 종류와 수로 말한다 ("새 식구: 닭 1마리, 소 2마리"). 종류는 처음 나오는 순서다.
        /// 창을 띄울 때만 부른다 (문자열을 만든다). table 이나 settings 가 null 이면 ArgumentNullException.
        /// </summary>
        public static string FormatArrivals(StringTable table, RanchSettings settings, int first, int end)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            string kinds = string.Empty;
            for (int i = first; i < end; i++)
            {
                AnimalDefinition kind = settings.GetAnimal(i);

                // 이 종류가 앞에서 이미 나왔으면 그때 세었다.
                bool isCounted = false;
                for (int earlier = first; earlier < i && !isCounted; earlier++)
                {
                    isCounted = settings.GetAnimal(earlier) == kind;
                }

                if (isCounted)
                {
                    continue;
                }

                int count = 0;
                for (int later = i; later < end; later++)
                {
                    if (settings.GetAnimal(later) == kind)
                    {
                        count++;
                    }
                }

                string one = GameText.Format(
                    table, TextKeys.ExpandRanchKind, GameText.Get(table, TextKeys.AnimalName(kind.Id)),
                    count.ToString(CultureInfo.InvariantCulture));
                kinds = kinds.Length == 0 ? one : GameText.Format(table, TextKeys.ExpandRanchPair, kinds, one);
            }

            return GameText.Format(table, TextKeys.ExpandRanchOpens, kinds);
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(RanchSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 빈 섹션이나 음수 단계면 코덱이 던진다. 기록 하나가 잘못된 것은 던지지 않고 그 동물만 비운다.
            RanchSaveData data = JsonUtility.FromJson<RanchSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            // 다시 그리지 않는다: 복원은 Awake 의 Register 안에서 일어나고 그때는 지역이 없다.
            RanchLedger restored = CreateLedger();
            int skipped = RanchSaveCodec.Restore(data, restored);
            _ledger = restored;
            Array.Clear(_touchedDays, 0, _touchedDays.Length);

            // 끝 단계를 넘는 값은 잘라 읽고, 저장된 단계보다 뒤에 오는 동물에게 기록이 있으면 그 동물까지 넓힌 것으로 읽는다 (기록을 버리지 않는다).
            if (restored.Level != data.Level)
            {
                CatLog.Warn(
                    "[Ranch] LevelAdjusted: 저장된 축사의 단계를 고쳐 읽었다: " + data.Level.ToString(CultureInfo.InvariantCulture)
                    + " -> " + restored.Level.ToString(CultureInfo.InvariantCulture),
                    this);
            }

            // 동물이 줄면 정상 저장도 남는다. 값이 잘못된 기록도 그 동물만 빈 채로 둔다 (던지면 넓힌 단계까지 잃는다).
            if (skipped > 0)
            {
                CatLog.Warn("[Ranch] RestoreAdjusted: 저장된 동물의 기록에서 쓸 수 없는 것을 건너뛰었다: " + skipped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 동물마다 오는 단계와 끝 단계를 에셋에 묻는 빈 장부 (0 단계). 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
        private RanchLedger CreateLedger()
        {
            var levels = new int[_settings.AnimalCount];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = _settings.GetAnimalLevel(i);
            }

            return new RanchLedger(levels, _expansion.RanchLevelCount);
        }

        // 지금 있는 동물의 번호인가. 아직 오지 않은 동물은 동물이 아니다: 돌봄, 줍기, 일꾼의 몫이 전부 여기서 걸러진다.
        private bool IsAnimal(int index)
        {
            return index >= 0 && index < AnimalCount;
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

        // 고양이의 돌봄을 장부에 적고 다시 그린다. 이미 돌봤으면 false 이고 아무것도 바꾸지 않는다. 때(목장, 전환)는 부르는 쪽이 봤다.
        private bool TendNow(int index)
        {
            if (!_ledger.Tend(index, _day))
            {
                return false;
            }

            Paint();
            return true;
        }

        // 고양이의 손길 하나를 알린다. 동물이 선 칸의 가운데에서 난다.
        private void PublishTouched(int index, bool isTendedNow, bool isFirstTouch)
        {
            _bus.Publish(new AnimalTouched(
                _settings.GetAnimal(index).Id,
                _world.CurrentRegion.CellToWorld(_settings.GetAnimalCell(index)),
                isTendedNow,
                isFirstTouch));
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

            if (_sign != null)
            {
                _sign.Hide();
            }
        }

        // 그 번호의 동물과 산출물의 오브젝트를 끈다 (아직 오지 않은 동물).
        private void HideAnimal(int index)
        {
            if (index < _animals.Length && _animals[index] != null)
            {
                _animals[index].Hide();
            }

            if (index < _products.Length && _products[index] != null)
            {
                _products[index].Hide();
            }
        }

        // 동물과 산출물을 (장부, 오늘)대로 놓는다. 목장이 아니거나 닫혀 있으면 전부 끈다. 오브젝트가 동물보다 적으면 있는 만큼만 그린다.
        // 아직 오지 않은 동물은 끈다 (꺼진 오브젝트는 동작의 대상으로 찾아지지 않는다).
        private void Paint()
        {
            if (!IsShown())
            {
                HideAll();
                return;
            }

            Region region = _world.CurrentRegion;
            int animalCount = _ledger.AnimalCount;
            int activeCount = AnimalCount;
            for (int i = 0; i < animalCount; i++)
            {
                if (i >= activeCount)
                {
                    HideAnimal(i);
                    continue;
                }

                AnimalDefinition definition = _settings.GetAnimal(i);
                if (i < _animals.Length && _animals[i] != null)
                {
                    _animals[i].Show(
                        region.CellToWorld(_settings.GetAnimalCell(i)),
                        definition.Poses,
                        definition.Height,
                        definition.HeadOffset,
                        _ledger.IsTendedOn(i, _day));
                }

                if (i >= _products.Length || _products[i] == null)
                {
                    continue;
                }

                if (_ledger.HasProduct(i, _day))
                {
                    _products[i].Show(region.CellToWorld(_settings.GetProductCell(i)), definition.ProductSprite);
                }
                else
                {
                    _products[i].Hide();
                }
            }
        }

        // 방금 온 동물(번호 first 부터)이 한 마리씩 차례로 축사 문에서 튀어나와 제 자리까지 뛰어가고, 고양이가 문 쪽을 보고 기뻐한다.
        // 그림만의 일이다: 동물은 Paint 가 이미 제 자리에 놓았고 바로 돌볼 수 있다. 목장이 보이지 않으면 (다른 지역에서 넓혔다) 아무 일도 없다.
        private void ShowArrivals(int first)
        {
            if (_cues == null || !IsShown())
            {
                return;
            }

            Region region = _world.CurrentRegion;
            Vector3 door = region.CellToWorld(_expansion.RanchDoorCell);
            int count = Mathf.Min(AnimalCount, _animals.Length);
            for (int i = first; i < count; i++)
            {
                if (_animals[i] != null)
                {
                    _cues.Arrive(
                        _animals[i], door, region.CellToWorld(_settings.GetAnimalCell(i)), _settings.GetAnimal(i).Height,
                        (i - first) * _expansion.ArriveStagger);
                }
            }

            if (count > first)
            {
                _cues.Celebrate(door);
            }
        }

        // 표지판은 넓힐 단계가 남은 동안 열린 목장의 그 칸에 서고, 서 있는 동안 그 칸은 지나갈 수 없다. 다 넓히면 사라지고 칸은 지형대로 돌아간다.
        // 목장이 아니거나 축사가 닫혀 있으면 끈다. 지역에 들어온 때와 넓힌 때에만 부른다.
        private void PlaceSign()
        {
            if (_sign == null)
            {
                return;
            }

            if (!IsShown())
            {
                _sign.Hide();
                return;
            }

            Region region = _world.CurrentRegion;
            Vector2Int cell = _expansion.RanchSignCell;
            bool isStanding = _ledger.Level < _ledger.MaxLevel;
            region.SetDecorTile(cell, null, isStanding);
            if (!isStanding)
            {
                _sign.Hide();
                return;
            }

            // 방문자는 지역 인스턴스가 파괴되면 잊힌다. 새 인스턴스마다 다시 알린다 (같은 인스턴스에 다시 알려도 한 번만 든다).
            region.AddVisitor(_sign);
            _sign.Show(region.CellToWorld(cell), this);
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
            PlaceSign();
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
