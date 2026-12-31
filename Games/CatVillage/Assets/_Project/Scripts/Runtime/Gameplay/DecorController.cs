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
    /// 세이브 섹션 "decor" 의 주인. 집에서 동작 한 번으로 앞 칸에 가구를 놓거나 거두고, 집에 들어설 때마다 놓인 조각을 그 지역의 꾸미기 층에 칠하고 그 칸을 막는다.
    /// 놓기의 규칙은 DecorLayout 이, 복원 검증은 DecorSaveCodec 이 갖는다. 지역 프리팹은 상태를 갖지 않는다.
    /// 집을 넓혔는지(단계)도 여기서 저장하고, 깨어날 때 월드에 알려 첫 지역이 넓힌 프리팹으로 뜨게 한다.
    /// 가구를 재화로 사고 재료로 만드는 것도 여기서 한다 (재료를 빼고 넣는 것은 가방이 한 번에 한다). 가구 창 하나를 가게와 작업대의 두 모양으로 채워 띄운다.
    /// 창은 가구도 레시피도 재화도 모른다. 창에서 오는 것은 줄 번호 하나고, 창이 닫혀 있을 때의 주문은 버린다.
    /// 첫 아침의 선물도 여기서 준다 (M10h): 안내를 끈 사람도 받아야 해서 안내가 아니라 가구의 주인이 준다.
    /// 집을 넓히는 것은 가게의 마지막 줄에서 한 번만 산다. 두 번 눌러야 사지고, 집 안에서는 사지지 않는다 (떠 있는 집을 갈아 끼우지 않는다).
    /// </summary>
    public sealed class DecorController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "decor";
        private const int SaveSectionVersion = 1;

        // 한 번 거둘 때 가방에 드는 수. 놓을 때는 TryConsumeSelected 가 하나를 뺀다.
        private const int ReturnedPerPickup = 1;

        // 한 번 살 때 가방에 드는 수.
        private const int BoughtPerOrder = 1;

        // 선물의 수.
        private const int GiftCount = 1;

        // 가게의 줄은 값 칸을 하나만 쓴다 (동전과 값).
        private const int PriceSlotCount = 1;
        private const int PriceSlot = 0;

        // 집을 아직 넓히지 않았을 때 가게의 가구 줄 뒤에 붙는 줄의 수.
        private const int ExpansionRowCount = 1;

        // 빈 자리의 레시피의 줄이 켜는 값 칸의 수.
        private const int NoCostSlots = 0;

        // 칸 (x, y) 의 가운데는 격자 좌표로 (x + 0.5, y + 0.5) 다.
        private const float HalfCell = 0.5f;

        // 집을 넓힐지 한 번 더 묻는 확인의 열쇠. 확인하는 것이 하나라 글자도 하나다.
        private const string ExpandConfirmKey = "HomeExpansion";

        [SerializeField] private DecorSettings _settings;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private CatMover _player;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private FurniturePanel _panel;

        // 집을 넓히기 전의 확인. 처음 누르면 묻기만 하고, 정해진 시간 안에 다시 누르면 넓힌다. 저장하지 않는다.
        private readonly EatConfirm _expandConfirm = new EatConfirm();

        private EventBus _bus;
        private SaveSystem _saves;
        private Func<string, int> _placementOf;
        private Func<int, DecorLayout> _createLayout;
        private DecorLayout _layout;
        private int _level = DecorSettings.BaseLevel;

        // 창이 떠 있는 동안만 None 이 아니다. 저장하지 않는다.
        private Mode _mode = Mode.None;

        /// <summary>집의 단계. 0 이면 처음 집, 1 이면 넓힌 집.</summary>
        public int HomeLevel => _level;

        /// <summary>집에 놓인 조각의 수.</summary>
        public int PieceCount => _layout.Count;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 델리게이트는 한 번만 만든다. 판정과 복원이 같은 것을 쓴다.
            _placementOf = _settings.GetPlacement;
            _createLayout = CreateLayout;

            // 섹션이 없으면(새 게임, 꾸미기가 생기기 전의 저장) 이 빈 처음 집이 그대로 쓰인다.
            _level = DecorSettings.BaseLevel;
            _layout = CreateLayout(DecorSettings.BaseLevel);

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그릴 지역은 아직 없다. 그림은 집의 RegionEntered 가 그린다.
            _saves.Register(this);

            // 복원된 단계를 쓴다. 모든 Awake 는 월드가 첫 지역을 띄우는 Start 보다 앞이라, 첫 지역이 넓힌 프리팹으로 뜬다.
            if (_level > DecorSettings.BaseLevel)
            {
                _world.ExpandRegion(_worldDefinition.HomeRegion.Id);
            }
        }

        private void OnEnable()
        {
            _bus.Subscribe<DayStarted>(OnDayStarted);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<FurnitureOrderRequested>(OnFurnitureOrderRequested);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<FurnitureOrderRequested>(OnFurnitureOrderRequested);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 칸에 놓인 조각을 찾는다 (집이 떠 있지 않아도).</summary>
        public bool TryGetPieceAt(Vector2Int cell, out DecorPiece piece)
        {
            return _layout.TryGetAt(cell, out piece);
        }

        /// <summary>집의 그 칸이 문에서 걸어서 닿는 칸인가 (집이 떠 있지 않아도). 바닥이 아닌 칸과 길을 막는 조각의 칸은 false. 할당이 없다.</summary>
        public bool IsReachable(Vector2Int cell)
        {
            return _layout.IsReachable(cell);
        }

        /// <summary>
        /// 지금 지역이 집이고 그 칸에 밟는 가구가 놓여 있으면 true: 고양이가 거기서 쉴 수 있다 (M10h). spot 은 그 가구 위에서 쉬는 고양이의 발의 자리다 (가로는 칸의 가운데).
        /// 전환 중이면 false. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool TryGetRestSpot(Vector2Int cell, out Vector3 spot)
        {
            spot = default;
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning || region.Id != _worldDefinition.HomeRegion.Id
                || !_layout.TryGetAt(cell, out DecorPiece piece) || !piece.IsWalkable)
            {
                return false;
            }

            // 복원이 모르는 id 를 버리므로 늘 있다.
            int index = _settings.IndexOf(piece.ItemId);
            if (index < 0)
            {
                return false;
            }

            var feet = new Vector2(cell.x + HalfCell, cell.y + _settings.GetRestFeet(index));
            spot = region.GridToWorld(feet, _player.transform.position.z);
            return true;
        }

        /// <summary>
        /// 지금 지역이 집이고 그 칸에 꾸미기의 할 일이 있으면 true: 조각이 있는 칸(무엇을 골랐든 거둔다)이거나,
        /// 가구를 골랐고 그 칸이 열린 바닥이고 고양이가 선 칸이 아니다 (놓기의 시도. 길을 막는가는 UseAt 이 본다). 아무것도 바꾸지 않는다.
        /// </summary>
        public bool CanUseAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning || region.Id != _worldDefinition.HomeRegion.Id)
            {
                return false;
            }

            if (_layout.TryGetAt(cell, out _))
            {
                return true;
            }

            ItemDefinition held = _inventory.SelectedItem;
            if (held == null || held.Kind != ItemKind.Furniture)
            {
                return false;
            }

            return _layout.IsOpen(cell) && cell != region.WorldToCell(_player.transform.position);
        }

        /// <summary>
        /// 지금 지역(집)의 그 칸에 놓인 조각을 거두거나, 고른 가구를 놓는다. 거리는 보지 않는다. 배치가 바뀌었으면 true.
        /// 거둔 조각은 가방에 들어가 고른 칸이 된다 (다음 누름이 빈 바닥에 그것을 놓는다).
        /// 가방이 가득 차 거두지 못하면 InventoryFull 을, 길이 막혀 놓지 못하면 PlacementBlocked 를 내고 false. 그때는 가방도 조각도 그림도 길도 그대로다.
        /// 바뀌었으면 DecorMoved 를 하나 낸다.
        /// </summary>
        public bool UseAt(Vector2Int cell)
        {
            // 판정부터 그리기까지 await 가 없다. 배치와 가방이 반쯤 바뀐 채로 저장될 틈이 없다.
            if (!CanUseAt(cell))
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            if (_layout.TryGetAt(cell, out DecorPiece piece))
            {
                return PickUp(region, cell, piece);
            }

            // CanUseAt 이 가구를 골랐음을 봤다.
            ItemDefinition held = _inventory.SelectedItem;
            if (_layout.Check(held.Id, cell) != DecorCheck.Ok)
            {
                _bus.Publish(new PlacementBlocked());
                return false;
            }

            // 놓인 뒤에만 가방에서 뺀다 (심기와 같다).
            _layout.Place(held.Id, cell);
            _inventory.TryConsumeSelected();
            int index = _settings.IndexOf(held.Id);
            region.SetDecorTile(cell, _settings.GetTile(index), !_settings.IsWalkable(index));
            _bus.Publish(new DecorMoved(held.Id, region.CellToWorld(cell), true));
            return true;
        }

        /// <summary>
        /// 가게의 그 줄의 가구 하나를 산다: 재화가 정확히 값만큼 줄고 그 가구가 가방에 하나 든다. 창이 닫혀 있어도 된다.
        /// 재화가 모자라면 아무것도 하지 않고 false (가방이 가득 차 있어도 안내가 없다). 재화는 있는데 가방에 자리가 없으면 InventoryFull 을 내고 false.
        /// 샀으면 떠 있는 창을 다시 채우고 FurnitureBought 를 내고 true. 범위 밖의 줄은 false.
        /// </summary>
        public bool Buy(int shopRow)
        {
            int index = _settings.GetShopFurniture(shopRow);
            if (index < 0)
            {
                return false;
            }

            ItemDefinition item = _settings.GetFurniture(index);
            int price = _settings.GetPrice(index);

            // 버튼이 꺼져 있을 때다. 안내도 내지 않는다. 판정의 순서는 값, 그다음 자리다.
            if (item == null || _economy.Coins < price)
            {
                return false;
            }

            if (!_inventory.CanAdd(item, BoughtPerOrder))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 자리를 확인한 뒤에 내므로 재화만 줄고 가구가 안 드는 일이 없다.
            if (!_economy.TrySpend(price))
            {
                return false;
            }

            // 산 가구가 골라진 빈 칸에 들어와 고른 것이 되지 않게 한다 (다음 동작이 그것을 놓는다).
            DropEmptySelection();
            _inventory.TryAdd(item, BoughtPerOrder);
            Refresh();
            _bus.Publish(new FurnitureBought());
            return true;
        }

        /// <summary>그 레시피의 재료가 가방에 다 있으면 true (자리는 보지 않는다). 범위 밖의 번호와 빈 자리의 레시피는 false.</summary>
        public bool CanCraft(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= _settings.RecipeCount)
            {
                return false;
            }

            RecipeDefinition recipe = _settings.GetRecipe(recipeIndex);
            if (recipe == null || recipe.Result == null || recipe.IngredientCount < 1)
            {
                return false;
            }

            int lineCount = recipe.IngredientCount;
            for (int i = 0; i < lineCount; i++)
            {
                ItemDefinition ingredient = recipe.GetIngredient(i);
                if (ingredient == null || _inventory.CountOf(ingredient.Id) < recipe.GetCount(i))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 그 레시피로 가구 하나를 만든다: 재료가 빠지고 가구 하나가 들어온다 (전부 아니면 전무). 창이 닫혀 있어도 된다.
        /// 재료가 모자라면 아무것도 하지 않고 false. 재료는 있는데 만든 뒤의 가방에 자리가 없으면 InventoryFull 을 내고 false.
        /// 만들었으면 핫바의 선택을 풀고 떠 있는 창을 다시 채우고 FurnitureCrafted 를 내고 true. 범위 밖의 번호는 false.
        /// </summary>
        public bool Craft(int recipeIndex)
        {
            // 버튼이 꺼져 있을 때다. 안내도 내지 않는다.
            if (!CanCraft(recipeIndex))
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재료는 있으므로 실패는 자리가 없다는 뜻이다. 그때 가방은 그대로다.
            if (!_inventory.TryExchange(_settings.GetRecipe(recipeIndex)))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            // 고른 재료 칸이 비고 그 칸에 가구가 들어오면 고른 것이 가구가 된다. 창을 닫고 누른 탭이 그것을 놓지 않게 선택을 푼다.
            int selected = _inventory.SelectedIndex;
            if (selected != Inventory.NoSelection)
            {
                _inventory.ToggleSelection(selected);
            }

            Refresh();
            _bus.Publish(new FurnitureCrafted());
            return true;
        }

        /// <summary>
        /// 집을 한 번 넓힌다: 재화가 정확히 값만큼 줄고 단계가 1 이 된다. 조각의 아이템과 칸과 순서는 그대로다. 되돌릴 수 없다. 창이 닫혀 있어도 된다.
        /// 이미 넓혔거나, 고양이가 집 안에 있거나, 재화가 모자라면 아무것도 하지 않고 false (안내도 없다).
        /// 처음 누른 것이면 ExpandConfirmNeeded 를 내고 false. 정해진 시간 안에 다시 누르면 넓히고 떠 있는 창을 다시 채우고 HomeExpanded 를 내고 true.
        /// 넓힌 집은 다음에 집에 들어설 때 뜬다.
        /// </summary>
        public bool Expand()
        {
            // 한 번뿐이다.
            if (_level >= DecorSettings.ExpandedLevel)
            {
                return false;
            }

            // 떠 있는 집을 갈아 끼우지 않는다.
            RegionDefinition home = _worldDefinition.HomeRegion;
            Region current = _world.CurrentRegion;
            if (current != null && current.Id == home.Id)
            {
                return false;
            }

            // 버튼이 꺼져 있을 때다. 살 수 없는 것은 묻지도 않는다.
            int price = _settings.ExpansionPrice;
            if (_economy.Coins < price)
            {
                return false;
            }

            // 창이 떠 있는 동안 게임의 시계는 멈춰 있다. 확인은 배속과 정지에 상관없는 실제 시간으로 잰다.
            if (!_expandConfirm.Request(ExpandConfirmKey, true, Time.unscaledTime, _settings.ExpandConfirmSeconds))
            {
                _bus.Publish(new ExpandConfirmNeeded());
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재화만 줄고 집이 그대로인 채로 저장될 틈이 없다.
            if (!_economy.TrySpend(price))
            {
                return false;
            }

            // 넓힌 집의 바닥은 처음 집의 바닥을 품는다. 그래서 잃는 조각이 없다.
            DecorLayout next = CreateLayout(DecorSettings.ExpandedLevel);
            int lost = _layout.CopyPiecesTo(next);
            if (lost > 0)
            {
                CatLog.Error("[Decor] PiecesLost: 넓힌 집에 옮기지 못한 조각이 있다: " + lost.ToString(CultureInfo.InvariantCulture), this);
            }

            _layout = next;
            _level = DecorSettings.ExpandedLevel;
            _world.ExpandRegion(home.Id);
            Refresh();
            _bus.Publish(new HomeExpanded());
            return true;
        }

        /// <summary>가구 창을 가게의 모양으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowShopAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 재화가 바뀐다. 확인도 처음부터다 (닫았다 다시 열면 한 번 더 묻는다).
            _mode = Mode.Shop;
            _expandConfirm.Clear();
            Refresh();
            try
            {
                await _panel.ShowAsync(cancellationToken);
            }
            finally
            {
                _mode = Mode.None;
            }
        }

        /// <summary>가구 창을 작업대의 모양으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowCraftAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 가방이 바뀐다.
            _mode = Mode.Craft;
            Refresh();
            try
            {
                await _panel.ShowAsync(cancellationToken);
            }
            finally
            {
                _mode = Mode.None;
            }
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(DecorSaveCodec.Capture(_level, _layout));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 집은 처음 단계에 조각이 없는 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다. 다른 MonoBehaviour 를 읽지 않는다.
            DecorSaveData data = JsonUtility.FromJson<DecorSaveData>(json);

            // 코덱이 새 배치를 만들어 돌려준다. 도중에 던져도 지금 배치는 건드려지지 않는다.
            DecorLayout restored = DecorSaveCodec.Restore(
                data, DecorSettings.ExpandedLevel, _createLayout, out int level, out int adjusted);
            _layout = restored;
            _level = level;

            // 지도나 가구가 바뀌면 정상 저장도 벗어난다. 던지지 않고 건너뛰거나 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Decor] RestoreAdjusted: 저장된 꾸미기에서 쓸 수 없는 값을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 그 단계의 빈 배치: 바닥과 비워 두는 칸이 든 것. 에셋만 읽는다 (Awake 순서에 기대지 않는다).
        private DecorLayout CreateLayout(int level)
        {
            var layout = new DecorLayout(
                _settings.GetMapWidth(level), _settings.GetMapHeight(level), _settings.DoorCell, _placementOf);
            int floorCount = _settings.GetFloorCellCount(level);
            for (int i = 0; i < floorCount; i++)
            {
                layout.MarkFloor(_settings.GetFloorCell(level, i));
            }

            // 격자 안의 바닥인 것만 표시한다. 바닥이 아닌 칸의 표시는 "비워 두는 칸이 문에서 닿는가"를 언제나 거짓으로 만든다.
            int keepClearCount = _settings.KeepClearCellCount;
            for (int i = 0; i < keepClearCount; i++)
            {
                Vector2Int cell = _settings.GetKeepClearCell(i);
                if (layout.IsFloor(cell))
                {
                    layout.MarkKeepClear(cell);
                }
            }

            return layout;
        }

        // 조각이 가방에 들어갈 때만 거둔다. 안 들어가면 배치도 가방도 그대로 두고 알리기만 한다. 거둔 가구는 고른 칸이 된다.
        private bool PickUp(Region region, Vector2Int cell, DecorPiece piece)
        {
            // 복원이 모르는 id 를 버리므로 오지 않는다.
            int index = _settings.IndexOf(piece.ItemId);
            if (index < 0)
            {
                return false;
            }

            ItemDefinition item = _settings.GetFurniture(index);
            if (!_inventory.CanAdd(item, ReturnedPerPickup))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            _layout.Remove(cell, out _);

            // 집은 것은 손에 든다 (M10h S8): 집기 -> 걷기 -> 놓기가 가방을 펴지 않고 이어진다. 월드를 누르던 때 (M10d 전) 에는 걸으려던 다음 탭이 그것을 놓아 버려 고르지 않았다.
            // 다른 것을 들고 있었어도 집은 가구로 바꿔 든다: 집에서 다음에 할 일은 그것을 놓는 것이다.
            _inventory.TryAdd(item, ReturnedPerPickup);
            Hold(item.Id);
            region.SetDecorTile(cell, null, false);
            _bus.Publish(new DecorMoved(item.Id, region.CellToWorld(cell), false));
            return true;
        }

        // 빈 칸의 선택만 푼다. 무엇이 든 칸의 선택은 그대로다 (얻은 가구가 그 칸에 들 수 없거나 같은 묶음에 쌓일 뿐이다).
        // 가구를 가방에 넣기 직전에, 넣을 수 있음을 확인한 뒤에 부른다.
        private void DropEmptySelection()
        {
            int selected = _inventory.SelectedIndex;
            if (selected != Inventory.NoSelection && _inventory.GetCount(selected) == 0)
            {
                _inventory.ToggleSelection(selected);
            }
        }

        // 창이 닫혀 있으면 아무것도 하지 않는다 (닫힌 창의 글자는 그대로 두고, 여는 쪽이 열 때 채운다).
        // 줄이나 값 칸이 모자라면 창이 오류를 남기고, 여기서는 있는 칸까지만 채운다.
        private void Refresh()
        {
            switch (_mode)
            {
                case Mode.Shop:
                    RefreshShop();
                    break;
                case Mode.Craft:
                    RefreshCraft();
                    break;
            }
        }

        // 가게의 모양: 값이 있는 가구마다 한 줄, 값 칸 하나(동전과 값). 재화가 값 이상일 때만 버튼이 켜진다.
        // 집을 아직 넓히지 않았으면 그 뒤에 넓히기의 줄이 하나 더 있다 (같은 모양이다).
        private void RefreshShop()
        {
            int coins = _economy.Coins;
            StringTable table = GameText.CurrentTable();
            string buyText = GameText.Get(table, TextKeys.CommonBuy);
            _panel.SetTitle(GameText.Get(table, TextKeys.FurnitureShopTitle));
            _panel.SetCoins(coins);

            int shopCount = _settings.ShopCount;
            int rows = Mathf.Min(shopCount, _panel.RowCapacity);
            bool hasPriceSlot = _panel.CostSlotsPerRow > PriceSlot;
            bool canExpand = _level < DecorSettings.ExpandedLevel;
            _panel.SetRowCount(canExpand ? shopCount + ExpansionRowCount : shopCount);
            for (int i = 0; i < rows; i++)
            {
                int index = _settings.GetShopFurniture(i);
                ItemDefinition item = _settings.GetFurniture(index);
                int price = _settings.GetPrice(index);
                bool isEnough = coins >= price;
                _panel.SetRow(i, item == null ? null : item.Icon, PriceSlotCount, buyText, item != null && isEnough);
                if (hasPriceSlot)
                {
                    _panel.SetCost(i, PriceSlot, _settings.CoinIcon, FurniturePanel.FormatPrice(price), isEnough);
                }
            }

            // 넓히기의 줄은 가구의 줄 바로 다음이다.
            if (canExpand && shopCount < _panel.RowCapacity)
            {
                int expansionPrice = _settings.ExpansionPrice;
                bool isEnough = coins >= expansionPrice;
                _panel.SetRow(shopCount, _settings.ExpansionIcon, PriceSlotCount, buyText, isEnough);
                if (hasPriceSlot)
                {
                    _panel.SetCost(shopCount, PriceSlot, _settings.CoinIcon, FurniturePanel.FormatPrice(expansionPrice), isEnough);
                }
            }
        }

        // 작업대의 모양: 레시피마다 한 줄, 재료마다 값 칸 하나(재료의 그림과 "가진 수/필요 수"). 재료가 다 있을 때만 버튼이 켜진다.
        private void RefreshCraft()
        {
            StringTable table = GameText.CurrentTable();
            string makeText = GameText.Get(table, TextKeys.FurnitureMake);
            _panel.SetTitle(GameText.Get(table, TextKeys.FurnitureCraftTitle));
            _panel.SetCoins(_economy.Coins);

            int recipeCount = _settings.RecipeCount;
            int rows = Mathf.Min(recipeCount, _panel.RowCapacity);
            _panel.SetRowCount(recipeCount);
            for (int i = 0; i < rows; i++)
            {
                RecipeDefinition recipe = _settings.GetRecipe(i);
                if (recipe == null || recipe.Result == null)
                {
                    _panel.SetRow(i, null, NoCostSlots, makeText, false);
                    continue;
                }

                int lineCount = recipe.IngredientCount;
                int slots = Mathf.Min(lineCount, _panel.CostSlotsPerRow);
                _panel.SetRow(i, recipe.Result.Icon, lineCount, makeText, CanCraft(i));
                for (int k = 0; k < slots; k++)
                {
                    ItemDefinition ingredient = recipe.GetIngredient(k);
                    int need = recipe.GetCount(k);
                    if (ingredient == null)
                    {
                        _panel.SetCost(i, k, null, FurniturePanel.FormatCount(0, need), false);
                    }
                    else
                    {
                        int have = _inventory.CountOf(ingredient.Id);
                        _panel.SetCost(i, k, ingredient.Icon, FurniturePanel.FormatCount(have, need), have >= need);
                    }
                }
            }
        }

        // 줄 번호의 뜻은 떠 있는 창의 모양이 정한다. 창이 닫혀 있을 때의 주문은 버린다.
        // 꺼진 버튼의 주문이 와도 값과 자리와 재료는 Buy 와 Craft 와 Expand 가 다시 본다.
        private void OnFurnitureOrderRequested(FurnitureOrderRequested message)
        {
            switch (_mode)
            {
                case Mode.Shop:
                    // 가구의 줄 바로 다음이 넓히기의 줄이다. 넓힌 뒤에는 그 줄이 없고, 주문이 와도 Expand 가 거절한다.
                    if (message.Row < _settings.ShopCount)
                    {
                        Buy(message.Row);
                    }
                    else if (message.Row == _settings.ShopCount)
                    {
                        Expand();
                    }

                    break;
                case Mode.Craft:
                    Craft(message.Row);
                    break;
            }
        }

        // 첫 아침의 선물. 날을 넘기는 동기 구간 안이라 가방과 배치와 날짜가 같은 저장에 실린다. 그날의 DayStarted 는 저장마다 한 번뿐이라 (새 게임의 첫날과 이어하기에는 없다) 받았다는 표시가 없어도 두 번 오지 않는다.
        private void OnDayStarted(DayStarted message)
        {
            ItemDefinition gift = _settings.Gift;
            if (message.Day != _settings.GiftDay || gift == null)
            {
                return;
            }

            if (_inventory.CanAdd(gift, GiftCount))
            {
                _inventory.TryAdd(gift, GiftCount);
                Hold(gift.Id);
            }
            else if (!TryLayGift(gift.Id))
            {
                // 가방도 후보 칸도 다 찼다. 첫 밤에는 그만한 가구를 모을 수 없다.
                CatLog.Error("[Decor] GiftLost: 선물을 둘 자리가 없다: " + gift.Id, this);
                return;
            }

            // 정산 없이 날만 넘기는 쪽 (시험, 뒤에 생길 흐름) 에서도 선물은 준다. 줄은 수 줄들에 섞지 않고 제 줄로, 받은 것의 그림과 함께 보인다 (M10h S8).
            if (message.Summary != null)
            {
                message.Summary.SetGift(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineGift), gift.Icon);
            }
        }

        // 그 가구가 든 첫 칸을 고른다. 사거나 만든 가구는 고르지 않지만 (창을 닫은 다음 누름이 놓아 버린다) 선물과 집은 가구는 골라 둔다:
        // 선물은 다음 누름이 놓는 것이 가르치려는 것이고, 집은 가구는 옮기려고 집은 것이다.
        private void Hold(string itemId)
        {
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetItemId(i) != itemId)
                {
                    continue;
                }

                // 고른 칸을 다시 고르면 풀린다. 골라진 빈 칸에 들어왔으면 이미 든 것이다.
                if (_inventory.SelectedIndex != i)
                {
                    _inventory.ToggleSelection(i);
                }

                return;
            }
        }

        // 가방이 찼을 때: 후보 칸 가운데 빈 첫 칸에 놓는다. 플레이어가 놓은 것이 아니므로 DecorMoved 는 내지 않는다.
        private bool TryLayGift(string itemId)
        {
            for (int i = 0; i < _settings.GiftCellCount; i++)
            {
                Vector2Int cell = _settings.GetGiftCell(i);
                if (!_layout.Place(itemId, cell))
                {
                    continue;
                }

                // 이미 집에 있으면 (침대에서 잤거나 막 옮겨졌다) 집에 들어서는 소식이 다시 오지 않는다. 밖이면 들어설 때 칠한다.
                Region region = _world.CurrentRegion;
                if (region != null && region.Id == _worldDefinition.HomeRegion.Id)
                {
                    int index = _settings.IndexOf(itemId);
                    region.SetDecorTile(cell, _settings.GetTile(index), !_settings.IsWalkable(index));
                }

                return true;
            }

            return false;
        }

        // 새로 띄운 집의 꾸미기 층은 비어 있다. 조각을 전부 칠하고 그 칸을 막는다.
        // 전환 중인지 보지 않는다: 걸어서 문을 지나면 이 이벤트가 전환 도중에 온다.
        private void OnRegionEntered(RegionEntered message)
        {
            if (message.RegionId != _worldDefinition.HomeRegion.Id)
            {
                return;
            }

            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            int count = _layout.Count;
            for (int i = 0; i < count; i++)
            {
                DecorPiece piece = _layout.GetPiece(i);
                int index = _settings.IndexOf(piece.ItemId);
                if (index < 0)
                {
                    continue;
                }

                region.SetDecorTile(piece.Cell, _settings.GetTile(index), !piece.IsWalkable);
            }

            // 조각 위거나, 가구에 둘러싸인 빈 칸이거나, 바닥 밖이다 (손으로 고친 저장). 문이나 침대 옆으로 들어온 때에는 오지 않는다.
            Vector2Int cat = region.WorldToCell(_player.transform.position);
            if (!_layout.IsReachable(cat))
            {
                CatLog.Warn("[Decor] CatMoved: 고양이가 문에서 닿지 않는 칸에 있어 깨는 자리로 옮긴다: " + cat, this);
                _world.PlaceAtWakeSpot();
            }
        }

        // 가구 창의 두 모양. 줄 번호를 가게의 줄로 읽을지 레시피의 번호로 읽을지를 정한다.
        private enum Mode
        {
            None,
            Shop,
            Craft,
        }
    }
}
