using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 지역 프리팹의 루트. 타일맵에서 걸을 수 있는 칸을 계산하고 스폰 지점, 포털, 상호작용 대상을 찾아 준다.
    /// 바닥 타일이 있고 장애물 타일이 없는 칸만 걸을 수 있다.
    /// 밭 그림 두 층은 받은 타일을 놓기만 한다. 밭의 상태를 갖지 않고, 어느 칸이 흙인지도 답하지 않는다.
    /// 씬에서 온 방문자(주민)는 알려 준 동안만 찾아 준다.
    /// 바깥 지역은 그림 층(새 그림, M10b S4)을 따로 갖는다: 바닥·장애물·밭의 흙 층은 칸의 뜻과 이름만 갖고 보이지 않으며,
    /// 이 지역이 그 층의 타일을 바꾸면 그림 층의 같은 자리도 PaintedTerrain 의 표대로 함께 바뀐다.
    /// </summary>
    public sealed class Region : MonoBehaviour
    {
        [SerializeField] private string _id;
        [SerializeField] private Grid _grid;
        [SerializeField] private Tilemap _ground;
        [SerializeField] private Tilemap _obstacles;
        [SerializeField] private SpawnPoint[] _spawnPoints;
        [SerializeField] private RegionPortal[] _portals;
        [SerializeField] private string _defaultSpawnId;
        [SerializeField] private Interactable[] _interactables;
        [SerializeField] private Tilemap _farmSoil;
        [SerializeField] private Tilemap _farmCrops;
        [SerializeField] private Tilemap _decor;

        [Header("Painted layers (outdoor regions)")]
        [Tooltip("Maps terrain tiles to the painted tiles that draw them. Empty for regions drawn by their terrain tiles (indoor).")]
        [SerializeField] private PaintedTerrain _paintedTerrain;
        [Tooltip("Every painted layer. Terrain tile swaps (season, festival booth) are mirrored on all of them.")]
        [SerializeField] private Tilemap[] _paintedLayers = new Tilemap[0];
        [Tooltip("Painted layer drawing the obstacles. Opening a blocked path clears it there too.")]
        [SerializeField] private Tilemap _paintedObstacles;
        [Tooltip("Painted layer drawing the farm soil state.")]
        [SerializeField] private Tilemap _paintedFarmSoil;

        // 이 지역에 와 있는, 프리팹의 것이 아닌 대상들. 알린 순서 그대로다. 저장하지 않는다.
        private readonly List<Interactable> _visitors = new List<Interactable>();

        private WalkGrid _walkGrid;
        private NoStayCells _noStayCells;

        public string Id => _id;

        public WalkGrid WalkGrid
        {
            get
            {
                if (_walkGrid == null)
                {
                    _walkGrid = BuildWalkGrid();

                    // 지형만 칠해진 이 순간의 격자로 정면을 정한다. 뒤에 놓이는 가구나 열리는 길은 바꾸지 않는다.
                    _noStayCells = BuildNoStayCells(_walkGrid);
                }

                return _walkGrid;
            }
        }

        /// <summary>
        /// 지나갈 수는 있어도 머물면 안 되는 칸: 포털 칸과 그 이웃, 프리팹의 상호작용 대상의 정면 칸. 지역을 띄우고 처음 읽을 때 지형으로 한 번 정한다.
        /// 비켜서기와 쉴 자리 고르기가 이 칸을 피한다. 씬에서 온 방문자(주민)는 넣지 않는다 (움직인다).
        /// </summary>
        public NoStayCells NoStayCells
        {
            get
            {
                if (_noStayCells == null)
                {
                    _ = WalkGrid;
                }

                return _noStayCells;
            }
        }

        /// <summary>바닥 타일맵이 차지하는 월드 영역. 카메라 범위 제한에 쓴다.</summary>
        public Bounds WorldBounds
        {
            get
            {
                WalkGrid grid = WalkGrid;
                Vector3 min = _grid.CellToWorld(new Vector3Int(grid.Origin.x, grid.Origin.y, 0));
                Vector3 max = _grid.CellToWorld(
                    new Vector3Int(grid.Origin.x + grid.Width, grid.Origin.y + grid.Height, 0));
                var bounds = new Bounds();
                bounds.SetMinMax(min, max);
                return bounds;
            }
        }

        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3Int cell = _grid.WorldToCell(worldPosition);
            return new Vector2Int(cell.x, cell.y);
        }

        /// <summary>칸의 중심 월드 좌표.</summary>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            return _grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
        }

        public bool TryGetSpawnPosition(string spawnId, out Vector3 position)
        {
            for (int i = 0; i < _spawnPoints.Length; i++)
            {
                if (_spawnPoints[i].Id == spawnId)
                {
                    // 스폰 지점이 칸 중심에서 조금 벗어나 있어도 항상 칸 중심에 놓는다.
                    position = CellToWorld(WorldToCell(_spawnPoints[i].transform.position));
                    return true;
                }
            }

            position = default;
            return false;
        }

        /// <summary>불러온 칸을 쓸 수 없을 때 고양이를 놓는 기본 스폰 지점의 위치.</summary>
        public bool TryGetDefaultSpawnPosition(out Vector3 position)
        {
            return TryGetSpawnPosition(_defaultSpawnId, out position);
        }

        public bool TryGetPortalAt(Vector2Int cell, out RegionPortal portal)
        {
            for (int i = 0; i < _portals.Length; i++)
            {
                if (WorldToCell(_portals[i].transform.position) == cell)
                {
                    portal = _portals[i];
                    return true;
                }
            }

            portal = null;
            return false;
        }

        /// <summary>
        /// 그 지역으로 가는 포털의 칸에서 장애물 타일을 치운다 (막혀 있던 길을 연다). 바닥이 있으면 그 칸은 걸을 수 있는 칸이 된다.
        /// 이 인스턴스에만 일어나는 일이고 프리팹은 닫힌 채다. 그런 포털이 없으면 false 이고 아무것도 바꾸지 않는다. 이미 열려 있으면 true 다.
        /// </summary>
        public bool OpenPortalTo(string targetRegionId)
        {
            for (int i = 0; i < _portals.Length; i++)
            {
                if (_portals[i].TargetRegionId != targetRegionId)
                {
                    continue;
                }

                Vector3Int position = _grid.WorldToCell(_portals[i].transform.position);
                _obstacles.SetTile(position, null);
                if (_paintedObstacles != null)
                {
                    _paintedObstacles.SetTile(position, null);
                }

                // 격자를 아직 만들지 않았으면 처음 읽을 때 타일에서 만들어진다. 이미 만들었으면 그 칸만 다시 판정한다.
                if (_walkGrid != null)
                {
                    _walkGrid.SetWalkable(new Vector2Int(position.x, position.y), _ground.HasTile(position));
                }

                return true;
            }

            return false;
        }

        /// <summary>그 칸을 차지한 상호작용 대상을 찾는다.</summary>
        public bool TryGetInteractableAt(Vector2Int cell, out Interactable interactable)
        {
            for (int i = 0; i < _interactables.Length; i++)
            {
                if (WorldToCell(_interactables[i].transform.position) == cell)
                {
                    interactable = _interactables[i];
                    return true;
                }
            }

            // 프리팹의 대상은 막힌 칸에, 방문자는 걸을 수 있는 칸에 있어 겹치지 않는다. 두 방문자가 한 칸이면 먼저 알린 쪽이다.
            for (int i = 0; i < _visitors.Count; i++)
            {
                Interactable visitor = _visitors[i];
                if (visitor != null
                    && visitor.gameObject.activeInHierarchy
                    && WorldToCell(visitor.transform.position) == cell)
                {
                    interactable = visitor;
                    return true;
                }
            }

            interactable = null;
            return false;
        }

        /// <summary>
        /// 이 지역에 와 있는, 프리팹의 것이 아닌 상호작용 대상(주민)을 알린다. 그 대상의 오브젝트가 켜져 있는 동안
        /// TryGetInteractableAt 이 그것이 지금 선 칸에서 찾아 준다. 걸을 수 있는 칸 판정은 바뀌지 않는다.
        /// 이 지역 인스턴스가 파괴되면 함께 잊힌다. 같은 대상을 다시 알려도 한 번만 든다. null 이면 ArgumentNullException.
        /// </summary>
        public void AddVisitor(Interactable visitor)
        {
            if (visitor == null)
            {
                throw new ArgumentNullException(nameof(visitor));
            }

            if (!_visitors.Contains(visitor))
            {
                _visitors.Add(visitor);
            }
        }

        /// <summary>
        /// 바닥과 장애물 두 층에서 from 타일을 전부 to 타일로 바꾼다 (계절의 그림). 타일이 있던 칸에는 여전히 타일이 있으므로
        /// 걸을 수 있는 칸 판정은 바뀌지 않는다. 둘 중 하나가 null 이거나 둘이 같으면 아무 일도 없다.
        /// 그림 층이 있으면 두 타일을 그리는 그림 타일들을 같은 순서끼리 짝지어 바꾼다 (풀의 변형 셋, 나무와 덤불).
        /// </summary>
        public void SwapTerrainTile(TileBase from, TileBase to)
        {
            if (from == null || to == null || from == to)
            {
                return;
            }

            _ground.SwapTile(from, to);
            _obstacles.SwapTile(from, to);
            SwapPaintedTiles(from, to);
        }

        /// <summary>칸의 밭 그림 두 층을 놓는다. null 이면 그 층의 그 칸을 비운다. 그림일 뿐이고 걸을 수 있는 칸 판정과 무관하다.</summary>
        public void SetFarmTiles(Vector2Int cell, TileBase soil, TileBase crop)
        {
            var position = new Vector3Int(cell.x, cell.y, 0);
            _farmSoil.SetTile(position, soil);
            _farmCrops.SetTile(position, crop);
            if (_paintedFarmSoil != null)
            {
                _paintedFarmSoil.SetTile(position, _paintedTerrain != null ? _paintedTerrain.GetPaintedOrSelf(soil) : soil);
            }
        }

        /// <summary>
        /// 칸의 꾸미기 그림을 놓는다 (null 이면 비운다). blocksPath 가 참이면 그 칸은 걸을 수 없는 칸이 되고,
        /// 거짓이면 지형대로 돌아간다 (바닥이 있고 장애물이 없으면 걸을 수 있다). 이 인스턴스에만 일어나는 일이다.
        /// 무엇이 놓였는지 기억하지 않는다 (같은 칸에 다시 부르면 덮어쓴다). 격자 밖의 칸이면 그림만 놓는다.
        /// </summary>
        public void SetDecorTile(Vector2Int cell, TileBase tile, bool blocksPath)
        {
            var position = new Vector3Int(cell.x, cell.y, 0);
            _decor.SetTile(position, tile);

            WalkGrid grid = WalkGrid;
            if (grid.InBounds(cell))
            {
                grid.SetWalkable(cell, !blocksPath && _ground.HasTile(position) && !_obstacles.HasTile(position));
            }
        }

        private void SwapPaintedTiles(TileBase from, TileBase to)
        {
            if (_paintedTerrain == null)
            {
                return;
            }

            bool hasFrom = _paintedTerrain.TryGetPainted(from, out TileBase[] paintedFrom);
            bool hasTo = _paintedTerrain.TryGetPainted(to, out TileBase[] paintedTo);

            // 둘 다 없으면 그림이 없는 타일이다 (실내 등). 한쪽만 있거나 수가 다르면 그림 층이 계절을 따라가지 못하므로 알린다.
            if (!hasFrom && !hasTo)
            {
                return;
            }

            if (hasFrom != hasTo)
            {
                CatLog.Warn("[Region] PaintedSwapMissing: 그림 표에 한쪽만 있다: " + from.name + " -> " + to.name, this);
                return;
            }

            if (paintedFrom.Length != paintedTo.Length)
            {
                CatLog.Warn("[Region] PaintedSwapMismatch: 그림 타일 수가 다르다: " + from.name + " -> " + to.name, this);
                return;
            }

            for (int layer = 0; layer < _paintedLayers.Length; layer++)
            {
                for (int i = 0; i < paintedFrom.Length; i++)
                {
                    if (paintedFrom[i] != null && paintedTo[i] != null && paintedFrom[i] != paintedTo[i])
                    {
                        _paintedLayers[layer].SwapTile(paintedFrom[i], paintedTo[i]);
                    }
                }
            }
        }

        private NoStayCells BuildNoStayCells(WalkGrid grid)
        {
            var cells = new NoStayCells(grid);
            for (int i = 0; i < _portals.Length; i++)
            {
                cells.AddPortal(WorldToCell(_portals[i].transform.position));
            }

            for (int i = 0; i < _interactables.Length; i++)
            {
                cells.AddTarget(WorldToCell(_interactables[i].transform.position));
            }

            return cells;
        }

        private WalkGrid BuildWalkGrid()
        {
            _ground.CompressBounds();
            BoundsInt bounds = _ground.cellBounds;
            var grid = new WalkGrid(new Vector2Int(bounds.xMin, bounds.yMin), bounds.size.x, bounds.size.y);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var position = new Vector3Int(x, y, 0);
                    bool walkable = _ground.HasTile(position) && !_obstacles.HasTile(position);
                    grid.SetWalkable(new Vector2Int(x, y), walkable);
                }
            }

            return grid;
        }
    }
}
