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
    /// 세이브 섹션 "inventory" 의 주인. 가방(= 핫바)을 갖고, 새 게임에 시작 물품(씨앗 두 가지와 낚싯대)을 넣고, 넣기·쓰기·선택이 일어날 때마다
    /// 모든 칸의 값을 버스로 알린다. 쌓기 규칙은 Inventory 가, 복원 검증은 InventorySaveCodec 이 갖는다.
    /// </summary>
    public sealed class InventoryController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "inventory";
        // 버전 3 (M11): 모양은 버전 2 와 같고 괭이와 물뿌리개가 없다. 옛 빌드가 그 두 아이템을 다시 적지 못하게 올렸다 (ADR 0002).
        private const int SaveSectionVersion = 3;

        // 가방이 8칸이고 낚싯대가 없던 때의 저장. 이 버전까지는 읽은 뒤에 낚싯대를 넣어 준다.
        private const int LastVersionWithoutRod = 1;

        // 고른 것을 한 번 쓸 때 줄어드는 수 (씨앗 하나).
        private const int ConsumedPerUse = 1;

        // 레시피 한 번에 들어오는 결과의 수.
        private const int ResultPerExchange = 1;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private GameSettings _settings;

        private EventBus _bus;
        private SaveSystem _saves;
        private Inventory _inventory;

        // TryExchange 가 줄의 id 와 수를 옮겨 담는 버퍼. 호출마다 새로 만들지 않는다.
        private string[] _exchangeIds = new string[0];
        private int[] _exchangeCounts = new int[0];

        public int SlotCount => _inventory.SlotCount;

        /// <summary>고른 칸의 번호. 없으면 Inventory.NoSelection.</summary>
        public int SelectedIndex => _inventory.SelectedIndex;

        /// <summary>고른 칸의 아이템 정의. 고른 칸이 없거나 비었으면 null.</summary>
        public ItemDefinition SelectedItem
        {
            get
            {
                // 카탈로그는 빈 id 를 못 찾은 것으로 본다. 고른 칸이 없거나 비었으면 여기서 null 이 된다.
                return _catalog.TryGetItem(_inventory.SelectedItemId, out ItemDefinition item) ? item : null;
            }
        }

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 농사가 생기기 전의 저장) 이 가방이 그대로 쓰인다.
            _inventory = CreateStarterInventory();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그 전에 시작 물품이 든 가방이 만들어져 있어야 한다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<HotbarSlotTapped>(OnHotbarSlotTapped);
        }

        private void Start()
        {
            PublishAll();
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HotbarSlotTapped>(OnHotbarSlotTapped);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 칸의 아이템 id. 빈 칸은 빈 문자열.</summary>
        public string GetItemId(int index)
        {
            return _inventory.GetItemId(index);
        }

        /// <summary>그 칸의 수량. 빈 칸은 0.</summary>
        public int GetCount(int index)
        {
            return _inventory.GetCount(index);
        }

        /// <summary>모든 칸에 든 그 아이템의 합.</summary>
        public int CountOf(string itemId)
        {
            return _inventory.CountOf(itemId);
        }

        /// <summary>count 개가 전부 들어갈 자리가 있으면 true. 아무것도 바꾸지 않는다.</summary>
        public bool CanAdd(ItemDefinition item, int count)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            return _inventory.CanAdd(item.Id, count, item.MaxStack);
        }

        /// <summary>전부 들어갈 때만 넣는다. 넣었으면 핫바 이벤트를 내고, 이어서 들어온 것(ItemAdded)을 낸다.</summary>
        public bool TryAdd(ItemDefinition item, int count)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!_inventory.TryAdd(item.Id, count, item.MaxStack))
            {
                return false;
            }

            PublishAll();
            _bus.Publish(new ItemAdded(item.Id, count));
            return true;
        }

        /// <summary>고른 칸에서 1개를 뺀다. 뺐으면 핫바 이벤트를 낸다. 선택은 그대로다.</summary>
        public bool TryConsumeSelected()
        {
            int index = _inventory.SelectedIndex;
            if (index == Inventory.NoSelection || !_inventory.TryRemoveAt(index, ConsumedPerUse))
            {
                return false;
            }

            PublishAll();
            return true;
        }

        /// <summary>그 칸에서 count 개를 뺀다. 뺐으면 핫바 이벤트를 낸다. 0 이 되면 빈 칸이고 선택은 그대로다. 범위 밖의 번호, 1 보다 작은 수, 모자란 칸은 false.</summary>
        public bool TryRemoveAt(int index, int count)
        {
            // 가방은 범위 밖의 번호와 1 보다 작은 수에 던진다. 여기서 먼저 걸러 던지지 않게 한다.
            if (index < 0 || index >= _inventory.SlotCount || count < 1)
            {
                return false;
            }

            if (!_inventory.TryRemoveAt(index, count))
            {
                return false;
            }

            PublishAll();
            return true;
        }

        /// <summary>
        /// 레시피의 재료를 전부 빼고 결과 하나를 넣는다 (Inventory.TryExchange. 전부 아니면 전무).
        /// 바꿨으면 핫바 이벤트를 한 번 낸다. 선택은 그대로다. 재료가 모자라거나 자리가 없으면 false 이고 아무것도 바뀌지 않는다.
        /// recipe 가 null 이면 ArgumentNullException. 결과나 재료가 비어 있는 레시피는 오류를 남기고 false 다.
        /// </summary>
        public bool TryExchange(RecipeDefinition recipe)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            // 가방은 빈 줄에 던진다. 버스 핸들러에서 불리는 길이라 여기서 먼저 걸러 던지지 않게 한다.
            int lineCount = recipe.IngredientCount;
            bool isBroken = recipe.Result == null || lineCount < 1;
            for (int i = 0; i < lineCount && !isBroken; i++)
            {
                isBroken = recipe.GetIngredient(i) == null || recipe.GetCount(i) < 1;
            }

            if (isBroken)
            {
                CatLog.Error("[Inventory] RecipeBroken: 결과나 재료가 비어 있는 레시피다: " + recipe.name, this);
                return false;
            }

            // 버퍼는 모자랄 때만 새로 만든다. 짧은 레시피에서는 뒤에 앞선 레시피의 값이 남지만 앞의 lineCount 칸만 넘긴다.
            if (_exchangeIds.Length < lineCount)
            {
                _exchangeIds = new string[lineCount];
                _exchangeCounts = new int[lineCount];
            }

            for (int i = 0; i < lineCount; i++)
            {
                _exchangeIds[i] = recipe.GetIngredient(i).Id;
                _exchangeCounts[i] = recipe.GetCount(i);
            }

            if (!_inventory.TryExchange(_exchangeIds, _exchangeCounts, lineCount, recipe.Result.Id, ResultPerExchange, recipe.Result.MaxStack))
            {
                return false;
            }

            PublishAll();
            return true;
        }

        /// <summary>칸의 선택을 뒤집는다 (핫바 칸을 탭한 것과 같다). 범위 밖의 번호는 무시한다.</summary>
        public void ToggleSelection(int index)
        {
            if (index < 0 || index >= _inventory.SlotCount)
            {
                return;
            }

            _inventory.ToggleSelection(index);
            PublishAll();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(InventorySaveCodec.Capture(_inventory));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 가방은 시작 물품으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다.
            InventorySaveData data = JsonUtility.FromJson<InventorySaveData>(json);

            // 새 가방에 읽은 뒤 끝에서 바꿔 끼운다. 도중에 던져도 지금 가방은 건드려지지 않는다.
            var restored = new Inventory(_settings.BagSlotCount);
            // 버전 2 까지의 저장은 코덱이 괭이와 물뿌리개의 칸만 비운다. 낚싯대는 그 뒤에 넣어, 빈 칸을 고르는 규칙이 버전 1 그대로다.
            int adjusted = InventorySaveCodec.Restore(data, restored, _catalog.GetMaxStack, version);
            if (version <= LastVersionWithoutRod)
            {
                GrantFishingRod(restored);
            }

            _inventory = restored;

            // 아이템이 사라졌거나 최대 묶음, 가방 칸 수가 줄면 정상 저장도 벗어난다. 던지지 않고 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Inventory] RestoreAdjusted: 저장된 가방에서 쓸 수 없는 값을 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 카탈로그의 순서대로 시작 수량이 있는 아이템을 넣은 새 가방. 낚싯대는 맨 끝 칸에 따로 놓는다. 고른 칸은 없다.
        private Inventory CreateStarterInventory()
        {
            var inventory = new Inventory(_settings.BagSlotCount);
            int itemCount = _catalog.ItemCount;
            for (int i = 0; i < itemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);

                // 카탈로그의 찾기와 같은 규칙이다: 빈 자리와 id 가 없는 아이템은 건너뛴다.
                if (item == null || string.IsNullOrEmpty(item.Id) || item.StartingCount <= 0)
                {
                    continue;
                }

                // 낚싯대는 고리 뒤에 끝 칸에 넣는다.
                if (item.Kind == ItemKind.FishingRod)
                {
                    continue;
                }

                if (!inventory.TryAdd(item.Id, item.StartingCount, item.MaxStack))
                {
                    CatLog.Error("[Inventory] StarterKitOverflow: 시작 물품이 가방에 다 들어가지 않는다: " + item.Id, this);
                }
            }

            GrantFishingRod(inventory);
            return inventory;
        }

        // 가방에 낚싯대가 없으면 번호가 가장 높은 빈 칸에 하나 넣는다. 새 게임과 낚싯대가 없던 때의 저장이 함께 쓴다.
        private void GrantFishingRod(Inventory inventory)
        {
            ItemDefinition rod = null;
            int itemCount = _catalog.ItemCount;
            for (int i = 0; i < itemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                if (item != null && item.Kind == ItemKind.FishingRod && item.StartingCount > 0 && !string.IsNullOrEmpty(item.Id))
                {
                    rod = item;
                    break;
                }
            }

            if (rod == null || inventory.CountOf(rod.Id) > 0)
            {
                return;
            }

            for (int i = inventory.SlotCount - 1; i >= 0; i--)
            {
                if (inventory.GetCount(i) == 0)
                {
                    inventory.SetSlot(i, rod.Id, rod.StartingCount);
                    return;
                }
            }

            CatLog.Warn("[Inventory] RodNotGranted: 가방에 빈 칸이 없어 낚싯대를 넣지 못했다", this);
        }

        // 모든 칸의 값을 번호 순서로, 이어서 고른 칸을 한 번 낸다. 이벤트는 struct 라 할당이 없다.
        private void PublishAll()
        {
            int slotCount = _inventory.SlotCount;
            for (int i = 0; i < slotCount; i++)
            {
                _bus.Publish(new HotbarSlotChanged(i, _inventory.GetItemId(i), _inventory.GetCount(i)));
            }

            _bus.Publish(new HotbarSelectionChanged(_inventory.SelectedIndex));
        }

        // 잠금이 없다. 잠자기 흐름과 지역 전환 중에는 화면의 다른 층이 핫바를 가려 눌리지 않는다.
        private void OnHotbarSlotTapped(HotbarSlotTapped message)
        {
            ToggleSelection(message.Index);
        }
    }
}
