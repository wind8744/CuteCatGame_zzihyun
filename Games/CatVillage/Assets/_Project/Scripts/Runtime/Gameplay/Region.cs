using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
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
    /// 밭의 둥근 테두리는 밭의 단계마다 한 층씩 칠해져 있고 받은 단계의 층만 그린다 (M10g). 지금 단계가 몇인지는 갖지 않는다.
    /// </summary>
    public sealed class Region : MonoBehaviour
    {
        // 렌더러가 없을 때의 정렬 층·순서 (Unity 의 기본값).
        private const int DefaultSorting = 0;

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
        [Tooltip("Rounded rims around the open farm soil, one layer per field level (index = level). Only one draws at a time. Empty where there is no field.")]
        [SerializeField] private TilemapRenderer[] _paintedSoilRims = new TilemapRenderer[0];

        // 이 지역에 와 있는, 프리팹의 것이 아닌 대상들. 알린 순서 그대로다. 저장하지 않는다.
        private readonly List<Interactable> _visitors = new List<Interactable>();

        private WalkGrid _walkGrid;

        // 키 큰 그림 층의 렌더러. 그림의 앞뒤를 정할 때 처음 한 번 찾는다.
        private TilemapRenderer _paintedTallRenderer;
        private NoStayCells _noStayCells;
        private Bounds _walkArea;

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
                    _walkArea = BuildWalkArea(_walkGrid);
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

        /// <summary>
        /// 걸을 수 있는 칸 전부를 둘러싼 월드 사각형 (칸의 가장자리까지). 지역을 띄우고 처음 읽을 때 지형으로 한 번 정한다: 뒤에 놓이는 가구는 바꾸지 않는다.
        /// 카메라가 방의 화면을 정할 때 쓴다 (M10g). 걸을 칸이 없으면 크기가 0 이다.
        /// </summary>
        public Bounds WalkArea
        {
            get
            {
                _ = WalkGrid;
                return _walkArea;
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

        private void Awake()
        {
            if (_paintedObstacles != null)
            {
                _paintedTallRenderer = _paintedObstacles.GetComponent<TilemapRenderer>();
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

        /// <summary>월드 좌표를 격자 좌표로: 칸 (x, y) 가 [x, x+1) × [y, y+1) 인 연속 좌표 (자유 이동의 충돌, GridBody 가 쓴다).</summary>
        public Vector2 WorldToGrid(Vector3 worldPosition)
        {
            Vector3 local = worldPosition - _grid.CellToWorld(Vector3Int.zero);
            Vector3 size = _grid.cellSize;
            return new Vector2(local.x / size.x, local.y / size.y);
        }

        /// <summary>격자 좌표를 월드 좌표로 (WorldToGrid 의 반대). z 는 그대로 쓴다.</summary>
        public Vector3 GridToWorld(Vector2 gridPosition, float z)
        {
            Vector3 origin = _grid.CellToWorld(Vector3Int.zero);
            Vector3 size = _grid.cellSize;
            return new Vector3(origin.x + gridPosition.x * size.x, origin.y + gridPosition.y * size.y, z);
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
        /// 그 지역 쪽으로 나가는 포털의 자리. 바로 가는 문이 없으면 이 지역의 첫 문이다: 농장이 가운데이고 나머지 지역은 농장으로 가는 문 하나뿐이라 그 문이 곧 가는 길이다.
        /// 문이 하나도 없으면 false. 길이 막혀 있는지는 보지 않는다. 할당이 없다.
        /// </summary>
        public bool TryGetExitToward(string targetRegionId, out Vector3 position)
        {
            position = default;
            if (_portals.Length == 0)
            {
                return false;
            }

            RegionPortal exit = _portals[0];
            for (int i = 0; i < _portals.Length; i++)
            {
                if (_portals[i].TargetRegionId == targetRegionId)
                {
                    exit = _portals[i];
                    break;
                }
            }

            position = CellToWorld(WorldToCell(exit.transform.position));
            return true;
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

        /// <summary>그 칸이 덮는 월드 사각형 (축에 맞춤). 동작 버튼의 대상 표시(꺾쇠)가 칸을 감쌀 때 쓴다. 할당이 없다.</summary>
        public Rect CellArea(Vector2Int cell)
        {
            Vector3 min = _grid.CellToWorld(new Vector3Int(cell.x, cell.y, 0));
            Vector3 max = _grid.CellToWorld(new Vector3Int(cell.x + 1, cell.y + 1, 0));
            return WorldArea(min, max);
        }

        /// <summary>
        /// 대상의 보이는 그림이 덮는 월드 사각형 (M10d 대상 표시). 대상이 알려 준 그림, 없으면 키 큰 그림 층의 타일 (M10c R3 의 그림 범위).
        /// 집 안의 시설과 침대도 키 큰 그림 층의 타일이다 (M10g S4). 그림이 없으면(막힌 길) 대상의 칸이다. 할당이 없다.
        /// </summary>
        public Rect TargetArea(Interactable target)
        {
            Vector2Int cell = WorldToCell(target.transform.position);
            TapPicture picture = PictureOf(target, cell);
            return picture.Area.width > 0f && picture.Area.height > 0f ? picture.Area : CellArea(cell);
        }

        /// <summary>그 렌더러의 그림(스프라이트 그물)이 덮는 월드 사각형 (애완동물처럼 대상이 아닌 그림). 그림이 없거나 꺼져 있으면 false. 할당이 없다.</summary>
        public bool TryGetPictureArea(SpriteRenderer renderer, out Rect area)
        {
            return TryGetPictureArea(renderer, null, out area);
        }

        /// <summary>
        /// 위와 같되 그물을 frame 의 자리·크기로 잰다 (그림의 Transform 대신). 그림이 트윈으로 숨 쉬고 튀는 것은 트윈이 걸리지 않는 부모를 준다: 쉬는 자세의 범위다.
        /// frame 이 null 이면 그림의 Transform 이다. 할당이 없다.
        /// </summary>
        public bool TryGetPictureArea(SpriteRenderer renderer, Transform frame, out Rect area)
        {
            area = default;
            if (renderer == null || !renderer.enabled || !TryGetOutline(renderer.sprite, out Vector2 min, out Vector2 max))
            {
                return false;
            }

            if (renderer.flipX)
            {
                (min.x, max.x) = (-max.x, -min.x);
            }

            if (renderer.flipY)
            {
                (min.y, max.y) = (-max.y, -min.y);
            }

            Transform pictureTransform = frame != null ? frame : renderer.transform;
            area = WorldArea(pictureTransform.TransformPoint(min), pictureTransform.TransformPoint(max));
            return true;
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

            // 프리팹의 대상은 막힌 칸에, 방문자는 프리팹의 대상이 없는 칸에 있어 겹치지 않는다 (주민과 동물은 걷는 칸, 넓히기 표지판은 빈 풀 칸).
            // 두 방문자가 한 칸이면 먼저 알린 쪽이다.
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

        /// <summary>이 지역의 프리팹에 있는 그 종류의 첫 대상 (침대, 출하 상자, 좌판, 게시판). 없으면 false. 띄우지 않은 프리팹에도 물을 수 있다. 할당이 없다.</summary>
        public bool TryFindInteractable<T>(out T found) where T : Interactable
        {
            for (int i = 0; i < _interactables.Length; i++)
            {
                if (_interactables[i] is T match)
                {
                    found = match;
                    return true;
                }
            }

            found = null;
            return false;
        }

        /// <summary>
        /// 이 지역에 와 있는, 프리팹의 것이 아닌 상호작용 대상(주민, 동물, 넓히기 표지판)을 알린다. 그 대상의 오브젝트가 켜져 있는 동안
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
        /// 열린 흙의 둥근 테두리를 밭의 그 단계의 것으로 그린다 (M10g). 테두리는 프리팹에 단계마다 한 층씩 칠해져 있고 (0 이 처음의 밭)
        /// 그 가운데 하나만 보인다. 이 지역의 끝 단계보다 높은 단계를 받으면 끝 단계의 층이다 (넓어지지 않는 마을의 밭은 늘 하나뿐인 층이다).
        /// 밭이 없는 지역에서는 아무 일도 없다. 그림일 뿐이고 이 인스턴스에만 일어난다. 할당이 없다.
        /// </summary>
        public void ShowSoilRim(int level)
        {
            int shown = Mathf.Clamp(level, 0, _paintedSoilRims.Length - 1);
            for (int i = 0; i < _paintedSoilRims.Length; i++)
            {
                _paintedSoilRims[i].enabled = i == shown;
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

        /// <summary>그 칸의 바닥 타일 (지금 계절의 것). 없으면 null. 걸음 소리가 읽는다. 할당이 없다.</summary>
        public TileBase GetGroundTile(Vector2Int cell)
        {
            return _ground.GetTile(new Vector3Int(cell.x, cell.y, 0));
        }

        /// <summary>그 칸의 바닥 위에 놓인 꾸미기 타일 (잠긴 밭의 잡초 덮개, 가구). 없으면 null. 할당이 없다.</summary>
        public TileBase GetDecorTile(Vector2Int cell)
        {
            return _decor.GetTile(new Vector3Int(cell.x, cell.y, 0));
        }

        private void SwapPaintedTiles(TileBase from, TileBase to)
        {
            if (_paintedTerrain == null)
            {
                return;
            }

            bool hasFrom = _paintedTerrain.TryGetPainted(from, out TileBase[] paintedFrom);
            bool hasTo = _paintedTerrain.TryGetPainted(to, out TileBase[] paintedTo);

            // 둘 다 없으면 그림이 없는 타일이다 (집 안의 마루와 안벽 등: 방의 그림은 계절로 바뀌지 않는다). 한쪽만 있거나 수가 다르면 그림 층이 계절을 따라가지 못하므로 알린다.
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

        // 대상의 보이는 그림. 대상이 그림(SpriteRenderer)을 알려 주면 그것을, 아니면 키 큰 그림 층에서 대상의 칸에 놓인 타일을 쓴다 (바깥 지역의 시설, 집 안의 시설과 침대).
        // 둘 다 없으면(막힌 길) 칸만으로 받는다. 앞뒤의 y 는 대상의 뿌리(칸의 가운데)다: 고양이의 Sorting Group 과
        // 키 큰 층의 Individual 정렬이 둘 다 그 자리로 가린다. 집 안은 그림의 발이 칸의 아랫변이라 (PaintedRegions.IndoorFeetDrop) 꺾쇠가 그 그림의 뒤에 깔린다.
        // 범위는 스프라이트 그물(외곽을 딴 Tight 메시)의 꼭짓점으로 잰다. Sprite.bounds 와 Renderer.bounds 는 캔버스 전체(256 px)라
        // 좌판이 옆 칸의 풀밭까지, 고양이가 위 칸 가운데까지 덮는다 (실측).
        private TapPicture PictureOf(Interactable target, Vector2Int cell)
        {
            float sortY = target.transform.position.y;
            SpriteRenderer renderer = target.Picture;
            if (renderer != null)
            {
                // flipX/flipY 는 피벗을 축으로 그물을 뒤집는다 (TryGetPictureArea).
                if (!TryGetPictureArea(renderer, target.PictureFrame, out Rect pictureArea))
                {
                    return TapPicture.Flat(sortY);
                }

                return new TapPicture(
                    pictureArea,
                    SortingLayer.GetLayerValueFromID(renderer.sortingLayerID),
                    renderer.sortingOrder,
                    sortY);
            }

            if (_paintedObstacles == null)
            {
                return TapPicture.Flat(sortY);
            }

            var tileCell = new Vector3Int(cell.x, cell.y, 0);
            if (!TryGetOutline(_paintedObstacles.GetSprite(tileCell), out Vector2 tileMin, out Vector2 tileMax))
            {
                return TapPicture.Flat(sortY);
            }

            // 타일 그림은 칸의 앵커에 피벗을 두고 타일의 변환을 거쳐 그려진다. 그물의 범위를 같은 길로 옮긴다.
            Vector3 tileAnchor = _paintedObstacles.tileAnchor;
            Vector3 anchor = _paintedObstacles.CellToLocalInterpolated(
                new Vector3(cell.x + tileAnchor.x, cell.y + tileAnchor.y, tileAnchor.z));
            Matrix4x4 tileTransform = _paintedObstacles.GetTransformMatrix(tileCell);
            Transform layer = _paintedObstacles.transform;
            Rect area = WorldArea(
                layer.TransformPoint(anchor + tileTransform.MultiplyPoint3x4(tileMin)),
                layer.TransformPoint(anchor + tileTransform.MultiplyPoint3x4(tileMax)));
            if (_paintedTallRenderer == null)
            {
                return new TapPicture(area, DefaultSorting, DefaultSorting, sortY);
            }

            return new TapPicture(
                area,
                SortingLayer.GetLayerValueFromID(_paintedTallRenderer.sortingLayerID),
                _paintedTallRenderer.sortingOrder,
                sortY);
        }

        // 스프라이트 그물의 꼭짓점이 차지하는 범위 (피벗 기준, 유닛). 꼭짓점은 엔진의 버퍼를 그대로 읽어 할당이 없다.
        private static bool TryGetOutline(Sprite sprite, out Vector2 min, out Vector2 max)
        {
            min = default;
            max = default;
            if (sprite == null)
            {
                return false;
            }

            NativeSlice<Vector3> positions = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            if (positions.Length == 0)
            {
                return false;
            }

            min = positions[0];
            max = min;
            for (int i = 1; i < positions.Length; i++)
            {
                Vector3 position = positions[i];
                min = Vector2.Min(min, position);
                max = Vector2.Max(max, position);
            }

            return true;
        }

        // 두 모서리를 옮긴 점에서 축에 맞춘 월드 사각형 (뒤집기·음의 배율이면 모서리가 바뀐다).
        private static Rect WorldArea(Vector3 a, Vector3 b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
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

        private Bounds BuildWalkArea(WalkGrid grid)
        {
            var area = new Bounds();
            bool hasCell = false;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector3Int(grid.Origin.x + x, grid.Origin.y + y, 0);
                    if (!grid.IsWalkable(new Vector2Int(cell.x, cell.y)))
                    {
                        continue;
                    }

                    Vector3 min = _grid.CellToWorld(cell);
                    Vector3 max = _grid.CellToWorld(cell + new Vector3Int(1, 1, 0));
                    if (!hasCell)
                    {
                        area.SetMinMax(min, max);
                        hasCell = true;
                    }
                    else
                    {
                        area.Encapsulate(min);
                        area.Encapsulate(max);
                    }
                }
            }

            return area;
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
