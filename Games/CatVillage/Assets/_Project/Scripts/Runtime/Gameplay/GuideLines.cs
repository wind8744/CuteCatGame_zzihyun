using System;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 첫 만남의 한 줄 (M10f §3.4, S6): 새로운 것을 처음 만난 자리에서 한 줄만, 한 번만 말한다. 언제 말할지를 알고, 차례와 틈은 GuideLineQueue 가, 본 기록은 GuideController 의 장부가 갖는다.
    /// 줄은 두 갈래다. 일어난 일 (창이 닫혔다, 주웠다) 은 말할 수 있을 때까지 기다리고, 지금의 상태 (줄이 물에 있다, 문을 가리킨다) 는 그동안에만 말한다.
    /// 그 일을 이미 스스로 해냈으면 본 것으로 적고 말하지 않는다. 기다리는 줄은 저장하지 않는다: 앱을 끄면 다음에 만날 때 다시 기다린다.
    /// 안내 판에는 하나씩만 맡긴다 (GuideLineGiven). 읽기 전에 창이 덮으면 거뒀다가 창이 닫힌 뒤에 다시 맡긴다.
    /// GuideController 바로 뒤, 다른 주인보다 먼저 깨어나 먼저 듣는다: 창의 요청을 들은 뒤 같은 호출 안에서 조작이 잠기면 그 창이 정말 열린 것이다.
    /// </summary>
    [DefaultExecutionOrder(-49)]
    public sealed class GuideLines : MonoBehaviour
    {
        private const int NoDay = 0;

        // 방치의 한 줄은 이 날부터다. 첫날의 물 주기는 아직 하룻밤을 본 적이 없다.
        private const int SecondDay = 2;

        [SerializeField] private GuideController _guide;
        [SerializeField] private GuideSettings _settings;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private WildSettings _wild;
        [SerializeField] private WorkSettings _workSettings;
        [SerializeField] private DecorSettings _decorSettings;

        [Header("Owners it reads")]
        [SerializeField] private PlayerController _player;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private QuestController _quests;
        [SerializeField] private RanchController _ranch;
        [SerializeField] private WorkController _work;
        [SerializeField] private PetController _pets;
        [SerializeField] private AlmanacController _almanac;
        [SerializeField] private CookingController _cooking;
        [SerializeField] private DecorController _decor;
        [SerializeField] private FestivalController _festival;
        [SerializeField] private FishingController _fishing;

        private EventBus _bus;
        private GuideLineQueue _queue;

        // 종류의 번호 -> 표의 줄. 표에서 뺀 종류는 NoRow 다.
        private int[] _rows;

        // 틈을 기다리지 않는 줄들의 비트.
        private int _urgentRows;

        // 표의 줄마다, 그 일이 일어났을 때 고양이가 선 자리. 그 곁에서만 말한다.
        private Vector3[] _places;

        // 맡긴 줄이 안내 판에 떴다. 떴으면 상태가 끝나도 거두지 않는다 (읽는 중이다).
        private bool _isGivenShown;

        // 방금 요청된 창과 지금 열려 있는 창. 한 줄이 없는 창은 None 이다.
        private GuideLineKind _requestedWindow;
        private GuideLineKind _openWindow;

        private int _day = NoDay;

        // 지난번에 본 뒤로 끝난 밭일의 수와 마지막 것, 잇따라 따로 누른 수.
        private int _newWorks;
        private bool _hasWorkMoved;
        private ActionKind _workKind;
        private Vector3 _workPosition;
        private int _seenRepeats;

        // 오늘 (둘째 날부터) 물을 줬다. 밭이 다 젖은 것을 보면 내린다.
        private bool _hasWatered;
        private int _streak;
        private ActionKind _streakKind;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _queue = new GuideLineQueue(_settings.LineGapSeconds);
            _places = new Vector3[_settings.LineCount];
            _rows = new int[(int)GuideLineKind.Rearrange + 1];
            Array.Fill(_rows, GuideLineQueue.NoRow);
            for (int i = 0; i < _settings.LineCount; i++)
            {
                GuideLineKind kind = _settings.GetGuideLine(i).Kind;
                _rows[(int)kind] = i;
                _urgentRows |= IsUrgent(kind) ? GuideLineQueue.Bit(i) : 0;
            }
        }

        private void OnEnable()
        {
            _guide.JoinedLate += OnJoinedLate;
            _bus.Subscribe<GuideSwitched>(OnGuideSwitched);
            _bus.Subscribe<GuideLineShown>(OnGuideLineShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<DayStarted>(OnDayStarted);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<TalkRequested>(OnTalkRequested);
            _bus.Subscribe<BoardRequested>(OnBoardRequested);
            _bus.Subscribe<BookshelfRequested>(OnBookshelfRequested);
            _bus.Subscribe<KitchenRequested>(OnKitchenRequested);
            _bus.Subscribe<CraftTableRequested>(OnCraftTableRequested);
            _bus.Subscribe<FieldWorked>(OnFieldWorked);
            _bus.Subscribe<ForagePicked>(OnForagePicked);
            _bus.Subscribe<FishingCast>(OnFishingCast);
            _bus.Subscribe<FishBiting>(OnFishBiting);
            _bus.Subscribe<FishCaught>(OnFishCaught);
            _bus.Subscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Subscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Subscribe<DecorMoved>(OnDecorMoved);
            _bus.Subscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Subscribe<DishEaten>(OnDishEaten);
            _bus.Subscribe<PetNotice>(OnPetNotice);
            _bus.Subscribe<WorkerHired>(OnWorkerHired);
            _bus.Subscribe<FestivalJudged>(OnFestivalJudged);
            _bus.Subscribe<MapRegionPicked>(OnMapRegionPicked);
        }

        private void Update()
        {
            // 긴 프레임은 앱이 자리를 비운 것이라 세지 않는다.
            float seconds = Time.unscaledDeltaTime;
            Advance(seconds <= _settings.LongFrameSeconds ? seconds : 0f);
        }

        private void OnDisable()
        {
            _guide.JoinedLate -= OnJoinedLate;
            _bus.Unsubscribe<GuideSwitched>(OnGuideSwitched);
            _bus.Unsubscribe<GuideLineShown>(OnGuideLineShown);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<TalkRequested>(OnTalkRequested);
            _bus.Unsubscribe<BoardRequested>(OnBoardRequested);
            _bus.Unsubscribe<BookshelfRequested>(OnBookshelfRequested);
            _bus.Unsubscribe<KitchenRequested>(OnKitchenRequested);
            _bus.Unsubscribe<CraftTableRequested>(OnCraftTableRequested);
            _bus.Unsubscribe<FieldWorked>(OnFieldWorked);
            _bus.Unsubscribe<ForagePicked>(OnForagePicked);
            _bus.Unsubscribe<FishingCast>(OnFishingCast);
            _bus.Unsubscribe<FishBiting>(OnFishBiting);
            _bus.Unsubscribe<FishCaught>(OnFishCaught);
            _bus.Unsubscribe<FurnitureBought>(OnFurnitureBought);
            _bus.Unsubscribe<FurnitureCrafted>(OnFurnitureCrafted);
            _bus.Unsubscribe<DecorMoved>(OnDecorMoved);
            _bus.Unsubscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Unsubscribe<DishEaten>(OnDishEaten);
            _bus.Unsubscribe<PetNotice>(OnPetNotice);
            _bus.Unsubscribe<WorkerHired>(OnWorkerHired);
            _bus.Unsubscribe<FestivalJudged>(OnFestivalJudged);
            _bus.Unsubscribe<MapRegionPicked>(OnMapRegionPicked);
        }

        /// <summary>
        /// 실제 시간을 흘리고, 차례가 된 줄이 있으면 안내 판에 맡긴다. 조작이 풀려 있을 때만 흐른다. Update 가 부르고 시험이 시간을 넘길 때도 쓴다.
        /// 줄을 맡기는 순간 말고는 할당이 없다.
        /// </summary>
        public void Advance(float realSeconds)
        {
            _requestedWindow = GuideLineKind.None;
            if (!_guide.IsOn || !_guide.IsPlayerFree)
            {
                return;
            }

            ReadFieldWork();
            ReadStates();
            _queue.Advance(realSeconds);

            // 맡겼지만 아직 뜨지 못한 사이에 말이 안 되는 자리로 왔다. 다시 줄에 세운다.
            if (_queue.Given != GuideLineQueue.NoRow && !_isGivenShown && !CanSayNow(_queue.Given))
            {
                Withdraw(_queue.TakeBack());
            }

            if (_queue.TryGive(FindSayable(), _urgentRows, out int row))
            {
                _isGivenShown = false;
                _bus.Publish(new GuideLineGiven(_settings.GetGuideLine(row).Id));
            }
        }

        // ------------------------------------------------------------------ 줄에 세우기와 빼기

        // 일어난 일의 줄. 이미 봤으면 아무 일도 없다.
        private void Want(GuideLineKind kind)
        {
            int row = _rows[(int)kind];
            if (row != GuideLineQueue.NoRow && _guide.IsOn && !_guide.HasSeenLine(_settings.GetGuideLine(row).Id))
            {
                _places[row] = _player.transform.position;
                _queue.Want(row);
            }
        }

        // 기다리는 줄 가운데 지금 여기서 말이 되는 것들.
        private int FindSayable()
        {
            int rows = 0;
            for (int i = 0; i < _places.Length; i++)
            {
                rows |= _queue.IsWanted(i) && CanSayNow(i) ? GuideLineQueue.Bit(i) : 0;
            }

            return rows;
        }

        // 틈 (LineGapSeconds) 을 기다리는 사이에 자리를 떠났거나 상태가 바뀌었으면 말하지 않는다: 밭에서 할 말이 마을 어귀에서, 게시판에서 할 말이 밭에서 떴다 (M10f 의 자동 주행).
        private bool CanSayNow(int row)
        {
            GuideLineKind kind = _settings.GetGuideLine(row).Kind;

            // 첫날의 흐름 가운데 하는 말은 자면 돈이 들어온다는 것 하나고, 줄을 드리운 동안에는 낚시의 말만 한다.
            ActionKind offer = _player.Offer.Kind;
            if ((_guide.IsFirstDayFlow && kind != GuideLineKind.Sleep) || (_fishing.Phase != FishingPhase.Idle && kind != GuideLineKind.Fishing))
            {
                return false;
            }

            // 첫 동물을 돌본 순간에는 목표 판이 끝의 인사를 한다 (내일 목장을 비춘다). 같은 때에 두 말이 겹치지 않게 인사가 내려간 뒤에 한다.
            if (kind == GuideLineKind.Ranch && (_guide.Shown.Goal == GuideGoalKind.TendAnimal || _guide.IsSayingFarewell))
            {
                return false;
            }

            if (IsTiedToPlace(kind) && Vector2.Distance(_places[row], _player.transform.position) > _settings.LineReachCells)
            {
                return false;
            }

            switch (kind)
            {
                case GuideLineKind.Repeat:
                    return GuideCues.IsFieldWork(offer);
                case GuideLineKind.Offline:
                    return _guide.IsFieldWatered;
                case GuideLineKind.Gift:
                    return HoldsNoGiftButHasOne();
                case GuideLineKind.Fishing:
                    // 다 읽기 전에 입질이 올 만큼만 남았으면 이번에는 말하지 않는다: 글을 읽느라 놓친다. 다음에 드리울 때 말한다.
                    return _fishing.Phase == FishingPhase.Waiting && _fishing.SecondsLeft >= _settings.LineReadSeconds;
                case GuideLineKind.Rearrange:
                    // 버튼이 "집기" 일 때만 말한다 (M10h S8d). 깬 자리에서 놓으면 그 방향은 손이 고른 것이 아니라 버튼이 "자기" 인데 줄은 "다시 집을 수 있다" 고 했다.
                    // 그 가구를 향해 돌아서서 집기가 뜨는 순간에 함께 말한다. 스스로 본 자리에서 놓았으면 놓자마자 집기라 전처럼 바로 뜬다.
                    // 걷는 동안에는 말하지 않는다: 문으로 가려고 민 첫 걸음에도 앞 칸이 잠깐 그 가구라, 버튼이 곧 바뀐 뒤에 줄만 떠 있고 읽은 것으로 적혔다.
                    return offer == ActionKind.Take && !_player.IsSteering;
                default:
                    return true;
            }
        }

        // 지금이 아니면 뜻이 없는 줄: 느낌표의 뜻은 첫 입질 전에, 못 자란다는 말은 심기 전에 들어야 한다. 앞의 줄을 읽은 뒤의 틈을 기다리지 않는다.
        // 다시 집는 법도 그렇다: 버튼이 집기를 보이는 동안에만 맞는데 (CanSayNow) 첫 아침에는 전날 밤 (잠의 줄) 의 틈이 남아 있어, 기다리면 돌아서 문을 나선 뒤다 (M10h 의 자동 주행).
        // 급해도 말할 수 없는 동안에는 줄에 서 있을 뿐 나가지 않으므로 (FindSayable) 뒤의 줄을 붙들지 않는다. 집을 나서거나 날이 바뀌면 거둔다.
        private static bool IsUrgent(GuideLineKind kind)
        {
            return kind == GuideLineKind.Fishing || kind == GuideLineKind.SeasonEnd || kind == GuideLineKind.Rearrange;
        }

        // 일어난 그 자리의 이야기인 줄. 나머지는 상태를 따라가거나 (Follow) 그날 내내, 또는 할 때까지 어디서든 맞다 (비, 축제 전날, 산 가구, 일꾼).
        private static bool IsTiedToPlace(GuideLineKind kind)
        {
            switch (kind)
            {
                case GuideLineKind.Repeat:
                case GuideLineKind.Offline:
                case GuideLineKind.Neighbor:
                case GuideLineKind.Gift:
                case GuideLineKind.Board:
                case GuideLineKind.Forage:
                case GuideLineKind.Almanac:
                case GuideLineKind.Kitchen:
                case GuideLineKind.Craft:
                case GuideLineKind.Ranch:
                case GuideLineKind.Rearrange:
                    return true;
                default:
                    return false;
            }
        }

        // 그 일을 스스로 해냈다. 말할 것이 없으니 본 것으로 적는다.
        private void MarkDone(GuideLineKind kind)
        {
            int row = _rows[(int)kind];
            if (row == GuideLineQueue.NoRow)
            {
                return;
            }

            _guide.MarkLineSeen(_settings.GetGuideLine(row).Id);
            Withdraw(_queue.Drop(row));
        }

        // 지금의 상태에 붙은 줄. 상태가 끝나면 뺀다. 이미 떠 있으면 두고 끝까지 읽힌다.
        private void Follow(GuideLineKind kind, bool isNow)
        {
            int row = _rows[(int)kind];
            if (row == GuideLineQueue.NoRow || isNow == _queue.IsWanted(row))
            {
                return;
            }

            if (isNow)
            {
                Want(kind);
            }
            else if (_queue.Given != row || !_isGivenShown)
            {
                Withdraw(_queue.Drop(row));
            }
        }

        private void Withdraw(bool wasGiven)
        {
            if (wasGiven)
            {
                _isGivenShown = false;
                _bus.Publish(GuideLineGiven.Withdrawn);
            }
        }

        // 끄면 기다리던 것을 버리고, 켤 때는 꺼 둔 동안의 밭일을 세지 않은 것으로 한다: 그동안 몰린 수가 켠 순간 "세 번 따로 눌렀다" 가 되지 않는다.
        private void OnGuideSwitched(GuideSwitched message)
        {
            Withdraw(_queue.Clear());
            _newWorks = 0;
            _hasWorkMoved = false;
            _seenRepeats = _player.RepeatCount;
            _hasWatered = false;
            _streak = 0;
        }

        private void OnGuideLineShown(GuideLineShown message)
        {
            for (int i = 0; i < _settings.LineCount; i++)
            {
                if (_settings.GetGuideLine(i).Id != message.Id)
                {
                    continue;
                }

                _isGivenShown |= _queue.Given == i;
                if (message.IsRead)
                {
                    _guide.MarkLineSeen(message.Id);
                    _queue.NoteRead(i);
                }

                return;
            }
        }

        // 지내던 저장이다. 저장이 말해 주는 것만 본 것으로 친다. 이어서 일하기, 지도, 방치, 책장, 부엌을 연 적, 계절 끝은 어디에도 적혀 있지 않다.
        private void OnJoinedLate()
        {
            for (int i = 0; i < _settings.LineCount; i++)
            {
                if (WasDoneBefore(_settings.GetGuideLine(i).Kind))
                {
                    MarkDone(_settings.GetGuideLine(i).Kind);
                }
            }
        }

        private bool WasDoneBefore(GuideLineKind kind)
        {
            switch (kind)
            {
                case GuideLineKind.Neighbor:
                    return _residents.HasTalkedToAnyone();
                case GuideLineKind.Gift:
                    return HasGivenAnyone(GameCalendar.FirstDay);
                case GuideLineKind.Board:
                    return HasDelivered();
                case GuideLineKind.Forage:
                    return KnowsWild(false);
                case GuideLineKind.Fishing:
                    return KnowsWild(true);
                case GuideLineKind.Pet:
                    return HasFedWild();
                case GuideLineKind.Kitchen:
                    return _cooking.FedDay > NoDay;
                case GuideLineKind.Furniture:
                case GuideLineKind.Rearrange:
                    return _decor.PieceCount > 0;
                case GuideLineKind.Craft:
                    return HasCrafted();
                case GuideLineKind.Ranch:
                    return _ranch.HasEverTended();
                case GuideLineKind.Worker:
                    return HasWorker();
                case GuideLineKind.Festival:
                    return _festival.HasEverEntered;
                case GuideLineKind.Rain:
                    return HasRainedBefore();
                case GuideLineKind.Sleep:
                    // 둘째 날부터만 불린다. 이미 자 봤다.
                    return true;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------------ 지금의 상태

        private void ReadStates()
        {
            ActionOffer offer = _player.Offer;
            Follow(GuideLineKind.Fishing, _fishing.Phase == FishingPhase.Waiting);
            Follow(GuideLineKind.SeasonEnd, offer.Kind == ActionKind.Plant && IsTooLate(_inventory.SelectedItem));
            Follow(GuideLineKind.Pet, offer.Kind == ActionKind.Pet && _pets.IsWildAt(offer.Cell));

            // "다른 곳이에요. 표시를 따라가요" 에 곧바로 이어 가는 길을 또 말하지 않는다. 다음에 다른 곳을 가리킬 때 말한다.
            Follow(GuideLineKind.Map, _guide.IsPointingElsewhere && !_guide.HasHintedElsewhere);

            // 자라는 까닭은 막힌 사람만이 아니라 누구에게나 처음에 한 번 말한다.
            Follow(GuideLineKind.Sleep, _guide.Shown.Goal == GuideGoalKind.Sleep);

            // 물이 마지막 칸까지 갔는지는 안내의 주인이 다음에 읽는 사실로 안다. 그래서 누른 순간에 묻지 않고 적셔질 때까지 본다.
            if (_hasWatered && _guide.IsFieldWatered)
            {
                _hasWatered = false;
                Want(GuideLineKind.Offline);
            }

            // 소식이 난 날에는 하루 내내 할 만한 말이다. 안내 판이 소식을 먼저 띄운다.
            if (_festival.HasAnnouncedEve)
            {
                Want(GuideLineKind.Festival);
            }
        }

        // 지금 심을 수는 있지만 (제철) 남은 날 안에 다 자라지 못한다. 철이 아닌 씨앗은 심기가 막히고 다른 안내가 말한다.
        private bool IsTooLate(ItemDefinition seed)
        {
            if (seed == null || seed.Crop == null)
            {
                return false;
            }

            int daysLeft = GuideSeasons.CountDaysLeft(GuideController.SeasonsOf(seed.Crop), _day, _seasons.DaysPerSeason);
            return daysLeft > 0 && daysLeft < seed.Crop.DaysToGrow;
        }

        // 누른 채 다른 칸으로 이었으면 이미 아는 사람이다. 갈고 곧바로 심는 것 (같은 칸) 은 이은 것이 아니다.
        private void ReadFieldWork()
        {
            bool isRepeat = _player.RepeatCount != _seenRepeats;
            _seenRepeats = _player.RepeatCount;
            if (_newWorks == 0)
            {
                return;
            }

            if (isRepeat && _hasWorkMoved)
            {
                MarkDone(GuideLineKind.Repeat);
                _streak = 0;
            }
            else if (!isRepeat)
            {
                _streak = _workKind == _streakKind ? _streak + _newWorks : _newWorks;
                _streakKind = _workKind;

                // 첫날에는 말하지 못하므로 기다리게 두지 않는다. 다음 날 밭에서 다시 세 번 누를 때가 말할 때다.
                if (_streak >= _settings.RepeatPresses && !_guide.IsFirstDayFlow)
                {
                    Want(GuideLineKind.Repeat);
                }
            }

            _hasWatered |= _workKind == ActionKind.Water && _day >= SecondDay;
            _newWorks = 0;
            _hasWorkMoved = false;
        }

        private bool HoldsNoGiftButHasOne()
        {
            ItemDefinition held = _inventory.SelectedItem;
            if (held != null && held.Kind == ItemKind.Produce)
            {
                return false;
            }

            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetCount(i) > 0 && _catalog.TryGetItem(_inventory.GetItemId(i), out ItemDefinition item) && item.Kind == ItemKind.Produce)
                {
                    return true;
                }
            }

            return false;
        }

        // 줄을 섰거나 안내 판에 맡긴 채다.
        private bool IsWaiting(GuideLineKind kind)
        {
            int row = _rows[(int)kind];
            return row != GuideLineQueue.NoRow && (_queue.IsWanted(row) || _queue.Given == row);
        }

        private bool HasSeen(GuideLineKind kind)
        {
            int row = _rows[(int)kind];
            return row == GuideLineQueue.NoRow || _guide.HasSeenLine(_settings.GetGuideLine(row).Id);
        }

        // ------------------------------------------------------------------ 저장이 말해 주는 것 (처음 켤 때 한 번만 읽는다)

        private bool HasGivenAnyone(int sinceDay)
        {
            for (int i = 0; i < _residents.ResidentCount; i++)
            {
                if (_residents.GetLastGiftDay(_residents.GetResident(i).Definition.Id) >= sinceDay)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasDelivered()
        {
            if (_quests.IsComplete || _quests.DeliveredCoins > 0)
            {
                return true;
            }

            for (int i = 0; i < _quests.EntryCount; i++)
            {
                if (_quests.GetDelivered(i) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool KnowsWild(bool wantsFish)
        {
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                if (item != null && _almanac.IsItemKnown(item.Id) && _wild.TryFindWild(item.Id, out _, out bool isFish) && isFish == wantsFish)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasFedWild()
        {
            for (int i = 0; i < _pets.PetCount; i++)
            {
                string id = _pets.GetPetId(i);
                if (_pets.IsFriend(id) || _pets.GetTameCount(id) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasCrafted()
        {
            for (int i = 0; i < _decorSettings.RecipeCount; i++)
            {
                if (_almanac.IsItemKnown(_decorSettings.GetRecipe(i).Result.Id))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasWorker()
        {
            for (int i = 0; i < _work.JobCount; i++)
            {
                if (_work.GetWorkerId(i).Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasRainedBefore()
        {
            for (int day = GameCalendar.FirstDay; day < _day; day++)
            {
                if (_seasons.GetWeather(day) == Weather.Rain)
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanHireSomeone()
        {
            for (int i = 0; i < _workSettings.WorkerCount; i++)
            {
                if (_residents.GetLevel(_workSettings.GetWorkerId(i)) >= _workSettings.MinFriendshipLevel)
                {
                    return true;
                }
            }

            return false;
        }

        // ------------------------------------------------------------------ 창: 열렸다 닫힌 것만 센다

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            if (message.IsLocked)
            {
                // 요청만 있고 잠기지 않은 창은 열리지 않은 것이다. 읽는 중이던 줄은 창이 닫힌 뒤에 처음부터 다시 뜬다.
                _openWindow = _requestedWindow;
                _requestedWindow = GuideLineKind.None;
                Withdraw(_queue.TakeBack());
                return;
            }

            GuideLineKind closed = _openWindow;
            _openWindow = GuideLineKind.None;
            if (closed == GuideLineKind.None || (closed == GuideLineKind.Neighbor && !_residents.HasTalkedToAnyone()))
            {
                return;
            }

            // 이 창에서 선물했으면 이미 아는 사람이다.
            if (closed == GuideLineKind.Neighbor && HasGivenAnyone(_day))
            {
                MarkDone(GuideLineKind.Gift);
            }

            if (closed == GuideLineKind.Neighbor && HasSeen(GuideLineKind.Neighbor) && HoldsNoGiftButHasOne())
            {
                Want(GuideLineKind.Gift);
            }

            // 축사를 다 고친 뒤의 게시판에는 할 말이 없다.
            if (closed != GuideLineKind.Board || !_quests.IsComplete)
            {
                Want(closed);
            }
        }

        private void OnTalkRequested(TalkRequested message)
        {
            _requestedWindow = GuideLineKind.Neighbor;
        }

        private void OnBoardRequested(BoardRequested message)
        {
            _requestedWindow = GuideLineKind.Board;
        }

        private void OnBookshelfRequested(BookshelfRequested message)
        {
            _requestedWindow = GuideLineKind.Almanac;
        }

        private void OnKitchenRequested(KitchenRequested message)
        {
            _requestedWindow = GuideLineKind.Kitchen;
        }

        private void OnCraftTableRequested(CraftTableRequested message)
        {
            _requestedWindow = GuideLineKind.Craft;
        }

        // ------------------------------------------------------------------ 일어난 일

        // 게임 분마다 온다. 우정의 단계는 저장에서 오기도 하므로 (앱을 껐다 켰다) 오른 순간이 아니라 지금의 단계를 본다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
            if (_guide.IsOn && !HasSeen(GuideLineKind.Worker) && CanHireSomeone())
            {
                Want(GuideLineKind.Worker);
            }
        }

        // 떠난 지역의 이야기는 버린다. 다음에 같은 일을 하면 그 자리에서 다시 줄을 선다.
        private void OnRegionEntered(RegionEntered message)
        {
            for (int i = 0; i < _places.Length; i++)
            {
                if (IsTiedToPlace(_settings.GetGuideLine(i).Kind))
                {
                    Withdraw(_queue.Drop(i));
                }
            }
        }

        // 그날의 줄은 그날에만 맞다 (비, 축제 전날). 그 순간에만 맞는 줄도 밤을 넘기지 않는다 (M10h S8): 일어난 자리의 이야기 (놓은 가구, 닫은 창, 주운 것) 와
        // 그때의 상태 (드리운 줄, 침대 앞, 가리키던 곳) 는 자고 일어난 침대 옆에서는 어제의 말이다. 집에서 잠들면 지역이 바뀌지 않아 그 줄들이 아침까지 줄을 서 있었다.
        // 본 것으로 적지 않는다: 같은 일이 다시 일어나거나 같은 상태가 다시 오면 그 자리에서 다시 줄을 선다. 잠, 억지 잠, 자리를 비운 사이의 날마다 온다.
        private void OnDayStarted(DayStarted message)
        {
            _hasWatered = false;
            for (int i = 0; i < _settings.LineCount; i++)
            {
                if (!KeepsOvernight(_settings.GetGuideLine(i).Kind))
                {
                    Withdraw(_queue.Drop(i));
                }
            }
        }

        // 다음 날에도 그대로 맞는 줄: 산 가구는 놓을 때까지, 맡길 이웃은 맡길 때까지 어디서든 할 말이다.
        private static bool KeepsOvernight(GuideLineKind kind)
        {
            return kind == GuideLineKind.Furniture || kind == GuideLineKind.Worker;
        }

        private void OnDayShown(DayShown message)
        {
            if (message.Kind == DayShownKind.Away)
            {
                MarkDone(GuideLineKind.Offline);
            }

            if (_seasons.GetWeather(message.Day) == Weather.Rain)
            {
                Want(GuideLineKind.Rain);
            }
        }

        private void OnFieldWorked(FieldWorked message)
        {
            _hasWorkMoved |= message.Position != _workPosition;
            _workKind = message.Kind;
            _workPosition = message.Position;
            _newWorks++;
        }

        private void OnForagePicked(ForagePicked message)
        {
            Want(GuideLineKind.Forage);
        }

        private void OnFishingCast(FishingCast message)
        {
            // 떠 있던 다른 줄은 비켜 준다 (다 읽지 않았으면 나중에 다시 뜬다). 그 줄이 내려가기를 기다리면 느낌표의 뜻을 말할 때가 지난다.
            if (!HasSeen(GuideLineKind.Fishing) && _queue.Given != _rows[(int)GuideLineKind.Fishing])
            {
                TakeDown();
            }
        }

        // 물었으면 읽을 때가 아니라 누를 때다. 이미 읽힌 뒤라도 떠 있으면 내린다.
        private void OnFishBiting(FishBiting message)
        {
            TakeDown();
        }

        // 읽힌 뒤 판에 남아 있는 줄까지 내린다.
        private void TakeDown()
        {
            _queue.TakeBack();
            _isGivenShown = false;
            _bus.Publish(GuideLineGiven.Withdrawn);
        }

        private void OnFishCaught(FishCaught message)
        {
            MarkDone(GuideLineKind.Fishing);
        }

        // 창 안에서 온다. 창이 닫힌 뒤에 뜬다.
        private void OnFurnitureBought(FurnitureBought message)
        {
            Want(GuideLineKind.Furniture);
        }

        private void OnFurnitureCrafted(FurnitureCrafted message)
        {
            MarkDone(GuideLineKind.Craft);
        }

        private void OnDecorMoved(DecorMoved message)
        {
            if (message.IsPlaced)
            {
                MarkDone(GuideLineKind.Furniture);
                Want(GuideLineKind.Rearrange);
            }
            else if (!IsWaiting(GuideLineKind.Rearrange))
            {
                // 스스로 집어 봤다. 기다리는 중이면 둔다: 줄을 읽기 전에 되집은 사람은 아직 듣지 못했다.
                // 든 동안에는 버튼이 "놓기" 라 말하지 않고 (CanSayNow), 다시 놓아 버튼이 집기가 되면 말한다. 이미 떠 있던 줄은 끝까지 읽힌다.
                MarkDone(GuideLineKind.Rearrange);
            }
        }

        private void OnAnimalTouched(AnimalTouched message)
        {
            if (message.IsTendedNow)
            {
                Want(GuideLineKind.Ranch);
            }
        }

        private void OnDishEaten(DishEaten message)
        {
            MarkDone(GuideLineKind.Kitchen);
        }

        private void OnPetNotice(PetNotice message)
        {
            if (message.Kind == PetNoticeKind.Befriended || message.Kind == PetNoticeKind.BefriendedHome)
            {
                MarkDone(GuideLineKind.Pet);
            }
        }

        private void OnWorkerHired(WorkerHired message)
        {
            MarkDone(GuideLineKind.Worker);
        }

        private void OnFestivalJudged(FestivalJudged message)
        {
            MarkDone(GuideLineKind.Festival);
        }

        private void OnMapRegionPicked(MapRegionPicked message)
        {
            MarkDone(GuideLineKind.Map);
        }
    }
}
