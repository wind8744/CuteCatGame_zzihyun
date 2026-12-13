using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using CatGames.CatVillage.Data;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 화면 탭을 받아 플레이어 고양이를 움직인다. 탭한 칸에 지금 고른 것으로 할 밭일이 있으면 닿는 곳에서는 그 자리에서 하고,
    /// 아니면 닿는 칸까지만 걸어가서 한다. 밭일이 없으면 그 칸까지 걸어가고, 그 칸에 상호작용 대상이 있으면 옆까지 걸어가서 실행한다.
    /// 낚시 중의 탭은 걷지 않고 줄을 당긴다. 낚싯대를 고르고 물 칸을 탭하면 닿는 곳에서는 그 자리에서, 아니면 물가까지 걸어가서 드리운다.
    /// 채집 자리에 난 것이 있는 칸을 탭하면 무엇을 골랐든 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 줍는다.
    /// 요리를 고르고 자기 칸을 탭하면 걷지 않고 먹는다.
    /// 집에서 가구를 고르고 빈 바닥을 탭하면 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 놓는다. 놓인 것을 탭하면 거둔다.
    /// 애완동물이 선 칸을 탭하면 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 먹이를 주거나 쓰다듬는다.
    /// 이 컴포넌트를 끄면 입력이 잠기고 걷던 것이 멈추고 드리운 줄이 거둬진다.
    /// 탭은 손가락마다 받는다. 한 손가락이 화면에 닿아 있어도 다른 손가락이 새로 닿으면 탭이고,
    /// 한 프레임에 여럿이 닿으면 닿은 순서대로 전부 처리한다.
    /// 누르고 걷기: 탭은 닿는 순간 위와 같이 처리하고, 마지막으로 월드를 누른 손가락 하나를 계속 본다. 그 손가락이 머물거나(평소의 이동일 때만)
    /// 끌리면 그때부터 고양이가 손가락이 가리키는 칸 쪽으로 계속 걷고, 걸어가서 하려던 일은 버린다. 떼면 지금 향하는 칸에서 멈춘다.
    /// 뗀다고 탭이 되지 않는다. UI 를 누른 손가락, 낚시 중의 누름, 입력이 잠기거나 지역이 바뀐 뒤의 손가락은 걷게 하지 않는다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 막힌 칸을 탭했을 때 주변에서 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        // 상호작용 대상이나 밭 칸에 닿았다고 보는 거리 (칸, 대각선 포함).
        private const int InteractRange = 1;

        // 물 칸에 낚싯대가 닿는 거리 (칸, 대각선 포함). 물은 막힌 칸이라 물가에서 던진다.
        private const int CastRange = 2;

        // 한 프레임에 기억해 두는 탭의 수. 터치스크린이 함께 다루는 손가락의 수와 같다. 넘치는 탭은 버린다.
        private const int MaxPendingTaps = 10;

        [SerializeField] private WorldController _world;
        [SerializeField] private Camera _camera;
        [SerializeField] private InputActionReference _tapAction;
        [SerializeField] private FarmController _farm;
        [SerializeField] private FishingController _fishing;
        [SerializeField] private ForageController _forage;
        [SerializeField] private CookingController _cooking;
        [SerializeField] private DecorController _decor;
        [SerializeField] private PetController _pets;
        [SerializeField] private GameSettings _settings;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        // 이번 프레임에 닿은 탭들의 화면 좌표. 입력 콜백이 쌓고 Update 가 닿은 순서대로 처리한다.
        private readonly Vector2[] _pendingTaps = new Vector2[MaxPendingTaps];

        // 탭마다 그 손가락(이나 버튼)의 눌림과 좌표 컨트롤. 누르고 걷기가 그 손가락을 계속 읽는다. 처리한 뒤에는 참조를 비운다.
        private readonly ButtonControl[] _pendingButtons = new ButtonControl[MaxPendingTaps];
        private readonly Vector2Control[] _pendingPositions = new Vector2Control[MaxPendingTaps];

        private readonly PressHoldTracker _press = new PressHoldTracker();

        private CatMover _mover;
        private Interactable _pendingInteractable;
        private PointerEventData _uiPointer;
        private int _pendingTapCount;

        // 걸어가서 할 일(밭일, 낚싯대 드리우기, 줍기, 집의 꾸미기, 애완동물). 종류와 칸과, 요청했을 때의 지역 인스턴스를 기억한다. 무엇을 할지는 도착한 순간의 선택으로 정한다.
        private PendingUse _pendingUse;
        private Vector2Int _pendingUseCell;
        private Region _pendingUseRegion;

        // 누르고 걷기가 보는 손가락. 누른 지역이 바뀌면 그만둔다. 손가락이 가리킨 마지막 칸이 바뀔 때만 길을 다시 찾는다.
        private ButtonControl _holdButton;
        private Vector2Control _holdPosition;
        private Region _holdRegion;
        private Vector2Int _holdFingerCell;
        private bool _hasHoldFingerCell;

        // 마지막 탭이 평소의 이동이 아니라 할 일(밭일, 낚시, 줍기, 먹기, 꾸미기, 애완동물, 대상)이었으면 true. 그런 누름은 끌어야만 걷기가 된다.
        private bool _lastTapActed;

        // 걸어가서 할 일의 종류. None 이면 기다리는 일이 없다.
        private enum PendingUse
        {
            None,
            Farm,
            Cast,
            Forage,
            Decor,
            Pet,
        }

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
        }

        private void OnEnable()
        {
            _mover.Arrived += OnMoverArrived;
            _tapAction.action.performed += OnTapPerformed;
            _tapAction.action.Enable();
        }

        private void Update()
        {
            if (_pendingTapCount > 0)
            {
                ProcessPendingTaps();
            }

            if (_press.IsTracking)
            {
                UpdateHold();
            }
        }

        private void OnDisable()
        {
            _mover.Arrived -= OnMoverArrived;
            _tapAction.action.performed -= OnTapPerformed;
            _tapAction.action.Disable();
            ClearPendingTaps();
            EndPress();
            _pendingInteractable = null;
            ClearPendingUse();
            _mover.Stop();

            // 어떤 흐름이든 시작되면 이 컴포넌트가 꺼진다. 드리운 줄을 여기서 거둔다. 씬이 내려갈 때는 먼저 파괴됐을 수 있다.
            if (_fishing != null)
            {
                _fishing.Cancel();
            }
        }

        /// <summary>
        /// 화면 탭 한 번을 처리한다. 그 칸에 지금 고른 것으로 할 일이 있으면, 닿는 곳에서는 그 자리에서 하고 아니면 닿는 칸까지 걸어가서 한다.
        /// 할 일이 없으면 RequestMoveTo 와 같다. 이 컴포넌트가 꺼져 있거나 지역 전환 중이거나 갈 길이 없으면 false 를 돌려주고 아무것도 바꾸지 않는다.
        /// </summary>
        public bool RequestTapAt(Vector3 worldPosition)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            // 아래의 평소의 이동만 false 로 바꾼다.
            _lastTapActed = true;

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            // 낚시 중의 탭은 어디를 누르든 당기기다. 걷지 않고 밭일도 하지 않는다.
            if (_fishing.IsActive)
            {
                _fishing.Pull();
                return true;
            }

            Vector2Int tapped = region.WorldToCell(worldPosition);
            Vector2Int start = region.WorldToCell(transform.position);
            if (!_farm.CanUseAt(tapped))
            {
                if (_fishing.CanCastAt(tapped))
                {
                    return RequestCastAt(region, start, tapped);
                }

                if (_forage.CanPickAt(tapped))
                {
                    return RequestPickAt(region, start, tapped);
                }

                // 요리를 고른 채 자기 칸을 탭하면 그 자리에서 먹는다. 그 칸에 다른 대상(같은 칸에 선 주민)이 있으면 그쪽이 먼저다.
                // 자기 칸이 아니면 주인을 부르지도 않는다. 요리를 고르지 않았으면 아래의 평소의 이동이다.
                if (tapped == start && _cooking.CanEat() && !region.TryGetInteractableAt(tapped, out Interactable _))
                {
                    // 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다. 결과와 무관하게 탭은 받아들여진 것이다 (오늘 이미 먹었어도 그렇다).
                    _mover.Stop();
                    _pendingInteractable = null;
                    ClearPendingUse();
                    _cooking.EatSelected();
                    return true;
                }

                // 집의 꾸미기: 놓인 것이 있는 칸이거나, 가구를 고른 채 누른 빈 바닥이다. 그 밖의 칸은 아래의 평소의 이동이다.
                if (_decor.CanUseAt(tapped))
                {
                    return RequestDecorAt(region, start, tapped);
                }

                // 애완동물이 선 칸이다. 먹이를 주거나 쓰다듬는다. 문과 다른 대상이 있는 칸은 주인이 걸러 평소의 이동으로 간다.
                if (_pets.CanUseAt(tapped))
                {
                    return RequestPetAt(region, start, tapped);
                }

                // 할 일이 없는 칸은 평소의 이동이다 (침대와 포털 포함). 흙 위로도 그냥 걸어간다.
                // 대상(침대, 주민, 가게)으로 걸어가는 것은 할 일이다. 누른 채 머물러도 걷기로 바꾸지 않는다.
                bool moved = RequestMoveTo(worldPosition);
                _lastTapActed = moved && _pendingInteractable != null;
                return moved;
            }

            if (InReach(start, tapped, InteractRange))
            {
                // 이미 닿는다. 걷지 않고 이 호출 안에서 한다. 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다.
                _mover.Stop();
                _pendingInteractable = null;
                ClearPendingUse();

                // 결과와 무관하게 탭은 받아들여진 것이다 (가방이 가득 차 수확하지 못해도 그렇다).
                _farm.UseAt(tapped);
                return true;
            }

            if (!_pathfinder.TryFindPath(region.WalkGrid, start, tapped, _cellPath))
            {
                return false;
            }

            // 서는 칸은 길에서 처음으로 대상에 닿는 칸이다. 그 뒤의 칸을 버린다.
            // 시작 칸은 닿지 않으므로 대상의 이웃 칸에서 반드시 잘린다. 그래서 탭한 칸 위에는 올라서지 않는다.
            TrimPathToReach(start, tapped);

            // 받아들인 탭만 걷던 길과 기다리던 것을 바꾼다.
            WalkAlongCellPath(region, start);
            _pendingInteractable = null;
            _pendingUse = PendingUse.Farm;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        /// <summary>
        /// 월드 좌표가 가리키는 칸까지 걸어가게 한다. 막힌 칸이면 가장 가까운 걸을 수 있는 칸으로 간다.
        /// 그 칸에 상호작용 대상이 있으면 도착한 뒤 실행한다. 그 칸이 걸을 수 있는 칸이고 대상(주민)이 서 있으면 닿는 칸까지만 간다.
        /// 밭일은 하지 않는다. 갈 수 있는 길이 없거나 이 컴포넌트가 꺼져 있으면
        /// false 를 돌려주고 아무것도 바꾸지 않는다 (걷던 길과 기다리던 상호작용, 기다리던 밭일이 그대로다).
        /// </summary>
        public bool RequestMoveTo(Vector3 worldPosition)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            WalkGrid grid = region.WalkGrid;
            Vector2Int start = region.WorldToCell(transform.position);
            Vector2Int tapped = region.WorldToCell(worldPosition);
            region.TryGetInteractableAt(tapped, out Interactable interactable);

            if (!GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int goal))
            {
                return false;
            }

            if (!_pathfinder.TryFindPath(grid, start, goal, _cellPath))
            {
                return false;
            }

            // 걸을 수 있는 칸에 선 대상(주민)은 그 칸을 밟지 않고 닿는 칸에서 멈춘다.
            // 막힌 칸의 대상(침대, 상자, 좌판)은 goal 이 이미 그 옆 칸이라 길을 자르지 않는다.
            if (interactable != null && goal == tapped)
            {
                TrimPathToReach(start, tapped);
            }

            // 받아들인 요청만 걷던 길과 기다리던 것을 바꾼다. 대상이 없는 칸이면 기다리던 상호작용이 지워지고, 기다리던 밭일은 언제나 지워진다.
            // 드리운 줄도 받아들인 요청만 거둔다.
            WalkAlongCellPath(region, start);
            _pendingInteractable = interactable;
            ClearPendingUse();
            _fishing.Cancel();
            return true;
        }

        private static bool InReach(Vector2Int from, Vector2Int to, int range)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y)) <= range;
        }

        // 낚싯대를 고르고 물 칸을 탭했다. 닿으면 이 호출 안에서 드리우고, 아니면 그 칸에서 가장 가까운 걸을 수 있는 칸(물가)까지 걸어가서 드리운다.
        private bool RequestCastAt(Region region, Vector2Int start, Vector2Int tapped)
        {
            if (InReach(start, tapped, CastRange))
            {
                // 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다.
                _mover.Stop();
                _pendingInteractable = null;
                ClearPendingUse();

                // 결과와 무관하게 탭은 받아들여진 것이다 (가방이 가득 차 드리우지 못해도 그렇다).
                _fishing.CastAt(tapped);
                return true;
            }

            WalkGrid grid = region.WalkGrid;
            if (!GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int goal))
            {
                return false;
            }

            if (!_pathfinder.TryFindPath(grid, start, goal, _cellPath))
            {
                return false;
            }

            // 길을 자르지 않는다. 가는 길에 이미 닿아도 물가까지 간다.
            WalkAlongCellPath(region, start);
            _pendingInteractable = null;
            _pendingUse = PendingUse.Cast;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        // 채집 자리에 난 것이 있는 칸을 탭했다. 닿으면 이 호출 안에서 줍고, 아니면 길에서 처음으로 닿는 칸까지 걸어가서 줍는다 (밭과 같다).
        private bool RequestPickAt(Region region, Vector2Int start, Vector2Int tapped)
        {
            if (InReach(start, tapped, InteractRange))
            {
                // 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다.
                _mover.Stop();
                _pendingInteractable = null;
                ClearPendingUse();

                // 결과와 무관하게 탭은 받아들여진 것이다 (가방이 가득 차 줍지 못해도 그렇다).
                _forage.PickAt(tapped);
                return true;
            }

            if (!_pathfinder.TryFindPath(region.WalkGrid, start, tapped, _cellPath))
            {
                return false;
            }

            // 자리는 걸을 수 있는 칸이지만 그 위에 올라서지 않고 이웃 칸에서 멈춘다.
            TrimPathToReach(start, tapped);
            WalkAlongCellPath(region, start);
            _pendingInteractable = null;
            _pendingUse = PendingUse.Forage;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        // 집의 꾸미기가 있는 칸을 탭했다. 닿으면 이 호출 안에서 놓거나 거두고, 아니면 길에서 처음으로 닿는 칸까지 걸어가서 한다.
        private bool RequestDecorAt(Region region, Vector2Int start, Vector2Int tapped)
        {
            if (InReach(start, tapped, InteractRange))
            {
                // 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다.
                _mover.Stop();
                _pendingInteractable = null;
                ClearPendingUse();

                // 결과와 무관하게 탭은 받아들여진 것이다 (가방이 가득 차 거두지 못해도 그렇다).
                _decor.UseAt(tapped);
                return true;
            }

            if (!TryFindDecorPath(region.WalkGrid, start, tapped))
            {
                // 걸어서 닿는 이웃이 없다. 아무것도 바꾸지 않는다 (걷던 길과 기다리던 것이 그대로다).
                return false;
            }

            // 처음으로 닿는 칸에서 멈춘다. 놓을 칸 위에는 올라서지 않는다.
            TrimPathToReach(start, tapped);
            WalkAlongCellPath(region, start);
            _pendingInteractable = null;
            _pendingUse = PendingUse.Decor;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        // 애완동물이 선 칸을 탭했다. 닿으면 이 호출 안에서 하고, 아니면 길에서 처음으로 닿는 칸까지 걸어가서 한다.
        // 길은 꾸미기의 탭과 같이 찾는다: 그 칸이 가구에 둘러싸여 걸어서 닿지 않으면 길이 있는 이웃 칸으로 간다.
        private bool RequestPetAt(Region region, Vector2Int start, Vector2Int tapped)
        {
            if (InReach(start, tapped, InteractRange))
            {
                _mover.Stop();
                _pendingInteractable = null;
                ClearPendingUse();
                _pets.UseAt(tapped);
                return true;
            }

            if (!TryFindDecorPath(region.WalkGrid, start, tapped))
            {
                return false;
            }

            TrimPathToReach(start, tapped);
            WalkAlongCellPath(region, start);
            _pendingInteractable = null;
            _pendingUse = PendingUse.Pet;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        // 탭한 칸(막힌 칸이면 그 옆의 가장 가까운 칸)까지의 길을 _cellPath 에 담는다.
        // 그 칸이 걸어서 닿지 않는 곳이면(둘러싸인 빈 칸이거나 그런 칸이 가장 가까운 칸으로 골라졌을 때)
        // 탭한 칸의 여덟 이웃을 아래 줄부터, 줄 안에서는 왼쪽부터 돌며 길이 있는 첫 칸으로 간다. 기존 버퍼만 쓰므로 할당이 없다.
        private bool TryFindDecorPath(WalkGrid grid, Vector2Int start, Vector2Int tapped)
        {
            if (GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int goal)
                && _pathfinder.TryFindPath(grid, start, goal, _cellPath))
            {
                return true;
            }

            for (int dy = -InteractRange; dy <= InteractRange; dy++)
            {
                for (int dx = -InteractRange; dx <= InteractRange; dx++)
                {
                    var side = new Vector2Int(tapped.x + dx, tapped.y + dy);
                    if (side != tapped && _pathfinder.TryFindPath(grid, start, side, _cellPath))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // _cellPath 를 target 에 처음 닿는 칸에서 자른다. 이미 닿아 있으면 걷지 않는다 (길을 비운다).
        private void TrimPathToReach(Vector2Int start, Vector2Int target)
        {
            if (InReach(start, target, InteractRange))
            {
                _cellPath.Clear();
                return;
            }

            for (int i = 0; i < _cellPath.Count; i++)
            {
                if (InReach(_cellPath[i], target, InteractRange))
                {
                    _cellPath.RemoveRange(i + 1, _cellPath.Count - i - 1);
                    return;
                }
            }
        }

        // _cellPath 의 칸들을 따라 걷기 시작한다. 버퍼를 재사용하므로 할당이 없다.
        private void WalkAlongCellPath(Region region, Vector2Int start)
        {
            // 칸과 칸 사이를 걷던 중이면 먼저 지금 칸의 중심으로 돌아가야 장애물 모서리를 스치지 않는다.
            _worldPath.Clear();
            _worldPath.Add(region.CellToWorld(start));
            for (int i = 0; i < _cellPath.Count; i++)
            {
                _worldPath.Add(region.CellToWorld(_cellPath[i]));
            }

            _mover.SetPath(_worldPath);
        }

        // 이번 프레임에 쌓인 탭을 닿은 순서대로 처리한다. 월드를 누른 마지막 손가락을 누르고 걷기가 이어 본다.
        private void ProcessPendingTaps()
        {
            // 입력 콜백 안에서 밭과 길을 바꾸지 않는다. 좌표만 쌓아 두고 여기서 닿은 순서대로 처리한다.
            int count = _pendingTapCount;
            _pendingTapCount = 0;
            for (int i = 0; i < count; i++)
            {
                Vector2 screenPosition = _pendingTaps[i];
                ButtonControl button = _pendingButtons[i];
                Vector2Control position = _pendingPositions[i];
                _pendingButtons[i] = null;
                _pendingPositions[i] = null;

                // UI 를 누른 손가락은 월드의 탭이 아니다. 같은 프레임의 다른 손가락은 그대로 처리한다.
                // 걷던 손가락도 그대로 둔다 (걸으면서 핫바를 고를 수 있다).
                if (IsOverUi(screenPosition))
                {
                    continue;
                }

                // 낚시 중의 누름은 당기기다. 그 손가락으로는 걷지 않는다.
                bool wasFishing = _fishing.IsActive;
                RequestTapAt(ScreenToWorld(screenPosition));
                BeginPress(button, position, screenPosition, !wasFishing);
            }
        }

        private void ClearPendingTaps()
        {
            _pendingTapCount = 0;
            for (int i = 0; i < MaxPendingTaps; i++)
            {
                _pendingButtons[i] = null;
                _pendingPositions[i] = null;
            }
        }

        // 월드를 누른 손가락을 따라가기 시작한다. 앞의 손가락은 잊는다 (새 탭이 이미 길을 바꿨다).
        // 탭으로 입력이 잠겼거나(흐름이 시작됨), 이미 뗐거나, 지역 전환 중이면 따라가지 않는다.
        private void BeginPress(ButtonControl button, Vector2Control position, Vector2 screenPosition, bool canHold)
        {
            Region region = _world.CurrentRegion;
            if (!canHold || button == null || position == null || !button.isPressed
                || !isActiveAndEnabled || region == null || _world.IsTransitioning)
            {
                EndPress();
                return;
            }

            _press.Begin(screenPosition, Time.unscaledTime, !_lastTapActed);
            _holdButton = button;
            _holdPosition = position;
            _holdRegion = region;
            _hasHoldFingerCell = false;
        }

        // 따라가는 손가락을 매 프레임 본다. 할당이 없다: 컨트롤을 읽고, 칸이 바뀔 때만 기존 버퍼로 길을 찾는다.
        private void UpdateHold()
        {
            // 지역이 바뀌었거나 전환 중이면 그만둔다. 전환이 끝나도 같은 손가락으로는 다시 걷지 않는다.
            Region region = _world.CurrentRegion;
            if (region == null || region != _holdRegion || _world.IsTransitioning || _fishing.IsActive)
            {
                EndPress();
                return;
            }

            // 떼면 지금 향하는 칸에서 멈춘다. 탭으로 시작한 걷기(아직 누르고 걷기가 아님)는 그대로 둔다.
            if (!_holdButton.isPressed)
            {
                bool wasHolding = _press.IsHolding;
                EndPress();
                if (wasHolding)
                {
                    _mover.StopAtNextWaypoint();
                }

                return;
            }

            // 손가락이 UI(핫바, HUD) 위에 있는 동안은 걷기가 되지 않고 길도 바꾸지 않는다 (걷던 길은 끝까지 간다).
            // 월드를 누르고 핫바로 끌어 뗀 손가락이 그 아래의 월드로 걷게 하지 않는다. 레이캐스트는 판정이 바뀔 때만 한다.
            Vector2 screenPosition = _holdPosition.ReadValue();
            if (!_press.IsHolding)
            {
                float slopPixels = Mathf.Min(Screen.width, Screen.height) * _settings.HoldWalkSlop;
                if (!_press.ShouldHold(screenPosition, Time.unscaledTime, _settings.HoldWalkSeconds, slopPixels)
                    || IsOverUi(screenPosition))
                {
                    return;
                }

                // 누르고 걷기가 된 순간이다. 누르고 걷기는 아무것도 하지 않으므로 걸어가서 하려던 일을 버린다.
                _press.MarkHolding();
                _pendingInteractable = null;
                ClearPendingUse();
            }

            // 카메라가 고양이를 따라 움직이므로 손가락이 머물러도 가리키는 칸은 바뀐다. 칸이 바뀔 때만 길을 다시 찾는다.
            Vector2Int fingerCell = region.WorldToCell(ScreenToWorld(screenPosition));
            if (_hasHoldFingerCell && fingerCell == _holdFingerCell)
            {
                return;
            }

            if (IsOverUi(screenPosition))
            {
                return;
            }

            _holdFingerCell = fingerCell;
            _hasHoldFingerCell = true;
            WalkToward(region, fingerCell);
        }

        // 손가락이 가리키는 칸 쪽으로 길을 바꾼다. 걷는 중이면 지금 향하는 칸에서 이어 간다.
        // 지금 칸의 중심으로 되돌아가지 않으므로 칸마다 길을 바꿔도 멈칫하지 않는다.
        private void WalkToward(Region region, Vector2Int fingerCell)
        {
            Vector2Int from = _mover.TryGetNextWaypoint(out Vector3 next)
                ? region.WorldToCell(next)
                : region.WorldToCell(transform.position);
            if (!HoldWalkTarget.TryFindGoal(region.WalkGrid, _pathfinder, from, fingerCell, _cellPath, out Vector2Int goal))
            {
                return;
            }

            // 손가락이 고양이 칸을 가리키고 이미 서 있다. 길을 새로 주면 제자리 도착(포털 칸이면 전환)이 생긴다.
            if (goal == from && !_mover.IsMoving)
            {
                return;
            }

            WalkAlongCellPath(region, from);
        }

        private void EndPress()
        {
            _press.End();
            _holdButton = null;
            _holdPosition = null;
            _holdRegion = null;
            _hasHoldFingerCell = false;
        }

        private Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            return _camera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
        }

        private void ClearPendingUse()
        {
            _pendingUse = PendingUse.None;
            _pendingUseCell = default;
            _pendingUseRegion = null;
        }

        // Tap 은 값을 그대로 넘기는(PassThrough) 액션이라 손가락마다, 그리고 누를 때와 뗄 때 모두 불린다.
        // 좌표는 탭한 그 손가락이나 그 기기에서 읽는다. 포인터 기기가 여럿이어도 다른 기기의 좌표가 섞이지 않는다.
        private void OnTapPerformed(InputAction.CallbackContext context)
        {
            Vector2 screenPosition;
            ButtonControl button;
            Vector2Control position;
            if (context.control.parent is TouchControl touch)
            {
                // 손가락이 새로 닿은 순간만 탭이다. 끌기와 떼기는 버린다 (누르고 걷기는 Update 가 그 손가락을 읽어 본다).
                if (touch.phase.ReadValue() != TouchPhase.Began)
                {
                    return;
                }

                screenPosition = touch.position.ReadValue();
                button = touch.press;
                position = touch.position;
            }
            else if (context.control.device is Pointer pointer)
            {
                // 마우스 버튼과 펜촉은 떼는 순간에도 불린다.
                if (!context.ReadValueAsButton())
                {
                    return;
                }

                screenPosition = pointer.position.ReadValue();
                button = context.control as ButtonControl;
                position = pointer.position;
            }
            else
            {
                return;
            }

            if (_pendingTapCount < MaxPendingTaps)
            {
                _pendingTaps[_pendingTapCount] = screenPosition;
                _pendingButtons[_pendingTapCount] = button;
                _pendingPositions[_pendingTapCount] = position;
                _pendingTapCount++;
            }
        }

        // 탭한 화면 좌표에 레이캐스트를 받는 UI 가 있으면 true.
        // 포인터 하나의 상태가 아니라 좌표로 묻는다. 손가락이 여럿이어도 그 손가락이 닿은 자리를 본다.
        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            // 이벤트 데이터는 한 번만 만들고 결과 목록과 함께 재사용한다.
            _uiPointer ??= new PointerEventData(eventSystem);
            _uiPointer.position = screenPosition;
            eventSystem.RaycastAll(_uiPointer, _uiHits);
            bool isOverUi = _uiHits.Count > 0;

            // 맞은 UI 오브젝트의 참조를 다음 탭까지 쥐고 있지 않는다.
            _uiHits.Clear();
            return isOverUi;
        }

        private void OnMoverArrived()
        {
            Interactable target = _pendingInteractable;
            _pendingInteractable = null;
            PendingUse use = _pendingUse;
            Vector2Int useCell = _pendingUseCell;
            Region useRegion = _pendingUseRegion;
            ClearPendingUse();

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            Vector2Int cell = region.WorldToCell(transform.position);
            if (use != PendingUse.None)
            {
                // 요청한 뒤에 지역이 바뀌었으면 하지 않는다. 파괴된 지역은 Unity null 이라 지금 지역과 같지 않다.
                if (useRegion != region)
                {
                    return;
                }

                // 무엇을 할지는 주인이 지금의 선택과 칸의 상태로 다시 판정한다. 할 일이 없으면 아무 일도 없다 (낚싯대를 내려놓았으면 드리우지 않는다).
                if (use == PendingUse.Farm && InReach(cell, useCell, InteractRange))
                {
                    _farm.UseAt(useCell);
                }
                else if (use == PendingUse.Cast && InReach(cell, useCell, CastRange))
                {
                    _fishing.CastAt(useCell);
                }
                else if (use == PendingUse.Forage && InReach(cell, useCell, InteractRange))
                {
                    _forage.PickAt(useCell);
                }
                else if (use == PendingUse.Decor && InReach(cell, useCell, InteractRange))
                {
                    _decor.UseAt(useCell);
                }
                else if (use == PendingUse.Pet && InReach(cell, useCell, InteractRange))
                {
                    _pets.UseAt(useCell);
                }

                return;
            }

            // 지역이 바뀌면 대상은 파괴된다.
            if (target == null)
            {
                return;
            }

            Vector2Int targetCell = region.WorldToCell(target.transform.position);
            if (InReach(cell, targetCell, InteractRange))
            {
                target.Interact();
            }
        }
    }
}
