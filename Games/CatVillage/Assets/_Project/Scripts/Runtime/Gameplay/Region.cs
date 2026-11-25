using UnityEngine;
using UnityEngine.Tilemaps;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 지역 프리팹의 루트. 타일맵에서 걸을 수 있는 칸을 계산하고 스폰 지점, 포털, 상호작용 대상을 찾아 준다.
    /// 바닥 타일이 있고 장애물 타일이 없는 칸만 걸을 수 있다.
    /// 밭 그림 두 층은 받은 타일을 놓기만 한다. 밭의 상태를 갖지 않고, 어느 칸이 흙인지도 답하지 않는다.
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

        private WalkGrid _walkGrid;

        public string Id => _id;

        public WalkGrid WalkGrid
        {
            get
            {
                if (_walkGrid == null)
                {
                    _walkGrid = BuildWalkGrid();
                }

                return _walkGrid;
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

            interactable = null;
            return false;
        }

        /// <summary>칸의 밭 그림 두 층을 놓는다. null 이면 그 층의 그 칸을 비운다. 그림일 뿐이고 걸을 수 있는 칸 판정과 무관하다.</summary>
        public void SetFarmTiles(Vector2Int cell, TileBase soil, TileBase crop)
        {
            var position = new Vector3Int(cell.x, cell.y, 0);
            _farmSoil.SetTile(position, soil);
            _farmCrops.SetTile(position, crop);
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
