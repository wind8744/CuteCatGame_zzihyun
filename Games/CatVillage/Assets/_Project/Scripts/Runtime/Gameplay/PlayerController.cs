using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 화면 탭을 받아 플레이어 고양이를 그 칸까지 걸어가게 한다. 탭한 칸에 상호작용 대상이 있으면 옆까지 걸어가서 실행한다.
    /// 이 컴포넌트를 끄면 입력이 잠기고 걷던 것이 멈춘다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 막힌 칸을 탭했을 때 주변에서 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        // 상호작용 대상에 닿았다고 보는 거리 (칸, 대각선 포함).
        private const int InteractRange = 1;

        [SerializeField] private WorldController _world;
        [SerializeField] private Camera _camera;
        [SerializeField] private InputActionReference _tapAction;
        [SerializeField] private InputActionReference _pointAction;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();

        private CatMover _mover;
        private Interactable _pendingInteractable;
        private bool _isTapPending;

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
        }

        private void OnEnable()
        {
            _mover.Arrived += OnMoverArrived;
            _tapAction.action.performed += OnTapPerformed;
            _tapAction.action.Enable();
            _pointAction.action.Enable();
        }

        private void Update()
        {
            if (!_isTapPending)
            {
                return;
            }

            // 입력 콜백 안에서는 UI 위인지 판정할 수 없으므로 다음 Update 에서 처리한다.
            _isTapPending = false;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 screenPosition = _pointAction.action.ReadValue<Vector2>();
            Vector3 worldPosition = _camera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
            RequestMoveTo(worldPosition);
        }

        private void OnDisable()
        {
            _mover.Arrived -= OnMoverArrived;
            _tapAction.action.performed -= OnTapPerformed;
            _tapAction.action.Disable();
            _pointAction.action.Disable();
            _isTapPending = false;
            _pendingInteractable = null;
            _mover.Stop();
        }

        /// <summary>
        /// 월드 좌표가 가리키는 칸까지 걸어가게 한다. 막힌 칸이면 가장 가까운 걸을 수 있는 칸으로 간다.
        /// 그 칸에 상호작용 대상이 있으면 도착한 뒤 실행한다. 갈 수 있는 길이 없거나 이 컴포넌트가 꺼져 있으면
        /// false 를 돌려주고 아무것도 바꾸지 않는다 (걷던 길과 기다리던 상호작용이 그대로다).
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

            // 칸과 칸 사이를 걷던 중이면 먼저 지금 칸의 중심으로 돌아가야 장애물 모서리를 스치지 않는다.
            _worldPath.Clear();
            _worldPath.Add(region.CellToWorld(start));
            for (int i = 0; i < _cellPath.Count; i++)
            {
                _worldPath.Add(region.CellToWorld(_cellPath[i]));
            }

            // 받아들인 요청만 걷던 길과 기다리던 상호작용을 바꾼다. 대상이 없는 칸이면 기다리던 것이 지워진다.
            _mover.SetPath(_worldPath);
            _pendingInteractable = interactable;
            return true;
        }

        private void OnTapPerformed(InputAction.CallbackContext context)
        {
            _isTapPending = true;
        }

        private void OnMoverArrived()
        {
            Interactable target = _pendingInteractable;
            _pendingInteractable = null;

            // 지역이 바뀌면 대상은 파괴된다.
            if (target == null)
            {
                return;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            Vector2Int cell = region.WorldToCell(transform.position);
            Vector2Int targetCell = region.WorldToCell(target.transform.position);
            int distance = Mathf.Max(Mathf.Abs(cell.x - targetCell.x), Mathf.Abs(cell.y - targetCell.y));
            if (distance <= InteractRange)
            {
                target.Interact();
            }
        }
    }
}
