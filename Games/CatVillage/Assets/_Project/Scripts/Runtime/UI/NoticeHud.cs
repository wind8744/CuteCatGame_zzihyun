using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 핫바 위에 잠깐 뜨는 안내. 가방이 가득 차 넣지 못했을 때(수확, 구매), 출하했을 때, 지금 계절에 심을 수 없는 씨앗을 썼을 때, 물고기를 잡았거나 놓쳤을 때, 요리를 만들었을 때, 먹었을 때, 비싼 요리를 먹기 전에 한 번 더 물을 때, 일을 맡겼을 때, 받는 상자의 것을 가방에 넣었을 때, 길이 막혀 가구를 놓지 못했을 때, 가구를 샀거나 만들었을 때, 애완동물에게 먹이를 주거나 골랐을 때, 도감의 새 항목을 처음 얻었을 때, 도감의 기념 가구를 받았을 때, 축제 부스가 닫혀 있거나 축제 가게에서 샀거나 표가 모자랄 때, 축제의 전날에 글자를 보이고, 실제 시간으로 잰 뒤 숨긴다.
    /// 이 컴포넌트는 늘 켜져 버스를 듣고, 글자가 든 판만 켰다 끈다.
    /// 새 항목의 안내와 축제의 전날 안내만은 온 자리에서 띄우지 않는다. 기다리게 두었다가 판이 비었을 때 띄운다 (떠 있는 안내를 덮지 않는다).
    /// </summary>
    public sealed class NoticeHud : MonoBehaviour
    {
        private const string BagFullText = "Bag is full";
        private const string NothingToShipText = "Nothing to ship";
        private const string ShippedPrefix = "Shipped ";
        private const string OutOfSeasonText = "Out of season";
        private const string FishCaughtText = "Caught a fish!";
        private const string FishEscapedText = "It got away";
        private const string DeliveredText = "Delivered!";
        private const string NothingToDeliverText = "Nothing to deliver";
        private const string QuestCompletedText = "Barn restored!";
        private const string CookedText = "Cooked!";
        private const string EatenText = "Yum! Speed up";
        private const string AlreadyFedText = "Already ate today";
        private const string EatConfirmText = "Tap again to eat";
        private const string WorkerHiredText = "Starts tomorrow";
        private const string CrateTakenPrefix = "Got ";
        private const string CantPlaceText = "Can't place here";
        private const string BoughtText = "Bought!";
        private const string CraftedText = "Crafted!";
        private const string ExpandConfirmText = "Tap again to expand";
        private const string HomeExpandedText = "Home expanded!";
        private const string PetHungryText = "It looks hungry";
        private const string PetLikedPrefix = "It likes that! ";
        private const string PetBefriendedText = "New friend!";
        private const string PetBefriendedHomeText = "New friend! At home";
        private const string PetFedPrefix = "Nom! Hearts ";
        private const string PetAlreadyFedText = "Already fed today";
        private const string PetNotFoodText = "It won't eat that";
        private const string PetSulkingText = "Sulking. Feed it";
        private const string PetFollowsText = "Follows you now";
        private const string PetStaysText = "Stays home now";
        private const string PetHeartsPrefix = "Hearts ";
        private const string PetCountSeparator = "/";
        private const string NewEntryPrefix = "New: ";
        private const string NewEntryMoreSeparator = " +";
        private const string KeepsakeText = "Got a keepsake!";
        private const string FestivalNextPrefix = "Next fair: ";
        private const string FestivalOpensPrefix = "Opens at ";
        private const string FestivalOverText = "Fair is over";
        private const string FestivalNoTicketsText = "Not enough tickets";
        private const string FestivalEveSuffix = " tomorrow";

        // Update 가 한 프레임에 흘릴 수 있는 것은 안내 시간의 이만큼까지다. 프레임이 아무리 길어도 뜬 안내가 그려지기 전에 지나가지 않는다.
        private const float MaxFrameFraction = 0.5f;

        // Advance 한 번에 내려가거나 뜰 수 있는 안내의 수 (떠 있던 것, 이어 뜬 새 항목, 그 뒤의 전날 안내).
        private const int AdvancePasses = 3;

        [SerializeField] private GameObject _plate;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private FestivalSettings _festival;

        private EventBus _bus;
        private float _remainingSeconds;

        // 기다리는 새 항목. 첫 항목의 id (없으면 null) 와 기다리는 수 (0 이면 없다). 저장하지 않는다.
        private string _pendingEntryId;
        private int _pendingEntryCount;

        // 기다리는 전날 안내의 글자 (없으면 null). 저장하지 않는다. 날이 넘어가면 버린다.
        private string _pendingEveText;

        /// <summary>안내가 떠 있으면 true.</summary>
        public bool IsVisible => _plate.activeSelf;

        /// <summary>안내의 글자.</summary>
        public string Text => _label.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<InventoryFull>(OnInventoryFull);
            _bus.Subscribe<ProduceShipped>(OnProduceShipped);
            _bus.Subscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Subscribe<FishCaught>(OnFishCaught);
            _bus.Subscribe<FishEscaped>(OnFishEscaped);
            _bus.Subscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Subscribe<DishCooked>(OnDishCooked);
            _bus.Subscribe<DishEaten>(OnDishEaten);
            _bus.Subscribe<AlreadyFed>(OnAlreadyFed);
            _bus.Subscribe<EatConfirmNeeded>(OnEatConfirmNeeded);
            _bus.Subscribe<WorkerHired>(OnWorkerHired);
            _bus.Subscribe<WorkCrateTaken>(OnWorkCrateTaken);
            _bus.Subscribe<PlacementBlocked>(OnPlacementBlocked);
            _bus.Subscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Subscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Subscribe<ExpandConfirmNeeded>(OnExpandConfirmNeeded);
            _bus.Subscribe<HomeExpanded>(OnHomeExpanded);
            _bus.Subscribe<PetNotice>(OnPetNotice);
            _bus.Subscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Subscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Subscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Subscribe<DayStarted>(OnDayStarted);
        }

        private void Update()
        {
            // 배속과 정지에 상관없이 실제 시간으로 사라진다. 긴 프레임은 잘라 흘린다 (Advance 를 직접 부르는 길은 자르지 않는다). 할당이 없다.
            Advance(Mathf.Min(Time.unscaledDeltaTime, _settings.NoticeSeconds * MaxFrameFraction));
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            _bus.Unsubscribe<ProduceShipped>(OnProduceShipped);
            _bus.Unsubscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Unsubscribe<FishCaught>(OnFishCaught);
            _bus.Unsubscribe<FishEscaped>(OnFishEscaped);
            _bus.Unsubscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Unsubscribe<DishCooked>(OnDishCooked);
            _bus.Unsubscribe<DishEaten>(OnDishEaten);
            _bus.Unsubscribe<AlreadyFed>(OnAlreadyFed);
            _bus.Unsubscribe<EatConfirmNeeded>(OnEatConfirmNeeded);
            _bus.Unsubscribe<WorkerHired>(OnWorkerHired);
            _bus.Unsubscribe<WorkCrateTaken>(OnWorkCrateTaken);
            _bus.Unsubscribe<PlacementBlocked>(OnPlacementBlocked);
            _bus.Unsubscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Unsubscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Unsubscribe<ExpandConfirmNeeded>(OnExpandConfirmNeeded);
            _bus.Unsubscribe<HomeExpanded>(OnHomeExpanded);
            _bus.Unsubscribe<PetNotice>(OnPetNotice);
            _bus.Unsubscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Unsubscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Unsubscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
        }

        /// <summary>
        /// 실제 시간을 흘린다. 떠 있는 안내의 남은 시간이 0 이하가 되면 숨긴다. 0, 음수, NaN 은 무시한다.
        /// 판이 비었고 기다리는 새 항목이나 전날 안내가 있으면 그것을 띄우고, 남은 시간은 방금 뜬 안내에 그대로 흐른다.
        /// Update 와 같은 경로이고 테스트가 시간을 넘길 때도 쓴다. 기다리는 것이 없으면 할당이 없다.
        /// </summary>
        public void Advance(float realSeconds)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다.
            if (!(realSeconds > 0f))
            {
                return;
            }

            // 많아야 세 번 돈다: 떠 있던 안내, 이어서 뜬 새 항목의 안내, 그 뒤의 전날 안내.
            for (int pass = 0; pass < AdvancePasses; pass++)
            {
                if (_remainingSeconds > 0f)
                {
                    _remainingSeconds -= realSeconds;
                    if (_remainingSeconds <= 0f)
                    {
                        // 내려간 안내가 다 쓰지 못한 시간은 이어서 뜨는 안내에 흐른다.
                        realSeconds = -_remainingSeconds;
                        _remainingSeconds = 0f;
                        _plate.SetActive(false);
                    }
                    else
                    {
                        return;
                    }
                }

                if (_pendingEntryCount > 0)
                {
                    // 새 항목이 먼저다.
                    ShowPendingEntry();
                }
                else if (_pendingEveText != null)
                {
                    string text = _pendingEveText;
                    _pendingEveText = null;
                    Show(text);
                }
                else
                {
                    return;
                }
            }
        }

        private void OnInventoryFull(InventoryFull message)
        {
            Show(BagFullText);
        }

        private void OnProduceShipped(ProduceShipped message)
        {
            // 옮긴 것이 없으면 수 대신 그 사실을 알린다. 출하 한 번마다 오는 이벤트라 글자를 여기서 만든다.
            Show(message.Count > 0
                ? ShippedPrefix + message.Count.ToString(CultureInfo.InvariantCulture)
                : NothingToShipText);
        }

        private void OnSeedOutOfSeason(SeedOutOfSeason message)
        {
            Show(OutOfSeasonText);
        }

        private void OnFishCaught(FishCaught message)
        {
            Show(FishCaughtText);
        }

        private void OnFishEscaped(FishEscaped message)
        {
            Show(FishEscapedText);
        }

        // 납품 한 번마다 온다. 아이템도 재화도 나간 것이 없으면 그 사실을 알린다.
        private void OnQuestDelivered(QuestDelivered message)
        {
            if (message.IsCompleted)
            {
                Show(QuestCompletedText);
            }
            else if (message.ItemCount + message.Coins > 0)
            {
                Show(DeliveredText);
            }
            else
            {
                Show(NothingToDeliverText);
            }
        }

        private void OnDishCooked(DishCooked message)
        {
            Show(CookedText);
        }

        private void OnDishEaten(DishEaten message)
        {
            Show(EatenText);
        }

        private void OnAlreadyFed(AlreadyFed message)
        {
            // 먹은 안내가 떠 있는 동안의 다시 탭(두 번 연달아 누른 손가락)은 그 안내를 덮지 않는다. 먹었는데 실패한 것처럼 읽히지 않게 한다.
            if (_plate.activeSelf && _label.text == EatenText)
            {
                return;
            }

            Show(AlreadyFedText);
        }

        // 확인의 둘째 탭은 이 안내와 상관없이 주인이 받는다. 먹으면 먹은 안내가 이 글자를 덮는다 (Show 는 떠 있는 글자를 가리지 않고 바꾼다).
        private void OnEatConfirmNeeded(EatConfirmNeeded message)
        {
            Show(EatConfirmText);
        }

        private void OnWorkerHired(WorkerHired message)
        {
            Show(WorkerHiredText);
        }

        // Take 한 번마다 온다 (하나도 못 옮겼으면 오지 않는다). 글자를 여기서 만든다.
        private void OnWorkCrateTaken(WorkCrateTaken message)
        {
            Show(CrateTakenPrefix + message.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void OnPlacementBlocked(PlacementBlocked message)
        {
            Show(CantPlaceText);
        }

        private void OnFurnitureBought(FurnitureBought message)
        {
            Show(BoughtText);
        }

        private void OnFurnitureCrafted(FurnitureCrafted message)
        {
            Show(CraftedText);
        }

        private void OnExpandConfirmNeeded(ExpandConfirmNeeded message)
        {
            Show(ExpandConfirmText);
        }

        private void OnHomeExpanded(HomeExpanded message)
        {
            Show(HomeExpandedText);
        }

        // 탭 한 번마다 온다. 수가 든 글자는 여기서 만든다 (프레임마다가 아니다). 모르는 종류는 아무것도 띄우지 않는다.
        private void OnPetNotice(PetNotice message)
        {
            switch (message.Kind)
            {
                case PetNoticeKind.Hungry:
                    Show(PetHungryText);
                    break;
                case PetNoticeKind.Liked:
                    Show(PetLikedPrefix + CountText(message));
                    break;
                case PetNoticeKind.Befriended:
                    Show(PetBefriendedText);
                    break;
                case PetNoticeKind.BefriendedHome:
                    Show(PetBefriendedHomeText);
                    break;
                case PetNoticeKind.Fed:
                    Show(PetFedPrefix + CountText(message));
                    break;
                case PetNoticeKind.AlreadyFed:
                    Show(PetAlreadyFedText);
                    break;
                case PetNoticeKind.NotFood:
                    Show(PetNotFoodText);
                    break;
                case PetNoticeKind.Sulking:
                    Show(PetSulkingText);
                    break;
                case PetNoticeKind.Follows:
                    Show(PetFollowsText);
                    break;
                case PetNoticeKind.Stays:
                    Show(PetStaysText);
                    break;
                case PetNoticeKind.Hearts:
                    Show(PetHeartsPrefix + CountText(message));
                    break;
            }
        }

        private void OnAlmanacRewardClaimed(AlmanacRewardClaimed message)
        {
            Show(KeepsakeText);
        }

        // 온 자리에서 띄우지 않는다. 기다리게만 두고 Advance 가 판이 비었을 때 띄운다. 빈 id 는 수에도 들지 않는다.
        private void OnAlmanacItemDiscovered(AlmanacItemDiscovered message)
        {
            if (string.IsNullOrEmpty(message.ItemId))
            {
                return;
            }

            if (_pendingEntryCount == 0)
            {
                _pendingEntryId = message.ItemId;
            }

            _pendingEntryCount++;
        }

        // 부스를 탭했을 때와 창의 버튼이 눌렸을 때, 그리고 전날에 하루 한 번 온다. 수가 든 글자는 여기서 만든다. 모르는 종류는 아무것도 띄우지 않는다.
        private void OnFestivalNotice(FestivalNotice message)
        {
            switch (message.Kind)
            {
                case FestivalNoticeKind.Next:
                    Show(FestivalNextPrefix + ClockTextFormatter.FormatDate(message.Season, message.Value));
                    break;
                case FestivalNoticeKind.OpensAt:
                    Show(FestivalOpensPrefix + ClockTextFormatter.FormatTime(message.Value));
                    break;
                case FestivalNoticeKind.Over:
                    Show(FestivalOverText);
                    break;
                case FestivalNoticeKind.Bought:
                    Show(BoughtText);
                    break;
                case FestivalNoticeKind.NoTickets:
                    Show(FestivalNoTicketsText);
                    break;
                case FestivalNoticeKind.Eve:
                    // 온 자리에서 띄우지 않는다.
                    QueueEve(message.Season);
                    break;
            }
        }

        // 날이 넘어가면 기다리던 전날 안내를 버린다. 축제의 날이나 그 뒤에 "내일" 이라고 뜨지 않는다. 이미 뜬 안내는 그대로 둔다.
        // 잠, 강제 취침, 자리를 비운 사이의 날마다 온다.
        private void OnDayStarted(DayStarted message)
        {
            _pendingEveText = null;
        }

        // 전날 안내는 떠 있는 안내를 덮지 않는다. 글자만 만들어 두고 Advance 가 판이 비었을 때 띄운다.
        // 그 계절의 축제가 설정에 없으면 아무것도 하지 않는다 (범위 밖의 계절도 같다).
        private void QueueEve(Season season)
        {
            FestivalDefinition festival = _festival.GetFestival(season);
            if (festival == null)
            {
                return;
            }

            // 하루에 한 번 만든다.
            _pendingEveText = festival.Title + FestivalEveSuffix;
        }

        // "수/상한" 의 글자.
        private static string CountText(PetNotice message)
        {
            return message.Value.ToString(CultureInfo.InvariantCulture)
                + PetCountSeparator
                + message.Max.ToString(CultureInfo.InvariantCulture);
        }

        // 기다리던 새 항목을 한 번에 띄운다: "New: 이름", 둘 이상이면 뒤에 " +나머지 수". 글자는 알림마다 한 번 만든다.
        private void ShowPendingEntry()
        {
            string text = NewEntryPrefix + AlmanacPanel.FormatName(_pendingEntryId);
            if (_pendingEntryCount > 1)
            {
                text += NewEntryMoreSeparator + (_pendingEntryCount - 1).ToString(CultureInfo.InvariantCulture);
            }

            _pendingEntryId = null;
            _pendingEntryCount = 0;
            Show(text);
        }

        // 글자 -> 판 켜기 -> 남은 시간. 떠 있는 중에 다시 오면 글자를 바꾸고 시간을 처음부터 다시 잰다.
        private void Show(string text)
        {
            _label.text = text;
            _plate.SetActive(true);
            _remainingSeconds = _settings.NoticeSeconds;
        }
    }
}
