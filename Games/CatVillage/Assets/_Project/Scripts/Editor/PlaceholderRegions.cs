using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 지역의 지도(문자열 격자)와 그 검증, 지역 프리팹 조립. 글자는 그 지역의 마커 표에서 먼저 찾고 없으면 공통 지형 표에서 찾는다.
    /// 맨 윗줄이 북쪽이고 칸 좌표는 왼쪽 아래가 (0, 0) 이다. 지도에 흙 글자로 적힌 칸이 그 지역의 밭이다.
    /// 밭을 넓히면 열리는 칸도 지도에서는 흙 글자다 (M11 S3: 프리팹에 처음부터 흙으로 그려 둔다). 어느 칸이 어느 단계에 열리는지는
    /// 지역의 사각형 목록(ExpansionSoil)이 갖고, 잠긴 동안은 Game 씬의 FarmExpansionScenery 가 그 칸에 잡초 덮개를 입힌다 (걸을 수 있다).
    /// 침대, 출하 상자, 가게 좌판, 화덕, 가구 진열대, 작업대는 칸을 막는 마커다. 고양이는 그 옆 칸에 서서 쓴다.
    /// 막힌 길(Gate)은 장애물 타일로 덮인 포털이다. 프리팹에서는 닫혀 있고, 플레이 중에 주인이 그 인스턴스의 것을 연다.
    /// 집의 지도는 둘이다: 처음 집과, 같은 좌표에 동쪽 벽만 민 넓힌 집. 집의 칸을 고칠 때는 두 지도를 함께 고친다.
    /// </summary>
    internal static class PlaceholderRegions
    {
        internal const string EnvironmentPrefabsFolder = PlaceholderWorldBuilder.ProjectRoot + "/Prefabs/Environment";

        internal const string VillageId = "Village";
        internal const string FarmId = "Farm";
        internal const string HomeId = "Home";
        internal const string RanchId = "Ranch";
        internal const string StartSpawnId = "Start";
        internal const string FromFarmSpawnId = "FromFarm";
        internal const string FromVillageSpawnId = "FromVillage";
        internal const string FromHomeSpawnId = "FromHome";
        internal const string FromRanchSpawnId = "FromRanch";
        internal const string BedSideSpawnId = "BedSide";

        /// <summary>빈 풀밭을 채우는 소품의 지도 글자 (M10b S4h). 앞의 넷은 칸을 막고 키 큰 층에 서며, 들꽃은 걸을 수 있고 표시 층에 깔린다.</summary>
        internal const char FlowerBushSymbol = 'F';
        internal const char RockSymbol = 'R';
        internal const char LampSymbol = 'L';
        internal const char BenchSymbol = 'N';
        internal const char FlowerPatchSymbol = '*';

        // 공통 지형 표의 글자를 걸을 수 있는지로 나눈 것. Validate 는 타일 에셋이 생기기 전에 돌기 때문에 글자만으로 판단한다.
        // TryGetTerrain 의 case 와 같아야 하고, 어긋나면 GetTerrain 이 조립을 멈춘다.
        // 빈 풀밭을 채우는 소품 (M10b S4h): 꽃 덤불(F)·돌(R)·가로등(L)·벤치(N)은 칸을 막고, 들꽃(*)은 걸을 수 있는 땅 장식이다. 바깥 지역에만 쓴다.
        private const string WalkableTerrain = "gpsoPD*";
        private const string BlockedTerrain = "wTHfWFRLN";

        // 마커의 바닥으로만 쓰는 글자. 지도에 직접 쓰지 않는다.
        private const string MarkerOnlyTerrain = "PD";

        // 농사를 지을 수 있는 흙. 지도에 직접 적힌 이 글자의 칸이 지역 정의의 흙 칸 목록이 된다.
        private const char SoilSymbol = 's';

        // 낚시할 수 있는 물. 지도에 직접 적힌 이 글자의 칸이 지역 정의의 물 칸 목록이 된다.
        private const char WaterSymbol = 'w';

        // 처음부터 열려 있는 흙의 단계. 넓히면 열리는 칸은 이 다음 단계부터다.
        private const int BaseSoilLevel = 0;

        // 밭 흙 층의 정렬 순서. 장애물(1) 위, 고양이(9) 아래다.
        private const int FarmSoilSortingOrder = 2;

        // 작물은 고양이·시설과 한 순서에서 타일마다 y 로 앞뒤를 가린다 (M10f 고침 6, 추천안. 답 기다림): 발이 작물의 줄보다 위인 고양이는 작물 뒤에 선다.
        // 순서, 타일마다 정렬하는 모드, 줄의 자리는 함께여야 뜻이 있어 값 하나로 정한다. 되돌리려면 false 로 바꾸고 빌더를 돌린다 (작물이 늘 고양이 뒤에 깔린다).
        // 함께 고칠 시험은 M10f 문서의 "코드 리뷰 5와 고침 7" 에 있다.
        private const bool AreFarmCropsSortedWithCats = true;
        private const int FarmCropsSortingOrder = AreFarmCropsSortedWithCats ? PaintedArtRules.CharacterSortingOrder : FarmSoilSortingOrder + 1;
        private const TilemapRenderer.Mode FarmCropsMode = AreFarmCropsSortedWithCats ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;

        // 작물의 줄: 칸의 아랫변에서 이만큼 위 (칸). 고양이는 칸의 가운데 (0.5) 에 서므로 그 바로 아래다. 타일의 앵커라 그림도 함께 내려간다 (0.04).
        // 줄만 밑동 (약 0.16) 에 두지 않는다: 칸의 아래쪽으로 걸어 내려가는 고양이의 눈을 작물의 꼭대기가 덮는다.
        private const float FarmCropsLine = AreFarmCropsSortedWithCats ? 0.46f : 0.5f;

        // 꾸미기 그림 층의 정렬 순서. 흙(2) 위, 고양이(9) 아래다.
        private const int DecorSortingOrder = 4;

        // Interactables 아래에 놓이는 오브젝트의 이름. 테스트가 이 이름으로 찾는다.
        private const string BedObjectName = "Bed";
        private const string ShippingBinObjectName = "ShippingBin";
        private const string SeedShopObjectName = "SeedShop";
        private const string QuestBoardObjectName = "QuestBoard";
        private const string StoveObjectName = "Stove";
        private const string WorkBoardObjectName = "WorkBoard";
        private const string FurnitureStallObjectName = "FurnitureStall";
        private const string FestivalBoothObjectName = "FestivalBooth";
        private const string CraftTableObjectName = "CraftTable";
        private const string BookshelfObjectName = "Bookshelf";

        /// <summary>네 지역의 지도. Village, Farm, Home, Ranch 순서다 (월드 정의의 지역 순서).</summary>
        internal static RegionSpec[] CreateSpecs()
        {
            return new[] { CreateVillageSpec(), CreateFarmSpec(), CreateHomeSpec(), CreateRanchSpec() };
        }

        /// <summary>네 지역의 지도에서 집의 자리만 넓힌 집으로 바꾼 것 (순서 그대로). 넓힌 집의 지도도 같은 검증을 지나게 하는 데 쓴다.</summary>
        internal static RegionSpec[] CreateSpecsWithExpandedHome()
        {
            RegionSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == HomeId)
                {
                    specs[i] = CreateHomeExpandedSpec();
                }
            }

            return specs;
        }

        /// <summary>지도와 마커가 서로 맞는지 확인한다. 하나라도 어긋나면 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(RegionSpec[] specs)
        {
            var regionIds = new HashSet<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                RegionSpec spec = specs[i];
                if (string.IsNullOrEmpty(spec.Id))
                {
                    throw new InvalidOperationException(i + "번째 지역에 id 가 없다");
                }

                if (!regionIds.Add(spec.Id))
                {
                    throw Invalid(spec, "지역 id 가 겹친다");
                }

                ValidateRows(spec);
                ValidateMarkers(spec);
                ValidateSpawns(spec);
                ValidateOutdoorProps(spec);
                ValidateConnected(spec);
            }

            // 다른 지역을 가리키는 규칙은 모든 지역이 혼자서 맞는 것을 확인한 뒤에 본다.
            for (int i = 0; i < specs.Length; i++)
            {
                ValidatePortals(specs[i], specs);
                ValidateBlockingMarkers(specs[i]);
                ValidateSoil(specs[i]);
                ValidateExpansionSoil(specs[i]);
                ValidateSoilRim(specs[i]);
                ValidateRoom(specs[i]);
                ValidateMovedSoil(specs[i]);
            }

            RequireSpawn(specs, VillageId, StartSpawnId);
            RequireSpawn(specs, HomeId, BedSideSpawnId);
            RequireSoil(specs, FarmId);
            RequireSoil(specs, VillageId);

            RegionSpec home = FindSpec(specs, HomeId);
            int homeBedCount = CountMarkers(home, MarkerKind.Bed);
            if (homeBedCount != 1)
            {
                throw Invalid(home, "침대가 정확히 하나가 아니다: " + homeBedCount);
            }

            // 화덕은 집에 하나다. RequireOnlyIn 은 실내의 마커를 막으므로 여기서 직접 센다.
            int homeStoveCount = CountMarkers(home, MarkerKind.Stove);
            if (homeStoveCount != 1)
            {
                throw Invalid(home, "화덕이 정확히 하나가 아니다: " + homeStoveCount);
            }

            for (int i = 0; i < specs.Length; i++)
            {
                int stoveCount = CountMarkers(specs[i], MarkerKind.Stove);
                if (specs[i].Id != HomeId && stoveCount > 0)
                {
                    throw Invalid(specs[i], "집이 아닌 지역에 화덕 마커가 있다: " + stoveCount);
                }
            }

            // 일꾼 게시판도 집에 하나다. 화덕과 같은 까닭으로 직접 센다.
            int homeWorkBoardCount = CountMarkers(home, MarkerKind.WorkBoard);
            if (homeWorkBoardCount != 1)
            {
                throw Invalid(home, "일꾼 게시판이 정확히 하나가 아니다: " + homeWorkBoardCount);
            }

            for (int i = 0; i < specs.Length; i++)
            {
                int workBoardCount = CountMarkers(specs[i], MarkerKind.WorkBoard);
                if (specs[i].Id != HomeId && workBoardCount > 0)
                {
                    throw Invalid(specs[i], "집이 아닌 지역에 일꾼 게시판 마커가 있다: " + workBoardCount);
                }
            }

            // 작업대도 집에 하나다. 화덕과 같은 까닭으로 직접 센다.
            int homeCraftTableCount = CountMarkers(home, MarkerKind.CraftTable);
            if (homeCraftTableCount != 1)
            {
                throw Invalid(home, "작업대가 정확히 하나가 아니다: " + homeCraftTableCount);
            }

            for (int i = 0; i < specs.Length; i++)
            {
                int craftTableCount = CountMarkers(specs[i], MarkerKind.CraftTable);
                if (specs[i].Id != HomeId && craftTableCount > 0)
                {
                    throw Invalid(specs[i], "집이 아닌 지역에 작업대 마커가 있다: " + craftTableCount);
                }
            }

            // 책장도 집에 하나다. 화덕과 같은 까닭으로 직접 센다.
            int homeBookshelfCount = CountMarkers(home, MarkerKind.Bookshelf);
            if (homeBookshelfCount != 1)
            {
                throw Invalid(home, "책장이 정확히 하나가 아니다: " + homeBookshelfCount);
            }

            for (int i = 0; i < specs.Length; i++)
            {
                int bookshelfCount = CountMarkers(specs[i], MarkerKind.Bookshelf);
                if (specs[i].Id != HomeId && bookshelfCount > 0)
                {
                    throw Invalid(specs[i], "집이 아닌 지역에 책장 마커가 있다: " + bookshelfCount);
                }
            }

            // 책장의 앞 칸은 비워 두는 칸이 아니다 (FindKeepClearCells). 여덟 이웃 가운데 비워 두는 칸이 하나는 있어야 언제나 닿는다.
            Vector2Int bookshelfCell = FindMarkerCells(home, MarkerKind.Bookshelf)[0];
            if (!HasKeepClearNeighbor(home, bookshelfCell))
            {
                throw Invalid(home, "책장의 이웃에 비워 두는 칸이 없다: (" + bookshelfCell.x + ", " + bookshelfCell.y + ")");
            }

            RequireOnlyIn(specs, MarkerKind.ShippingBin, FarmId);
            RequireOnlyIn(specs, MarkerKind.SeedShop, VillageId);
            RequireOnlyIn(specs, MarkerKind.QuestBoard, VillageId);
            RequireOnlyIn(specs, MarkerKind.Gate, FarmId);
            RequireOnlyIn(specs, MarkerKind.FurnitureStall, VillageId);
            RequireOnlyIn(specs, MarkerKind.FestivalBooth, VillageId);
        }

        /// <summary>공통 지형 표. 글자 하나가 Ground 타일 하나와 (막힌 칸이면) Obstacles 타일 하나를 정한다.</summary>
        internal static bool TryGetTerrain(char symbol, PlaceholderArt.TileSet tiles, out Tile ground, out Tile obstacle)
        {
            obstacle = null;
            switch (symbol)
            {
                case 'g':
                    ground = tiles.Grass;
                    return true;
                case 'p':
                    ground = tiles.Path;
                    return true;
                case SoilSymbol:
                    ground = tiles.Soil;
                    return true;
                case WaterSymbol:
                    ground = tiles.Grass;
                    obstacle = tiles.Water;
                    return true;
                case 'T':
                    ground = tiles.Grass;
                    obstacle = tiles.Tree;
                    return true;
                case FlowerBushSymbol:
                case RockSymbol:
                case LampSymbol:
                case BenchSymbol:
                    // 칸을 막는 뜻만 있는 보이지 않는 장애물이다 (바깥 지역은 그림 층이 그린다). 나무의 계절 타일이라 계절 바꾸기에 함께 바뀌고,
                    // 꽃 덤불의 계절 그림이 그 짝을 따라 바뀐다 (PaintedRegions.BuildTerrain).
                    ground = tiles.Grass;
                    obstacle = tiles.Tree;
                    return true;
                case FlowerPatchSymbol:
                    // 풀 위의 장식. 계절 그림은 풀의 짝을 따라 바뀐다.
                    ground = tiles.Grass;
                    return true;
                case 'H':
                    ground = tiles.Grass;
                    obstacle = tiles.Wall;
                    return true;
                case 'f':
                    ground = tiles.Grass;
                    obstacle = tiles.Fence;
                    return true;
                case 'o':
                    ground = tiles.Floor;
                    return true;
                case 'W':
                    ground = tiles.Floor;
                    obstacle = tiles.InnerWall;
                    return true;
                case 'P':
                    ground = tiles.Portal;
                    return true;
                case 'D':
                    ground = tiles.Door;
                    return true;
                default:
                    ground = null;
                    return false;
            }
        }

        /// <summary>
        /// 처음부터 열려 있는 밭: 지도에 흙 글자로 적힌 칸에서 넓히면 열리는 칸(ExpansionSoil)을 뺀 것. y 오름차순, 같은 y 안에서는 x 오름차순이다.
        /// 넓히면 열리는 칸은 들어 있지 않다 (FindExpansionSoil, FindAllSoilCells).
        /// 마커의 바닥은 흙일 수 없으므로 (Validate) 프리팹의 Ground 에 칠해지는 흙 타일의 칸은 FindAllSoilCells 와 같다.
        /// </summary>
        internal static List<Vector2Int> FindSoilCells(RegionSpec spec)
        {
            var cells = new List<Vector2Int>();
            int height = spec.Rows.Length;
            for (int y = 0; y < height; y++)
            {
                string line = spec.Rows[height - 1 - y];
                for (int x = 0; x < line.Length; x++)
                {
                    if (line[x] == SoilSymbol && !IsExpansionSoil(spec, x, y))
                    {
                        cells.Add(new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        // 넓히면 열리는 흙의 사각형 가운데 하나에 든 칸인가.
        private static bool IsExpansionSoil(RegionSpec spec, int x, int y)
        {
            RectInt[] stages = spec.ExpansionSoil;
            if (stages == null)
            {
                // 목록이 없는 표는 검증(ValidateExpansionSoil)이 막는다. 여기서는 넓어지는 칸이 없는 것으로 본다.
                return false;
            }

            var cell = new Vector2Int(x, y);
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].Contains(cell))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 밭을 넓히면 흙이 되는 칸(cells)과 그 칸이 열리는 밭의 단계(levels, 1 이상). 같은 번째끼리 짝이다.
        /// 단계의 오름차순이고, 같은 단계 안에서는 y 오름차순, 같은 y 안에서는 x 오름차순이다. 넓어지는 흙이 없으면 둘 다 빈 목록이다.
        /// </summary>
        internal static void FindExpansionSoil(RegionSpec spec, List<Vector2Int> cells, List<int> levels)
        {
            cells.Clear();
            levels.Clear();
            RectInt[] stages = spec.ExpansionSoil;
            for (int i = 0; i < stages.Length; i++)
            {
                RectInt stage = stages[i];
                for (int y = stage.yMin; y < stage.yMax; y++)
                {
                    for (int x = stage.xMin; x < stage.xMax; x++)
                    {
                        cells.Add(new Vector2Int(x, y));
                        levels.Add(BaseSoilLevel + 1 + i);
                    }
                }
            }
        }

        /// <summary>
        /// 어느 단계에든 흙인 칸: 지도의 흙(FindSoilCells) 뒤에 넓히면 열리는 칸(FindExpansionSoil)이 온다.
        /// 흙을 피해야 하는 것(주민의 일과와 길, 소품)은 아직 열리지 않은 칸도 피한다.
        /// </summary>
        internal static List<Vector2Int> FindAllSoilCells(RegionSpec spec)
        {
            List<Vector2Int> cells = FindSoilCells(spec);
            var expansion = new List<Vector2Int>();
            FindExpansionSoil(spec, expansion, new List<int>());
            cells.AddRange(expansion);
            return cells;
        }

        /// <summary>밭의 끝 단계: 넓히면 열리는 흙의 사각형이 가장 많은 지역의 그 수. 넓어지는 흙이 없으면 0.</summary>
        internal static int FindMaxSoilLevel(RegionSpec[] specs)
        {
            int max = BaseSoilLevel;
            for (int i = 0; i < specs.Length; i++)
            {
                max = Math.Max(max, BaseSoilLevel + specs[i].ExpansionSoil.Length);
            }

            return max;
        }

        /// <summary>
        /// 지도에 물 글자로 직접 적힌 칸. y 오름차순, 같은 y 안에서는 x 오름차순이다.
        /// 프리팹의 Obstacles 에 칠해지는 물 타일의 칸과 같다.
        /// </summary>
        internal static List<Vector2Int> FindWaterCells(RegionSpec spec)
        {
            var cells = new List<Vector2Int>();
            int height = spec.Rows.Length;
            for (int y = 0; y < height; y++)
            {
                string line = spec.Rows[height - 1 - y];
                for (int x = 0; x < line.Length; x++)
                {
                    if (line[x] == WaterSymbol)
                    {
                        cells.Add(new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        /// <summary>
        /// 예전 지도의 흙 칸(from)과 그 칸이 옮겨 간 지금의 흙 칸(to). 같은 번째끼리 짝이다. 예전 흙이 없으면 둘 다 빈 목록이다.
        /// </summary>
        internal static void FindMovedSoil(RegionSpec spec, List<Vector2Int> from, List<Vector2Int> to)
        {
            from.Clear();
            to.Clear();
            RectInt previous = spec.PreviousSoil;
            for (int y = previous.yMin; y < previous.yMax; y++)
            {
                for (int x = previous.xMin; x < previous.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    from.Add(cell);
                    to.Add(cell + spec.PreviousSoilOffset);
                }
            }
        }

        /// <summary>
        /// 지도에서 걸을 수 있는 칸. y 오름차순, 같은 y 안에서는 x 오름차순이다 (FindSoilCells 와 같은 순서).
        /// 집의 꾸미기 수치가 이 목록을 바닥으로 갖는다.
        /// </summary>
        internal static List<Vector2Int> FindFloorCells(RegionSpec spec)
        {
            var cells = new List<Vector2Int>();
            int height = spec.Rows.Length;
            int width = spec.Rows[0].Length;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (IsWalkableCell(spec, x, y))
                    {
                        cells.Add(new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        /// <summary>
        /// 가구를 놓지 않고 비워 두는 칸: 포털과 막힌 길의 칸, 스폰의 칸, 막는 마커의 바로 아래 칸 가운데 걸을 수 있는 것.
        /// 겹치는 것은 한 번만 든다. y 오름차순, 같은 y 안에서는 x 오름차순이다.
        /// </summary>
        internal static List<Vector2Int> FindKeepClearCells(RegionSpec spec)
        {
            var cells = new List<Vector2Int>();
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (marker.Kind == MarkerKind.Portal || marker.Kind == MarkerKind.Gate)
                {
                    AddOnce(cells, FindCell(spec, marker.Symbol));
                }
            }

            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (marker.Kind == MarkerKind.Spawn)
                {
                    AddOnce(cells, FindCell(spec, marker.Symbol));
                }
            }

            // 막는 마커는 옆 칸에서 쓴다. 북쪽 벽의 시설은 설 자리가 바로 아래 칸 하나뿐이다.
            // 책장의 앞 칸은 비워 두지 않는다: 양옆의 대각 칸이 이미 비워 두는 칸이라 닿는다.
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (!IsBlockingMarker(marker.Kind) || marker.Kind == MarkerKind.Bookshelf)
                {
                    continue;
                }

                Vector2Int below = FindCell(spec, marker.Symbol) + Vector2Int.down;
                if (IsWalkableCell(spec, below.x, below.y))
                {
                    AddOnce(cells, below);
                }
            }

            cells.Sort(CompareCells);
            return cells;
        }

        /// <summary>그 지역으로 가는 포털(막힌 길 포함)의 칸. 없으면 InvalidOperationException.</summary>
        internal static Vector2Int FindPortalCell(RegionSpec spec, string targetRegionId)
        {
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                bool isPortal = marker.Kind == MarkerKind.Portal || marker.Kind == MarkerKind.Gate;
                if (isPortal && marker.TargetRegionId == targetRegionId)
                {
                    return FindCell(spec, marker.Symbol);
                }
            }

            throw Invalid(spec, "그 지역으로 가는 포털이 없다: " + targetRegionId);
        }

        /// <summary>지도에서 걸을 수 있는 칸의 격자. 지역 프리팹의 Region.WalkGrid 와 같아야 한다 (원점 (0, 0), 지도의 너비와 높이).</summary>
        internal static WalkGrid CreateWalkGrid(RegionSpec spec)
        {
            int height = spec.Rows.Length;
            int width = spec.Rows[0].Length;
            var grid = new WalkGrid(Vector2Int.zero, width, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    grid.SetWalkable(new Vector2Int(x, y), IsWalkableCell(spec, x, y));
                }
            }

            return grid;
        }

        /// <summary>그 종류의 마커가 놓인 칸들.</summary>
        internal static List<Vector2Int> FindMarkerCells(RegionSpec spec, MarkerKind kind)
        {
            var cells = new List<Vector2Int>();
            int height = spec.Rows.Length;
            for (int y = 0; y < height; y++)
            {
                string line = spec.Rows[height - 1 - y];
                for (int x = 0; x < line.Length; x++)
                {
                    MarkerSpec marker = FindMarker(spec, line[x]);
                    if (marker != null && marker.Kind == kind)
                    {
                        cells.Add(new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        /// <summary>지역 프리팹을 조립해 저장한다. Validate 를 통과한 지도만 받는다.</summary>
        internal static Region BuildRegionPrefab(RegionSpec spec, PlaceholderArt.TileSet tiles)
        {
            int height = spec.Rows.Length;
            int width = spec.Rows[0].Length;

            var root = new GameObject(spec.PrefabName);
            var region = root.AddComponent<Region>();

            var gridObject = new GameObject("Grid");
            gridObject.transform.SetParent(root.transform, false);
            var grid = gridObject.AddComponent<Grid>();

            Tilemap ground = CreateTilemap(gridObject.transform, "Ground", 0);
            Tilemap obstacles = CreateTilemap(gridObject.transform, "Obstacles", 1);

            // 장애물 층은 Chunk 모드 그대로다. 어느 지역에서도 보이지 않는다 (그림 층이 대신 그린다. 집 안은 M10g S4 부터).
            // 고양이와 앞뒤를 가리는 것은 그림의 키 큰 층(PaintedRegions, 순서 9·Individual)이다 (§8.15, M10b S4).

            // 밭 그림 두 층은 타일 없이 저장한다. 밭의 상태는 프리팹이 아니라 Game 씬의 FarmController 가 갖고 플레이 중에 칠한다.
            Tilemap farmSoil = CreateTilemap(gridObject.transform, "FarmSoil", FarmSoilSortingOrder);
            Tilemap farmCrops = CreateTilemap(gridObject.transform, "FarmCrops", FarmCropsSortingOrder);
            farmCrops.GetComponent<TilemapRenderer>().mode = FarmCropsMode;
            farmCrops.tileAnchor = new Vector3(farmCrops.tileAnchor.x, FarmCropsLine, 0f);

            // 꾸미기 그림 층도 타일 없이 저장한다. 놓인 가구는 Game 씬의 주인이 갖고 집에 들어설 때마다 칠한다.
            Tilemap decor = CreateTilemap(gridObject.transform, "Decor", DecorSortingOrder);

            Transform spawnsRoot = CreateGroup(root.transform, "Spawns");
            Transform portalsRoot = CreateGroup(root.transform, "Portals");
            Transform interactablesRoot = CreateGroup(root.transform, "Interactables");

            var spawns = new List<Object>();
            var portals = new List<Object>();
            var interactables = new List<Object>();

            for (int row = 0; row < height; row++)
            {
                string line = spec.Rows[row];
                for (int x = 0; x < width; x++)
                {
                    int y = height - 1 - row;
                    var cell = new Vector3Int(x, y, 0);
                    var center = new Vector3(x + 0.5f, y + 0.5f, 0f);

                    MarkerSpec marker = FindMarker(spec, line[x]);
                    char terrain = marker != null ? marker.Ground : line[x];
                    GetTerrain(spec, terrain, tiles, out Tile groundTile, out Tile obstacleTile);
                    ground.SetTile(cell, groundTile);
                    if (obstacleTile != null)
                    {
                        obstacles.SetTile(cell, obstacleTile);
                    }

                    if (marker == null)
                    {
                        continue;
                    }

                    switch (marker.Kind)
                    {
                        case MarkerKind.Spawn:
                            spawns.Add(CreateSpawn(spawnsRoot, marker.SpawnId, center));
                            break;
                        case MarkerKind.Portal:
                            portals.Add(CreatePortal(portalsRoot, marker, center));
                            break;
                        case MarkerKind.Bed:
                            // 침대 칸은 막힌 칸이다. 고양이는 옆 칸까지만 간다.
                            obstacles.SetTile(cell, tiles.Bed);
                            Bed bed = CreateInteractable<Bed>(interactablesRoot, BedObjectName, center);
                            if (spec.IsIndoor)
                            {
                                // 자는 고양이는 침대 안에 보인다 (M10h). 방의 그림으로 그린 침대에만 단다.
                                PaintedRegions.AddBedSleepSpot(bed);
                            }

                            interactables.Add(bed);
                            break;
                        case MarkerKind.ShippingBin:
                            // 출하 상자와 가게 좌판도 침대처럼 막힌 칸이고 옆 칸에서 쓴다.
                            obstacles.SetTile(cell, tiles.ShippingBin);
                            interactables.Add(
                                CreateInteractable<ShippingBin>(interactablesRoot, ShippingBinObjectName, center));
                            break;
                        case MarkerKind.SeedShop:
                            obstacles.SetTile(cell, tiles.ShopStall);
                            interactables.Add(
                                CreateInteractable<SeedShop>(interactablesRoot, SeedShopObjectName, center));
                            break;
                        case MarkerKind.QuestBoard:
                            // 벽의 자리에 놓인다. 벽의 타일을 게시판의 타일로 덮어쓴다.
                            obstacles.SetTile(cell, tiles.QuestBoard);
                            interactables.Add(
                                CreateInteractable<QuestBoard>(interactablesRoot, QuestBoardObjectName, center));
                            break;
                        case MarkerKind.Stove:
                            // 벽의 자리에 놓인다. 바닥은 마루고 장애물 타일이 화덕이다.
                            obstacles.SetTile(cell, tiles.Stove);
                            interactables.Add(CreateInteractable<Stove>(interactablesRoot, StoveObjectName, center));
                            break;
                        case MarkerKind.WorkBoard:
                            // 벽의 자리에 놓인다. 바닥은 마루고 장애물 타일이 일꾼 게시판이다.
                            obstacles.SetTile(cell, tiles.WorkBoard);
                            interactables.Add(
                                CreateInteractable<WorkBoard>(interactablesRoot, WorkBoardObjectName, center));
                            break;
                        case MarkerKind.FurnitureStall:
                            // 벽의 자리에 놓인다. 벽의 타일을 진열대의 타일로 덮어쓴다.
                            obstacles.SetTile(cell, tiles.FurnitureStall);
                            interactables.Add(
                                CreateInteractable<FurnitureStall>(interactablesRoot, FurnitureStallObjectName, center));
                            break;
                        case MarkerKind.FestivalBooth:
                            // 벽의 자리에 놓인다. 닫힌 부스의 타일은 이 칸에만 놓인다 (주인이 그 타일을 통째로 열린 그림과 맞바꾼다).
                            obstacles.SetTile(cell, tiles.FestivalBoothClosed);
                            interactables.Add(
                                CreateInteractable<FestivalBooth>(interactablesRoot, FestivalBoothObjectName, center));
                            break;
                        case MarkerKind.CraftTable:
                            // 벽의 자리에 놓인다. 바닥은 마루고 장애물 타일이 작업대다.
                            obstacles.SetTile(cell, tiles.CraftTable);
                            interactables.Add(
                                CreateInteractable<CraftTable>(interactablesRoot, CraftTableObjectName, center));
                            break;
                        case MarkerKind.Bookshelf:
                            // 벽의 자리에 놓인다. 바닥은 마루고 장애물 타일이 책장이다.
                            obstacles.SetTile(cell, tiles.Bookshelf);
                            interactables.Add(
                                CreateInteractable<Bookshelf>(interactablesRoot, BookshelfObjectName, center));
                            break;
                        case MarkerKind.Gate:
                            // 닫힌 채로 저장하는 포털. 장애물 타일이 포털의 바닥을 덮어 그 칸에 도착할 길이 없다.
                            obstacles.SetTile(cell, tiles.GateClosed);
                            portals.Add(CreatePortal(portalsRoot, marker, center));
                            break;
                        default:
                            throw Invalid(spec, "모르는 마커 종류다: " + marker.Kind);
                    }
                }
            }

            // 바깥도 집 안도 새 그림의 층으로 그린다. 지형의 세 층은 칸의 뜻과 이름을 갖고 보이지 않는다.
            var hiddenLayers = new[] { ground, obstacles, farmSoil };
            if (spec.IsIndoor)
            {
                PaintedRegions.DressIndoor(spec, region, gridObject.transform, hiddenLayers);
            }
            else
            {
                PaintedRegions.Dress(spec, region, gridObject.transform, hiddenLayers);
            }

            SetString(region, "_id", spec.Id);
            SetObject(region, "_grid", grid);
            SetObject(region, "_ground", ground);
            SetObject(region, "_obstacles", obstacles);
            SetObjectArray(region, "_spawnPoints", spawns);
            SetObjectArray(region, "_portals", portals);
            SetString(region, "_defaultSpawnId", spec.DefaultSpawnId);
            SetObjectArray(region, "_interactables", interactables);
            SetObject(region, "_farmSoil", farmSoil);
            SetObject(region, "_farmCrops", farmCrops);
            SetObject(region, "_decor", decor);

            string path = EnvironmentPrefabsFolder + "/" + spec.PrefabName + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Region>();
        }

        // ------------------------------------------------------------------ 지도

        // 40 × 22 (M10b S4g, 사용자 결정 "B 두 배"). 화면(가로 약 16 칸, 세로 7.5 칸)보다 커서 카메라가 고양이를 따라간다.
        // 큰길(y 10)이 서쪽 끝에서 동쪽 끝의 포털(1)까지 가로지르고, 가운데에 광장(8 × 3 의 길), 그 위에 연못이 있다.
        // 연못은 시안보다 한 줄 낮다 (6 칸 넓이에 다섯 줄이면 가운데 물 칸에 낚싯대가 닿지 않아 PlaceholderWilds 의 검증에 걸린다).
        // 집 둘(4 × 2)의 왼쪽 위 칸은 (5, 18)·(31, 18) 이고, 각 집에서 길이 큰길로 내려간다. 왼쪽 집의 길은 큰길을 건너 아래 끝 (7, 2) 까지 이어진다.
        // 새 게임의 Start(S) 는 가게 좌판과 큰길 사이의 (7, 12) 다 (M10b S6). 첫 화면에 가게, 큰길(핫바 위), 아침의 Mochi 가 보인다.
        // 화면은 세로 7.5 칸이라 큰길(y 10)과 집의 아랫줄(y 17)을 함께 담지 못한다. 한 칸 위면 큰길이 핫바에 가린다.
        // 게시판(q)·가구 진열대(n)는 왼쪽 집의 벽 칸 (6, 17)·(7, 17), 축제 부스(v)는 오른쪽 집의 벽 칸 (33, 17) 이고, 가게 좌판(m)은 왼쪽 길 옆의 (5, 13) 이다.
        // 밭은 아래쪽 가운데의 흙 4 × 2 (x 16–19, y 4–5) 이고 울타리가 세 쪽을 두르고 아래로 열린다.
        // 흙의 수는 넓히기 전과 같은 여덟 칸이다 (경제를 바꾸지 않는다). 넓히기 전의 흙에서 옮겨 온 칸은 CreateMovedSoil 이 갖는다.
        // 빈 풀밭 채우기 (M10b S4h, 사용자 결정 시안 "나"): 위 가장자리의 두 줄 숲 둘, 왼쪽 아래(x 1–3)와 오른쪽 아래(x 26–30)의 숲,
        // 광장 네 귀의 가로등(L)과 위쪽 벤치(N) 둘, 흩어 둔 꽃 덤불(F)·돌(R)·들꽃(*). 주민의 일과 칸, 채집 자리, 애완동물 자리, 시설 옆 칸, 밭의 열린 쪽은 비워 둔다.
        // 오른쪽 아래 숲의 (30, 6) 은 셋째 채집 자리 (31, 6) 옆에 서는 칸이라 비워 둔다.
        private static RegionSpec CreateVillageSpec()
        {
            return new RegionSpec
            {
                Id = VillageId,
                PrefabName = "P_Region_Village",
                IsIndoor = false,
                DefaultSpawnId = StartSpawnId,
                Rows = new[]
                {
                    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
                    "TgggggggggTTTTTgggggggggTTTTTggggggggggT",
                    "TgggggggggTTTTgggggggggggTTg*gggg*gggg*T",
                    "Tgg*gHHHHgggTggggggggggggggTgggHHHHg*ggT",
                    "TggggHqnHgFggggggwwwwwwg*gggFggHHvH*g*gT",
                    "TgggFggpgggggggggwwwwwwgggg*gggggpggFggT",
                    "Tggggggpgggggggg*wwwwwwggggggggggpggTggT",
                    "TggggggpggggRgggggwwwwgggggRgggggpggg*gT",
                    "Tggg*mgpggggggggTggggggggggggggggpgggggT",
                    "TggggggSgggggggLggNggNggLggggggggpggRggT",
                    "TggRgggpg*ggggggpppppppp*ggggggggpggg*gT",
                    "Tpppppppppppppppppppppppppppppppppppppa1",
                    "TggggggpggggggggppppppppggggggggRggggggT",
                    "TgTggggpgggggggLggggggggLggggggggggggg*T",
                    "TggggggpgFgggggggggggggggTgTTggggggFTggT",
                    "TTTTgggpgggggggffffff*gggggTTTgggTgggg*T",
                    "TTTTgggpgggggF*fssssfgFgggTTTTTgggTggggT",
                    "TTTTgggpgggggggfssssfgggggTTTTTggggggFgT",
                    "TTTTg**pggggggggggggggggggTTTTgggggTgggT",
                    "TggTFggpggFgggg*gggggRgggggggggggggggggT",
                    "TggggggggggggggggggggggggggggggggggggggT",
                    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
                },
                Markers = new[]
                {
                    MarkerSpec.Spawn('S', 'p', StartSpawnId),
                    MarkerSpec.Spawn('a', 'p', FromFarmSpawnId),
                    MarkerSpec.Portal('1', 'P', FarmId, FromVillageSpawnId),
                    MarkerSpec.SeedShop('m', 'g'),
                    MarkerSpec.QuestBoard('q', 'g'),
                    MarkerSpec.FurnitureStall('n', 'g'),
                    MarkerSpec.FestivalBooth('v', 'g'),
                },

                // 넓히기 전(M10b S4g)의 흙. 같은 모양 그대로 옮겼다.
                PreviousSoil = new RectInt(9, 3, 4, 2),
                PreviousSoilOffset = new Vector2Int(7, 1),
            };
        }

        // 30 × 17 (M10b S4g). 넓히기 전(20 × 12)과 같은 것을 같은 수로 두고 사이를 벌렸다: 흙 6 × 3, 물 4 × 3, 출하 상자 하나, 채집 자리 넷.
        // 서쪽 끝의 포털(1)에서 큰길(y 8)이 동쪽으로 가고, 동쪽 끝 (29, 8) 이 목장으로 가는 막힌 길(3), 그 앞 (28, 8) 이 목장에서 돌아오는 자리(c)다.
        // 막힌 길은 나무가 있던 칸이라 닫힌 동안 걸을 수 있는 칸은 그대로다.
        // 오른쪽 아래의 집(H, 3 × 2)은 아랫줄 가운데가 문(2)이고, 큰길에서 내려오는 길이 문 앞(b)까지 이어진다.
        // 출하 상자(x)는 집의 오른쪽 옆 (24, 4) 이다. 집에서 나와 그 아래 칸 (24, 3) 에 선다.
        // 빈 풀밭 채우기 (M10b S4h): 위 가운데·오른쪽 위·왼쪽 아래·오른쪽 아래 구석의 두 줄 숲, 집 앞 길가의 가로등(L) 하나, 흩어 둔 꽃 덤불·돌·들꽃.
        // 밭 넓히기 (M11): 1 단계는 흙의 오른쪽 4 × 3 (x 11–14, y 10–12), 2 단계는 그 아래 한 줄 10 × 1 (x 5–14, y 9) 이다. 다 넓히면 10 × 4 한 덩어리다.
        // 처음의 흙 6 × 3 은 그대로다. 1 단계의 자리에 있던 들꽃 (12, 10) 하나만 밭 밖으로 옮겼다: 표지판 (15, 9) 의 곁을 비우려고 (17, 10) 에 둔다 (R1. 전에는 (16, 10)).
        private static RegionSpec CreateFarmSpec()
        {
            return new RegionSpec
            {
                Id = FarmId,
                PrefabName = "P_Region_Farm",
                IsIndoor = false,
                DefaultSpawnId = FromVillageSpawnId,
                Rows = new[]
                {
                    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
                    "Tgggg*gggggggTTTTgggggTTTggggT",
                    "TgTTRggggggFgTTTgggggggTTTTggT",
                    "TgTgggggggggTgggggwwwwgRggTggT",
                    "Tggggssssssssssg*gwwwwggggg*gT",
                    "Tg*ggssssssssssgggwwwwggTggTgT",
                    "TggFgssssssssssgg*gggg*ggggggT",
                    "Tggggssssssssssggggggggggg*ggT",
                    "1apppppppppppppppppppppgggggc3",
                    "Tgggggg*ggggg*ggggggpggggggggT",
                    "Tgg*ggggFgggggggRgggpggggFgggT",
                    "Tggggggggggggggggg*gpggggggggT",
                    "TggggffffffggFTTgggLpHHHxggTTT",
                    "TggggggggRgggggTggggpH2HggTTTT",
                    "TTTTTggggg*ggggggFggppbggggTTT",
                    "TTTTTg*ggggggggggggggggg*ggggT",
                    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
                },
                Markers = new[]
                {
                    MarkerSpec.Portal('1', 'P', VillageId, FromFarmSpawnId),
                    MarkerSpec.Spawn('a', 'p', FromVillageSpawnId),
                    MarkerSpec.Portal('2', 'D', HomeId, FromFarmSpawnId),

                    // 문 바로 아래. 집에서 나오자마자 문을 다시 밟지 않는다.
                    MarkerSpec.Spawn('b', 'p', FromHomeSpawnId),
                    MarkerSpec.ShippingBin('x', 'g'),
                    MarkerSpec.Spawn('c', 'g', FromRanchSpawnId),
                    MarkerSpec.Gate('3', 'P', RanchId, FromFarmSpawnId),
                },

                // 넓히기 전(M10b S4g)의 흙. 같은 모양 그대로 옮겼다.
                PreviousSoil = new RectInt(3, 7, 6, 3),
                PreviousSoilOffset = new Vector2Int(2, 3),

                // 밭 1 단계에 +12 칸, 2 단계에 +10 칸 (설계 §2.3). 지도에서는 처음의 흙(x 5–10, y 10–12)과 같은 흙 글자다.
                // 값과 표지판의 자리는 PlaceholderExpansion 의 표가 갖는다.
                ExpansionSoil = new[] { new RectInt(11, 10, 4, 3), new RectInt(5, 9, 10, 1) },
            };
        }

        // 화면보다 작은 실내. 침대(B) 바로 아래가 강제 취침 뒤 깨어나는 자리(b)다.
        // 작업대(t)는 북쪽 벽의 한 칸 (2, 6) 이다. 벽이던 칸이라 걸을 수 있는 칸은 그대로고, 그 아래 (2, 5) 에서 위를 보고 쓴다.
        // 책장(h)은 그 옆 (3, 6) 이다. 아래 (3, 5) 에서 쓰고, 그 칸이 가구로 막히면 대각의 (2, 5) 나 (4, 5) 에서 그쪽을 보고 쓴다 (대각선에서만 닿는 대상, M10d S4b-1).
        // 이 지도의 칸을 고치면 CreateHomeExpandedSpec 의 같은 칸도 함께 고친다.
        private static RegionSpec CreateHomeSpec()
        {
            return new RegionSpec
            {
                Id = HomeId,
                PrefabName = "P_Region_Home",
                IsIndoor = true,
                DefaultSpawnId = FromFarmSpawnId,
                Rows = new[]
                {
                    "WWthjWkWW",
                    "WBooooooW",
                    "WbooooooW",
                    "WoooooooW",
                    "WoooooooW",
                    "WoooaoooW",
                    "WWWW1WWWW",
                },
                Markers = new[]
                {
                    MarkerSpec.Bed('B', 'o'),
                    MarkerSpec.Spawn('b', 'o', BedSideSpawnId),
                    MarkerSpec.Spawn('a', 'o', FromFarmSpawnId),
                    MarkerSpec.Portal('1', 'D', FarmId, FromHomeSpawnId),
                    MarkerSpec.Stove('k', 'o'),
                    MarkerSpec.WorkBoard('j', 'o'),
                    MarkerSpec.CraftTable('t', 'o'),
                    MarkerSpec.Bookshelf('h', 'o'),
                },
            };
        }

        /// <summary>
        /// 넓힌 집 (13 × 7). 처음 집과 같은 지역 id, 같은 좌표에 동쪽 벽만 네 칸 밀었다. 시설·스폰·포털의 칸이 같아 놓아 둔 가구의 칸이 그대로다.
        /// 월드 정의의 지역은 아니다 (CreateSpecs 에 없다). 집의 정의가 넓힌 프리팹으로 가리킨다.
        /// </summary>
        internal static RegionSpec CreateHomeExpandedSpec()
        {
            return new RegionSpec
            {
                Id = HomeId,
                PrefabName = "P_Region_HomeLarge",
                IsIndoor = true,
                DefaultSpawnId = FromFarmSpawnId,
                Rows = new[]
                {
                    "WWthjWkWWWWWW",
                    "WBooooooooooW",
                    "WbooooooooooW",
                    "WoooooooooooW",
                    "WoooooooooooW",
                    "WoooaoooooooW",
                    "WWWW1WWWWWWWW",
                },
                Markers = new[]
                {
                    MarkerSpec.Bed('B', 'o'),
                    MarkerSpec.Spawn('b', 'o', BedSideSpawnId),
                    MarkerSpec.Spawn('a', 'o', FromFarmSpawnId),
                    MarkerSpec.Portal('1', 'D', FarmId, FromHomeSpawnId),
                    MarkerSpec.Stove('k', 'o'),
                    MarkerSpec.WorkBoard('j', 'o'),
                    MarkerSpec.CraftTable('t', 'o'),
                    MarkerSpec.Bookshelf('h', 'o'),
                },
            };
        }

        // 목장 24 × 15 (M10b S4g). 화면보다 커서 카메라가 따라간다. 포털은 Farm 으로 가는 하나뿐이고 흙, 물, 상호작용 대상이 없다.
        // 위쪽의 집(H)은 축사 건물이고 보기만 한다. 동물과 산출물의 칸은 PlaceholderRanch 의 표가 갖는다.
        // 빈 풀밭 채우기 (M10b S4h): 위 양쪽 구석과 울타리 아래 띠의 두 줄 숲 (띠는 양 끝 x 1·22 로 열려 있다), 길 끝의 가로등과 길가의 벤치, 흩어 둔 꽃 덤불·돌·들꽃.
        // 축사 넓히기의 표지판이 (11, 10) 에 선다 (M11 R1). 그 칸에 있던 들꽃은 건물 앞마당의 (14, 9) 로 옮겼다.
        // 공방의 절임 항아리가 (14, 5) 에 선다 (M11b S11). 그 칸에 있던 들꽃은 길 아래의 (15, 6) 으로 옮겼다.
        private static RegionSpec CreateRanchSpec()
        {
            return new RegionSpec
            {
                Id = RanchId,
                PrefabName = "P_Region_Ranch",
                IsIndoor = false,
                DefaultSpawnId = FromFarmSpawnId,
                Rows = new[]
                {
                    "TTTTTTTTTTTTTTTTTTTTTTTT",
                    "TTTTTggFgggggggggggTTTTT",
                    "TTTTTg*ggTggHHHHgFgTTTTT",
                    "TgTgggggggggHHHHggggTgTT",
                    "TggggggggggggggggggggggT",
                    "Tggggggggggggg*ggggg*TgT",
                    "TggRggggggNgggggLggggTgT",
                    "1apppppppppppppggggggg*T",
                    "Tggg*gggggggggg*gggRgggT",
                    "TggggggggggggggggggggFgT",
                    "TgFgggggg*gggggggggggggT",
                    "TgffffffffffffffffffffgT",
                    "Tg*ggggRgggg*gTTTTggg*gT",
                    "TgggTTgggggFggTTTTTggggT",
                    "TTTTTTTTTTTTTTTTTTTTTTTT",
                },
                Markers = new[]
                {
                    MarkerSpec.Portal('1', 'P', FarmId, FromRanchSpawnId),
                    MarkerSpec.Spawn('a', 'p', FromFarmSpawnId),
                },
            };
        }

        // ------------------------------------------------------------------ 검증

        private static void ValidateRows(RegionSpec spec)
        {
            if (spec.Rows == null || spec.Rows.Length == 0 || string.IsNullOrEmpty(spec.Rows[0]))
            {
                throw Invalid(spec, "지도가 비어 있다");
            }

            int width = spec.Rows[0].Length;
            for (int row = 0; row < spec.Rows.Length; row++)
            {
                string line = spec.Rows[row];
                if (line == null || line.Length != width)
                {
                    throw Invalid(
                        spec, row + "번째 줄 길이가 다르다: " + (line == null ? 0 : line.Length) + " != " + width);
                }
            }
        }

        private static void ValidateMarkers(RegionSpec spec)
        {
            if (spec.Markers == null)
            {
                throw Invalid(spec, "마커 표가 없다");
            }

            var symbols = new HashSet<char>();
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (IsTerrain(marker.Symbol))
                {
                    throw Invalid(spec, "마커 글자가 지형 글자와 겹친다: '" + marker.Symbol + "'");
                }

                if (!symbols.Add(marker.Symbol))
                {
                    throw Invalid(spec, "마커 글자가 겹친다: '" + marker.Symbol + "'");
                }

                if (!IsWalkableTerrain(marker.Ground))
                {
                    throw Invalid(
                        spec, "마커 '" + marker.Symbol + "' 의 바닥이 걸을 수 있는 지형이 아니다: '" + marker.Ground + "'");
                }
            }

            for (int row = 0; row < spec.Rows.Length; row++)
            {
                string line = spec.Rows[row];
                for (int x = 0; x < line.Length; x++)
                {
                    char symbol = line[x];
                    if (symbols.Contains(symbol))
                    {
                        continue;
                    }

                    if (!IsTerrain(symbol))
                    {
                        throw Invalid(spec, "모르는 글자가 있다: '" + symbol + "'");
                    }

                    if (MarkerOnlyTerrain.IndexOf(symbol) >= 0)
                    {
                        throw Invalid(spec, "마커의 바닥으로만 쓰는 글자가 지도에 직접 나온다: '" + symbol + "'");
                    }
                }
            }

            for (int i = 0; i < spec.Markers.Length; i++)
            {
                int count = CountSymbol(spec, spec.Markers[i].Symbol);
                if (count != 1)
                {
                    throw Invalid(
                        spec, "마커 '" + spec.Markers[i].Symbol + "' 가 지도에 정확히 한 번 나오지 않는다: " + count);
                }
            }
        }

        private static void ValidateSpawns(RegionSpec spec)
        {
            var spawnIds = new HashSet<string>();
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (marker.Kind != MarkerKind.Spawn)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(marker.SpawnId) || !spawnIds.Add(marker.SpawnId))
                {
                    throw Invalid(spec, "스폰 id 가 없거나 겹친다: " + marker.SpawnId);
                }
            }

            if (!HasSpawn(spec, spec.DefaultSpawnId))
            {
                throw Invalid(spec, "기본 스폰이 이 지역에 없다: " + spec.DefaultSpawnId);
            }
        }

        private static void ValidatePortals(RegionSpec spec, RegionSpec[] specs)
        {
            var targetRegionIds = new HashSet<string>();
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (marker.Kind != MarkerKind.Portal && marker.Kind != MarkerKind.Gate)
                {
                    continue;
                }

                RegionSpec target = FindSpec(specs, marker.TargetRegionId);
                if (target == null)
                {
                    throw Invalid(spec, "포털의 대상 지역이 없다: " + marker.TargetRegionId);
                }

                if (!HasSpawn(target, marker.TargetSpawnId))
                {
                    throw Invalid(
                        spec, "포털의 대상 스폰이 없다: " + marker.TargetRegionId + "/" + marker.TargetSpawnId);
                }

                // 오브젝트 이름 Portal_To<Region> 이 한 지역 안에서 유일해야 한다.
                if (!targetRegionIds.Add(marker.TargetRegionId))
                {
                    throw Invalid(spec, "같은 지역으로 가는 포털이 둘 이상이다: " + marker.TargetRegionId);
                }
            }
        }

        // 막는 마커(침대, 출하 상자, 가게 좌판)는 막힌 칸이라 옆 칸에서 쓴다.
        // 옆에 설 자리가 있어야 하고, 그 자리가 포털이면 다가가다 지역이 바뀐다.
        private static void ValidateBlockingMarkers(RegionSpec spec)
        {
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                MarkerSpec marker = spec.Markers[i];
                if (!IsBlockingMarker(marker.Kind))
                {
                    continue;
                }

                string label = GetMarkerLabel(marker.Kind);
                Vector2Int cell = FindCell(spec, marker.Symbol);
                bool hasWalkableNeighbour = false;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int x = cell.x + dx;
                        int y = cell.y + dy;
                        if (IsPortalCell(spec, x, y))
                        {
                            throw Invalid(spec, label + " 옆 칸이 포털이다: (" + x + ", " + y + ")");
                        }

                        hasWalkableNeighbour |= IsWalkableCell(spec, x, y);
                    }
                }

                if (!hasWalkableNeighbour)
                {
                    throw Invalid(spec, label + " 옆에 걸을 수 있는 칸이 없다: (" + cell.x + ", " + cell.y + ")");
                }
            }
        }

        // 그 종류의 마커가 regionId 지역에 정확히 하나 있고 다른 지역에는 없어야 한다. 실내에는 두지 않는다.
        // 출하 상자는 밭 옆에, 가게는 마을에 하나씩 둔다는 기획을 지도가 벗어나지 않게 한다.
        private static void RequireOnlyIn(RegionSpec[] specs, MarkerKind kind, string regionId)
        {
            if (FindSpec(specs, regionId) == null)
            {
                throw new InvalidOperationException("지역이 없다: " + regionId);
            }

            string label = GetMarkerLabel(kind);
            for (int i = 0; i < specs.Length; i++)
            {
                RegionSpec spec = specs[i];
                int count = CountMarkers(spec, kind);
                if (spec.IsIndoor && count > 0)
                {
                    throw Invalid(spec, "실내 지역에 " + label + " 마커가 있다: " + count);
                }

                if (spec.Id == regionId)
                {
                    if (count != 1)
                    {
                        throw Invalid(spec, label + " 마커가 정확히 하나가 아니다: " + count);
                    }
                }
                else if (count > 0)
                {
                    throw Invalid(spec, label + " 마커는 " + regionId + " 지역에만 둔다: " + count);
                }
            }
        }

        // 넓히면 열리는 칸은 지도에서 흙 글자여야 한다 (프리팹에 처음부터 흙으로 그려 둔다. 길, 들꽃, 소품, 마커가 아니다).
        // 열린 뒤에는 흙과 같으므로 흙의 규칙(실내가 아니다, 옆 칸이 포털이 아니다)도 같이 지킨다. 한 칸이 두 단계에 들지 않는다.
        private static void ValidateExpansionSoil(RegionSpec spec)
        {
            RectInt[] stages = spec.ExpansionSoil;
            if (stages == null)
            {
                throw Invalid(spec, "넓히면 열리는 흙의 목록이 없다 (없으면 빈 배열이다)");
            }

            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].width <= 0 || stages[i].height <= 0)
                {
                    throw Invalid(spec, "넓히면 열리는 흙의 " + i + "번째 사각형이 비어 있다");
                }
            }

            var cells = new List<Vector2Int>();
            FindExpansionSoil(spec, cells, new List<int>());
            if (spec.IsIndoor && cells.Count > 0)
            {
                throw Invalid(spec, "실내 지역에 넓히면 열리는 흙이 있다: (" + cells[0].x + ", " + cells[0].y + ")");
            }

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                if (!TryGetSymbol(spec, cell.x, cell.y, out char symbol) || symbol != SoilSymbol)
                {
                    throw Invalid(spec, "넓히면 열리는 칸 (" + cell.x + ", " + cell.y + ") 이 지도의 흙 글자가 아니다");
                }

                if (cells.IndexOf(cell) != i)
                {
                    throw Invalid(spec, "넓히면 흙이 되는 칸 (" + cell.x + ", " + cell.y + ") 이 두 번 들어 있다");
                }

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (IsPortalCell(spec, cell.x + dx, cell.y + dy))
                        {
                            throw Invalid(
                                spec,
                                "넓히면 흙이 되는 칸 (" + cell.x + ", " + cell.y + ") 의 옆 칸이 포털이다: ("
                                + (cell.x + dx) + ", " + (cell.y + dy) + ")");
                        }
                    }
                }
            }
        }

        // 열린 흙의 둘레에 얹는 둥근 테두리의 조각은 사각형 밭의 여덟뿐이다 (M10g, PaintedRegions.FindSoilRim).
        // 어느 단계에서든 조각이 없는 모양이면 프리팹을 만들기 전에 여기서 멈춘다. 실내에는 밭이 없다 (ValidateSoil).
        private static void ValidateSoilRim(RegionSpec spec)
        {
            if (spec.IsIndoor)
            {
                return;
            }

            for (int level = BaseSoilLevel; level <= BaseSoilLevel + spec.ExpansionSoil.Length; level++)
            {
                PaintedRegions.FindSoilRim(spec, level);
            }
        }

        // 집 안은 방의 그림 (마루, 벽면, 띠, 문턱) 으로 그릴 수 있는 사각형의 방이어야 한다 (M10g S4, PaintedRegions.ValidateRoom).
        // 아니면 프리팹을 만들기 전에 여기서 멈춘다.
        private static void ValidateRoom(RegionSpec spec)
        {
            if (spec.IsIndoor)
            {
                PaintedRegions.ValidateRoom(spec);
            }
        }

        // 옮긴 흙은 예전 칸이 지금 흙이 아니고(그래야 저장의 칸이 예전 것인지 안다) 옮겨 간 칸이 모두 지금 흙이어야 한다.
        // 여기의 "지금 흙"은 처음부터 열린 흙이다. 예전 칸이 넓히면 열리는 칸과 겹치는 것은 괜찮다: 예전 지도의 저장은 farm 버전 1 이고,
        // 버전 1 은 넓히면 열리는 칸을 흙으로 읽지 않아 옮겨 읽는다 (FarmSaveCodec). 버전 2 의 저장에는 예전 지도의 칸이 남아 있지 않다.
        private static void ValidateMovedSoil(RegionSpec spec)
        {
            var from = new List<Vector2Int>();
            var to = new List<Vector2Int>();
            FindMovedSoil(spec, from, to);
            List<Vector2Int> soil = FindSoilCells(spec);
            for (int i = 0; i < from.Count; i++)
            {
                if (soil.Contains(from[i]))
                {
                    throw Invalid(spec, "예전 흙의 칸이 지금도 흙이다: " + from[i]);
                }

                if (!soil.Contains(to[i]))
                {
                    throw Invalid(spec, "예전 흙이 옮겨 간 칸이 흙이 아니다: " + from[i] + " -> " + to[i]);
                }
            }
        }

        // 고양이는 흙 칸이나 그 옆 칸에 서서 밭일을 한다. 흙 칸에 마커가 있으면 동작이 밭일과 겹치고,
        // 옆 칸이 포털이면 일하러 다가가다 지역이 바뀐다. 실내에는 밭을 두지 않는다.
        private static void ValidateSoil(RegionSpec spec)
        {
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                if (spec.Markers[i].Ground == SoilSymbol)
                {
                    throw Invalid(spec, "마커 '" + spec.Markers[i].Symbol + "' 의 바닥이 흙이다. 흙 칸에는 마커를 두지 않는다");
                }
            }

            List<Vector2Int> soilCells = FindSoilCells(spec);
            if (spec.IsIndoor && soilCells.Count > 0)
            {
                throw Invalid(spec, "실내 지역에 흙 칸이 있다: (" + soilCells[0].x + ", " + soilCells[0].y + ")");
            }

            for (int i = 0; i < soilCells.Count; i++)
            {
                Vector2Int cell = soilCells[i];
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cell.x + dx;
                        int y = cell.y + dy;
                        if (IsPortalCell(spec, x, y))
                        {
                            throw Invalid(
                                spec, "흙 칸 (" + cell.x + ", " + cell.y + ") 의 옆 칸이 포털이다: (" + x + ", " + y + ")");
                        }
                    }
                }
            }
        }

        private static void RequireSoil(RegionSpec[] specs, string regionId)
        {
            RegionSpec spec = FindSpec(specs, regionId);
            if (spec == null)
            {
                throw new InvalidOperationException("지역이 없다: " + regionId);
            }

            if (FindSoilCells(spec).Count == 0)
            {
                throw Invalid(spec, "흙 칸이 하나도 없다");
            }
        }

        // 빈 풀밭의 소품(S4h)은 바깥 지역에만 둔다. 집 안의 그림은 방의 모양으로만 칠한다 (PaintedRegions.DressIndoor).
        private static void ValidateOutdoorProps(RegionSpec spec)
        {
            if (!spec.IsIndoor)
            {
                return;
            }

            for (int row = 0; row < spec.Rows.Length; row++)
            {
                foreach (char symbol in spec.Rows[row])
                {
                    if (IsOutdoorPropSymbol(symbol))
                    {
                        throw Invalid(spec, "실내에 바깥 소품 글자가 있다: '" + symbol + "'");
                    }
                }
            }
        }

        // 걸을 수 있는 칸은 모두 한 덩어리로 이어져야 한다 (상하좌우. 대각 이동은 양옆이 열려야 해서 이음을 늘리지 않는다).
        // 소품이나 숲이 칸을 막아 섬이 생기면 그곳의 고양이·주민·채집 자리에 닿을 수 없다. 닫힌 막힌 길은 막힌 칸으로 센다.
        private static void ValidateConnected(RegionSpec spec)
        {
            int height = spec.Rows.Length;
            int width = spec.Rows[0].Length;
            var seen = new bool[width, height];
            var open = new Stack<Vector2Int>();
            int walkable = 0;
            Vector2Int start = new Vector2Int(-1, -1);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (IsWalkableCell(spec, x, y))
                    {
                        walkable++;
                        if (start.x < 0)
                        {
                            start = new Vector2Int(x, y);
                        }
                    }
                }
            }

            if (walkable == 0)
            {
                throw Invalid(spec, "걸을 수 있는 칸이 없다");
            }

            int reached = 1;
            seen[start.x, start.y] = true;
            open.Push(start);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (open.Count > 0)
            {
                Vector2Int cell = open.Pop();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (next.x >= 0 && next.y >= 0 && next.x < width && next.y < height && !seen[next.x, next.y]
                        && IsWalkableCell(spec, next.x, next.y))
                    {
                        seen[next.x, next.y] = true;
                        reached++;
                        open.Push(next);
                    }
                }
            }

            if (reached != walkable)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (IsWalkableCell(spec, x, y) && !seen[x, y])
                        {
                            throw Invalid(spec, "걸을 수 있는 칸이 한 덩어리가 아니다: (" + x + ", " + y + ") 에 닿을 수 없다 ("
                                + reached + "/" + walkable + ")");
                        }
                    }
                }
            }
        }

        /// <summary>빈 풀밭을 채우는 소품(꽃 덤불, 돌, 가로등, 벤치, 들꽃)의 글자인가.</summary>
        internal static bool IsOutdoorPropSymbol(char symbol)
        {
            return symbol == FlowerBushSymbol || symbol == RockSymbol || symbol == LampSymbol || symbol == BenchSymbol
                || symbol == FlowerPatchSymbol;
        }

        private static void RequireSpawn(RegionSpec[] specs, string regionId, string spawnId)
        {
            RegionSpec spec = FindSpec(specs, regionId);
            if (spec == null)
            {
                throw new InvalidOperationException("지역이 없다: " + regionId);
            }

            if (!HasSpawn(spec, spawnId))
            {
                throw Invalid(spec, "스폰이 없다: " + spawnId);
            }
        }

        private static bool IsTerrain(char symbol)
        {
            return IsWalkableTerrain(symbol) || BlockedTerrain.IndexOf(symbol) >= 0;
        }

        private static bool IsWalkableTerrain(char symbol)
        {
            return WalkableTerrain.IndexOf(symbol) >= 0;
        }

        private static RegionSpec FindSpec(RegionSpec[] specs, string regionId)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == regionId)
                {
                    return specs[i];
                }
            }

            return null;
        }

        internal static MarkerSpec FindMarker(RegionSpec spec, char symbol)
        {
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                if (spec.Markers[i].Symbol == symbol)
                {
                    return spec.Markers[i];
                }
            }

            return null;
        }

        private static bool HasSpawn(RegionSpec spec, string spawnId)
        {
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                if (spec.Markers[i].Kind == MarkerKind.Spawn && spec.Markers[i].SpawnId == spawnId)
                {
                    return true;
                }
            }

            return false;
        }

        // 그 칸의 여덟 이웃 가운데 비워 두는 칸이 하나라도 있는가.
        private static bool HasKeepClearNeighbor(RegionSpec spec, Vector2Int cell)
        {
            List<Vector2Int> keepClear = FindKeepClearCells(spec);
            for (int i = 0; i < keepClear.Count; i++)
            {
                Vector2Int offset = keepClear[i] - cell;
                if (offset != Vector2Int.zero && Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountMarkers(RegionSpec spec, MarkerKind kind)
        {
            int count = 0;
            for (int i = 0; i < spec.Markers.Length; i++)
            {
                if (spec.Markers[i].Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountSymbol(RegionSpec spec, char symbol)
        {
            int count = 0;
            for (int row = 0; row < spec.Rows.Length; row++)
            {
                string line = spec.Rows[row];
                for (int x = 0; x < line.Length; x++)
                {
                    if (line[x] == symbol)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        // 지도에 정확히 한 번 나오는 글자의 칸.
        private static Vector2Int FindCell(RegionSpec spec, char symbol)
        {
            for (int row = 0; row < spec.Rows.Length; row++)
            {
                int x = spec.Rows[row].IndexOf(symbol);
                if (x >= 0)
                {
                    return new Vector2Int(x, spec.Rows.Length - 1 - row);
                }
            }

            throw Invalid(spec, "지도에 없는 글자다: '" + symbol + "'");
        }

        private static bool TryGetSymbol(RegionSpec spec, int x, int y, out char symbol)
        {
            int row = spec.Rows.Length - 1 - y;
            if (row < 0 || row >= spec.Rows.Length || x < 0 || x >= spec.Rows[row].Length)
            {
                symbol = default;
                return false;
            }

            symbol = spec.Rows[row][x];
            return true;
        }

        internal static bool IsWalkableCell(RegionSpec spec, int x, int y)
        {
            if (!TryGetSymbol(spec, x, y, out char symbol))
            {
                return false;
            }

            // 마커의 바닥은 걸을 수 있는 지형이다 (ValidateMarkers). 막는 마커만 그 위를 막는다.
            MarkerSpec marker = FindMarker(spec, symbol);
            return marker != null ? !IsBlockingMarker(marker.Kind) : IsWalkableTerrain(symbol);
        }

        // 칸을 막고 옆 칸에서 쓰는 마커인가. 프리팹 조립이 이 종류의 칸에 Obstacles 타일을 놓는다.
        internal static bool IsBlockingMarker(MarkerKind kind)
        {
            return kind == MarkerKind.Bed || kind == MarkerKind.ShippingBin || kind == MarkerKind.SeedShop
                || kind == MarkerKind.QuestBoard || kind == MarkerKind.Gate || kind == MarkerKind.Stove
                || kind == MarkerKind.WorkBoard || kind == MarkerKind.FurnitureStall || kind == MarkerKind.CraftTable
                || kind == MarkerKind.Bookshelf || kind == MarkerKind.FestivalBooth;
        }

        // 검증 메시지에 쓰는 마커 종류의 이름.
        private static string GetMarkerLabel(MarkerKind kind)
        {
            switch (kind)
            {
                case MarkerKind.Bed:
                    return "침대";
                case MarkerKind.ShippingBin:
                    return "출하 상자";
                case MarkerKind.SeedShop:
                    return "가게 좌판";
                case MarkerKind.QuestBoard:
                    return "의뢰 게시판";
                case MarkerKind.Gate:
                    return "막힌 길";
                case MarkerKind.Stove:
                    return "화덕";
                case MarkerKind.WorkBoard:
                    return "일꾼 게시판";
                case MarkerKind.FurnitureStall:
                    return "가구 진열대";
                case MarkerKind.CraftTable:
                    return "작업대";
                case MarkerKind.Bookshelf:
                    return "책장";
                case MarkerKind.FestivalBooth:
                    return "축제 부스";
                default:
                    return kind.ToString();
            }
        }

        private static bool IsPortalCell(RegionSpec spec, int x, int y)
        {
            if (!TryGetSymbol(spec, x, y, out char symbol))
            {
                return false;
            }

            MarkerSpec marker = FindMarker(spec, symbol);
            // 막힌 길도 열리면 포털이다. 흙 칸과 막는 마커의 옆에 두지 않는다.
            return marker != null && (marker.Kind == MarkerKind.Portal || marker.Kind == MarkerKind.Gate);
        }

        private static void AddOnce(List<Vector2Int> cells, Vector2Int cell)
        {
            if (!cells.Contains(cell))
            {
                cells.Add(cell);
            }
        }

        // y 오름차순, 같은 y 안에서는 x 오름차순.
        private static int CompareCells(Vector2Int first, Vector2Int second)
        {
            return first.y != second.y ? first.y.CompareTo(second.y) : first.x.CompareTo(second.x);
        }

        private static InvalidOperationException Invalid(RegionSpec spec, string problem)
        {
            return new InvalidOperationException(spec.Id + " 지역의 지도가 틀렸다. " + problem);
        }

        // ------------------------------------------------------------------ 프리팹 조립

        private static void GetTerrain(
            RegionSpec spec, char symbol, PlaceholderArt.TileSet tiles, out Tile ground, out Tile obstacle)
        {
            if (!TryGetTerrain(symbol, tiles, out ground, out obstacle)
                || (obstacle == null) != IsWalkableTerrain(symbol))
            {
                throw Invalid(spec, "지형 표의 글자 목록과 타일 표가 어긋난다: '" + symbol + "'");
            }
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            var groupObject = new GameObject(name);
            groupObject.transform.SetParent(parent, false);
            return groupObject.transform;
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var tilemapObject = new GameObject(name);
            tilemapObject.transform.SetParent(parent, false);
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            var renderer = tilemapObject.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        private static SpawnPoint CreateSpawn(Transform parent, string id, Vector3 position)
        {
            var spawnObject = new GameObject("Spawn_" + id);
            spawnObject.transform.SetParent(parent, false);
            spawnObject.transform.localPosition = position;
            var spawn = spawnObject.AddComponent<SpawnPoint>();
            SetString(spawn, "_id", id);
            return spawn;
        }

        private static RegionPortal CreatePortal(Transform parent, MarkerSpec marker, Vector3 position)
        {
            var portalObject = new GameObject("Portal_To" + marker.TargetRegionId);
            portalObject.transform.SetParent(parent, false);
            portalObject.transform.localPosition = position;
            var portal = portalObject.AddComponent<RegionPortal>();
            SetString(portal, "_targetRegionId", marker.TargetRegionId);
            SetString(portal, "_targetSpawnId", marker.TargetSpawnId);
            return portal;
        }

        // 상호작용 대상은 상태가 없다. 오브젝트의 위치가 곧 칸이다.
        private static T CreateInteractable<T>(Transform parent, string name, Vector3 position)
            where T : Interactable
        {
            var interactableObject = new GameObject(name);
            interactableObject.transform.SetParent(parent, false);
            interactableObject.transform.localPosition = position;
            return interactableObject.AddComponent<T>();
        }

        internal enum MarkerKind
        {
            Spawn = 0,
            Portal = 1,
            Bed = 2,
            ShippingBin = 3,
            SeedShop = 4,
            QuestBoard = 5,
            Gate = 6,
            Stove = 7,
            WorkBoard = 8,
            FurnitureStall = 9,
            CraftTable = 10,
            Bookshelf = 11,
            FestivalBooth = 12,
        }

        /// <summary>지도의 글자 하나가 만드는 오브젝트. 그 칸의 바닥은 Ground 가 가리키는 지형 글자다.</summary>
        internal sealed class MarkerSpec
        {
            public char Symbol { get; private set; }
            public MarkerKind Kind { get; private set; }
            public char Ground { get; private set; }
            public string SpawnId { get; private set; }
            public string TargetRegionId { get; private set; }
            public string TargetSpawnId { get; private set; }

            public static MarkerSpec Spawn(char symbol, char ground, string spawnId)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.Spawn, Ground = ground, SpawnId = spawnId };
            }

            public static MarkerSpec Portal(char symbol, char ground, string targetRegionId, string targetSpawnId)
            {
                return new MarkerSpec
                {
                    Symbol = symbol,
                    Kind = MarkerKind.Portal,
                    Ground = ground,
                    TargetRegionId = targetRegionId,
                    TargetSpawnId = targetSpawnId,
                };
            }

            public static MarkerSpec Bed(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.Bed, Ground = ground };
            }

            public static MarkerSpec ShippingBin(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.ShippingBin, Ground = ground };
            }

            public static MarkerSpec SeedShop(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.SeedShop, Ground = ground };
            }

            public static MarkerSpec QuestBoard(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.QuestBoard, Ground = ground };
            }

            public static MarkerSpec Stove(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.Stove, Ground = ground };
            }

            public static MarkerSpec WorkBoard(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.WorkBoard, Ground = ground };
            }

            public static MarkerSpec FurnitureStall(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.FurnitureStall, Ground = ground };
            }

            public static MarkerSpec CraftTable(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.CraftTable, Ground = ground };
            }

            public static MarkerSpec Bookshelf(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.Bookshelf, Ground = ground };
            }

            public static MarkerSpec FestivalBooth(char symbol, char ground)
            {
                return new MarkerSpec { Symbol = symbol, Kind = MarkerKind.FestivalBooth, Ground = ground };
            }

            public static MarkerSpec Gate(char symbol, char ground, string targetRegionId, string targetSpawnId)
            {
                return new MarkerSpec
                {
                    Symbol = symbol,
                    Kind = MarkerKind.Gate,
                    Ground = ground,
                    TargetRegionId = targetRegionId,
                    TargetSpawnId = targetSpawnId,
                };
            }
        }

        /// <summary>지역 하나의 지도와 마커 표.</summary>
        internal sealed class RegionSpec
        {
            public string Id { get; set; }
            public string PrefabName { get; set; }
            public bool IsIndoor { get; set; }
            public string DefaultSpawnId { get; set; }
            public string[] Rows { get; set; }
            public MarkerSpec[] Markers { get; set; }

            /// <summary>예전 지도의 흙 (빈 사각형이면 없음). 지도를 넓히기 전의 저장을 읽으려고 둔다.</summary>
            public RectInt PreviousSoil { get; set; }

            /// <summary>예전 흙의 칸에 더하면 지금 흙의 칸이 되는 거리.</summary>
            public Vector2Int PreviousSoilOffset { get; set; }

            /// <summary>
            /// 밭을 넓히면 흙이 되는 칸의 사각형. i 번째 사각형이 밭 i + 1 단계에 열린다 (없으면 빈 배열).
            /// 지도에서는 빈 풀이고 걸을 수 있다. 처음부터 열린 흙(지도의 흙 글자)의 칸은 바꾸지 않는다.
            /// </summary>
            public RectInt[] ExpansionSoil { get; set; } = Array.Empty<RectInt>();
        }
    }
}
