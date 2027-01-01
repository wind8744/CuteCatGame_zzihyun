using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 핫바 위에 잠깐 뜨는 안내. 가방이 가득 차 넣지 못했을 때(수확, 구매), 출하했을 때, 지금 계절에 심을 수 없는 씨앗을 썼을 때, 물고기를 잡았거나 놓쳤을 때, 요리를 만들었을 때, 먹었을 때, 비싼 요리를 먹거나 씨앗·가구를 팔기 전에 한 번 더 물을 때, 가득 찬 가방에서 팔 것을 고르라고 할 때, 일을 맡겼을 때, 받는 상자의 것을 가방에 넣었을 때, 길이 막혀 가구를 놓지 못했을 때, 가구를 샀거나 만들었을 때, 애완동물에게 먹이를 주거나 골랐을 때, 도감의 새 항목을 처음 얻었을 때, 도감의 기념 가구를 받았을 때, 축제 부스가 닫혀 있거나 축제 가게에서 샀거나 표가 모자랄 때, 축제의 전날에, 칸이 다 찬 설비를 들여다봤을 때, 일꾼에 대해 한 번 일러 줄 때 (WorkHint), 막힌 사람에게 어떻게 하는지 알려 줄 때 (GuideHint), 처음 만난 것을 한 줄로 알려 줄 때 (GuideLineGiven) 글자를 보이고, 실제 시간으로 잰 뒤 숨긴다.
    /// 이 컴포넌트는 늘 켜져 버스를 듣고, 글자가 든 판만 켰다 끈다.
    /// 새 항목의 안내와 축제의 전날 안내와 한 번 일러 주는 안내만은 온 자리에서 띄우지 않는다. 기다리게 두었다가 판이 비었을 때 띄운다 (떠 있는 안내를 덮지 않는다).
    /// 한 번 일러 주는 안내 (S18) 는 다시 볼 길이 없어 더 오래 떠 있고 (GameSettings.HintSeconds), HintMinSeconds 를 못 채우고 다른 안내에 덮이면 그 뒤에 다시 뜬다.
    /// </summary>
    public sealed class NoticeHud : MonoBehaviour
    {
        // Update 가 한 프레임에 흘릴 수 있는 것은 안내 시간의 이만큼까지다. 프레임이 아무리 길어도 뜬 안내가 그려지기 전에 지나가지 않는다.
        private const float MaxFrameFraction = 0.5f;

        // 공방을 지은 단계 (그 줄만 0 단계가 "없음"이다).
        private const int FirstLevel = 1;

        // 이 밤의 수까지는 "내일 아침"이다.
        private const int TomorrowNights = 1;

        // 한 번 일러 주는 안내들 (더 오래 뜨고, 일찍 덮이면 다시 뜬다).
        private const Waiting Hints = Waiting.GuideHint | Waiting.AtelierHire | Waiting.AtelierUses | Waiting.GuideLine;

        [SerializeField] private GameObject _plate;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private FestivalSettings _festival;
        [SerializeField] private GuideSettings _guide;
        [Tooltip("While the key hints show, the last input was the keyboard and the line about the stick is skipped.")]
        [SerializeField] private KeyHints _keyHints;

        private EventBus _bus;
        private float _remainingSeconds;

        // 정산 판이 떠 있어 HUD 가 통째로 꺼져 있다. 시간을 흘리지 않는다.
        private bool _isHudHidden;

        // 판이 비기를 기다리는 안내들. 저장하지 않는다. 글자가 아니라 종류로 기다리므로 언어가 바뀌어도 띄울 때의 언어로 뜬다.
        private Waiting _waiting;

        // 기다리는 새 항목의 첫 id 와 수.
        private string _waitingEntryId;
        private int _waitingEntryCount;

        // 기다리는 전날 안내의 계절.
        private Season _waitingEveSeason;

        // 기다리는 (또는 덮여 돌아올) 늦은 힌트의 글자 키.
        private string _guideHintKey;

        // 맡은 첫 만남의 한 줄의 id. 떠 있는 동안에도 갖고 있다 (일찍 덮이면 다시 뜬다). 읽혔다고 알렸으면 _isLineRead 다.
        private string _lineId;
        private bool _isLineRead;

        // 떠 있는 안내의 표의 키. 글자 대신 이것으로 어느 안내인지 가른다 (언어가 달라도 같다).
        private string _shownKey;

        // 떠 있는 것이 한 번 일러 주는 안내면 그 종류 (아니면 None) 와, 그것이 떠 있은 실제 시간. 너무 일찍 덮이면 다시 줄에 넣는다.
        private Waiting _shownHint;
        private float _shownSeconds;

        // 기다리는 안내의 종류. 작은 값이 먼저 뜬다. 종류를 더할 때는 여기와 ShowWaiting 에 하나씩 더한다.
        [Flags]
        private enum Waiting
        {
            None = 0,

            // 새로 얻은 것의 이름이 먼저고, 그것에 이어지는 말 (일꾼을 맡기는 곳) 이 뒤따른다.
            NewEntry = 1,

            // 막힌 사람에게 주는 말이 한 번 일러 주는 말보다 급하다 (M10f S4).
            GuideHint = 2,
            AtelierHire = 4,
            AtelierUses = 8,
            FestivalEve = 16,

            // 급하지 않은 말이라 맨 뒤다. 축제의 한 줄이 "내일은 …" 뒤에 오는 것도 이 차례가 맡는다 (M10f S6).
            GuideLine = 32,
        }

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
            _bus.Subscribe<ShipConfirmChanged>(OnShipConfirmChanged);
            _bus.Subscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Subscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Subscribe<BagChoiceEnded>(OnBagChoiceEnded);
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
            _bus.Subscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
            _bus.Subscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Subscribe<StationBusy>(OnStationBusy);
            _bus.Subscribe<WorkHint>(OnWorkHint);
            _bus.Subscribe<GuideHint>(OnGuideHint);
            _bus.Subscribe<GuideLineGiven>(OnGuideLineGiven);
            _bus.Subscribe<GuideSwitched>(OnGuideSwitched);
            _bus.Subscribe<PetNotice>(OnPetNotice);
            _bus.Subscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Subscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Subscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Subscribe<DayStarted>(OnDayStarted);
            _bus.Subscribe<HudShownChanged>(OnHudShownChanged);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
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
            _bus.Unsubscribe<ShipConfirmChanged>(OnShipConfirmChanged);
            _bus.Unsubscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Unsubscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Unsubscribe<BagChoiceEnded>(OnBagChoiceEnded);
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
            _bus.Unsubscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
            _bus.Unsubscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Unsubscribe<StationBusy>(OnStationBusy);
            _bus.Unsubscribe<WorkHint>(OnWorkHint);
            _bus.Unsubscribe<GuideHint>(OnGuideHint);
            _bus.Unsubscribe<GuideLineGiven>(OnGuideLineGiven);
            _bus.Unsubscribe<GuideSwitched>(OnGuideSwitched);
            _bus.Unsubscribe<PetNotice>(OnPetNotice);
            _bus.Unsubscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _bus.Unsubscribe<AlmanacRewardClaimed>(OnAlmanacRewardClaimed);
            _bus.Unsubscribe<FestivalNotice>(OnFestivalNotice);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
            _bus.Unsubscribe<HudShownChanged>(OnHudShownChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>
        /// 실제 시간을 흘린다. 떠 있는 안내의 남은 시간이 0 이하가 되면 숨긴다. 0, 음수, NaN 은 무시한다.
        /// 판이 비었고 기다리는 새 항목이나 한 번 일러 주는 안내나 전날 안내가 있으면 그것을 띄우고, 남은 시간은 방금 뜬 안내에 그대로 흐른다.
        /// Update 와 같은 경로이고 테스트가 시간을 넘길 때도 쓴다. 기다리는 것이 없으면 할당이 없다.
        /// </summary>
        public void Advance(float realSeconds)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다. HUD 가 꺼져 있는 동안에는 뜬 것도 기다리는 것도 그대로 둔다.
            if (!(realSeconds > 0f) || _isHudHidden)
            {
                return;
            }

            // 돌 때마다 기다리는 것이 하나씩 줄어 끝난다 (떠 있던 안내 한 번 + 기다리는 종류마다 한 번).
            while (true)
            {
                if (_remainingSeconds > 0f)
                {
                    _shownSeconds += realSeconds;
                    _remainingSeconds -= realSeconds;
                    ReportLineRead();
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

                if (_waiting == Waiting.None)
                {
                    return;
                }

                ShowWaiting();
            }
        }

        // 기다리는 것 가운데 가장 앞의 하나를 줄에서 빼고 띄운다.
        private void ShowWaiting()
        {
            if ((_waiting & Waiting.NewEntry) != 0)
            {
                _waiting &= ~Waiting.NewEntry;
                ShowNewEntry();
            }
            else if ((_waiting & Waiting.GuideHint) != 0)
            {
                ShowHint(Waiting.GuideHint, _guideHintKey);
            }
            else if ((_waiting & Waiting.AtelierHire) != 0)
            {
                ShowHint(Waiting.AtelierHire, TextKeys.NoticeAtelierHire);
            }
            else if ((_waiting & Waiting.AtelierUses) != 0)
            {
                ShowHint(Waiting.AtelierUses, TextKeys.NoticeAtelierUses);
            }
            else if ((_waiting & Waiting.FestivalEve) != 0)
            {
                // 남은 것은 뒤에 선 한 줄뿐이다.
                _waiting &= Waiting.GuideLine;
                StringTable table = GameText.CurrentTable();
                ShowFormat(TextKeys.NoticeFestivalEve, GameText.Get(table, TextKeys.FestivalTitle(_waitingEveSeason)));
            }
            else
            {
                _waiting = Waiting.None;
                ShowHint(Waiting.GuideLine, TextKeys.GuideLine(_lineId));
                _isLineRead = false;
                _bus.Publish(new GuideLineShown(_lineId, false));
            }
        }

        // 한 줄이 읽을 만큼 떠 있었으면 한 번 알린다.
        private void ReportLineRead()
        {
            if (_shownHint == Waiting.GuideLine && !_isLineRead && _shownSeconds >= _guide.LineReadSeconds)
            {
                _isLineRead = true;
                _bus.Publish(new GuideLineShown(_lineId, true));
            }
        }

        private void OnInventoryFull(InventoryFull message)
        {
            ShowKey(TextKeys.NoticeBagFull);
        }

        private void OnProduceShipped(ProduceShipped message)
        {
            // 옮긴 것이 없으면 수 대신 그 사실을 알린다. 의뢰에 낼 것을 남겼으면 그 말을 함께 한다: 말이 없으면 상자가 덜 가져간 것처럼 보인다.
            // 출하 한 번마다 오는 이벤트라 글자를 여기서 만든다.
            string count = message.Count.ToString(CultureInfo.InvariantCulture);
            string kept = message.Kept.ToString(CultureInfo.InvariantCulture);
            if (message.Count > 0 && message.Kept > 0)
            {
                ShowFormat(TextKeys.NoticeShippedKept, count, kept);
            }
            else if (message.Count > 0)
            {
                ShowFormat(TextKeys.NoticeShipped, count);
            }
            else if (message.Kept > 0)
            {
                ShowFormat(TextKeys.NoticeShipKept, kept);
            }
            else
            {
                ShowKey(TextKeys.NoticeNothingToShip);
            }
        }

        // 물음은 답할 수 있는 동안 떠 있고, 풀리면 함께 내려간다: 이미 떠난 상자의 "한 번 더" 가 남지 않는다. 그사이 다른 안내가 덮었으면 손대지 않는다.
        private void OnShipConfirmChanged(ShipConfirmChanged message)
        {
            if (message.IsAsked)
            {
                ShowFormat(message.IsForQuest ? TextKeys.NoticeShipQuest : TextKeys.NoticeShipConfirm, message.Count.ToString(CultureInfo.InvariantCulture));
                _remainingSeconds = _settings.ShipConfirmSeconds;
            }
            else if (_plate.activeSelf && (_shownKey == TextKeys.NoticeShipConfirm || _shownKey == TextKeys.NoticeShipQuest))
            {
                HidePlate();
            }
        }

        private void OnShipChoiceRequested(ShipChoiceRequested message)
        {
            ShowUntilChosen(TextKeys.NoticeShipPick);
        }

        private void OnSeedChoiceRequested(SeedChoiceRequested message)
        {
            ShowUntilChosen(TextKeys.NoticeSeedPick);
        }

        // 가방 판만 펼쳐지고 말이 없으면 무엇을 하라는 것인지 모른다. 고르는 동안 내내 떠 있고, 판이 접히면 (골랐거나 그만뒀다) 함께 내려간다.
        private void ShowUntilChosen(string key)
        {
            ShowKey(key);
            _remainingSeconds = float.PositiveInfinity;
        }

        // 그사이 다른 안내가 덮었으면 손대지 않는다.
        private void OnBagChoiceEnded(BagChoiceEnded message)
        {
            if (_plate.activeSelf && (_shownKey == TextKeys.NoticeSeedPick || _shownKey == TextKeys.NoticeShipPick))
            {
                HidePlate();
            }
        }

        private void OnSeedOutOfSeason(SeedOutOfSeason message)
        {
            ShowKey(TextKeys.NoticeOutOfSeason);
        }

        private void OnFishCaught(FishCaught message)
        {
            ShowKey(TextKeys.NoticeFishCaught);
        }

        private void OnFishEscaped(FishEscaped message)
        {
            ShowKey(TextKeys.NoticeFishEscaped);
        }

        // 납품 한 번마다 온다. 아이템도 재화도 나간 것이 없으면 그 사실을, 재화만 들고 왔으면 그 까닭을 알린다.
        private void OnQuestDelivered(QuestDelivered message)
        {
            if (message.IsCompleted)
            {
                ShowKey(TextKeys.NoticeQuestCompleted);
            }
            else if (message.ItemCount + message.Coins > 0)
            {
                ShowKey(TextKeys.NoticeDelivered);
            }
            else
            {
                ShowKey(message.AreCoinsEarly ? TextKeys.NoticeCoinsLast : TextKeys.NoticeNothingToDeliver);
            }
        }

        private void OnDishCooked(DishCooked message)
        {
            ShowKey(TextKeys.NoticeCooked);
        }

        private void OnDishEaten(DishEaten message)
        {
            ShowKey(TextKeys.NoticeEaten);
        }

        private void OnAlreadyFed(AlreadyFed message)
        {
            // 먹은 안내가 떠 있는 동안의 다시 누름(두 번 연달아 누른 손가락)은 그 안내를 덮지 않는다. 먹었는데 실패한 것처럼 읽히지 않게 한다.
            if (_plate.activeSelf && _shownKey == TextKeys.NoticeEaten)
            {
                return;
            }

            ShowKey(TextKeys.NoticeAlreadyFed);
        }

        // 확인의 둘째 누름은 이 안내와 상관없이 주인이 받는다. 먹으면 먹은 안내가 이 글자를 덮는다 (Show 는 떠 있는 글자를 가리지 않고 바꾼다).
        private void OnEatConfirmNeeded(EatConfirmNeeded message)
        {
            ShowKey(TextKeys.NoticeEatConfirm);
        }

        private void OnWorkerHired(WorkerHired message)
        {
            ShowKey(TextKeys.NoticeWorkerHired);
        }

        // Take 한 번마다 온다 (하나도 못 옮겼으면 오지 않는다). 글자를 여기서 만든다.
        private void OnWorkCrateTaken(WorkCrateTaken message)
        {
            ShowFormat(TextKeys.NoticeCrateTaken, message.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void OnPlacementBlocked(PlacementBlocked message)
        {
            ShowKey(TextKeys.NoticeCantPlace);
        }

        private void OnFurnitureBought(FurnitureBought message)
        {
            ShowKey(TextKeys.NoticeBought);
        }

        private void OnFurnitureCrafted(FurnitureCrafted message)
        {
            ShowKey(TextKeys.NoticeCrafted);
        }

        private void OnExpandConfirmNeeded(ExpandConfirmNeeded message)
        {
            ShowKey(TextKeys.NoticeExpandConfirm);
        }

        private void OnHomeExpanded(HomeExpanded message)
        {
            ShowKey(TextKeys.NoticeHomeExpanded);
        }

        // 넓어진 그 자리에서 온다. 모르는 줄은 아무것도 띄우지 않는다.
        private void OnExpansionLevelRaised(ExpansionLevelRaised message)
        {
            switch (message.Kind)
            {
                case ExpansionKind.Farm:
                    ShowKey(TextKeys.NoticeFarmExpanded);
                    break;
                case ExpansionKind.Ranch:
                    ShowKey(TextKeys.NoticeRanchExpanded);
                    break;
                case ExpansionKind.Atelier:
                    // 공방만 처음 (0 단계) 이 "없음"이라 1 단계가 된 것은 지은 것이다. 일꾼을 맡기는 곳은 여기서 잇지 않는다 (S18):
                    // 처음 손으로 꺼낸 뒤에 일꾼의 주인이 일러 준다 (WorkHint).
                    ShowKey(message.Level <= FirstLevel ? TextKeys.NoticeAtelierBuilt : TextKeys.NoticeAtelierExpanded);
                    break;
            }
        }

        // 설비에 넣을 재료가 가방에 없었다. 무엇을 넣으면 무엇이 되는지 한 줄 (설비마다의 글자).
        private void OnStationIngredientMissing(StationIngredientMissing message)
        {
            ShowKey(TextKeys.AtelierNeeds(message.StationId));
        }

        // 칸이 전부 익는 중인 설비를 눌렀다. 하룻밤이면 "내일 아침에", 더 남았으면 남은 밤의 수를 적는다 (누름 한 번마다 글자를 만든다).
        private void OnStationBusy(StationBusy message)
        {
            if (message.NightsLeft <= TomorrowNights)
            {
                ShowKey(TextKeys.NoticeAtelierBusyTomorrow);
            }
            else
            {
                ShowFormat(TextKeys.NoticeAtelierBusyNights, message.NightsLeft.ToString(CultureInfo.InvariantCulture));
            }
        }

        // 온 자리에서 띄우지 않는다 (방금 뜬 "내일부터 일해요"나 새 항목을 덮지 않는다). 모르는 종류는 아무것도 하지 않는다.
        private void OnWorkHint(WorkHint message)
        {
            switch (message.Kind)
            {
                case WorkHintKind.HireAtBoard:
                    _waiting |= Waiting.AtelierHire;
                    break;
                case WorkHintKind.AtelierUsesCrate:
                    _waiting |= Waiting.AtelierUses;
                    break;
            }
        }

        // 떠 있는 결과나 거절을 덮지 않고 줄을 선다. 거두면 아직 못 뜬 것을 빼고, 떠 있는 것은 두되 덮여도 돌아오지 않는다 (이미 풀린 일이다).
        // 키보드로 하는 사람에게는 스틱을 밀라고 하지 않는다.
        private void OnGuideHint(GuideHint message)
        {
            bool isWalkByKeys = message.Key == TextKeys.NoticeGuideWalk && _keyHints != null && _keyHints.IsShown;
            if (message.IsGiven && message.Key != null && !isWalkByKeys)
            {
                _guideHintKey = message.Key;
                _waiting |= Waiting.GuideHint;
                return;
            }

            _waiting &= ~Waiting.GuideHint;
            if (_shownHint == Waiting.GuideHint)
            {
                _shownHint = Waiting.None;
            }
        }

        // 맡은 줄은 다른 안내가 다 지나간 뒤에 뜬다. 거두면 기다리던 것은 빠지고 떠 있던 것은 바로 내려간다.
        private void OnGuideLineGiven(GuideLineGiven message)
        {
            if (message.Id != null)
            {
                _lineId = message.Id;
                _waiting |= Waiting.GuideLine;
                return;
            }

            _waiting &= ~Waiting.GuideLine;
            if (_shownHint == Waiting.GuideLine && _plate.activeSelf)
            {
                _shownHint = Waiting.None;
                HidePlate();
            }
        }

        // 안내를 껐으면 떠 있는 안내의 글도 바로 내린다. 이미 읽혔거나 일이 풀려 주인이 더 거두지 않는 글도 판에는 남아 있을 수 있다 (힌트는 그때 종류를 잃으므로 키로 가린다).
        private void OnGuideSwitched(GuideSwitched message)
        {
            if (message.IsOn)
            {
                return;
            }

            _waiting &= ~(Waiting.GuideHint | Waiting.GuideLine);
            if (_plate.activeSelf && (_shownHint == Waiting.GuideLine || (_shownKey != null && _shownKey == _guideHintKey)))
            {
                _shownHint = Waiting.None;
                HidePlate();
            }
        }

        // 동작 한 번마다 온다. 수가 든 글자는 여기서 만든다 (프레임마다가 아니다). 모르는 종류는 아무것도 띄우지 않는다.
        private void OnPetNotice(PetNotice message)
        {
            switch (message.Kind)
            {
                case PetNoticeKind.Hungry:
                    ShowKey(TextKeys.NoticePetHungry);
                    break;
                case PetNoticeKind.Liked:
                    ShowFormat(TextKeys.NoticePetLiked, message.Value.ToString(CultureInfo.InvariantCulture), message.Max.ToString(CultureInfo.InvariantCulture));
                    break;
                case PetNoticeKind.Befriended:
                    ShowKey(TextKeys.NoticePetBefriended);
                    break;
                case PetNoticeKind.BefriendedHome:
                    ShowKey(TextKeys.NoticePetBefriendedHome);
                    break;
                case PetNoticeKind.Fed:
                    ShowFormat(TextKeys.NoticePetFed, message.Value.ToString(CultureInfo.InvariantCulture), message.Max.ToString(CultureInfo.InvariantCulture));
                    break;
                case PetNoticeKind.AlreadyFed:
                    ShowKey(TextKeys.NoticePetAlreadyFed);
                    break;
                case PetNoticeKind.NotFood:
                    ShowKey(TextKeys.NoticePetNotFood);
                    break;
                case PetNoticeKind.Sulking:
                    ShowKey(TextKeys.NoticePetSulking);
                    break;
                case PetNoticeKind.Follows:
                    ShowKey(TextKeys.NoticePetFollows);
                    break;
                case PetNoticeKind.Stays:
                    ShowKey(TextKeys.NoticePetStays);
                    break;
                case PetNoticeKind.Hearts:
                    ShowFormat(TextKeys.NoticePetHearts, message.Value.ToString(CultureInfo.InvariantCulture), message.Max.ToString(CultureInfo.InvariantCulture));
                    break;
            }
        }

        private void OnAlmanacRewardClaimed(AlmanacRewardClaimed message)
        {
            ShowKey(TextKeys.NoticeKeepsake);
        }

        // 온 자리에서 띄우지 않는다. 기다리게만 두고 Advance 가 판이 비었을 때 띄운다. 빈 id 는 수에도 들지 않는다.
        private void OnAlmanacItemDiscovered(AlmanacItemDiscovered message)
        {
            if (string.IsNullOrEmpty(message.ItemId))
            {
                return;
            }

            if ((_waiting & Waiting.NewEntry) == 0)
            {
                _waiting |= Waiting.NewEntry;
                _waitingEntryId = message.ItemId;
                _waitingEntryCount = 0;
            }

            _waitingEntryCount++;
        }

        // 부스를 탭했을 때와 창의 버튼이 눌렸을 때, 그리고 전날에 하루 한 번 온다. 수가 든 글자는 여기서 만든다. 모르는 종류는 아무것도 띄우지 않는다.
        private void OnFestivalNotice(FestivalNotice message)
        {
            switch (message.Kind)
            {
                case FestivalNoticeKind.Next:
                    ShowFestivalNext(message.Season, message.Value);
                    break;
                case FestivalNoticeKind.OpensAt:
                    ShowFormat(TextKeys.NoticeFestivalOpensAt, ClockTextFormatter.FormatTime(message.Value));
                    break;
                case FestivalNoticeKind.Over:
                    ShowKey(TextKeys.NoticeFestivalOver);
                    break;
                case FestivalNoticeKind.Bought:
                    ShowKey(TextKeys.NoticeBought);
                    break;
                case FestivalNoticeKind.NoTickets:
                    ShowKey(TextKeys.NoticeFestivalNoTickets);
                    break;
                case FestivalNoticeKind.Eve:
                    // 온 자리에서 띄우지 않는다.
                    QueueEve(message.Season);
                    break;
            }
        }

        // 언어가 바뀌면 떠 있던 안내는 내린다 (옛 언어의 글자를 새 언어로 다시 만들 길이 없다). 기다리는 안내는 글자로 기다리지 않으므로 손대지 않는다.
        private void OnLocaleChanged(Locale locale)
        {
            RequeueCoveredHint();
            HidePlate();
        }

        // 정산 판이 뜨면 (HUD 가 꺼지면) 떠 있던 안내는 내린다: 어두워지는 동안 보였고, 아침까지 남기면 어제의 말이 된다. 한 번 일러 주는 안내는 읽을 시간을 못 채웠으면 다시 줄을 선다.
        // 그 뒤에 온 안내는 시간이 흐르지 않은 채 기다렸다가 HUD 가 돌아온 뒤에 제 시간만큼 뜬다.
        private void OnHudShownChanged(HudShownChanged message)
        {
            _isHudHidden = !message.IsShown;
            if (_isHudHidden)
            {
                RequeueCoveredHint();
                HidePlate();
            }
        }

        private void HidePlate()
        {
            _plate.SetActive(false);
            _remainingSeconds = 0f;
            _shownKey = null;
        }

        // 날이 넘어가면 기다리던 전날 안내를 버린다. 축제의 날이나 그 뒤에 "내일" 이라고 뜨지 않는다. 이미 뜬 안내는 그대로 둔다.
        // 막힌 사람에게 주던 말도 버린다 (M10h S8): 밤이 HUD 를 끄며 다시 줄을 세운 어제의 "어떻게" 는 아침의 목표와 맞지 않는다. 아침에도 막혀 있으면 안내의 주인이 다시 준다.
        // 첫 만남의 한 줄은 그 주인 (GuideLines) 이 같은 때에 거둔다. 일꾼의 한 번뿐인 말은 다음 날에도 맞아 그대로 기다린다.
        // 잠, 강제 취침, 자리를 비운 사이의 날마다 온다.
        private void OnDayStarted(DayStarted message)
        {
            _waiting &= ~Waiting.FestivalEve;
            _waiting &= ~Waiting.GuideHint;
        }

        // 전날 안내는 떠 있는 안내를 덮지 않는다. 계절만 적어 두고 Advance 가 판이 비었을 때 띄운다.
        // 그 계절의 축제가 설정에 없으면 아무것도 하지 않는다 (범위 밖의 계절도 같다).
        private void QueueEve(Season season)
        {
            if (_festival.GetFestival(season) == null)
            {
                return;
            }

            _waiting |= Waiting.FestivalEve;
            _waitingEveSeason = season;
        }

        // 기다리던 새 항목을 한 번에 띄운다: "New: 이름", 둘 이상이면 뒤에 " +나머지 수". 글자는 알림마다 한 번 만든다.
        private void ShowNewEntry()
        {
            string name = GameText.Get(GameText.CurrentTable(), TextKeys.ItemName(_waitingEntryId));
            if (_waitingEntryCount > 1)
            {
                ShowFormat(
                    TextKeys.NoticeNewEntryMore,
                    name,
                    (_waitingEntryCount - 1).ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                ShowFormat(TextKeys.NoticeNewEntry, name);
            }
        }

        // "Next fair: 날짜". 날짜는 시계와 같은 서식이다.
        private void ShowFestivalNext(Season season, int dayOfSeason)
        {
            StringTable table = GameText.CurrentTable();
            Show(
                TextKeys.NoticeFestivalNext,
                GameText.Format(table, TextKeys.NoticeFestivalNext, ClockTextFormatter.FormatDate(table, season, dayOfSeason)));
        }

        // 고정 문구. 표에서 그때 꺼낸다 (담아 두지 않는다).
        private void ShowKey(string key)
        {
            Show(key, GameText.Get(GameText.CurrentTable(), key));
        }

        private void ShowFormat(string key, string arg0)
        {
            Show(key, GameText.Format(GameText.CurrentTable(), key, arg0));
        }

        private void ShowFormat(string key, string arg0, string arg1)
        {
            Show(key, GameText.Format(GameText.CurrentTable(), key, arg0, arg1));
        }

        // 한 번 일러 주는 안내를 줄에서 빼고 띄운다. 보통의 안내보다 오래 떠 있다.
        private void ShowHint(Waiting hint, string key)
        {
            _waiting &= ~hint;
            ShowKey(key);
            _shownHint = hint;
            _remainingSeconds = _settings.HintSeconds;
        }

        // 떠 있는 것이 한 번 일러 주는 안내인데 읽을 시간을 못 채웠으면 다시 줄에 넣는다 (덮는 안내가 내려간 뒤에 다시 뜬다). 첫 만남의 한 줄만 그 시간이 더 길다.
        private void RequeueCoveredHint()
        {
            float readSeconds = _shownHint == Waiting.GuideLine ? _guide.LineReadSeconds : _settings.HintMinSeconds;
            if (_plate.activeSelf && (_shownHint & Hints) != 0 && _shownSeconds < readSeconds)
            {
                _waiting |= _shownHint;
            }

            _shownHint = Waiting.None;
        }

        // 키와 글자 -> 판 켜기 -> 남은 시간. 떠 있는 중에 다시 오면 글자를 바꾸고 시간을 처음부터 다시 잰다.
        private void Show(string key, string text)
        {
            RequeueCoveredHint();
            _shownKey = key;
            _shownSeconds = 0f;
            _label.text = text;
            _plate.SetActive(true);
            _remainingSeconds = _settings.NoticeSeconds;
        }
    }
}
