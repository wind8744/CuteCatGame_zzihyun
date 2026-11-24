using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>화면 탭을 받아 플레이어 고양이를 그 칸까지 걸어가게 한다.</summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 막힌 칸을 탭했을 때 주변에서 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        [SerializeField] private WorldController _world;
        [SerializeField] private Camera _camera;
        [SerializeField] private InputActionReference _tapAction;
        [SerializeField] private InputActionReference _pointAction;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();

        private CatMover _mover;
        private bool _isTapPending;

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
        }

        private void OnEnable()
        {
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
            _tapAction.action.performed -= OnTapPerformed;
            _tapAction.action.Disable();
            _pointAction.action.Disable();
            _isTapPending = false;
        }

        /// <summary>
        /// 월드 좌표가 가리키는 칸까지 걸어가게 한다. 막힌 칸이면 가장 가까운 걸을 수 있는 칸으로 간다.
        /// 갈 수 있는 길이 없으면 false 를 돌려주고 움직이지 않는다.
        /// </summary>
        public bool RequestMoveTo(Vector3 worldPosition)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            WalkGrid grid = region.WalkGrid;
            Vector2Int start = region.WorldToCell(transform.position);
            Vector2Int goal = region.WorldToCell(worldPosition);

            if (!GridPathfinder.TryFindNearestWalkable(grid, goal, start, MaxSnapRadius, out goal))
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

            _mover.SetPath(_worldPath);
            return true;
        }

        private void OnTapPerformed(InputAction.CallbackContext context)
        {
            _isTapPending = true;
        }
    }
}
