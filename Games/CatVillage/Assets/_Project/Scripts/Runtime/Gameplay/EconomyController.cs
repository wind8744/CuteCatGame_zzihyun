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
    /// 세이브 섹션 "economy" 의 주인. 재화와 출하 상자를 갖고, 가방의 수확물을 상자로 옮기고, 하루가 끝나면 상자를 팔아 정산 줄을 더하고,
    /// 가게에서 산 것을 가방에 넣는다. 재화가 바뀌면 버스로 알린다. 규칙은 Wallet 과 Shipment 가, 복원 검증은 EconomySaveCodec 이 갖는다.
    /// 출하와 구매는 버스의 요청으로만 일어난다. 가게는 지금 계절에 파는 것만 판다.
    /// 구매는 수확물이 들어갈 칸(비었거나 수확물이 든 칸)을 가방에 하나 이상 남긴다.
    /// </summary>
    public sealed class EconomyController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "economy";
        private const int SaveSectionVersion = 1;
        private const string ShippedLabel = "Shipped";
        private const string EarnedLabel = "Earned";

        // Buy 한 번에 사는 수.
        private const int BoughtPerTap = 1;

        // 구매 뒤에도 남아야 하는 "비었거나 수확물이 든 칸"의 수.
        // 씨앗과 도구는 사는 길로만 들어오고 가방에서 나가는 길이 없다. 그런 칸이 없어지면 수확도 출하도 못 해 영영 풀리지 않는다.
        private const int ReservedHarvestSlots = 1;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private SeasonSettings _seasons;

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

        // 가방의 수확물을 전부 상자로 옮긴다. 잠금이 없다: 요청은 고양이가 상자 옆에 도착했을 때(입력이 살아 있을 때)만 오고,
        // await 가 없는 한 번의 호출이라 반쯤 옮긴 채로 저장될 틈이 없다.
        private void OnShipRequested(ShipRequested message)
        {
            int moved = 0;
            int slotCount = _inventory.SlotCount;
            for (int i = 0; i < slotCount; i++)
            {
                string itemId = _inventory.GetItemId(i);
                int count = _inventory.GetCount(i);
                if (count < 1)
                {
                    continue;
                }

                // 수확물만 옮긴다. 씨앗과 도구는 가방에 남는다.
                if (!_catalog.TryGetItem(itemId, out ItemDefinition item) || item.Kind != ItemKind.Produce)
                {
                    continue;
                }

                // 가방에서 빠진 만큼만 상자에 넣는다. 아이템이 생기지도 사라지지도 않는다.
                if (!_inventory.TryRemoveAt(i, count))
                {
                    continue;
                }

                _shipment.Add(itemId, count);
                moved += count;
            }

            // 0 이면 옮길 것이 없었다. 문장은 듣는 쪽이 만든다.
            _bus.Publish(new ProduceShipped(moved));
        }

        // DayCycle 이 하루를 넘기는 동기 구간 안, 저장 전에 불린다. 판매와 정산 줄이 같은 저장에 실린다.
        private void OnDayEnded(DayEnded message)
        {
            int coins = _shipment.SellAll(_sellPriceOf, out int itemCount);

            // 상한에 닿으면 값의 합보다 적게 는다. 수입 줄에는 실제로 는 만큼만 적는다.
            int earned = _wallet.Add(coins);

            // 0 이면 그 줄을 내지 않는다. 줄의 자리는 구독 순서가 아니라 순서 값이 정한다.
            DaySummary summary = message.Summary;
            if (summary != null)
            {
                if (itemCount > 0)
                {
                    summary.AddCount(ShippedLabel, itemCount, DaySummary.EconomyLineOrder);
                }

                if (earned > 0)
                {
                    summary.AddCount(EarnedLabel, earned, DaySummary.EconomyLineOrder);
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

        // 전부 아니면 전무다. 값이 모자라거나 가방에 자리가 없으면 재화도 가방도 그대로다.
        private void OnShopBuyRequested(ShopBuyRequested message)
        {
            // 가게가 지금 팔지 않는 것이다.
            if (!_catalog.TryGetItem(message.ItemId, out ItemDefinition item) || !item.IsSoldIn(_seasons.GetSeason(_day)))
            {
                return;
            }

            // 값을 먼저 본다. 그 줄의 버튼이 꺼져 있어야 할 때라 조용히 무시한다.
            // 자리를 먼저 보면 꺼져 있는 줄에 가방이 가득 찼다는 안내가 뜬다.
            if (!_wallet.CanAfford(item.BuyPrice))
            {
                return;
            }

            if (!_inventory.CanAdd(item, BoughtPerTap))
            {
                _bus.Publish(new InventoryFull());
                return;
            }

            // 새 칸을 쓰는 구매는 수확물이 들어갈 칸을 남길 때만 받는다. 이미 가진 묶음에 더해지는 구매는 칸을 쓰지 않는다.
            if (_inventory.NeedsNewSlot(item, BoughtPerTap) && CountHarvestSlots() <= ReservedHarvestSlots)
            {
                _bus.Publish(new HarvestSlotNeeded());
                return;
            }

            // 위에서 전부 확인했으므로 둘 다 성공한다. 가방이 바뀌면 가방의 주인이 스스로 핫바 이벤트를 낸다.
            _wallet.TrySpend(item.BuyPrice);
            _inventory.TryAdd(item, BoughtPerTap);
            PublishCoins();
        }

        // 수확물이 들어갈 수 있는 칸의 수: 비었거나 수확물이 든 칸. 칸을 한 번 돌고 할당이 없다.
        private int CountHarvestSlots()
        {
            int found = 0;
            int slotCount = _inventory.SlotCount;
            for (int i = 0; i < slotCount; i++)
            {
                if (_inventory.GetCount(i) < 1)
                {
                    found++;
                    continue;
                }

                if (_catalog.TryGetItem(_inventory.GetItemId(i), out ItemDefinition item) && item.Kind == ItemKind.Produce)
                {
                    found++;
                }
            }

            return found;
        }
    }
}
