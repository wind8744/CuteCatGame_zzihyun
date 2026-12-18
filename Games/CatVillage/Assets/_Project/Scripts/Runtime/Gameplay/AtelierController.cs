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
    /// 세이브 섹션 "atelier" 의 주인 (M11b). 공방의 단계와 설비의 칸에 든 것을 들고 있다 (AtelierLedger).
    /// 칸이 다 됐는가는 날짜에서 나온다. 날이 바뀌어도 장부를 건드리지 않으므로 잠, 꺼 둔 날, 날 건너뛰기가 같은 결과다.
    /// 공방은 넓히기의 공통 길로 산다 (S11): 목장의 표지판 (ExpansionSign) → DayCycle 의 넓히기 흐름 → ShowExpandAsync → BuyExpansion.
    /// 0 단계는 "없음"이라 첫 값이 짓는 값이고 확인 창의 글이 "짓기"다. 지으면 오두막과 그 단계의 설비가 그 자리에 서고, 끝 단계에서 표지판이 물러난다.
    /// 월드의 설비 (StationProp), 오두막의 그림, 표지판은 Game 씬에 있고 이 주인이 놓는다 (목장의 동물과 같은 방식): 공방의 지역에 들어온 때,
    /// 단계가 오른 때, 칸이 바뀐 때, 날짜가 바뀐 때에만 다시 그린다. 손으로 넣고 꺼내는 것은 동작 버튼 하나다 (GetAction, Use).
    /// 공방 일꾼의 하루치 (HasShift, RunShift) 는 일꾼의 주인이 새 날 아침에 부른다. 규칙은 AtelierShift 가 갖는다.
    /// 프레임마다 도는 메시지가 없다.
    /// </summary>
    public sealed class AtelierController : MonoBehaviour, ISaveable, IExpansionOwner
    {
        private const string SaveSectionId = "atelier";
        private const int SaveSectionVersion = AtelierSaveCodec.CurrentVersion;

        // 공방을 짓지 않은 단계.
        private const int BaseLevel = 0;

        // 한 번 눌러 설비에 들어가는 재료의 수 (날우유를 요리에 남길 수 있게 하나씩이다).
        private const int LoadedPerTap = 1;

        // 꺼내기를 제안하려면 가방에 들어가야 하는 가공품의 수.
        private const int LeastCollected = 1;

        // 익는 칸이 없는 설비의 "남은 밤".
        private const int NoNights = 0;

        // 아침의 "공방에서 기다리는 것" 줄의 순서 값. 어제의 줄들 (일꾼의 줄 13 까지) 의 아래다: 오늘 아침에 할 일이다.
        private const int WaitingLineOrder = 14;

        // 남은 밤을 따로 그리는 익는 칸의 수의 상한 (설비 하나). 그보다 많은 칸은 막 넣은 것의 그림이 된다.
        private const int MaxPaintedBusy = 16;

        // 새로 선 것의 머리 위 반짝임이 그림의 꼭대기보다 이만큼 아래에서 뜬다 (월드 단위).
        private const float RaiseSparkDrop = 0.2f;

        [SerializeField] private AtelierSettings _settings;
        [SerializeField] private ExpansionSettings _expansion;
        [SerializeField] private WorldController _world;
        [Tooltip("The workshop stands on the restored ranch. Before the barn quest is done there is no sign and nothing can be bought.")]
        [SerializeField] private QuestController _quests;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private EconomyController _economy;
        [Tooltip("The shared expand confirmation window. Shown with the workshop's next price.")]
        [SerializeField] private ModalPanel _expandConfirm;
        [Tooltip("The sign that sells the workshop. Lives in the Game scene, off until the open ranch shows it.")]
        [SerializeField] private ExpansionSign _sign;
        [Tooltip("The hut's picture. Lives in the Game scene, off until the workshop is built.")]
        [SerializeField] private SpriteRenderer _hut;
        [Tooltip("One prop per station, same order as the settings. Live in the Game scene, off until their level.")]
        [SerializeField] private StationProp[] _stations = new StationProp[0];
        [Tooltip("Plays the hut and the stations rising from the ground. Optional: without it they just appear.")]
        [SerializeField] private ExpansionCues _cues;

        private EventBus _bus;
        private SaveSystem _saves;
        private AtelierLedger _ledger;

        // 일꾼이 맡는 설비의 재료 id (설비의 번호 순서). 손으로만 쓰는 설비의 자리는 null 이다. 에셋에서 한 번 채운다.
        private string[] _shiftIngredientIds;

        // 마지막 ClockChanged 의 날짜. 칸이 다 됐는가가 쓴다.
        private int _day = GameClock.FirstDay;

        // 설비 하나의 익는 칸마다 남은 밤의 수를 적는 자리 (칸의 점이 그 몫만큼 찬 그림이 된다). 점을 다시 그릴 때마다 덮어쓴다.
        private readonly int[] _nightsLeft = new int[MaxPaintedBusy];

        // 복원한 기록의 너무 먼 "다 되는 날"을 이미 당겼는가. 복원된 날짜를 처음 들은 때에 한 번 한다.
        private bool _hasPulledReadyDays;

        /// <summary>공방의 단계 (0 이 아직 짓지 않은 것).</summary>
        public int Level => _ledger.Level;

        /// <summary>공방의 끝 단계.</summary>
        public int MaxLevel => _ledger.MaxLevel;

        /// <summary>공방을 지었으면 true (1 단계 이상).</summary>
        public bool IsBuilt => _ledger.Level > BaseLevel;

        /// <summary>공방을 살 수 있는 때면 true: 공방이 서는 목장이 되살아났다 (의뢰의 완수). 축사의 표지판과 같은 조건이다.</summary>
        public bool IsOpen => _quests != null && _quests.IsComplete;

        /// <summary>다음 단계로 올리는 값 (0 단계에서는 짓는 값). 이미 끝 단계면 0.</summary>
        public int NextExpansionPrice => _ledger.Level < _ledger.MaxLevel ? _expansion.GetAtelierPrice(_ledger.Level + 1) : 0;

        /// <summary>설비의 수 (아직 열리지 않은 설비도 센다).</summary>
        public int StationCount => _ledger.StationCount;

        /// <summary>차 있는 칸의 수 (모든 설비, 만드는 중과 다 됨을 합쳐).</summary>
        public int FilledCount => _ledger.SlotCount;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = CreateLedger();
            _shiftIngredientIds = CreateShiftIngredientIds();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 장부를 바꿔 끼운다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>지금 단계에서 그 설비의 칸의 수. 공방이 없거나 그 단계에 아직 없는 설비거나 번호가 범위 밖이면 0.</summary>
        public int GetCapacity(int station)
        {
            return IsStation(station) ? _ledger.GetCapacity(station) : 0;
        }

        /// <summary>그 설비의 차 있는 칸의 수 (만드는 중과 다 됨). 범위 밖이면 0.</summary>
        public int CountFilled(int station)
        {
            return IsStation(station) ? _ledger.CountFilled(station) : 0;
        }

        /// <summary>그 설비에 오늘 다 되어 있는 칸의 수. 범위 밖이면 0.</summary>
        public int CountReady(int station)
        {
            return IsStation(station) ? _ledger.CountReady(station, _day) : 0;
        }

        /// <summary>그 설비의 빈 칸의 수. 범위 밖이면 0.</summary>
        public int CountFree(int station)
        {
            return IsStation(station) ? _ledger.CountFree(station) : 0;
        }

        /// <summary>
        /// 동작 버튼이 그 설비에 할 일: 오늘 다 된 것이 있으면 꺼내기 (Collect), 없고 빈 칸이 있으면 넣기 (Load),
        /// 칸이 전부 익는 중이면 들여다보기 (Open: 언제 다 되는지 한 줄을 낸다, S18), 칸이 없으면 None.
        /// 꺼내기와 넣기를 한 번에 하지 않는다. 다 된 것이 있어도 가방에 하나도 들어가지 않고, 빈 칸이 있고 그 재료가 가방에 있으면 넣기다 (S18):
        /// 재료를 넣어 가방을 비우는 길이 막히지 않는다. 재료가 없으면 꺼내기 그대로고 누르면 가방이 가득 찼다고 알린다.
        /// 공방의 지역이 아니거나 그 단계에 아직 없는 설비거나 번호가 범위 밖이면 None. 할당이 없다 (프레임마다 물어도 된다).
        /// </summary>
        public ActionKind GetAction(int station)
        {
            if (!IsStation(station) || !InAtelier() || _ledger.GetCapacity(station) == 0)
            {
                return ActionKind.None;
            }

            bool hasFree = _ledger.CountFree(station) > 0;
            if (_ledger.CountReady(station, _day) > 0)
            {
                StationDefinition definition = _settings.GetStation(station);
                bool isBagFull = !_inventory.CanAdd(definition.Product, LeastCollected);
                return isBagFull && hasFree && FindInBag(definition.Ingredient.Id) >= 0 ? ActionKind.Load : ActionKind.Collect;
            }

            if (hasFree)
            {
                return ActionKind.Load;
            }

            return _ledger.CountFilled(station) > 0 ? ActionKind.Open : ActionKind.None;
        }

        /// <summary>
        /// 동작 버튼이 그 설비를 고른 채 눌렸다: 지금의 할 일 (GetAction) 을 한다. 넣었거나 꺼냈으면 true.
        /// 들여다보기는 아무것도 바꾸지 않고 StationBusy 만 낸다 (false).
        /// </summary>
        public bool Use(int station)
        {
            switch (GetAction(station))
            {
                case ActionKind.Collect:
                    return Collect(station) > 0;
                case ActionKind.Load:
                    return Load(station);
                case ActionKind.Open:
                    _bus.Publish(new StationBusy(_settings.GetStation(station).Id, GetNightsLeft(station)));
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>지금 그 설비를 누르면 가방의 재료 하나가 들어가는가: 할 일이 넣기고 그 재료가 가방에 있다. 할당이 없다.</summary>
        public bool CanLoad(int station)
        {
            return GetAction(station) == ActionKind.Load && FindInBag(_settings.GetStation(station).Ingredient.Id) >= 0;
        }

        /// <summary>
        /// 그 설비의 익는 칸 가운데 가장 먼저 다 되는 것까지 남은 밤의 수 (1 이면 내일 아침이다). 익는 칸이 없거나 번호가 범위 밖이면 0. 할당이 없다.
        /// </summary>
        public int GetNightsLeft(int station)
        {
            if (!IsStation(station))
            {
                return NoNights;
            }

            int soonest = NoNights;
            for (int slot = 0; slot < _ledger.SlotCount; slot++)
            {
                int left = _ledger.GetSlotStation(slot) == station ? _ledger.GetSlotReadyDay(slot) - _day : NoNights;
                if (left > NoNights && (soonest == NoNights || left < soonest))
                {
                    soonest = left;
                }
            }

            return soonest;
        }

        /// <summary>
        /// 공방에서 맨 먼저 손에 드는 가공품이면 true: 집들이 선물이 익는 설비의 것이고, 선물이 없는 표에서는 첫 설비의 것이다.
        /// 그것을 처음 얻은 때가 "처음 손으로 꺼낸 때"다 (일꾼을 맡긴 적이 없으면). 일꾼의 주인이 묻는다. null·빈 글자는 false.
        /// </summary>
        public bool IsFirstProduct(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || _settings.StationCount == 0)
            {
                return false;
            }

            int station = IsStation(_settings.HousewarmingStation) ? _settings.HousewarmingStation : 0;
            return string.Equals(_settings.GetStation(station).Product.Id, itemId, StringComparison.Ordinal);
        }

        /// <summary>
        /// 그 설비의 다 된 것을 가방에 들어가는 만큼 전부 꺼낸다 (먼저 넣은 것부터). 꺼낸 수를 돌려준다. 하나도 들어가지 않으면 InventoryFull 을 내고 그대로다.
        /// 다 된 것이 없거나 공방의 지역이 아니면 0 이고 아무 일도 없다. 거리는 보지 않는다.
        /// </summary>
        public int Collect(int station)
        {
            if (!IsStation(station) || !InAtelier() || _ledger.GetCapacity(station) == 0 || _ledger.CountReady(station, _day) == 0)
            {
                return 0;
            }

            // 가방에 한꺼번에 들어가는 가장 큰 수를 찾는다 (가공품은 설비마다 한 가지다).
            ItemDefinition product = _settings.GetStation(station).Product;
            int count = _ledger.CountReady(station, _day);
            while (count > 0 && !_inventory.CanAdd(product, count))
            {
                count--;
            }

            if (count == 0)
            {
                _bus.Publish(new InventoryFull());
                return 0;
            }

            // 장부부터 가방까지 await 가 없다. 꺼낸 칸과 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            for (int i = 0; i < count; i++)
            {
                _ledger.TakeReady(station, _day, out _);
            }

            _inventory.TryAdd(product, count);
            PaintStation(station);
            ShowUsed(station);
            _bus.Publish(new StationUsed(ActionKind.Collect, PositionOf(station)));
            return count;
        }

        /// <summary>
        /// 그 설비의 빈 칸 하나에 가방의 재료 하나를 넣는다. 재료는 스스로 찾는다: 고른 칸이 그 재료면 거기서, 아니면 앞에서부터 처음 든 칸에서 뺀다.
        /// 재료가 가방에 없으면 StationIngredientMissing 을 내고 그대로다 (안내 한 줄과 갸웃). 빈 칸이 없거나 공방의 지역이 아니면 아무 일도 없다. 넣었으면 true.
        /// </summary>
        public bool Load(int station)
        {
            if (!IsStation(station) || !InAtelier() || _ledger.CountFree(station) == 0)
            {
                return false;
            }

            StationDefinition definition = _settings.GetStation(station);
            int slot = FindInBag(definition.Ingredient.Id);
            if (slot < 0)
            {
                _bus.Publish(new StationIngredientMissing(definition.Id));
                return false;
            }

            // 가방부터 장부까지 await 가 없다. 재료만 줄고 칸이 빈 채로 저장될 틈이 없다.
            if (!_inventory.TryRemoveAt(slot, LoadedPerTap))
            {
                return false;
            }

            _ledger.Load(station, _day);
            PaintStation(station);
            ShowUsed(station);

            // 가방에서 무엇이 얼마나 나갔는지 (접힌 핫바 위의 "-1" 딱지가 듣는다).
            _bus.Publish(new ItemSpent(definition.Ingredient.Id, LoadedPerTap));
            _bus.Publish(new StationUsed(ActionKind.Load, PositionOf(station)));
            return true;
        }

        /// <summary>
        /// 그날 설비에서 손을 기다리는 것의 수: 지금 단계에 서 있는 모든 설비의 다 된 칸 (손으로만 쓰는 설비의 것, 상자가 가득 차 일꾼이 두고 간 것, 일꾼이 없는 날의 것).
        /// 주인이 아는 날짜가 아니라 인자의 날짜로 센다 (새 날의 시작에는 주인의 날짜가 아직 어제다). 공방이 없거나 day 가 1 보다 작으면 0. 할당이 없다.
        /// </summary>
        public int CountWaiting(int day)
        {
            if (!IsBuilt || day < GameClock.FirstDay)
            {
                return 0;
            }

            int waiting = 0;
            for (int station = 0; station < _ledger.StationCount; station++)
            {
                if (_ledger.GetCapacity(station) > 0)
                {
                    waiting += _ledger.CountReady(station, day);
                }
            }

            return waiting;
        }

        /// <summary>
        /// 아침의 정산에 "공방에서 기다리는 것 N" 을 적는다 (CountWaiting). 0 이면 줄이 없다 (앞의 날이 적은 줄도 지운다: 비운 날들은 마지막 아침의 것만 남는다).
        /// 일꾼의 하루치가 끝난 뒤에 일꾼의 주인이 부른다: 같은 새 날의 시작을 듣는 순서에 기대지 않고, 일꾼이 꺼내 간 것은 세지 않는다.
        /// summary 가 null 이면 아무 일도 없다.
        /// </summary>
        public void ReportWaiting(DaySummary summary, int day)
        {
            if (summary == null)
            {
                return;
            }

            summary.SetCount(
                GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineAtelierWaiting), CountWaiting(day), WaitingLineOrder);
        }

        /// <summary>
        /// 일꾼의 몫: 그날 공방 일꾼이 할 일이 있으면 true (꺼내 올 것이 있고 상자에 자리가 있거나, 빈 칸에 넣을 재료가 상자에 있다).
        /// 아무것도 바꾸지 않는다. 지역도 주인이 아는 날짜도 보지 않는다. 공방이 없으면 false.
        /// </summary>
        public bool HasShift(WorkRoster crate, int day)
        {
            return IsBuilt && AtelierShift.HasWork(_ledger, _shiftIngredientIds, crate, day);
        }

        /// <summary>
        /// 일꾼의 몫: 그날 공방 일꾼이 재료가 없어 쉬는 것이면 true (할 일이 없고, 빈 칸은 있는데 그 재료가 상자에 없다). 게시판의 상태 글자가 묻는다.
        /// 아무것도 바꾸지 않는다. 공방이 없으면 false.
        /// </summary>
        public bool LacksIngredients(WorkRoster crate, int day)
        {
            return IsBuilt && AtelierShift.LacksIngredients(_ledger, _shiftIngredientIds, crate, day);
        }

        /// <summary>
        /// 일꾼의 몫: 그날의 하루치를 한다 (칸마다 다 된 것을 상자로 꺼내고 바로 상자의 재료를 넣는다). 상자로 꺼내 온 수를 돌려준다.
        /// 손으로만 쓰는 설비 (숙성 선반) 는 건드리지 않는다. 공방이 없으면 0 이고 그대로다. 사건도 연출도 내지 않는다 (자는 사이의 일이다).
        /// </summary>
        public int RunShift(WorkRoster crate, int day)
        {
            if (!IsBuilt)
            {
                return 0;
            }

            // 칸의 점은 뒤따르는 ClockChanged 가 새 날짜로 다시 그린다 (OnClockChanged).
            return AtelierShift.Run(_ledger, _shiftIngredientIds, crate, day);
        }

        /// <summary>
        /// 공방을 한 단계 올린다 (0 단계에서는 짓는다). 그 단계의 칸이 그 자리에서 열리고, 공방의 지역에 있으면 오두막과 새 설비가 서고 (땅에서 솟는다),
        /// ExpansionLevelRaised 를 낸다 (알림이 뜬다). 끝 단계가 되면 표지판이 물러난다. 이미 끝 단계면 아무것도 바꾸지 않고 false.
        /// 값을 치르지 않고, 집들이 선물이 없고, 저장하지 않는다 (단계는 다음 저장에 실린다). 값을 치르는 길은 BuyExpansion 이다.
        /// </summary>
        public bool Expand()
        {
            return Raise(false);
        }

        /// <summary>
        /// 지금 BuyExpansion 을 부르면 살 수 있을 때 true: 목장이 되살아났고, 끝 단계가 아니고, 재화가 값에 닿는다. 표지판의 딱지가 이것을 본다.
        /// 아무것도 바꾸지 않고 할당하지 않는다.
        /// </summary>
        public bool CanBuyExpansion()
        {
            return IsOpen && _ledger.Level < _ledger.MaxLevel
                && ExpansionOffer.CanAfford(_expansion.GetAtelierPrice(_ledger.Level + 1), _economy.Coins);
        }

        /// <summary>
        /// 값을 치르고 공방을 한 단계 올린다 (0 단계에서는 짓는다). 재화 차감, 단계, 집들이 선물 (지을 때 한 번: 한 칸이 이미 익고 있다), 그림과 알림, 저장이
        /// 이 호출 안에서 끝난다. 목장이 닫혀 있거나 이미 끝 단계거나 재화가 모자라면 아무것도 바꾸지 않고 false (안내도 없다). 창이 닫혀 있어도 된다.
        /// </summary>
        public bool BuyExpansion()
        {
            if (!IsOpen || _ledger.Level >= _ledger.MaxLevel)
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재화만 줄고 공방이 그대로인 채로, 또는 그 반대로 저장될 틈이 없다.
            if (!_economy.TrySpend(_expansion.GetAtelierPrice(_ledger.Level + 1)))
            {
                return false;
            }

            Raise(true);

            // 산 그 자리에서 쓴다. 바로 뒤에 앱이 꺼져도 줄어든 재화와 선 공방이 같은 파일에 있다.
            _saves.Save();
            return true;
        }

        /// <summary>
        /// 공방의 확인 창을 다음 단계의 값과 지금 재화로 채워 띄우고 닫힐 때까지 기다린다. 첫 버튼이 눌렸으면 그 자리에서 산다 (BuyExpansion).
        /// 0 단계에서는 제목과 첫 버튼이 "짓기"고 그 뒤로는 "넓히기"다. 목장이 닫혀 있거나 이미 끝 단계면 띄우지 않고 끝난다.
        /// DayCycle 의 넓히기 흐름만 부른다 (잠근 뒤에).
        /// </summary>
        public async Awaitable ShowExpandAsync(CancellationToken cancellationToken)
        {
            if (!IsOpen || _ledger.Level >= _ledger.MaxLevel)
            {
                return;
            }

            int next = _ledger.Level + 1;
            bool isBuilding = _ledger.Level == BaseLevel;
            StringTable table = GameText.CurrentTable();
            string title = GameText.Get(table, isBuilding ? TextKeys.ExpandAtelierBuildTitle : TextKeys.ExpandAtelierTitle);
            string opens = FormatOpens(table, isBuilding, _settings.HousewarmingStation >= 0, OpensHandStation(next));
            bool isBuying = await ExpansionOffer.ShowAsync(
                _expandConfirm, title, opens, isBuilding ? TextKeys.ExpandBuild : TextKeys.ExpandConfirm,
                _expansion.GetAtelierPrice(next), _economy.Coins, string.Empty, cancellationToken);
            if (isBuying)
            {
                BuyExpansion();
            }
        }

        /// <summary>
        /// 확인 창의 본문: 지을 때는 무엇이 서는지 한 줄이고 집들이 선물이 있으면 그 아래에 한 줄이 붙는다. 넓힐 때는 무엇이 느는지 한 줄이고,
        /// 그 단계에 일꾼이 맡지 않는 설비 (숙성 선반) 가 새로 서면 손으로 올린다는 한 줄이 붙는다 (S18).
        /// 창을 띄울 때만 부른다 (문자열을 만든다). table 이 null 이면 ArgumentNullException.
        /// </summary>
        public static string FormatOpens(StringTable table, bool isBuilding, bool hasGift, bool opensHandStation)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (!isBuilding)
            {
                string more = GameText.Get(table, TextKeys.ExpandAtelierOpens);
                return opensHandStation ? more + "\n" + GameText.Get(table, TextKeys.ExpandAtelierByHand) : more;
            }

            string opens = GameText.Get(table, TextKeys.ExpandAtelierBuildOpens);
            return hasGift ? opens + "\n" + GameText.Get(table, TextKeys.ExpandAtelierGift) : opens;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(AtelierSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채 (0 단계) 로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 빈 섹션이나 음수 단계면 코덱이 던진다. 기록 하나가 잘못된 것은 던지지 않고 그 기록만 버린다.
            AtelierSaveData data = JsonUtility.FromJson<AtelierSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            AtelierLedger restored = CreateLedger();
            int dropped = AtelierSaveCodec.Restore(data, restored);
            _ledger = restored;
            _hasPulledReadyDays = false;

            // 끝 단계를 넘는 값은 잘라 읽는다 (수치를 줄인 빌드에서는 정상 저장도 넘는다).
            if (restored.Level != data.Level)
            {
                CatLog.Warn(
                    "[Atelier] LevelAdjusted: 저장된 공방의 단계를 고쳐 읽었다: " + data.Level.ToString(CultureInfo.InvariantCulture)
                    + " -> " + restored.Level.ToString(CultureInfo.InvariantCulture),
                    this);
            }

            // 설비나 가공품이 줄면 정상 저장도 남는다. 값이 잘못된 기록도 그것만 버린다 (던지면 지은 단계와 나머지 칸까지 잃는다).
            if (dropped > 0)
            {
                CatLog.Warn(
                    "[Atelier] RestoreAdjusted: 저장된 공방의 칸에서 쓸 수 없는 기록을 버렸다: " + dropped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 설비의 규칙과 끝 단계를 에셋에 묻는 빈 장부 (0 단계). 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
        private AtelierLedger CreateLedger()
        {
            int maxLevel = _expansion.AtelierLevelCount;
            var stations = new AtelierStation[_settings.StationCount];
            for (int i = 0; i < stations.Length; i++)
            {
                StationDefinition definition = _settings.GetStation(i);
                var slotCounts = new int[maxLevel];
                for (int level = 1; level <= maxLevel; level++)
                {
                    slotCounts[level - 1] = definition.GetSlotCount(level);
                }

                stations[i] = new AtelierStation(definition.Id, definition.Product.Id, definition.Nights, slotCounts);
            }

            return new AtelierLedger(stations, maxLevel);
        }

        // 일꾼이 맡는 설비의 재료 id. 손으로만 쓰는 설비의 자리는 null 이다.
        private string[] CreateShiftIngredientIds()
        {
            var ids = new string[_settings.StationCount];
            for (int i = 0; i < ids.Length; i++)
            {
                StationDefinition definition = _settings.GetStation(i);
                ids[i] = definition.WorkerLoads ? definition.Ingredient.Id : null;
            }

            return ids;
        }

        private bool IsStation(int station)
        {
            return station >= 0 && station < _ledger.StationCount;
        }

        // 그 단계에서 처음 서는 설비 가운데 일꾼이 맡지 않는 것 (손으로만 쓰는 것) 이 있는가.
        private bool OpensHandStation(int level)
        {
            for (int i = 0; i < _settings.StationCount; i++)
            {
                StationDefinition definition = _settings.GetStation(i);
                if (!definition.WorkerLoads && definition.GetSlotCount(level) > 0 && definition.GetSlotCount(level - 1) == 0)
                {
                    return true;
                }
            }

            return false;
        }

        // 단계를 하나 올리고 그 자리에서 그림, 연출, 표지판, 알림까지 끝낸다. withGift 면 지을 때 (0 → 1) 집들이 선물을 넣는다.
        private bool Raise(bool withGift)
        {
            int before = _ledger.Level;
            if (!_ledger.Expand())
            {
                return false;
            }

            // 집들이 선물: 지은 날 한 칸이 이미 익고 있어 다음 아침에 꺼내기부터 배운다. 재료를 치르지 않는다.
            int gift = _settings.HousewarmingStation;
            if (withGift && before == BaseLevel && IsStation(gift))
            {
                _ledger.Load(gift, _day);
            }

            bool retires = _sign != null && _sign.isActiveAndEnabled && _ledger.Level >= _ledger.MaxLevel;
            if (retires && _cues != null)
            {
                _cues.Retire(_sign.Picture, _sign.Badge);
            }

            Paint();
            ShowRaised(before, retires);
            _bus.Publish(new ExpansionLevelRaised(ExpansionKind.Atelier, _ledger.Level));
            return true;
        }

        // 방금 선 것들이 차례로 땅에서 솟고, 고양이가 오두막 쪽을 보고 기뻐한다. 오두막이 먼저고 (단계마다 그림이 달라 다시 솟는다) 새로 생긴 설비가 뒤따른다.
        // 그림만의 일이다: 설비는 Paint 가 이미 제 자리에 놓았고 바로 쓸 수 있다. 공방의 지역이 보이지 않으면 (다른 지역에서 올렸다) 아무 일도 없다.
        // 표지판이 물러나는 자리에 서는 설비가 판과 겹치지 않게, 표지판이 물러날 때는 설비가 그만큼 늦게 솟는다.
        private void ShowRaised(int before, bool signRetires)
        {
            if (_cues == null || !IsShown())
            {
                return;
            }

            if (_hut != null && _hut.sprite != null)
            {
                Vector3 size = _hut.sprite.bounds.size;
                _cues.Raise(_hut.transform, size.x, size.y - RaiseSparkDrop, 0f);
                _cues.Celebrate(_hut.transform.position);
            }

            float delay = signRetires ? _expansion.SignExitSeconds : _expansion.RaiseStagger;
            int count = Mathf.Min(_ledger.StationCount, _stations.Length);
            for (int i = 0; i < count; i++)
            {
                StationProp prop = _stations[i];
                if (prop == null || _ledger.GetCapacity(i) == 0 || _ledger.GetStation(i).GetSlotCount(before) > 0)
                {
                    continue;
                }

                Vector3 size = prop.Picture.sprite.bounds.size;
                _cues.Raise(prop.PictureRoot, size.x, size.y, delay);
                delay += _expansion.RaiseStagger;
            }
        }

        // 가방에서 그 아이템이 든 칸: 고른 칸이 그것이면 그 칸, 아니면 앞에서부터 처음 든 칸. 없으면 -1.
        private int FindInBag(string itemId)
        {
            int selected = _inventory.SelectedIndex;
            if (selected >= 0 && selected < _inventory.SlotCount && _inventory.GetCount(selected) > 0
                && string.Equals(_inventory.GetItemId(selected), itemId, StringComparison.Ordinal))
            {
                return selected;
            }

            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetCount(i) > 0 && string.Equals(_inventory.GetItemId(i), itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        // 손으로 넣거나 꺼낸 순간: 설비가 눌렸다 펴지고 그 위에서 반짝임 하나가 뜬다.
        private void ShowUsed(int station)
        {
            StationProp prop = PropOf(station);
            if (prop == null)
            {
                return;
            }

            prop.Bump();
            if (_cues != null)
            {
                _cues.Sparkle(prop.transform.position + Vector3.up * TopOf(prop.Picture), 0f);
            }
        }

        // 그 설비의 월드의 모습. 씬에 없으면 null.
        private StationProp PropOf(int station)
        {
            return station >= 0 && station < _stations.Length ? _stations[station] : null;
        }

        // 그 설비가 선 자리 (발). 씬에 없으면 원점.
        private Vector3 PositionOf(int station)
        {
            StationProp prop = PropOf(station);
            return prop != null ? prop.transform.position : Vector3.zero;
        }

        // 발이 피벗인 그림의 발에서 꼭대기까지의 높이 (월드 단위). 그림이 없으면 0.
        private static float TopOf(SpriteRenderer picture)
        {
            return picture != null && picture.sprite != null ? picture.sprite.bounds.max.y : 0f;
        }

        // 공방이 보이는 때: 목장이 되살아났고 지금 지역이 공방의 지역이다.
        private bool IsShown()
        {
            if (!IsOpen || _world == null)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            return region != null && string.Equals(region.Id, _settings.RegionId, StringComparison.Ordinal);
        }

        // 공방의 설비에 손이 닿는 때: 공방이 보이고 지역이 바뀌는 중이 아니다.
        private bool InAtelier()
        {
            return IsShown() && !_world.IsTransitioning;
        }

        // 씬이 내려갈 때는 오브젝트가 먼저 파괴됐을 수 있어서 null 을 본다.
        private void HideAll()
        {
            if (_hut != null)
            {
                _hut.gameObject.SetActive(false);
            }

            for (int i = 0; i < _stations.Length; i++)
            {
                if (_stations[i] != null)
                {
                    _stations[i].Hide();
                }
            }

            if (_sign != null)
            {
                _sign.Hide();
            }
        }

        // 지금 지역에 공방의 모습을 입힌다: 표지판, 오두막 (선 칸들을 막는다), 그 단계에 있는 설비 (제 칸을 막는다) 와 칸의 점.
        // 공방의 지역이 아니거나 목장이 닫혀 있으면 전부 끈다. 지역에 들어온 때, 단계가 오른 때, 날짜가 바뀐 때에만 부른다.
        // 표지판을 먼저 놓는다: 끝 단계에서 표지판이 물러난 칸에 설비가 서면 그 칸은 설비가 다시 막는다.
        private void Paint()
        {
            if (!IsShown())
            {
                HideAll();
                return;
            }

            Region region = _world.CurrentRegion;
            PlaceSign(region);
            PlaceHut(region);
            int count = Mathf.Min(_ledger.StationCount, _stations.Length);
            for (int i = 0; i < count; i++)
            {
                StationProp prop = _stations[i];
                if (prop == null)
                {
                    continue;
                }

                if (_ledger.GetCapacity(i) == 0)
                {
                    prop.Hide();
                    continue;
                }

                // 설비의 발은 칸의 가운데보다 조금 아래다 (칸의 점이 길을 덮지 않게). 그 자리도 같은 칸 안이라 동작은 그 칸으로 찾는다.
                Vector2Int cell = _settings.GetStationCell(i);
                region.SetDecorTile(cell, null, true);
                prop.Show(region.CellToWorld(cell) + Vector3.down * _settings.StationDrop, _settings.GetStation(i).Sprite);
                PaintStation(i);
            }
        }

        // 그 설비의 칸의 점만 다시 그린다 (넣었거나 꺼냈다). 꺼져 있으면 아무 일도 없다.
        private void PaintStation(int station)
        {
            StationProp prop = PropOf(station);
            if (prop == null || !prop.gameObject.activeSelf)
            {
                return;
            }

            int ready = _ledger.CountReady(station, _day);
            int busy = CollectNightsLeft(station);
            prop.Paint(_ledger.GetCapacity(station), ready, busy, _ledger.GetStation(station).Nights, _nightsLeft);
        }

        // 그 설비의 익는 칸마다 남은 밤의 수를 _nightsLeft 의 앞에서부터 적고 (넣은 순서: 먼저 넣은 것이 왼쪽) 익는 칸의 수를 돌려준다.
        // 적는 자리보다 많은 칸은 세기만 한다 (점도 그만큼만 있다). 할당이 없다.
        private int CollectNightsLeft(int station)
        {
            int busy = 0;
            for (int slot = 0; slot < _ledger.SlotCount; slot++)
            {
                if (_ledger.GetSlotStation(slot) != station)
                {
                    continue;
                }

                int left = _ledger.GetSlotReadyDay(slot) - _day;
                if (left <= 0)
                {
                    continue;
                }

                if (busy < _nightsLeft.Length)
                {
                    _nightsLeft[busy] = left;
                }

                busy++;
            }

            return busy;
        }

        // 오두막은 지은 뒤로 늘 서 있고 선 칸들을 막는다. 단계마다 그림이 다르다. 발 (앞 벽의 가운데) 이 그 칸의 가운데에 온다.
        private void PlaceHut(Region region)
        {
            if (_hut == null)
            {
                return;
            }

            Sprite sprite = _settings.GetHutSprite(_ledger.Level);
            if (sprite == null)
            {
                _hut.gameObject.SetActive(false);
                return;
            }

            for (int i = 0; i < _settings.HutBlockedCellCount; i++)
            {
                region.SetDecorTile(_settings.GetHutBlockedCell(i), null, true);
            }

            _hut.sprite = sprite;
            _hut.transform.position = region.CellToWorld(_settings.HutCell);
            _hut.gameObject.SetActive(true);
        }

        // 표지판은 올릴 단계가 남은 동안 그 칸에 서고, 서 있는 동안 그 칸은 지나갈 수 없다. 끝 단계에서 사라지고 칸은 지형대로 돌아간다.
        private void PlaceSign(Region region)
        {
            if (_sign == null)
            {
                return;
            }

            Vector2Int cell = _expansion.AtelierSignCell;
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

        // 새 지역 인스턴스는 언제나 닫힌 프리팹에서 뜬다. 걸어서 들어올 때 이 이벤트는 지역 전환 도중에 온다. 전환 여부를 보지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            if (!IsShown())
            {
                HideAll();
                return;
            }

            // 방문자는 지역 인스턴스가 파괴되면 잊힌다. 새 인스턴스마다 다시 알린다 (꺼진 오브젝트도 알린다. 켜져 있는 동안만 찾아진다).
            Region region = _world.CurrentRegion;
            for (int i = 0; i < _stations.Length; i++)
            {
                if (_stations[i] != null)
                {
                    region.AddVisitor(_stations[i]);
                }
            }

            Paint();
        }

        // 분마다 온다 (할당 없음). 처음 듣는 것은 DayCycle.Start 가 복원된 날짜로 낸 것이다: 씬의 모든 복원이 끝난 뒤고 첫 날 넘김보다 앞이다.
        // 복원은 시계의 주인을 읽지 않으므로 오늘이 며칠인지는 여기서 처음 안다. 그때 한 번, 오늘 넣은 것보다 늦게 되는 기록을 당긴다.
        // 날짜가 바뀌었거나 처음 들었으면 장부는 그대로 두고 그림만 다시 그린다 (익던 칸의 점이 다 됨이 된다).
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day && _hasPulledReadyDays)
            {
                return;
            }

            _day = message.Day;
            if (!_hasPulledReadyDays)
            {
                _hasPulledReadyDays = true;
                int pulled = _ledger.PullReadyDays(_day);
                if (pulled > 0)
                {
                    CatLog.Warn(
                        "[Atelier] ReadyDayPulled: 오늘 넣은 것보다 늦게 되는 칸을 당겨 읽었다: " + pulled.ToString(CultureInfo.InvariantCulture), this);
                }
            }

            Paint();
        }
    }
}
