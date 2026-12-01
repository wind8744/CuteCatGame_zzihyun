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
    /// 세이브 섹션 "decor" 의 주인. 집에서 탭 한 번으로 가구를 놓거나 거두고, 집에 들어설 때마다 놓인 조각을 그 지역의 꾸미기 층에 칠하고 그 칸을 막는다.
    /// 놓기의 규칙은 DecorLayout 이, 복원 검증은 DecorSaveCodec 이 갖는다. 지역 프리팹은 상태를 갖지 않는다.
    /// 집을 넓혔는지(단계)도 여기서 저장하고, 깨어날 때 월드에 알려 첫 지역이 넓힌 프리팹으로 뜨게 한다.
    /// </summary>
    public sealed class DecorController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "decor";
        private const int SaveSectionVersion = 1;

        // 한 번 놓을 때 고른 칸에서 빠지는 수와, 한 번 거둘 때 가방에 드는 수.
        private const int PlacedPerUse = 1;
        private const int ReturnedPerPickup = 1;

        [SerializeField] private DecorSettings _settings;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private CatMover _player;

        private EventBus _bus;
        private SaveSystem _saves;
        private Func<string, int> _placementOf;
        private Func<int, DecorLayout> _createLayout;
        private DecorLayout _layout;
        private int _level = DecorSettings.BaseLevel;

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
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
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
        /// 가방이 가득 차 거두지 못하면 InventoryFull 을, 길이 막혀 놓지 못하면 PlacementBlocked 를 내고 false. 그때는 가방도 조각도 그림도 길도 그대로다.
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
            return true;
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

        // 조각이 가방에 들어갈 때만 거둔다. 안 들어가면 배치도 가방도 그대로 두고 알리기만 한다.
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

            // 거둔 가구가 골라진 빈 칸에 들어와 고른 것이 되지 않게 한다 (걸으려던 다음 탭이 그것을 놓는다).
            DropEmptySelection();
            _inventory.TryAdd(item, ReturnedPerPickup);
            region.SetDecorTile(cell, null, false);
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
    }
}
