using System;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// Game 씬의 사건을 소리로 바꾼다. 어떤 순간에 무엇이 나는지의 표가 이 파일이다 (M10e §2.5). 목소리의 표는 EventVoices 다. 겹침과 틈은 SoundBoard 가 맡는다.
    /// 동작 버튼을 눌렀는데 할 것이 없어 안내만 뜨는 일도 부드러운 거절로 답한다 (M10e S10b): 눌린 것은 알아야 한다.
    /// 여기 없는 사건은 일부러 조용하다 (§2.7): 시각과 날씨, 대상 꺾쇠, 일반 안내, ItemAdded·ItemSpent·CoinsChanged·FedChanged 그 자체.
    /// </summary>
    [RequireComponent(typeof(SoundBoard))]
    public sealed class EventSounds : MonoBehaviour
    {
        private const int FirstRank = 1;

        [SerializeField] private SeasonSettings _seasons;

        private SoundBoard _board;
        private EventBus _bus;
        private int _selectedIndex;
        private bool _hasSelection;
        private bool _hasRegion;
        private bool _isIndoor;
        private bool _isTraveling;

        // 하루가 끝나고 아침이 보이기까지. 그 사이의 지역 바뀜은 문이 아니다.
        // 아침을 알리지 못하고 끝난 밤 (흐름이 예외로 끝났다) 에도 조작이 풀리면 내린다: 아니면 다음 아침까지 문도 고르는 소리도 종도 없다
        private bool _isDayTurning;

        // 아침 징글이 끝나는 실제 시각. 그 전에 온 축제 전날의 종은 기다린다
        private double _morningEnd;
        private bool _hasChime;

        private void Awake()
        {
            _board = GetComponent<SoundBoard>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<FieldWorked>(OnFieldWorked);
            _bus.Subscribe<StationUsed>(OnStationUsed);
            _bus.Subscribe<ForagePicked>(OnForagePicked);
            _bus.Subscribe<FishingCast>(OnFishingCast);
            _bus.Subscribe<FishBiting>(OnFishBiting);
            _bus.Subscribe<FishingReeled>(OnFishingReeled);
            _bus.Subscribe<FishCaught>(OnFishCaught);
            _bus.Subscribe<FishEscaped>(OnFishEscaped);
            _bus.Subscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Subscribe<AnimalProductCollected>(OnAnimalProductCollected);
            _bus.Subscribe<PetPatted>(OnPetPatted);
            _bus.Subscribe<PetNotice>(OnPetNotice);
            _bus.Subscribe<GiftReacted>(OnGiftReacted);
            _bus.Subscribe<FriendshipLevelRaised>(OnFriendshipLevelRaised);
            _bus.Subscribe<DishEaten>(OnDishEaten);
            _bus.Subscribe<DishCooked>(OnDishCooked);
            _bus.Subscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Subscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Subscribe<ShopBought>(OnShopBought);
            _bus.Subscribe<DecorMoved>(OnDecorMoved);
            _bus.Subscribe<HomeExpanded>(OnHomeExpanded);
            _bus.Subscribe<ProduceShipped>(OnProduceShipped);
            _bus.Subscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Subscribe<WorkerHired>(OnWorkerHired);
            _bus.Subscribe<WorkCrateTaken>(OnWorkCrateTaken);
            _bus.Subscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
            _bus.Subscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Subscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Subscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Subscribe<FestivalJudged>(OnFestivalJudged);
            _bus.Subscribe<InventoryFull>(OnInventoryFull);
            _bus.Subscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Subscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Subscribe<StationBusy>(OnStationBusy);
            _bus.Subscribe<PlacementBlocked>(OnPlacementBlocked);
            _bus.Subscribe<EatConfirmNeeded>(OnEatConfirmNeeded);
            _bus.Subscribe<ShipConfirmChanged>(OnShipConfirmChanged);
            _bus.Subscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Subscribe<MapRegionPicked>(OnMapRegionPicked);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<SleepStarted>(OnSleepStarted);
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<DaySummaryShown>(OnDaySummaryShown);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        private void Update()
        {
            ChimeWhenMorningEnds();
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<FieldWorked>(OnFieldWorked);
            _bus.Unsubscribe<StationUsed>(OnStationUsed);
            _bus.Unsubscribe<ForagePicked>(OnForagePicked);
            _bus.Unsubscribe<FishingCast>(OnFishingCast);
            _bus.Unsubscribe<FishBiting>(OnFishBiting);
            _bus.Unsubscribe<FishingReeled>(OnFishingReeled);
            _bus.Unsubscribe<FishCaught>(OnFishCaught);
            _bus.Unsubscribe<FishEscaped>(OnFishEscaped);
            _bus.Unsubscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Unsubscribe<AnimalProductCollected>(OnAnimalProductCollected);
            _bus.Unsubscribe<PetPatted>(OnPetPatted);
            _bus.Unsubscribe<PetNotice>(OnPetNotice);
            _bus.Unsubscribe<GiftReacted>(OnGiftReacted);
            _bus.Unsubscribe<FriendshipLevelRaised>(OnFriendshipLevelRaised);
            _bus.Unsubscribe<DishEaten>(OnDishEaten);
            _bus.Unsubscribe<DishCooked>(OnDishCooked);
            _bus.Unsubscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Unsubscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Unsubscribe<ShopBought>(OnShopBought);
            _bus.Unsubscribe<DecorMoved>(OnDecorMoved);
            _bus.Unsubscribe<HomeExpanded>(OnHomeExpanded);
            _bus.Unsubscribe<ProduceShipped>(OnProduceShipped);
            _bus.Unsubscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Unsubscribe<WorkerHired>(OnWorkerHired);
            _bus.Unsubscribe<WorkCrateTaken>(OnWorkCrateTaken);
            _bus.Unsubscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
            _bus.Unsubscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Unsubscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Unsubscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Unsubscribe<FestivalJudged>(OnFestivalJudged);
            _bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            _bus.Unsubscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Unsubscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Unsubscribe<StationBusy>(OnStationBusy);
            _bus.Unsubscribe<PlacementBlocked>(OnPlacementBlocked);
            _bus.Unsubscribe<EatConfirmNeeded>(OnEatConfirmNeeded);
            _bus.Unsubscribe<ShipConfirmChanged>(OnShipConfirmChanged);
            _bus.Unsubscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Unsubscribe<MapRegionPicked>(OnMapRegionPicked);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<SleepStarted>(OnSleepStarted);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<DaySummaryShown>(OnDaySummaryShown);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        private void OnFieldWorked(FieldWorked message)
        {
            switch (message.Kind)
            {
                case ActionKind.Till:
                    _board.Request(SoundId.FarmTill);
                    break;
                case ActionKind.Plant:
                    _board.Request(SoundId.FarmPlant);
                    break;
                case ActionKind.Water:
                    _board.Request(SoundId.FarmWater);
                    break;
                case ActionKind.Harvest:
                    _board.Request(SoundId.FarmHarvest);
                    break;
            }
        }

        private void OnStationUsed(StationUsed message)
        {
            _board.Request(message.Kind == ActionKind.Load ? SoundId.AtelierLoad : SoundId.AtelierCollect);
        }

        private void OnForagePicked(ForagePicked message)
        {
            _board.Request(SoundId.ForagePick);
        }

        private void OnFishingCast(FishingCast message)
        {
            _board.Request(SoundId.FishCast);
        }

        private void OnFishBiting(FishBiting message)
        {
            _board.Request(SoundId.FishBite);
        }

        private void OnFishingReeled(FishingReeled message)
        {
            _board.Request(SoundId.FishReel);
        }

        private void OnFishCaught(FishCaught message)
        {
            _board.Request(SoundId.FishCatch);
        }

        private void OnFishEscaped(FishEscaped message)
        {
            _board.Request(SoundId.FishEscape);
        }

        private void OnAnimalTouched(AnimalTouched message)
        {
            // 하트가 뜨거나 동물이 기뻐하는 손길에만. 오늘 이미 만진 동물은 목소리만 낸다 (EventVoices)
            if (message.IsTendedNow || message.IsFirstTouch)
            {
                _board.Request(SoundId.HeartPop);
            }
        }

        private void OnAnimalProductCollected(AnimalProductCollected message)
        {
            if (_board.Audio.TryGetProductSound(message.ItemId, out SoundId sound))
            {
                _board.Request(sound);
            }
        }

        private void OnPetPatted(PetPatted message)
        {
            _board.Request(SoundId.PetPat);
        }

        private void OnPetNotice(PetNotice message)
        {
            // 조름, 삐침, 안 먹음, 배부름, 따라옴, 집에 있음은 펫의 목소리만 난다 (EventVoices)
            switch (message.Kind)
            {
                case PetNoticeKind.Liked:
                case PetNoticeKind.Fed:
                    _board.Request(SoundId.HeartPop);
                    break;
                case PetNoticeKind.Befriended:
                case PetNoticeKind.BefriendedHome:
                    _board.Request(SoundId.JingleFriend);
                    break;
            }
        }

        private void OnGiftReacted(GiftReacted message)
        {
            // 나머지 취향은 주민의 목소리만 난다 (EventVoices)
            if (message.Taste == GiftTaste.Loved)
            {
                _board.Request(SoundId.GiftLoved);
            }
        }

        private void OnFriendshipLevelRaised(FriendshipLevelRaised message)
        {
            _board.Request(SoundId.JingleFriend);
        }

        private void OnDishEaten(DishEaten message)
        {
            _board.Request(SoundId.EatMunch);
        }

        private void OnDishCooked(DishCooked message)
        {
            _board.Request(SoundId.CookDone);
        }

        private void OnFurnitureCrafted(FurnitureCrafted message)
        {
            _board.Request(SoundId.CraftDone);
        }

        private void OnFurnitureBought(FurnitureBought message)
        {
            _board.Request(SoundId.ShopCoin);
        }

        private void OnShopBought(ShopBought message)
        {
            _board.Request(SoundId.ShopCoin);
        }

        private void OnDecorMoved(DecorMoved message)
        {
            _board.Request(message.IsPlaced ? SoundId.DecorPlace : SoundId.DecorTake);
        }

        private void OnHomeExpanded(HomeExpanded message)
        {
            _board.Request(SoundId.JingleBig);
        }

        private void OnProduceShipped(ProduceShipped message)
        {
            // 0 이면 옮길 것이 없었다
            _board.Request(message.Count > 0 ? SoundId.ShipDrop : SoundId.UiSoftNo);
        }

        private void OnQuestDelivered(QuestDelivered message)
        {
            if (message.IsCompleted)
            {
                _board.Request(SoundId.JingleBig);
            }
            else
            {
                // 둘 다 0 이면 건넬 것이 없었다
                _board.Request(message.ItemCount > 0 || message.Coins > 0 ? SoundId.QuestDeliver : SoundId.UiSoftNo);
            }
        }

        private void OnWorkerHired(WorkerHired message)
        {
            _board.Request(SoundId.WorkHire);
        }

        private void OnWorkCrateTaken(WorkCrateTaken message)
        {
            _board.Request(SoundId.WorkCrate);
        }

        private void OnExpansionLevelRaised(ExpansionLevelRaised message)
        {
            _board.Request(SoundId.JingleBig);
        }

        private void OnAlmanacItemDiscovered(AlmanacItemDiscovered message)
        {
            _board.Request(SoundId.AlmanacNew);
        }

        private void OnAlmanacRewardClaimed(AlmanacRewardClaimed message)
        {
            _board.Request(SoundId.JingleBig);
        }

        private void OnFestivalNotice(FestivalNotice message)
        {
            switch (message.Kind)
            {
                case FestivalNoticeKind.Eve:
                    _hasChime = true;
                    ChimeWhenMorningEnds();
                    break;
                case FestivalNoticeKind.Bought:
                    _board.Request(SoundId.ShopCoin);
                    break;
                case FestivalNoticeKind.NoTickets:
                case FestivalNoticeKind.Next:
                case FestivalNoticeKind.OpensAt:
                case FestivalNoticeKind.Over:
                    _board.Request(SoundId.UiSoftNo);
                    break;
            }
        }

        // 전날의 안내는 아침의 첫 분에 온다. 종이 아침 징글과 섞이지 않게 그 끝에 이어 낸다
        private void ChimeWhenMorningEnds()
        {
            if (!_hasChime || _isDayTurning || Time.realtimeSinceStartupAsDouble < _morningEnd)
            {
                return;
            }

            _hasChime = false;
            _board.Request(SoundId.FestivalChime);
        }

        private void OnFestivalJudged(FestivalJudged message)
        {
            _board.Request(message.Rank == FirstRank ? SoundId.JingleFestival : SoundId.JingleFestivalThanks);
        }

        private void OnInventoryFull(InventoryFull message)
        {
            _board.Request(SoundId.UiSoftNo);
        }

        private void OnSeedOutOfSeason(SeedOutOfSeason message)
        {
            _board.Request(SoundId.UiSoftNo);
        }

        private void OnStationIngredientMissing(StationIngredientMissing message)
        {
            _board.Request(SoundId.UiSoftNo);
        }

        private void OnStationBusy(StationBusy message)
        {
            _board.Request(SoundId.UiSoftNo);
        }

        private void OnPlacementBlocked(PlacementBlocked message)
        {
            _board.Request(SoundId.UiSoftNo);
        }

        // 귀한 요리라 한 번 더 묻는다. 거절이 아니라 받아들인 첫 누름이다
        private void OnEatConfirmNeeded(EatConfirmNeeded message)
        {
            _board.RequestTap();
        }

        // 상자가 팔지 묻는다. 먹기의 물음과 같은 소리다. 물음이 풀릴 때는 소리가 없다
        private void OnShipConfirmChanged(ShipConfirmChanged message)
        {
            if (message.IsAsked)
            {
                _board.RequestTap();
            }
        }

        private void OnHotbarSelectionChanged(HotbarSelectionChanged message)
        {
            // 가방을 불러올 때도, 칸의 내용만 바뀔 때도 온다. 고른 칸이 바뀐 때만 소리를 낸다
            bool isMoved = _hasSelection && message.SelectedIndex != _selectedIndex;
            _hasSelection = true;
            _selectedIndex = message.SelectedIndex;

            // 날이 넘어가는 동안의 바뀜은 손이 고른 것이 아니다 (첫 아침의 선물을 골라 둔다). 검은 막 뒤에서 고르는 소리를 내지 않는다
            if (isMoved && !_isDayTurning)
            {
                _board.Request(SoundId.UiSelect);
            }
        }

        private void OnMapRegionPicked(MapRegionPicked message)
        {
            _isTraveling = true;
            _board.Request(SoundId.MapTravel);
        }

        private void OnRegionEntered(RegionEntered message)
        {
            // 문은 걸어서 드나들 때만 연다: 씬의 첫 지역, 지도로 건너간 곳, 잠과 그동안이 옮겨 놓은 침대 옆은 조용하다
            bool isThroughDoor = _hasRegion && !_isTraveling && !_isDayTurning && message.IsIndoor != _isIndoor;
            _hasRegion = true;
            _isTraveling = false;
            _isIndoor = message.IsIndoor;
            if (isThroughDoor)
            {
                _board.Request(message.IsIndoor ? SoundId.DoorOpen : SoundId.DoorClose);
            }
        }

        private void OnSleepStarted(SleepStarted message)
        {
            _board.Request(SoundId.JingleSleep);
        }

        private void OnDayEnded(DayEnded message)
        {
            _isDayTurning = true;
            _hasChime = false;
        }

        private void OnDaySummaryShown(DaySummaryShown message)
        {
            // 자리를 비운 날들은 소리를 내지 않는다. 돌아와 받을 것이 있을 때 하나, 창이 닫힌 뒤의 아침 하나만 난다.
            // 밤마다 일꾼이 가져온 것까지 울리면 일꾼을 둔 뒤로 조용한 밤이 없어진다
            DaySummary summary = message.Summary;
            if (summary.CoinsEarned > 0 || (summary.IsAway && summary.ItemsBrought > 0))
            {
                _board.Request(SoundId.JingleSummary);
            }
        }

        // 날을 넘기는 흐름은 조작을 잠근 채로 돌고, 끝나면 조작을 푼 바로 다음에 아침을 알린다 (DayCycle.RunFlow 의 끝. 그 사이에 프레임이 없고 문·고른 칸·종에 닿는 알림도 없다).
        // 그래서 평소의 밤에는 여기서 내리나 아침에 내리나 같고, 정산까지 가지 못한 밤에는 여기가 내리는 한 곳이다.
        // 정산이 떠 있는 사이 넘길 날이 또 쌓인 때만 다르다: 아침을 내지 않고 다음 Advance 의 DayEnded 가 다시 올린다. 그 사이에 지나는 문도 종도 없다.
        // 밤사이의 지역 바뀜과 고른 칸의 바뀜은 잠긴 동안에 오므로 여전히 조용하다
        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            if (!message.IsLocked)
            {
                _isDayTurning = false;
            }
        }

        private void OnDayShown(DayShown message)
        {
            _isDayTurning = false;
            if (_board.Audio.IsMorning(message))
            {
                SoundId morning = MorningOf(_seasons.GetSeason(message.Day));
                _morningEnd = Time.realtimeSinceStartupAsDouble + _board.Audio.Get(morning).GetCue(0).GetClip(0).length;
                _board.Request(morning);
            }
        }

        /// <summary>그 계절의 아침 징글.</summary>
        internal static SoundId MorningOf(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return SoundId.JingleMorningSpring;
                case Season.Summer:
                    return SoundId.JingleMorningSummer;
                case Season.Autumn:
                    return SoundId.JingleMorningAutumn;
                case Season.Winter:
                    return SoundId.JingleMorningWinter;
                default:
                    throw new ArgumentOutOfRangeException(nameof(season), season, "아침 징글이 없는 계절이다");
            }
        }
    }
}
