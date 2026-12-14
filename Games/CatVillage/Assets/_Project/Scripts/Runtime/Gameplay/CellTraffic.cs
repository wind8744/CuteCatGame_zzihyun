using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 고양이끼리 한 칸에 겹쳐 서지 않게 한다. 플레이어와 걷는 것들(주민)의 칸을 지금 지역의 칸 예약에 적고, 걷는 것들의 문(ICellGate)이 된다.
    /// 플레이어는 예약을 보지 않는다 (막히지 않는다). 걷는 것은 다음 칸이 차 있으면 잠깐 서서 기다리고, 그다음 찬 칸을 피해 길을 다시 찾고,
    /// 그래도 없으면 지나간다 (서로 막혀 멈추는 일이 없다). 플레이어가 그 칸에 서거나 그 칸으로 가면 빈 이웃 칸으로 비켰다가 제자리로 돌아온다.
    /// 조종하는 플레이어(M10d)는 걷는 동안 지나가는 것이라 차지하는 칸이 없다. 멈춘 뒤 ControlSettings.PlayerClaimDelaySeconds 가 지나야 선 칸을 차지한다.
    /// 머물기 금지 칸(Region.NoStayCells)에는 비켜 서지 않는다. 길을 정하는 주인(시각의 일과)은 이 일을 모르고, 막는 것이 없으면 걷는 시간과 길이 그대로다.
    /// 프레임마다의 일에 할당이 없다.
    /// </summary>
    public sealed class CellTraffic : MonoBehaviour, ICellGate
    {
        private const int NoCommand = -1;

        [SerializeField] private WorldController _world;
        [SerializeField] private CatMover _player;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private ControlSettings _controls;
        [SerializeField] private CatMover[] _walkers;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();

        private int _playerOccupant;

        // 플레이어가 조종을 멈추고 서 있은 시간 (게임 초). 처음과 순간 이동 뒤에는 이미 선 것으로 친다 (상한에서 시작한다).
        private float _playerStillSeconds = float.MaxValue;

        // 걷는 것마다: 예약 번호, 칸을 기다린 시간, 마지막으로 본 길 명령의 번호, 길을 정한 주인이 보낸 자리, 비켜 서 있는가.
        private int[] _occupants;
        private float[] _waited;
        private int[] _seenCommand;
        private Vector2Int[] _goals;
        private bool[] _isAside;

        /// <summary>걷는 것의 수.</summary>
        public int WalkerCount => _walkers.Length;

        private void Awake()
        {
            CellOccupancy occupancy = _world.Occupancy;
            _playerOccupant = _world.PlayerOccupant;
            _occupants = new int[_walkers.Length];
            _waited = new float[_walkers.Length];
            _seenCommand = new int[_walkers.Length];
            _goals = new Vector2Int[_walkers.Length];
            _isAside = new bool[_walkers.Length];
            for (int i = 0; i < _walkers.Length; i++)
            {
                _occupants[i] = occupancy.Register();
                _seenCommand[i] = NoCommand;
                _walkers[i].SetGate(this, i);
            }
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        /// <summary>그 번호의 걷는 것이 플레이어를 비켜 제자리가 아닌 칸에 있거나 그 칸으로 가는 중이면 true.</summary>
        public bool IsAside(int walker)
        {
            return _isAside[walker];
        }

        /// <summary>
        /// 칸 예약을 적고 걷는 것마다 기다림, 다시 찾기, 지나가기, 비켜서기, 돌아오기를 정한다 (Update 와 같은 경로). 할당이 없다.
        /// </summary>
        public void Advance(float seconds)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            CellOccupancy occupancy = _world.Occupancy;

            // 플레이어가 차지하려는 칸: 길을 걸으면 갈 칸, 조종하면 없음, 서 있으면 (조종을 멈춘 뒤 잠깐 지나) 선 칸. 이 칸에 선 것은 비킨다.
            // 예약에도 이것만 적는다: 조종하는 동안과 멈춘 직후의 플레이어는 지나가는 것이라 주민의 문이 막지 않는다 (멈칫·돌아가기가 없다).
            // 애완동물의 주인도 이 예약으로 플레이어가 차지한 칸을 본다 (같은 규칙).
            bool hasPlayerClaim = TryGetPlayerClaim(region, seconds, out Vector2Int playerClaim);
            if (hasPlayerClaim)
            {
                occupancy.Set(_playerOccupant, region.WorldToCell(_player.transform.position), playerClaim);
            }
            else
            {
                occupancy.Remove(_playerOccupant);
            }

            for (int i = 0; i < _walkers.Length; i++)
            {
                CatMover walker = _walkers[i];
                int occupant = _occupants[i];
                if (!walker.gameObject.activeInHierarchy)
                {
                    // 지역을 떠났거나 집 안이다.
                    occupancy.Remove(occupant);
                    _seenCommand[i] = NoCommand;
                    continue;
                }

                WriteCells(region, occupancy, walker, occupant);
                if (walker.CommandCount != _seenCommand[i])
                {
                    // 길을 정하는 주인이 새 길을 주거나 놓았다. 그 끝이 새 제자리다.
                    _seenCommand[i] = walker.CommandCount;
                    _goals[i] = walker.TryGetDestination(out Vector3 goal)
                        ? region.WorldToCell(goal)
                        : region.WorldToCell(walker.transform.position);
                    _isAside[i] = false;
                    _waited[i] = 0f;
                }

                // 서 있게 한 것(대화)은 그대로 둔다.
                if (!walker.enabled)
                {
                    continue;
                }

                if (walker.IsMoving)
                {
                    AdvanceWalking(region, occupancy, i, seconds);
                    continue;
                }

                _waited[i] = 0f;
                Vector2Int cell = region.WorldToCell(walker.transform.position);
                if (hasPlayerClaim && cell == playerClaim)
                {
                    StepAside(region, occupancy, i, cell, playerClaim);
                }
                else if (cell == _goals[i])
                {
                    _isAside[i] = false;
                }
                else if (_isAside[i] && (!hasPlayerClaim || _goals[i] != playerClaim) && !occupancy.IsTaken(_goals[i], occupant))
                {
                    // 제자리가 비었다. 돌아간다.
                    WalkTo(region, occupancy, i, cell, _goals[i]);
                }
            }
        }

        /// <summary>문: 다음 칸이 남의 칸이면 막고, 아니면 두 칸을 예약하고 허락한다. 지역이 없으면 언제나 허락한다.</summary>
        public bool CanEnter(int walker, Vector3 from, Vector3 to)
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return true;
            }

            CellOccupancy occupancy = _world.Occupancy;
            int occupant = _occupants[walker];
            Vector2Int fromCell = region.WorldToCell(from);
            Vector2Int toCell = region.WorldToCell(to);
            if (toCell != fromCell && occupancy.IsTaken(toCell, occupant))
            {
                return false;
            }

            occupancy.Set(occupant, fromCell, toCell);
            return true;
        }

        // 플레이어가 차지하려는 칸. 길을 걸으면 그 끝 칸이고, 그 길로 도착해 서면 바로 그 칸이다.
        // 조종하는 동안은 없고, 조종을 멈춘 뒤 PlayerClaimDelaySeconds 가 지나야 선 칸이다.
        private bool TryGetPlayerClaim(Region region, float seconds, out Vector2Int claim)
        {
            float delay = _controls.PlayerClaimDelaySeconds;
            if (_player.TryGetDestination(out Vector3 destination))
            {
                _playerStillSeconds = delay;
                claim = region.WorldToCell(destination);
                return true;
            }

            claim = region.WorldToCell(_player.transform.position);
            if (_player.IsSteering)
            {
                _playerStillSeconds = 0f;
                return false;
            }

            // 더하기만 하면 언젠가 넘치므로 기다림을 채운 뒤에는 그대로 둔다.
            if (_playerStillSeconds < delay)
            {
                _playerStillSeconds += seconds;
            }

            return _playerStillSeconds >= delay;
        }

        // 서 있으면 선 칸 하나, 걸으면 지금 선분의 두 끝 칸. 칸을 기다리며 선 것은 선 칸 하나다 (막힌 칸을 예약하지 않는다).
        private static void WriteCells(Region region, CellOccupancy occupancy, CatMover mover, int occupant)
        {
            if (!mover.IsHeld && mover.TryGetSegment(out Vector3 from, out Vector3 to))
            {
                occupancy.Set(occupant, region.WorldToCell(from), region.WorldToCell(to));
                return;
            }

            Vector2Int cell = region.WorldToCell(mover.transform.position);
            occupancy.Set(occupant, cell, cell);
        }

        private void AdvanceWalking(Region region, CellOccupancy occupancy, int index, float seconds)
        {
            CatMover walker = _walkers[index];
            if (!walker.IsHeld)
            {
                _waited[index] = 0f;
                return;
            }

            _waited[index] += seconds;
            if (_waited[index] < _settings.CellWaitSeconds)
            {
                return;
            }

            _waited[index] = 0f;
            int occupant = _occupants[index];
            Vector2Int cell = region.WorldToCell(walker.transform.position);
            walker.TryGetDestination(out Vector3 destinationPosition);
            Vector2Int destination = region.WorldToCell(destinationPosition);
            if (occupancy.IsTaken(destination, occupant))
            {
                // 갈 자리에 누가 서 있다. 돌아가도 그 자리는 비지 않으니 여기서 서고, 비면 돌아간다 (여기가 머물 수 있는 칸이면).
                if (!region.NoStayCells.Contains(cell))
                {
                    walker.Stop();
                    _seenCommand[index] = walker.CommandCount;
                    _isAside[index] = true;
                    return;
                }

                walker.PassNextGate();
                return;
            }

            // 찬 칸을 피한 길. 첫 칸이 비었을 때만 그 길로 간다. 없으면 지나간다.
            if (!WalkTo(region, occupancy, index, cell, destination))
            {
                walker.PassNextGate();
            }
        }

        // 찬 칸을 피해 goal 까지 걷게 한다. 길이 없거나 첫 칸이 차 있으면 false 이고 아무것도 바꾸지 않는다.
        private bool WalkTo(Region region, CellOccupancy occupancy, int index, Vector2Int start, Vector2Int goal)
        {
            int occupant = _occupants[index];
            if (!_pathfinder.TryFindPath(
                    region.WalkGrid, start, goal, _cellPath, new OccupiedCells(occupancy, occupant))
                || _cellPath.Count == 0
                || occupancy.IsTaken(_cellPath[0], occupant))
            {
                return false;
            }

            _worldPath.Clear();
            for (int i = 0; i < _cellPath.Count; i++)
            {
                _worldPath.Add(region.CellToWorld(_cellPath[i]));
            }

            CatMover walker = _walkers[index];
            walker.SetPath(_worldPath);
            _seenCommand[index] = walker.CommandCount;
            return true;
        }

        // 빈 이웃 칸으로 한 칸 비킨다: 걸을 수 있고, 머물기 금지가 아니고, 남의 칸이 아니고, 플레이어가 차지하려는 칸이 아닌 첫 칸
        // (가로·세로 먼저, 대각선은 두 모서리가 다 걸을 수 있을 때만). 그런 칸이 없으면 그대로 선다.
        private void StepAside(Region region, CellOccupancy occupancy, int index, Vector2Int cell, Vector2Int playerClaim)
        {
            WalkGrid grid = region.WalkGrid;
            NoStayCells noStay = region.NoStayCells;
            int occupant = _occupants[index];
            Vector2Int playerCell = region.WorldToCell(_player.transform.position);
            for (int n = 0; n < FollowTrail.NeighborCount; n++)
            {
                Vector2Int side = FollowTrail.NeighborOf(cell, n);
                if (!grid.IsWalkable(side)
                    || noStay.Contains(side)
                    || side == playerClaim
                    || side == playerCell
                    || occupancy.IsTaken(side, occupant)
                    || !grid.IsWalkable(new Vector2Int(side.x, cell.y))
                    || !grid.IsWalkable(new Vector2Int(cell.x, side.y)))
                {
                    continue;
                }

                _worldPath.Clear();
                _worldPath.Add(region.CellToWorld(side));
                CatMover walker = _walkers[index];
                walker.SetPath(_worldPath);
                _seenCommand[index] = walker.CommandCount;
                _isAside[index] = true;
                return;
            }
        }
    }
}
