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
    /// 세이브 섹션 "economy" 의 주인. 재화와 출하 상자를 갖고, 가방의 수확물을 의뢰에 낼 만큼 남기고 (없으면 한 번 더 물어 고른 칸의 씨앗이나 가구, 의뢰의 것을. 팔아서 0 인 씨앗과 가구는 받지 않는다) 상자로 옮기고, 하루가 끝나면 상자를 팔아 정산 줄을 더하고,
    /// 가게에서 산 것을 가방에 넣는다. 재화가 바뀌면 버스로 알린다. 규칙은 Wallet 과 Shipment 가, 복원 검증은 EconomySaveCodec 이 갖는다.
    /// 출하와 구매는 버스의 요청으로만 일어난다. 가게는 지금 계절에 파는 것만 판다.
    /// </summary>
    public sealed class EconomyController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "economy";
        private const int SaveSectionVersion = 1;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private QuestController _quests;

        // 고른 씨앗이나 가구, 의뢰에 낼 것을 팔기 전의 확인. 저장하지 않는다.
        private readonly ShipConfirm _shipConfirm = new ShipConfirm();

        // 상자 앞에 선 동안 의뢰의 것을 남겼다고 말했다. 그 뒤의 누름만 손에 든 씨앗이나 가구의 것이다.
        private bool _isKeptTold;

        private EventBus _bus;
        private SaveSystem _saves;
        private Wallet _wallet;
        private Shipment _shipment;
        private Func<string, int> _sellPriceOf;

        // 마지막 ClockChanged 의 날짜. 구매 판정이 쓴다.
        private int _day = GameClock.FirstDay;

        public int Coins => _wallet.Coins;

        /// <summary>출하 상자에 든 아이템의 수 (모든 종류의 합).</summary>
        public int ShippedCount => _shipment.TotalCount;

        /// <summary>출하 상자에 든 것을 오늘 다 팔면 받을 재화. 할당이 없다.</summary>
        public int ShippedCoins
        {
            get
            {
                int coins = 0;
                for (int i = 0; i < _shipment.EntryCount; i++)
                {
                    coins += _shipment.GetCount(i) * _catalog.GetSellPrice(_shipment.GetItemId(i));
                }

                return coins;
            }
        }

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 경제가 생기기 전의 저장) 이 재화 0 과 빈 상자가 그대로 쓰인다.
            _wallet = new Wallet(_settings.MaxCoins);
            _shipment = new Shipment();

            // 값을 묻는 델리게이트는 여기서 한 번만 만든다. 하루가 끝날 때마다 새로 만들지 않는다.
            _sellPriceOf = _catalog.GetSellPrice;

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<ShipRequested>(OnShipRequested);
            _bus.Subscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Subscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Subscribe<ShopBuyRequested>(OnShopBuyRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void Start()
        {
            // 첫 값은 발행하는 쪽이 낸다. 듣는 쪽은 OnEnable 에서 이미 구독했다.
            PublishCoins();
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<ShipRequested>(OnShipRequested);
            _bus.Unsubscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
            _bus.Unsubscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Unsubscribe<ShopBuyRequested>(OnShopBuyRequested);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>출하 상자에 든 그 아이템의 수.</summary>
        public int CountShipped(string itemId)
        {
            return _shipment.CountOf(itemId);
        }

        /// <summary>
        /// 지금 출하 상자를 누르면 무엇을 하는지 (동작 버튼의 그림, M10f S1 나). 한 번 더 누르면 물어 둔 묶음이 팔리는 동안에는 Sell 과 그 아이템의 id,
        /// 가득 찬 가방을 펼치는 누름이면 OpensBag 이다. 그 밖에는 None (수확물을 넣거나, 팔지 묻거나, 남겼다고 말하거나, 넣을 것이 없다). 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public ActionDetail GetShipDetail(out string itemId)
        {
            itemId = null;
            if (HasFreeProduce())
            {
                return ActionDetail.None;
            }

            int slot = FindSlotToAsk();
            if (slot != Inventory.NoSelection)
            {
                string askedId = _inventory.GetItemId(slot);
                if (!_shipConfirm.IsPending(slot, askedId, _inventory.GetCount(slot), Time.unscaledTime))
                {
                    return ActionDetail.None;
                }

                itemId = askedId;
                return ActionDetail.Sell;
            }

            return FindSellableInFullBag() != 0 ? ActionDetail.OpensBag : ActionDetail.None;
        }

        /// <summary>
        /// 지금 상자를 눌러도 아무것도 나가지 않으면 true: 의뢰의 몫 말고는 넣을 수확물이 없고, 팔지 묻는 중도 아니고, 가방에 빈 칸이 있다 (M10f).
        /// 수확물을 넣은 바로 뒤 씨앗을 든 손에게 상자가 여전히 "지금 할 일" 로 보이지 않게 버튼과 꺾쇠를 옅게 한다. 할당이 없다.
        /// </summary>
        public bool IsBoxIdle()
        {
            return !HasFreeProduce() && GetShipDetail(out _) == ActionDetail.None && FindSellableInFullBag() == 0;
        }

        /// <summary>재화를 amount 만큼 낸다. 모자라면 false 를 돌려주고 그대로다. 냈으면 CoinsChanged 를 낸다. amount 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!_wallet.TrySpend(amount))
            {
                return false;
            }

            PublishCoins();
            return true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(EconomySaveCodec.Capture(_wallet, _shipment));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 재화 0 과 빈 상자로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            EconomySaveData data = JsonUtility.FromJson<EconomySaveData>(json);

            // 새 모델에 읽은 뒤 끝에서 바꿔 끼운다. 도중에 던져도 지금 재화와 상자는 건드려지지 않는다.
            var wallet = new Wallet(_settings.MaxCoins);
            var shipment = new Shipment();
            int adjusted = EconomySaveCodec.Restore(data, wallet, shipment, _catalog.GetMaxStack);
            _wallet = wallet;
            _shipment = shipment;

            // 재화의 상한이 줄거나 아이템이 사라지면 정상 저장도 벗어난다. 던지지 않고 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Economy] RestoreAdjusted: 저장된 재화나 출하 상자에서 쓸 수 없는 값을 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        private void PublishCoins()
        {
            _bus.Publish(new CoinsChanged(_wallet.Coins));
        }

        // 의뢰의 몫을 뺀 수확물이 있으면 그것만 옮긴다 (결정 201). 없으면 고른 칸의 씨앗이나 가구를, 고른 것이 그런 것이 아니면 의뢰의 것을 한 번 더 눌러야 옮긴다 (결정 195):
        // 씨앗을 든 채 온 손이 남은 씨앗을, 모으라 한 것을 말없이 팔지 않는다.
        // 잠금이 없다: 요청은 고양이가 상자 옆에 도착했을 때(입력이 살아 있을 때)만 오고,
        // await 가 없는 한 번의 호출이라 반쯤 옮긴 채로 저장될 틈이 없다.
        private void OnShipRequested(ShipRequested message)
        {
            if (HasFreeProduce())
            {
                WithdrawShipConfirm();
                _shipConfirm.NotePress(Time.unscaledTime);
                int moved = ShipProduce();
                TellShipped(moved, CountProduce());
                return;
            }

            // 의뢰의 것을 넣으러 온 손에 씨앗이 들려 있을 수 있다. 곧바로 "씨앗을 팔까" 를 물으면 넣으려던 것의 답인 줄 알고 씨앗을 판다. 남겼다는 말이 먼저다.
            int kept = CountProduce();
            if (kept > 0 && !_isKeptTold && CanSellAt(_inventory.SelectedIndex))
            {
                WithdrawShipConfirm();
                _shipConfirm.NotePress(Time.unscaledTime);
                TellShipped(0, kept);
                return;
            }

            int slot = FindSlotToAsk();
            if (slot != Inventory.NoSelection)
            {
                AskOrSell(slot);
                return;
            }

            // 가방이 가득 찼는데 고른 것이 없다. "넣을 게 없어요" 로 끝내면 가방을 비우러 온 사람이 다음에 할 일을 모른다.
            int sellable = FindSellableInFullBag();
            if (sellable != 0)
            {
                _bus.Publish(new ShipChoiceRequested(sellable));
                return;
            }

            // 0 이면 옮길 것이 없었다. 문장은 듣는 쪽이 만든다.
            _bus.Publish(new ProduceShipped(0));
        }

        private void TellShipped(int moved, int kept)
        {
            _isKeptTold = kept > 0;
            _bus.Publish(new ProduceShipped(moved, kept));
        }

        // 그 칸의 묶음: 처음이면 묻고, 물은 것에 답했으면 옮긴다.
        private void AskOrSell(int slot)
        {
            int count = _inventory.GetCount(slot);
            ShipConfirmResult result = _shipConfirm.Press(
                slot, _inventory.GetItemId(slot), count, Time.unscaledTime, _settings.ShipConfirmSeconds, _settings.ShipConfirmMinGapSeconds);
            if (result == ShipConfirmResult.Asked)
            {
                _bus.Publish(new ShipConfirmChanged(count, IsKindAt(slot, ItemKind.Produce)));
            }
            else if (result == ShipConfirmResult.Confirmed)
            {
                _bus.Publish(new ProduceShipped(ShipSlot(slot, count)));
            }
        }

        private int ShipProduce()
        {
            int moved = 0;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                int free = CountFreeAt(i);
                moved += free > 0 ? ShipSlot(i, free) : 0;
            }

            return moved;
        }

        // 그 칸에서 count 개를 상자로 옮기고 그 수를 돌려준다. 가방에서 빠진 만큼만 상자에 넣는다: 아이템이 생기지도 사라지지도 않는다. 칸을 비워도 선택은 그대로다.
        private int ShipSlot(int slot, int count)
        {
            string itemId = _inventory.GetItemId(slot);
            if (!_inventory.TryRemoveAt(slot, count))
            {
                return 0;
            }

            _shipment.Add(itemId, count);
            return count;
        }

        // 의뢰의 몫을 남기고도 옮길 수확물이 있다. 버튼이 프레임마다 묻는다.
        private bool HasFreeProduce()
        {
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (CountFreeAt(i) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // 그 칸의 수확물 가운데 의뢰의 몫이 아닌 수. 같은 것이 여러 칸이면 앞 칸부터 옮기고 뒤 칸에 남긴다.
        private int CountFreeAt(int slot)
        {
            if (!IsKindAt(slot, ItemKind.Produce))
            {
                return 0;
            }

            string itemId = _inventory.GetItemId(slot);
            return Mathf.Clamp(_inventory.CountOf(itemId) - _quests.CountWanted(itemId), 0, _inventory.GetCount(slot));
        }

        private int CountProduce()
        {
            int count = 0;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                count += IsKindAt(i, ItemKind.Produce) ? _inventory.GetCount(i) : 0;
            }

            return count;
        }

        // 의뢰의 것만 남았을 때 한 번 더 눌러 팔 묶음의 칸: 고른 씨앗이나 가구나 수확물. 고른 것이 그런 것이 아니면 첫 수확물이다.
        // 가방이 가득 찬 사람에게는 먼저 고르게 한다 (FindSellableInFullBag). 물을 것이 없으면 NoSelection.
        private int FindSlotToAsk()
        {
            int selected = _inventory.SelectedIndex;
            if (CanSellAt(selected) || (selected != Inventory.NoSelection && IsKindAt(selected, ItemKind.Produce)))
            {
                return selected;
            }

            if (FindSellableInFullBag() != 0)
            {
                return Inventory.NoSelection;
            }

            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (IsKindAt(i, ItemKind.Produce))
                {
                    return i;
                }
            }

            return Inventory.NoSelection;
        }

        // 고른 칸일 때만 상자가 받는 것: 씨앗과 가구. 도구는 받지 않는다.
        // 팔아서 0 인 것도 받지 않는다 (M10h S8): 하나뿐인 집들이 깔개와 축제·트로피 가구가 값 없이 사라진다. 묻지도 않고, 가득 찬 가방에서 팔 것으로 꼽지도 않는다.
        // 상자 앞에 선 동안 프레임마다, 가방의 칸마다 불린다 (IsBoxIdle). 정의는 한 번만 찾아 종류와 값을 함께 본다.
        private bool CanSellAt(int slot)
        {
            if (slot == Inventory.NoSelection || _inventory.GetCount(slot) < 1 || !_catalog.TryGetItem(_inventory.GetItemId(slot), out ItemDefinition item))
            {
                return false;
            }

            return (item.Kind == ItemKind.Seed || item.Kind == ItemKind.Furniture) && item.SellPrice > 0;
        }

        private bool IsKindAt(int slot, ItemKind kind)
        {
            return _inventory.GetCount(slot) > 0 && _catalog.TryGetItem(_inventory.GetItemId(slot), out ItemDefinition item) && item.Kind == kind;
        }

        // 가방에 빈 칸이 없으면 팔 수 있는 칸들의 비트, 빈 칸이 있으면 0. 자리가 있는 사람에게는 팔 것을 고르라고 하지 않는다.
        private int FindSellableInFullBag()
        {
            int slots = 0;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetCount(i) < 1)
                {
                    return 0;
                }

                slots |= CanSellAt(i) ? 1 << i : 0;
            }

            return slots;
        }

        private void WithdrawShipConfirm()
        {
            if (_shipConfirm.IsAsked)
            {
                _shipConfirm.Clear();
                _bus.Publish(ShipConfirmChanged.Withdrawn);
            }
        }

        // 다른 칸을 골랐거나 선택을 풀었다. 되돌아와도 처음부터 다시 묻는다.
        private void OnHotbarSelectionChanged(HotbarSelectionChanged message)
        {
            _isKeptTold = false;
            WithdrawShipConfirm();
        }

        // 상자 앞을 떠났거나 창이 떴다 (잠긴 동안의 제안은 "없음" 이다).
        private void OnActionOfferChanged(ActionOfferChanged message)
        {
            if (message.Kind != ActionKind.Ship)
            {
                _isKeptTold = false;
                WithdrawShipConfirm();
            }
        }

        // DayCycle 이 하루를 넘기는 동기 구간 안, 저장 전에 불린다. 판매와 정산 줄이 같은 저장에 실린다.
        private void OnDayEnded(DayEnded message)
        {
            int coins = _shipment.SellAll(_sellPriceOf, out int itemCount);

            // 상한에 닿으면 값의 합보다 적게 는다. 정산에는 실제로 는 만큼만 적는다.
            int earned = _wallet.Add(coins);

            // 0 이면 그 줄을 내지 않는다. 줄의 자리는 구독 순서가 아니라 순서 값이 정한다.
            DaySummary summary = message.Summary;
            if (summary != null)
            {
                if (itemCount > 0)
                {
                    summary.AddCount(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineShipped), itemCount, DaySummary.EconomyLineOrder);
                }

                if (earned > 0)
                {
                    // 줄이 아니다. 정산 판이 재화 그림 옆의 큰 수로 보인다.
                    summary.AddCoinsEarned(earned);
                }
            }

            if (earned > 0)
            {
                PublishCoins();
            }
        }

        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
        }

        // 전부 아니면 전무다. 값이 모자라거나 가방에 자리가 없으면 재화도 가방도 그대로다. 여러 개를 사도 같다 (몇 개만 사지 않는다).
        private void OnShopBuyRequested(ShopBuyRequested message)
        {
            int count = message.Count;
            if (count < 1)
            {
                return;
            }

            // 가게가 지금 팔지 않는 것이다.
            if (!_catalog.TryGetItem(message.ItemId, out ItemDefinition item) || !item.IsSoldIn(_seasons.GetSeason(_day)))
            {
                return;
            }

            // 값을 먼저 본다. 그 줄의 버튼이 꺼져 있어야 할 때라 조용히 무시한다.
            // 자리를 먼저 보면 꺼져 있는 줄에 가방이 가득 찼다는 안내가 뜬다. 값 × 수가 int 를 넘으면 낼 수 없는 값이다.
            long total = (long)item.BuyPrice * count;
            if (total > int.MaxValue || !_wallet.CanAfford((int)total))
            {
                return;
            }

            if (!_inventory.CanAdd(item, count))
            {
                _bus.Publish(new InventoryFull());
                return;
            }

            // 위에서 둘 다 확인했으므로 둘 다 성공한다. 가방이 바뀌면 가방의 주인이 스스로 핫바 이벤트를 낸다.
            _wallet.TrySpend((int)total);
            _inventory.TryAdd(item, count);
            PublishCoins();
            _bus.Publish(new ShopBought(item.Id, count));
        }
    }
}
