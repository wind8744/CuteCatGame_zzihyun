using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 바깥 지역(마을, 농장, 목장)의 그림 층을 지도에서 만든다 (M10b S4). 지역의 바닥·장애물·밭의 흙 층은 그대로 칸의 뜻과 이름을 갖되
    /// 보이지 않게 두고, 그 위에 새 그림의 층 넷을 칠한다:
    /// 바닥(풀의 변형 셋, 흙), 가장자리(길·물의 blob 47 조각), 표시(출입구의 발자국, 밭의 일군 흙, 들꽃),
    /// 키 큰 것(나무·덤불·집·울타리·좌판·꽃 덤불·돌·가로등·벤치, 고양이와 같은 순서).
    /// 밭이 있는 지역은 열린 흙의 둥근 테두리 층을 밭의 단계마다 하나씩 더 갖는다 (M10g S3, PaintSoilRims).
    /// 배치 규칙은 Art/Pipeline/make_village.py 의 compose_village 와 같다. 임시 타일은 그림 층에 두지 않는다 (M10g S2): 그림이 없는 모양의 지도면 멈춘다.
    /// 집 안(실내)도 같은 원칙으로 같은 이름의 층 넷을 칠한다 (M10g S4, DressIndoor): 마루와 북쪽 벽면, 벽의 윗면 띠와 문턱, 벽의 꾸밈, 시설 넷과 침대.
    /// 침대에는 자는 고양이를 그리는 자는 자리를 단다 (M10h, AddBedSleepSpot): 자는 그림과 덮개의 묶음이고 꺼진 채로 저장한다.
    /// 그림은 먼저 Build Painted Art 로 들여와 있어야 한다. 같은 지도면 같은 층이 나온다.
    /// </summary>
    internal static class PaintedRegions
    {
        /// <summary>마을 그림의 폴더 (Art/Pipeline 의 make_village.py 가 쓴다).</summary>
        internal const string VillageFolder = PaintedArtBuilder.PaintedFolder + "/Village";

        /// <summary>지형 타일 → 그림 타일의 표.</summary>
        internal const string TerrainPath = PlaceholderWorldBuilder.DataFolder + "/SO_PaintedTerrain_Outdoor.asset";

        /// <summary>그림 층의 이름 (Grid 아래). 테스트가 이 이름으로 찾는다.</summary>
        internal const string GroundLayerName = "PaintedGround";
        internal const string EdgesLayerName = "PaintedEdges";
        internal const string MarksLayerName = "PaintedMarks";
        internal const string TallLayerName = "PaintedTall";

        /// <summary>밭의 테두리 층의 이름 앞머리. 뒤에 밭의 단계가 붙는다 (PaintedSoilRim0 이 처음의 밭). 테스트가 SoilRimLayerName 으로 찾는다.</summary>
        internal const string SoilRimLayerPrefix = "PaintedSoilRim";

        // 그림 층의 정렬 순서. 바닥(0) < 길·물 가장자리(1) < 표시(2, 밭의 흙 층과 같다) < 밭의 테두리(3) < 꾸미기·채집물·덮개(4)
        // < 키 큰 것(9, 고양이·작물과 같다). 물은 키 큰 층과 따로 두어 낚시 찌(4)가 물 위에 뜬다.
        private const int GroundOrder = 0;
        private const int EdgesOrder = 1;
        private const int MarksOrder = 2;

        /// <summary>
        /// 밭의 테두리 층의 정렬 순서 (M10g §5.1). 갈린 흙·젖은 흙의 덧그림(2) 위라 맨흙과 함께 한 번에 깎이고, 잠긴 칸의 덮개(4)와 작물(9)의 아래다.
        /// </summary>
        internal const int SoilRimOrder = 3;

        // 풀의 변형 셋과 그 이름 뒤에 붙는 글자 (SPR_Tile_Grass<계절>, _B, _C). 칸마다 VariantIndex 로 고른다.
        private static readonly string[] s_grassVariantSuffixes = { string.Empty, "_B", "_C" };

        // 칸의 이웃 비트 (blob 47). 대각은 양옆 직교 이웃이 둘 다 같은 땅일 때만 센다. 북쪽이 y + 1 이다.
        private const int North = 1;
        private const int NorthEast = 2;
        private const int East = 4;
        private const int SouthEast = 8;
        private const int South = 16;
        private const int SouthWest = 32;
        private const int West = 64;
        private const int NorthWest = 128;

        // 이웃 여덟이 모두 같은 땅인 칸 (안쪽 칸).
        private const int FullMask = North | NorthEast | East | SouthEast | South | SouthWest | West | NorthWest;

        // 밭의 테두리 조각 (M10g §5.1): 풀색의 띠와 둥근 모서리를 열린 흙의 바깥 줄 위에 덧그린다. 흙·갈린 흙·젖은 흙의 타일은 그대로다.
        // 그림은 사각형 밭에 필요한 여덟뿐이다 (바깥 모서리 넷, 변 넷. Art/Pipeline/spec.json 의 village.soil_rim.masks).
        // 이름은 길의 가장자리처럼 "열린 흙인 이웃" 의 마스크다. 이 순서로 풀의 그림 줄에 실려 계절마다 짝지어 바뀐다 (BuildTerrain).
        private const string SoilRimFamily = "SoilRim";
        private static readonly int[] s_soilRimMasks =
        {
            East | SouthEast | South,
            East | SouthEast | South | SouthWest | West,
            South | SouthWest | West,
            North | NorthEast | East | SouthEast | South,
            North | South | SouthWest | West | NorthWest,
            North | NorthEast | East,
            North | NorthEast | East | West | NorthWest,
            North | West | NorthWest,
        };

        // 변형을 고르는 해시 (make_village.py 의 grass_variant 와 같은 식).
        private const long VariantHashX = 73856093L;
        private const long VariantHashY = 19349663L;
        private const int VariantHashModulo = 7;

        /// <summary>
        /// 지역 바깥에 그림 층만 까는 테두리의 너비 (칸, M10d R3). 카메라는 구석의 고양이를 조작 뭉치 위로 올리거나(약 2 칸) 꺾쇠를 위 HUD 띠 밑으로 내릴 때
        /// 지역 밖을 보인다. 그 자리에 "지도 밖"의 바탕색 대신 같은 풀과 덤불 한 줄이 보이게 한다. 걷기 격자와 카메라 경계(숨긴 지형 층)는 그대로다.
        /// </summary>
        internal const int OutsideMargin = 4;

        // 나무의 잎은 발에서 약 2.3칸 솟고 좌우로 반 칸 넘게 퍼진다. 그 안(위 두 줄, 옆 한 칸)에 출입구·밭·채집 자리가 있으면
        // 그 칸을 가리지 않게 덤불(약 0.85칸)을 둔다. 덤불은 바로 위 칸의 아래쪽만 조금 덮는다.
        private const int TreeCoverRows = 2;
        private const int TreeCoverColumns = 1;

        /// <summary>
        /// 집 그림의 발을 덩어리 아래 줄의 가운데보다 이만큼(유닛) 올린다. Individual 정렬은 타일의 칸 자리에 칸의 변환을 더한 곳으로 앞뒤를 가려서(실측),
        /// 같은 줄의 게시판·좌판과 비기면 집이 앞에 그려져 그것들을 가렸다. 2 px 올려 집이 뒤에 온다. 눈에는 보이지 않는다.
        /// </summary>
        internal const float HouseSortLift = 0.02f;

        // 이웃집의 그림(SPR_House_Pink)이 덮는 덩어리: 4×2 칸. 발은 아래 줄의 가로 가운데다.
        private const string NeighborHouseSprite = "SPR_House_Pink";
        private const int HouseWidthCells = 4;
        private const int HouseHeightCells = 2;

        // 농장의 내 집(SPR_House_Home)이 덮는 덩어리: 3×2 칸이고 아래 줄의 가운데가 문이다 (M10g §5.2).
        // 발은 이웃집과 달리 덩어리의 아랫변(문 칸의 아랫변)이다: 문 앞에 선 고양이는 집의 앞이고, 문 칸에 드는 순간 집의 뒤가 되어 어두운 문 안으로 사라진다.
        private const string HomeHouseSprite = "SPR_House_Home";
        private const int HomeWidthCells = 3;
        private const int HomeHeightCells = 2;
        private const float HomeFeetDrop = -0.5f;

        // 닫힌 나무 문의 발은 칸의 가운데보다 이만큼 아래다: 가운데에 세우면 문 칸의 발자국이 문살 밑으로 반쯤 비어져 나온다.
        internal const float GateFeetDrop = -0.25f;

        // 지형 글자 (PlaceholderRegions.TryGetTerrain 과 같다).
        private const char GrassSymbol = 'g';
        private const char PathSymbol = 'p';
        private const char SoilSymbol = 's';
        private const char WaterSymbol = 'w';
        private const char TreeSymbol = 'T';
        private const char WallSymbol = 'H';
        private const char FenceSymbol = 'f';
        private const char PortalSymbol = 'P';
        private const char DoorSymbol = 'D';

        // 집 안의 지형 글자: 마루와 안벽 (PlaceholderRegions.TryGetTerrain).
        private const char FloorSymbol = 'o';
        private const char InnerWallSymbol = 'W';

        // 집 안의 그림 (Art/Pipeline/make_home.py). 마루는 풀처럼 변형 셋을 칸마다 섞고, 북쪽 벽면은 아랫장 (줄 y = 높이 - 1) 과
        // 격자 밖의 윗장 (그 위 줄: 벽지의 끝과 벽의 윗면) 두 장이다. 옆벽과 앞벽은 윗면만 보이는 띠고 그 바깥은 카메라의 어둠이다.
        private const string HomeFloorSprite = "SPR_Tile_HomeFloor";
        private const string HomeWallSprite = "SPR_Tile_HomeWall";
        private const string HomeWallKnotSuffix = "_B";
        private const string HomeWallTopSprite = "SPR_Tile_HomeWallTop";
        private const string HomeEdgeSprite = "SPR_Tile_HomeEdge_";
        private const string HomeDoorSprite = "SPR_Tile_HomeEdge_Door";
        private const string HomeDecorSprite = "SPR_Tile_HomeDecor_";
        private const string HomeBedSprite = "SPR_HomeBed_Default";
        private const string HomeBedCoverSprite = "SPR_HomeBed_Cover";

        /// <summary>침대의 자는 자리 (M10h): 침대의 자식인 묶음과 그 안의 자는 그림·덮개의 이름. 테스트가 이 이름으로 찾는다.</summary>
        internal const string BedSleepSpotName = "SleepSpot";
        internal const string BedSleepCatName = "Cat";
        internal const string BedSleepCoverName = "Cover";

        /// <summary>
        /// 자는 자리의 묶음이 침대 그림의 발 (침대 칸의 아랫변) 보다 앞에 서는 거리 (유닛). 앞뒤는 발의 y 로 가리므로 (IndoorFeetDrop) 이만큼 아래에 두면 침대 그림 위에 그려진다.
        /// 침대 앞 칸에 선 것의 발은 그 칸의 가운데이거나 (애완동물) 몸의 반지름 0.3 칸만큼 변에서 떨어져 있어 (조종하는 고양이) 이 묶음보다 앞이다.
        /// </summary>
        internal const float BedSleepSortGap = 0.1f;

        // 자는 그림을 놓는 자리: 침대 캔버스 (100 × 120) 안의 (가로 가운데의 열, 위에서 센 발 줄). Art/Pipeline/make_home.py 의 SLEEP_TUCKED·SLEEP_ON_TOP 과 같은 값이다.
        // 이불 속인지 이불 위인지는 여기서 고르지 않는다: 덮개의 그림이 정한다 (BedSleepOffset).
        private const int BedCanvasWidth = 100;
        private const int BedCanvasHeight = 120;
        private const int BedSleepColumn = 46;
        private const int BedSleepTuckedRow = 100;
        private const int BedSleepOnTopRow = 108;

        // 덮개의 보이는 키가 이보다 크면 이불까지 그린 덮개다 (이불 속). 발치 판만이면 13 px, 이불까지면 57 px 이다.
        private const int BedQuiltMinPixels = 30;
        private const byte BedCoverVisibleAlpha = 128;
        private const string HomeStationSprite = "SPR_HomeStation_";

        // 널에 옹이가 있는 벽면 (_B) 을 두는 칸: 세 칸에 하나 (x 2, 5, 8, 11. 시설이 가리지 않는 칸이 섞이게 고른 자리다).
        private const int HomeWallKnotEvery = 3;
        private const int HomeWallKnotPhase = 2;

        /// <summary>
        /// 집 안의 시설과 침대는 발을 칸의 가운데가 아니라 아랫변에 둔다 (M10g §4.5). 북쪽 벽의 시설은 벽 밑 (바닥의 윗변) 에 서서 그 앞줄의 고양이가 늘 앞이고,
        /// 침대는 아래 칸에 선 고양이의 뒤, 옆 칸 가운데에 선 고양이의 앞이다. 앞뒤는 옮긴 발의 자리로 가린다 (HouseSortLift 의 실측).
        /// </summary>
        internal const float IndoorFeetDrop = -0.5f;

        // 북쪽 벽의 꾸밈: 시설이 없는 벽 칸의 열 (x) 과 그 조각. 두 집이 같은 표를 쓰고 (넓힌 집은 같은 좌표에 동쪽만 넓다) 방 밖의 열은 건너뛴다.
        // (1, 6) 은 폰에서 목표의 판 밑이라 비운다. 넓힌 집의 (8, 6)·(11, 6) 은 빈 벽으로 둔다: 칸마다 걸면 벽이 시설의 줄처럼 읽힌다.
        private static readonly KeyValuePair<int, string>[] s_homeWallDecor =
        {
            new KeyValuePair<int, string>(5, "Window"),
            new KeyValuePair<int, string>(7, "Frame"),
            new KeyValuePair<int, string>(9, "Plant"),
            new KeyValuePair<int, string>(10, "Window"),
        };

        // 빈 풀밭을 채우는 소품의 그림 (S4h). 꽃 덤불과 들꽃은 계절 넷이 있고, 돌·가로등·벤치는 사철 같다.
        private const string FlowerBushSprite = "SPR_FlowerBush_";
        private const string FlowerPatchSprite = "SPR_Tile_FlowerPatch_";
        private const string RockSprite = "SPR_Rock";
        private const string LampSprite = "SPR_Lamp";
        private const string BenchSprite = "SPR_Bench";

        /// <summary>
        /// 지형 타일 → 그림 타일의 표를 만든다. 계절의 풀(변형 셋)과 나무(나무, 덤불), 축제 부스의 닫힘·열림, 밭의 흙 셋.
        /// 같은 지형 타일의 계절끼리는 그림 타일의 순서가 같아 짝지어 바뀐다. 임시 타일(계절 타일 포함)이 먼저 있어야 한다.
        /// </summary>
        internal static PaintedTerrain BuildTerrain(PlaceholderArt.TileSet tiles)
        {
            var rows = new List<KeyValuePair<TileBase, TileBase[]>>();
            var grassSet = new List<TileBase[]>();
            var treeSet = new List<TileBase[]>();
            foreach (Season season in Seasons())
            {
                // 풀의 짝: 변형 셋과 그 위에 깔린 들꽃 (S4h), 밭의 테두리 여덟 (M10g: 그 계절 풀의 바탕색이라 풀과 한 번에 바뀌어야 한다).
                // 들꽃은 표시 층, 테두리는 제 층들에 있지만 짝지어 바꾸기는 모든 그림 층을 본다 (보이지 않는 단계의 테두리 층도).
                int flowerIndex = s_grassVariantSuffixes.Length;
                var grass = new TileBase[flowerIndex + 1 + s_soilRimMasks.Length];
                for (int i = 0; i < s_grassVariantSuffixes.Length; i++)
                {
                    grass[i] = GrassTile(season, i);
                }

                grass[flowerIndex] = VillageTile(FlowerPatchSprite + season);
                for (int i = 0; i < s_soilRimMasks.Length; i++)
                {
                    grass[flowerIndex + 1 + i] = SoilRimTile(season, s_soilRimMasks[i]);
                }

                rows.Add(Row(LoadRequiredAsset<TileBase>(PlaceholderSeasons.GetGrassTilePath(season)), grass));
                grassSet.Add(grass);

                // 나무의 짝: 나무, 덤불, 꽃 덤불 (꽃 덤불의 칸도 보이지 않는 나무 타일이 막는다).
                var tree = new[] { VillageTile("SPR_Tree_" + season), VillageTile("SPR_Bush_" + season), VillageTile(FlowerBushSprite + season) };
                rows.Add(Row(LoadRequiredAsset<TileBase>(PlaceholderSeasons.GetTreeTilePath(season)), tree));
                treeSet.Add(tree);
            }

            var boothClosed = new[] { VillageTile("SPR_FestivalBooth_Closed") };
            var boothOpen = new[] { VillageTile("SPR_FestivalBooth_Open") };
            rows.Add(Row(tiles.FestivalBoothClosed, boothClosed));
            rows.Add(Row(tiles.FestivalBoothOpen, boothOpen));

            // Region.SwapTerrainTile 이 서로 바꾸는 줄끼리 (계절은 어느 계절에서 어느 계절로든 건너뛴다).
            ValidateSwapSet("grass", grassSet);
            ValidateSwapSet("tree", treeSet);
            ValidateSwapSet("festival booth", new List<TileBase[]> { boothClosed, boothOpen });
            rows.Add(Row(tiles.Soil, new[] { VillageTile("SPR_Tile_Soil") }));
            rows.Add(Row(tiles.SoilTilled, new[] { VillageTile("SPR_Tile_SoilTilled") }));
            rows.Add(Row(tiles.SoilWatered, new[] { VillageTile("SPR_Tile_SoilWatered") }));

            var terrain = LoadOrCreateAsset<PaintedTerrain>(TerrainPath);
            var serialized = new SerializedObject(terrain);
            SerializedProperty array = serialized.FindProperty("_rows");
            array.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                SerializedProperty row = array.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("_terrain").objectReferenceValue = rows[i].Key;
                SerializedProperty painted = row.FindPropertyRelative("_painted");
                painted.arraySize = rows[i].Value.Length;
                for (int j = 0; j < rows[i].Value.Length; j++)
                {
                    painted.GetArrayElementAtIndex(j).objectReferenceValue = rows[i].Value[j];
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(terrain);
            return terrain;
        }

        /// <summary>
        /// 지역 프리팹(조립 중)에 그림 층 넷과 밭의 테두리 층들을 만들어 칠하고, 지형의 세 층(바닥, 장애물, 밭의 흙)은 보이지 않게 한다.
        /// 지역의 그림 필드(_paintedTerrain, _paintedLayers, _paintedObstacles, _paintedFarmSoil, _paintedSoilRims)도 채운다.
        /// </summary>
        internal static void Dress(
            PlaceholderRegions.RegionSpec spec,
            Region region,
            Transform grid,
            Tilemap[] hiddenLayers)
        {
            var terrain = LoadRequiredAsset<PaintedTerrain>(TerrainPath);
            Tilemap ground = CreateLayer(grid, GroundLayerName, GroundOrder, false);
            Tilemap edges = CreateLayer(grid, EdgesLayerName, EdgesOrder, false);
            Tilemap marks = CreateLayer(grid, MarksLayerName, MarksOrder, false);
            Tilemap tall = CreateLayer(grid, TallLayerName, PaintedArtRules.CharacterSortingOrder, true);

            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    char symbol = SymbolAt(spec, x, y);
                    PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
                    char floor = marker != null ? marker.Ground : symbol;

                    ground.SetTile(cell, FloorFor(spec, floor, x, y));
                    if (IsPathLike(floor))
                    {
                        edges.SetTile(cell, EdgeTile("PathEdge", Mask(spec, x, y, IsPathLike)));
                    }
                    else if (floor == WaterSymbol)
                    {
                        edges.SetTile(cell, EdgeTile("WaterEdge", Mask(spec, x, y, IsWater)));
                    }

                    if (floor == PortalSymbol)
                    {
                        marks.SetTile(cell, VillageTile("SPR_Tile_PortalPaw"));
                    }
                    else if (floor == PlaceholderRegions.FlowerPatchSymbol)
                    {
                        // 들꽃은 걸을 수 있는 땅 장식이라 고양이(9) 아래의 표시 층에 깐다.
                        marks.SetTile(cell, VillageTile(FlowerPatchSprite + Season.Spring));
                    }

                    TileBase standing = marker != null ? MarkerTile(spec, marker) : TerrainTile(spec, symbol, x, y);
                    if (standing != null)
                    {
                        tall.SetTile(cell, standing);
                        if (marker != null && marker.Kind == PlaceholderRegions.MarkerKind.Gate)
                        {
                            tall.SetTransformMatrix(cell, Matrix4x4.Translate(new Vector3(0f, GateFeetDrop, 0f)));
                        }
                    }
                }
            }

            PlaceHouses(spec, tall);
            DressOutside(spec, ground, edges, tall);
            List<Tilemap> soilRims = PaintSoilRims(spec, grid);

            foreach (Tilemap hidden in hiddenLayers)
            {
                hidden.GetComponent<TilemapRenderer>().enabled = false;
            }

            // 테두리 층도 그림 층이다: 계절의 짝지어 바꾸기가 보이지 않는 단계의 층까지 닿아야 넓힌 순간에 그 계절의 테두리가 나온다.
            var layers = new List<Object> { ground, edges, marks, tall };
            var rimRenderers = new List<Object>();
            foreach (Tilemap rim in soilRims)
            {
                layers.Add(rim);
                rimRenderers.Add(rim.GetComponent<TilemapRenderer>());
            }

            SetObject(region, "_paintedTerrain", terrain);
            SetObjectArray(region, "_paintedLayers", layers);
            SetObject(region, "_paintedObstacles", tall);
            SetObject(region, "_paintedFarmSoil", marks);
            SetObjectArray(region, "_paintedSoilRims", rimRenderers);
        }

        /// <summary>
        /// 집 안의 프리팹(조립 중)에 그림 층 넷을 만들어 칠하고, 지형의 층(바닥, 장애물, 밭의 흙)은 보이지 않게 한다 (M10g S4).
        /// 바닥 층에 마루와 북쪽 벽면, 가장자리 층에 벽의 윗면 띠·벽면의 윗장·문턱과 깔개, 표시 층에 벽의 꾸밈, 키 큰 층에 시설과 침대.
        /// 윗장과 북쪽 구석의 띠는 격자 밖의 줄 (y = 높이) 에 칠한다 (걷기 격자와 카메라의 경계는 숨긴 지형 층 그대로다).
        /// 가구의 층 (Decor) 은 그대로 보인다. 지역의 _paintedLayers 와 _paintedObstacles 를 채운다: 꺾쇠가 시설의 그림을 감싼다 (Region.TargetArea).
        /// 계절과 밭이 없어 그림 표 (_paintedTerrain) 는 두지 않는다.
        /// </summary>
        internal static void DressIndoor(
            PlaceholderRegions.RegionSpec spec,
            Region region,
            Transform grid,
            Tilemap[] hiddenLayers)
        {
            ValidateRoom(spec);
            Tilemap ground = CreateLayer(grid, GroundLayerName, GroundOrder, false);
            Tilemap edges = CreateLayer(grid, EdgesLayerName, EdgesOrder, false);
            Tilemap marks = CreateLayer(grid, MarksLayerName, MarksOrder, false);
            Tilemap tall = CreateLayer(grid, TallLayerName, PaintedArtRules.CharacterSortingOrder, true);

            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            int east = width - 1;
            int north = height - 1;
            for (int y = 0; y <= height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    bool isSide = x == 0 || x == east;
                    if (y == height)
                    {
                        // 격자 밖의 줄: 벽면의 윗장과 그 위에 얹힌 벽의 윗면.
                        edges.SetTile(cell, isSide ? HomeEdgeTile(x == 0 ? "NW" : "NE") : VillageTile(HomeWallTopSprite));
                    }
                    else if (isSide)
                    {
                        edges.SetTile(cell, HomeEdgeTile(y == 0 ? (x == 0 ? "SW" : "SE") : (x == 0 ? "W" : "E")));
                    }
                    else if (y == 0)
                    {
                        edges.SetTile(cell, IsRoomDoor(spec, x, y) ? VillageTile(HomeDoorSprite) : HomeEdgeTile("S"));
                    }
                    else if (y == north)
                    {
                        ground.SetTile(cell, VillageTile(HomeWallSprite + (x % HomeWallKnotEvery == HomeWallKnotPhase ? HomeWallKnotSuffix : string.Empty)));
                    }
                    else
                    {
                        ground.SetTile(cell, VillageTile(HomeFloorSprite + s_grassVariantSuffixes[VariantIndex(x, y)]));
                    }

                    if (y == height)
                    {
                        continue;
                    }

                    PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, SymbolAt(spec, x, y));
                    string standing = marker != null ? IndoorStandingSprite(marker.Kind) : null;
                    if (standing != null)
                    {
                        tall.SetTile(cell, VillageTile(standing));
                        tall.SetTransformMatrix(cell, Matrix4x4.Translate(new Vector3(0f, IndoorFeetDrop, 0f)));
                    }
                }
            }

            foreach (KeyValuePair<int, string> decor in s_homeWallDecor)
            {
                if (decor.Key < east)
                {
                    marks.SetTile(new Vector3Int(decor.Key, north, 0), VillageTile(HomeDecorSprite + decor.Value));
                }
            }

            foreach (Tilemap hidden in hiddenLayers)
            {
                hidden.GetComponent<TilemapRenderer>().enabled = false;
            }

            SetObjectArray(region, "_paintedLayers", new List<Object> { ground, edges, marks, tall });
            SetObject(region, "_paintedObstacles", tall);
        }

        /// <summary>
        /// 집 안의 지도가 방의 그림으로 그릴 수 있는 모양인가: 안벽이 두른 사각형이고, 안은 모두 마루 (침대와 스폰의 바닥도 마루),
        /// 북쪽 줄은 안벽이거나 시설, 앞줄은 안벽이거나 문이다. 벽의 꾸밈을 거는 열은 시설이 없는 벽이어야 한다.
        /// 아니면 InvalidOperationException 이다 (임시 타일로 물러서지 않는다). 에셋을 건드리지 않는다.
        /// </summary>
        internal static void ValidateRoom(PlaceholderRegions.RegionSpec spec)
        {
            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            int east = width - 1;
            int north = height - 1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char symbol = SymbolAt(spec, x, y);
                    PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
                    bool isSide = x == 0 || x == east;
                    bool isInside = !isSide && y > 0 && y < north;
                    bool isWall = symbol == InnerWallSymbol;
                    bool isStation = marker != null && marker.Kind != PlaceholderRegions.MarkerKind.Bed && IndoorStandingSprite(marker.Kind) != null;
                    bool fits;
                    if (isInside)
                    {
                        // 안의 마커는 스폰과 침대뿐이다 (시설은 벽의 줄에 선다).
                        bool isFloor = (marker != null ? marker.Ground : symbol) == FloorSymbol;
                        bool isRoomMarker = marker == null || marker.Kind == PlaceholderRegions.MarkerKind.Spawn
                            || marker.Kind == PlaceholderRegions.MarkerKind.Bed;
                        fits = isFloor && isRoomMarker;
                    }
                    else if (isSide)
                    {
                        fits = isWall;
                    }
                    else if (y == north)
                    {
                        fits = isWall || (isStation && marker.Ground == FloorSymbol);
                    }
                    else
                    {
                        fits = isWall || IsRoomDoor(spec, x, y);
                    }

                    if (!fits)
                    {
                        throw new InvalidOperationException(
                            spec.Id + " 지역: 방의 그림으로 그릴 수 없는 칸이다: (" + x + ", " + y + ") 의 '" + symbol + "'");
                    }
                }
            }

            foreach (KeyValuePair<int, string> decor in s_homeWallDecor)
            {
                if (decor.Key < east && SymbolAt(spec, decor.Key, north) != InnerWallSymbol)
                {
                    throw new InvalidOperationException(
                        spec.Id + " 지역: 벽의 꾸밈 (" + decor.Value + ") 을 걸 열 " + decor.Key + " 이 빈 벽이 아니다");
                }
            }
        }

        /// <summary>
        /// 침대에 자는 자리를 단다 (M10h §5.1): 침대의 자식 SleepSpot (Sorting Group, 고양이와 같은 순서) 과 그 안의 자는 그림 Cat, 덮개 Cover.
        /// 묶음의 발은 침대 그림의 발보다 BedSleepSortGap 앞이고, 두 그림은 그만큼 올려 침대 그림과 같은 자리에 포갠다. 묶음 안에서 덮개가 고양이 위다.
        /// 자는 그림은 플레이어와 같은 배율 (PaintedCats.BodyScale) 이고 비워 둔다: 잠들 때 그 털의 그림을 넣는다 (BedSleepSpot.Show).
        /// 주민·표지판과 같이 기본 재질이라 방의 조명을 함께 받는다. 꺼진 채로 저장한다. 내려앉기의 수치는 하루의 수치 (DaySettings) 에 있어 그 에셋이 먼저 있어야 한다.
        /// </summary>
        internal static BedSleepSpot AddBedSleepSpot(Bed bed)
        {
            var spotObject = new GameObject(BedSleepSpotName);
            spotObject.transform.SetParent(bed.transform, false);

            // 침대는 칸의 가운데에 있고 그림의 발은 칸의 아랫변이다.
            spotObject.transform.localPosition = new Vector3(0f, IndoorFeetDrop - BedSleepSortGap, 0f);
            var group = spotObject.AddComponent<SortingGroup>();
            group.sortingOrder = PaintedArtRules.CharacterSortingOrder;
            var spot = spotObject.AddComponent<BedSleepSpot>();

            var catObject = new GameObject(BedSleepCatName);
            catObject.transform.SetParent(spotObject.transform, false);
            Vector2 offset = BedSleepOffset();
            catObject.transform.localPosition = new Vector3(offset.x, BedSleepSortGap + offset.y, 0f);
            catObject.transform.localScale = new Vector3(PaintedCats.BodyScale, PaintedCats.BodyScale, 1f);
            var catRenderer = catObject.AddComponent<SpriteRenderer>();
            PaintedArtRules.ApplyCharacterSorting(catRenderer);

            var coverObject = new GameObject(BedSleepCoverName);
            coverObject.transform.SetParent(spotObject.transform, false);
            coverObject.transform.localPosition = new Vector3(0f, BedSleepSortGap, 0f);
            var coverRenderer = coverObject.AddComponent<SpriteRenderer>();
            coverRenderer.sprite = LoadRequiredAsset<Sprite>(VillageFolder + "/" + HomeBedCoverSprite + ".png");
            PaintedArtRules.ApplyCharacterSorting(coverRenderer);
            coverRenderer.sortingOrder = PaintedArtRules.CharacterSortingOrder + 1;

            SetObject(spot, "_cat", catRenderer);
            SetObject(spot, "_cover", coverRenderer);
            SetObject(spot, "_settings", LoadRequiredAsset<DaySettings>(PlaceholderWorldBuilder.DaySettingsAssetPath));
            SetObject(bed, "_sleepSpot", spot);
            spotObject.SetActive(false);
            return spot;
        }

        /// <summary>
        /// 자는 그림의 발이 침대 그림의 발에서 떨어진 거리 (유닛, 플레이어의 배율로 놓은 그림의 피벗). 덮개의 그림이 이불까지 그렸으면 이불 속의 자리, 발치 판만이면 이불 위의 자리다.
        /// 어느 쪽인지는 그림을 만드는 쪽 (Art/Pipeline/spec.json 의 village.home.sleep) 이 덮개를 그릴 때 정하고, 게임은 들여온 덮개에서 읽는다: 고르는 값이 한 곳에만 있다.
        /// </summary>
        internal static Vector2 BedSleepOffset()
        {
            Vector2Int pixel = BedSleepPixel(BedCoverIsQuilt());
            float pixels = PaintedArtRules.PixelsPerUnit;
            return new Vector2(
                (pixel.x - BedCanvasWidth / 2) / pixels,
                (BedCanvasHeight - PaintedArtRules.FeetMarginPixels - pixel.y) / pixels);
        }

        /// <summary>자는 그림을 놓는 자리: 침대 캔버스 안의 (가로 가운데의 열, 위에서 센 발 줄). 이불 속과 이불 위의 값이고 make_home.py 의 SLEEP_TUCKED·SLEEP_ON_TOP 과 같다 (테스트가 견준다).</summary>
        internal static Vector2Int BedSleepPixel(bool isQuilt)
        {
            return new Vector2Int(BedSleepColumn, isQuilt ? BedSleepTuckedRow : BedSleepOnTopRow);
        }

        /// <summary>덮개의 그림이 이불까지 그린 것인가 (이불 속). 발치 판만이면 false (이불 위). 들여온 PNG 의 보이는 키로 가른다. 캔버스가 침대의 것이 아니면 던진다.</summary>
        internal static bool BedCoverIsQuilt()
        {
            string path = VillageFolder + "/" + HomeBedCoverSprite + ".png";
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!File.Exists(path) || !texture.LoadImage(File.ReadAllBytes(path)))
                {
                    throw new InvalidOperationException(path + ": 침대의 덮개 그림을 읽을 수 없다. 먼저 Build Painted Art 를 실행한다");
                }

                if (texture.width != BedCanvasWidth || texture.height != BedCanvasHeight)
                {
                    throw new InvalidOperationException(
                        path + ": 덮개의 캔버스가 침대의 것 (" + BedCanvasWidth + "×" + BedCanvasHeight + ") 이 아니다: " + texture.width + "×" + texture.height);
                }

                // 픽셀은 아래 줄부터다. 보이는 가장 위 줄까지가 덮개의 키다.
                Color32[] pixels = texture.GetPixels32();
                int top = -1;
                for (int i = pixels.Length - 1; i >= 0 && top < 0; i--)
                {
                    if (pixels[i].a >= BedCoverVisibleAlpha)
                    {
                        top = i / texture.width;
                    }
                }

                return top - PaintedArtRules.FeetMarginPixels + 1 > BedQuiltMinPixels;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // 집 안의 마커 칸에 서는 그림의 이름. 서는 것이 없는 마커 (스폰, 문) 는 null 이다.
        private static string IndoorStandingSprite(PlaceholderRegions.MarkerKind kind)
        {
            switch (kind)
            {
                case PlaceholderRegions.MarkerKind.Bed:
                    return HomeBedSprite;
                case PlaceholderRegions.MarkerKind.CraftTable:
                case PlaceholderRegions.MarkerKind.Bookshelf:
                case PlaceholderRegions.MarkerKind.WorkBoard:
                case PlaceholderRegions.MarkerKind.Stove:
                    return HomeStationSprite + kind;
                default:
                    return null;
            }
        }

        // 앞벽의 문 칸인가 (바닥이 문인 포털).
        private static bool IsRoomDoor(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, SymbolAt(spec, x, y));
            return marker != null && marker.Kind == PlaceholderRegions.MarkerKind.Portal && marker.Ground == DoorSymbol;
        }

        // 벽의 윗면 띠의 조각 (W, E, S 와 네 구석).
        private static TileBase HomeEdgeTile(string piece)
        {
            return VillageTile(HomeEdgeSprite + piece);
        }

        /// <summary>밭이 그 단계일 때의 테두리 층의 이름 (Grid 아래).</summary>
        internal static string SoilRimLayerName(int level)
        {
            return SoilRimLayerPrefix + level.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 밭이 그 단계일 때 열린 흙의 바깥 줄의 칸과, 그 칸에 얹는 테두리 조각의 마스크 (열린 흙인 이웃의 비트). 안쪽 칸은 들어 있지 않다.
        /// 흙이 없는 지역이면 빈 표다. 조각이 여덟뿐이라 열린 흙이 두 칸 이상 폭의 사각형이 아니면 멈춘다 (한 칸 폭, ㄱ 자, 맞붙은 두 밭):
        /// 다른 모양의 밭을 두려면 조각을 먼저 그린다 (Art/Pipeline 의 soil_rim).
        /// </summary>
        internal static Dictionary<Vector2Int, int> FindSoilRim(PlaceholderRegions.RegionSpec spec, int level)
        {
            List<Vector2Int> cells = PlaceholderRegions.FindSoilCells(spec);
            RectInt[] stages = spec.ExpansionSoil;
            for (int i = 0; i < level && i < stages.Length; i++)
            {
                foreach (Vector2Int cell in stages[i].allPositionsWithin)
                {
                    cells.Add(cell);
                }
            }

            var open = new HashSet<Vector2Int>(cells);
            var rim = new Dictionary<Vector2Int, int>();
            foreach (Vector2Int cell in cells)
            {
                int mask = Mask((x, y) => open.Contains(new Vector2Int(x, y)), cell.x, cell.y);
                if (mask == FullMask)
                {
                    continue;
                }

                if (Array.IndexOf(s_soilRimMasks, mask) < 0)
                {
                    throw new InvalidOperationException(
                        spec.Id + " 지역: 밭의 " + level + " 단계에서 열린 흙이 두 칸 이상 폭의 사각형이 아니다. 칸 (" + cell.x + ", " + cell.y
                        + ") 에 얹을 테두리 조각이 없다 (마스크 " + mask + ")");
                }

                rim[cell] = mask;
            }

            return rim;
        }

        // 밭의 테두리 층: 단계마다 한 층이고 (0 번이 처음의 밭, 끝이 다 넓힌 밭) 그 단계에 열린 흙의 바깥 줄에 봄의 조각을 칠한다.
        // 프리팹은 넓히면 열릴 칸까지 흙으로 그려 두고 잠긴 칸을 덮개로 가리므로, 열린 흙의 둘레는 단계마다 다르다.
        // 처음 단계의 층만 그리게 두고, 지금 단계의 층은 지역이 고른다 (Region.ShowSoilRim. 덮개를 입히는 FarmExpansionScenery 가 부른다).
        // 런타임에 조각 표로 칠하는 길보다 이쪽인 까닭: 조각을 고르는 규칙과 모양의 검사가 빌더 한 곳에 있고, 테두리가 풀과 같은 호출로 계절을 바꾼다.
        private static List<Tilemap> PaintSoilRims(PlaceholderRegions.RegionSpec spec, Transform grid)
        {
            var layers = new List<Tilemap>();
            if (PlaceholderRegions.FindAllSoilCells(spec).Count == 0)
            {
                return layers;
            }

            for (int level = 0; level <= spec.ExpansionSoil.Length; level++)
            {
                Tilemap layer = CreateLayer(grid, SoilRimLayerName(level), SoilRimOrder, false);
                foreach (KeyValuePair<Vector2Int, int> piece in FindSoilRim(spec, level))
                {
                    layer.SetTile(new Vector3Int(piece.Key.x, piece.Key.y, 0), SoilRimTile(Season.Spring, piece.Value));
                }

                layer.GetComponent<TilemapRenderer>().enabled = level == 0;
                layers.Add(layer);
            }

            return layers;
        }

        /// <summary>칸의 풀 변형 번호 (0..변형 수-1). 결정적이라 같은 칸은 늘 같은 변형이다. 지역 바깥(음수 칸)도 0 이상이다.</summary>
        internal static int VariantIndex(int x, int y)
        {
            long hash = (x * VariantHashX) ^ (y * VariantHashY);
            long index = hash % VariantHashModulo % s_grassVariantSuffixes.Length;
            return (int)(index < 0 ? index + s_grassVariantSuffixes.Length : index);
        }

        // 지역 바깥 테두리 (OutsideMargin 칸): 바닥은 풀(변형 섞음)이고, 지역에 바로 붙은 한 줄은 덤불이다. 지역 끝까지 온 길(출입구)은
        // 그 줄에서 바깥으로 곧게 이어지고 덤불을 두지 않는다. 풀·덤불은 지역 안의 그림과 같은 타일이라 계절이 바뀌면 함께 바뀐다.
        private static void DressOutside(PlaceholderRegions.RegionSpec spec, Tilemap ground, Tilemap edges, Tilemap tall)
        {
            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            TileBase bush = VillageTile("SPR_Bush_" + Season.Spring);
            for (int y = -OutsideMargin; y < height + OutsideMargin; y++)
            {
                for (int x = -OutsideMargin; x < width + OutsideMargin; x++)
                {
                    bool isOutsideX = x < 0 || x >= width;
                    bool isOutsideY = y < 0 || y >= height;
                    if (!isOutsideX && !isOutsideY)
                    {
                        continue;
                    }

                    var cell = new Vector3Int(x, y, 0);
                    ground.SetTile(cell, GrassTile(Season.Spring, VariantIndex(x, y)));

                    // 한쪽 축으로만 바깥인 칸은 가장 가까운 안쪽 칸의 땅을 본다 (모서리 바깥은 늘 풀이다).
                    bool continuesPath = isOutsideX != isOutsideY
                        && SameAt(spec, x, y, IsPathLike);
                    if (continuesPath)
                    {
                        edges.SetTile(cell, EdgeTile("PathEdge", Mask(spec, x, y, IsPathLike)));
                        continue;
                    }

                    bool isTouching = x >= -1 && x <= width && y >= -1 && y <= height;
                    if (isTouching)
                    {
                        tall.SetTile(cell, bush);
                    }
                }
            }
        }

        /// <summary>그 계절의 풀 변형 타일 (봄의 0 번이 SPR_Tile_GrassSpring).</summary>
        internal static TileBase GrassTile(Season season, int variant)
        {
            return VillageTile("SPR_Tile_Grass" + season + s_grassVariantSuffixes[variant]);
        }

        // 길(출입구·문 포함)과 물. 가장자리 조각을 고를 때 같은 땅으로 본다.
        private static bool IsPathLike(char floor)
        {
            return floor == PathSymbol || floor == PortalSymbol || floor == DoorSymbol;
        }

        private static bool IsWater(char floor)
        {
            return floor == WaterSymbol;
        }

        private static TileBase FloorFor(PlaceholderRegions.RegionSpec spec, char floor, int x, int y)
        {
            switch (floor)
            {
                case SoilSymbol:
                    return VillageTile("SPR_Tile_Soil");
                case GrassSymbol:
                case PathSymbol:
                case WaterSymbol:
                case TreeSymbol:
                case WallSymbol:
                case FenceSymbol:
                case PortalSymbol:
                case DoorSymbol:
                case PlaceholderRegions.FlowerBushSymbol:
                case PlaceholderRegions.RockSymbol:
                case PlaceholderRegions.LampSymbol:
                case PlaceholderRegions.BenchSymbol:
                case PlaceholderRegions.FlowerPatchSymbol:
                    // 길·물의 가장자리 조각은 테두리가 투명해 아래의 풀이 비친다. 문 칸에는 길의 끝 조각이 깔리고 집의 그림이 덮는다.
                    return GrassTile(Season.Spring, VariantIndex(x, y));
                default:
                    throw new InvalidOperationException(spec.Id + " 지역: 바깥 그림이 없는 지형 글자다: '" + floor + "'");
            }
        }

        // 마커 칸에 서는 것. 스폰과 출입구는 서는 것이 없다.
        private static TileBase MarkerTile(PlaceholderRegions.RegionSpec spec, PlaceholderRegions.MarkerSpec marker)
        {
            switch (marker.Kind)
            {
                case PlaceholderRegions.MarkerKind.Spawn:
                case PlaceholderRegions.MarkerKind.Portal:
                    return null;
                case PlaceholderRegions.MarkerKind.SeedShop:
                    return VillageTile("SPR_ShopStall_Seeds");
                case PlaceholderRegions.MarkerKind.QuestBoard:
                    return VillageTile("SPR_QuestBoard_Default");
                case PlaceholderRegions.MarkerKind.FurnitureStall:
                    return VillageTile("SPR_FurnitureStall_Default");
                case PlaceholderRegions.MarkerKind.FestivalBooth:
                    return VillageTile("SPR_FestivalBooth_Closed");
                case PlaceholderRegions.MarkerKind.ShippingBin:
                    return VillageTile("SPR_ShippingBin_Closed");
                case PlaceholderRegions.MarkerKind.Gate:
                    // 닫힌 나무 문. 열면 지역이 이 층의 타일도 치운다 (Region.OpenPortalTo).
                    return VillageTile("SPR_Gate_Closed");
                default:
                    throw new InvalidOperationException(spec.Id + " 지역: 바깥 그림이 없는 마커다: " + marker.Kind);
            }
        }

        // 마커가 아닌 칸에 서는 것. 집의 벽은 PlaceHouses 가 덩어리로 칠한다.
        private static TileBase TerrainTile(PlaceholderRegions.RegionSpec spec, char symbol, int x, int y)
        {
            switch (symbol)
            {
                case TreeSymbol:
                    return VillageTile((IsLowTree(spec, x, y) ? "SPR_Bush_" : "SPR_Tree_") + Season.Spring);
                case FenceSymbol:
                    return VillageTile(FenceName(spec, x, y));
                case PlaceholderRegions.FlowerBushSymbol:
                    return VillageTile(FlowerBushSprite + Season.Spring);
                case PlaceholderRegions.RockSymbol:
                    return VillageTile(RockSprite);
                case PlaceholderRegions.LampSymbol:
                    return VillageTile(LampSprite);
                case PlaceholderRegions.BenchSymbol:
                    return VillageTile(BenchSprite);
                default:
                    return null;
            }
        }

        // 덤불(낮은 나무)로 둘 칸. 바로 위가 걷는 칸이면 큰 나무의 잎이 그 칸의 고양이를 거의 다 가린다 (M10b S4c, 캡처).
        private static bool IsLowTree(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            return PlaceholderRegions.IsWalkableCell(spec, x, y + 1) || CoversSomethingAbove(spec, x, y);
        }

        // 나무의 잎이 덮을 칸(위 두 줄, 옆 한 칸)에 누르는 것(출입구·막힌 길·출하함·가판대 등)이나 밭, 채집 자리가 있는가.
        private static bool CoversSomethingAbove(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            for (int up = 1; up <= TreeCoverRows; up++)
            {
                for (int side = -TreeCoverColumns; side <= TreeCoverColumns; side++)
                {
                    if (MustStayVisible(spec, x + side, y + up))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool MustStayVisible(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            if (!TryGetSymbol(spec, x, y, out char symbol))
            {
                return false;
            }

            PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
            // 스폰 지점을 뺀 마커는 모두 다가가 누르는 것이다 (출입구, 막힌 길, 출하함, 가판대, 게시판).
            bool isInteractable = marker != null && marker.Kind != PlaceholderRegions.MarkerKind.Spawn;
            if (isInteractable || symbol == SoilSymbol)
            {
                return true;
            }

            foreach (PlaceholderWilds.SpotSpec spot in PlaceholderWilds.CreateSpots())
            {
                if (spot.RegionId == spec.Id && spot.Cell == new Vector2Int(x, y))
                {
                    return true;
                }
            }

            return false;
        }

        // 울타리 조각의 이름: 이웃 울타리 쪽 (N E S W 순), 없으면 Post.
        private static string FenceName(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            string sides = string.Empty;
            if (IsFence(spec, x, y + 1))
            {
                sides += "N";
            }

            if (IsFence(spec, x + 1, y))
            {
                sides += "E";
            }

            if (IsFence(spec, x, y - 1))
            {
                sides += "S";
            }

            if (IsFence(spec, x - 1, y))
            {
                sides += "W";
            }

            return "SPR_Fence_" + (sides.Length > 0 ? sides : "Post");
        }

        private static bool IsFence(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            return TryGetSymbol(spec, x, y, out char symbol) && symbol == FenceSymbol;
        }

        // 벽(H)의 덩어리(4-이웃)마다 집 그림 한 장: 4×2 이고 안의 칸이 벽이나 막는 마커뿐이면 이웃집, 3×2 이고 아래 줄의 가운데가 문이면 내 집이다.
        // 다른 모양이면 그릴 그림이 없으니 멈춘다 (임시 벽 타일로 물러서지 않는다).
        private static void PlaceHouses(PlaceholderRegions.RegionSpec spec, Tilemap tall)
        {
            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            var visited = new bool[width, height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (visited[x, y] || SymbolAt(spec, x, y) != WallSymbol)
                    {
                        continue;
                    }

                    RectInt rect = BoundsOf(CollectWalls(spec, x, y, visited));
                    if (IsNeighborHouse(spec, rect))
                    {
                        PlaceHouse(tall, rect, NeighborHouseSprite, HouseSortLift);
                    }
                    else if (IsHomeHouse(spec, rect))
                    {
                        PlaceHouse(tall, rect, HomeHouseSprite, HomeFeetDrop);
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            spec.Id + " 지역: 집 그림이 없는 벽 덩어리다: (" + rect.xMin + ", " + rect.yMin + ") 의 " + rect.width + "×" + rect.height);
                    }
                }
            }
        }

        // 집 그림은 덩어리의 왼쪽 위 칸에 두고 칸의 변환으로 발을 아래 줄의 가로 가운데(에서 feetLift 만큼 위)로 옮긴다. 위 칸에 두는 것은
        // 아래 줄의 칸을 같은 덩어리 안의 게시판·좌판이 쓰기 때문이다. 앞뒤는 옮긴 발의 자리로 가린다.
        private static void PlaceHouse(Tilemap tall, RectInt rect, string spriteName, float feetLift)
        {
            var anchor = new Vector3Int(rect.xMin, rect.yMax - 1, 0);
            tall.SetTile(anchor, VillageTile(spriteName));
            var offset = new Vector3(rect.width * 0.5f - 0.5f, -(rect.height - 1) + feetLift, 0f);
            tall.SetTransformMatrix(anchor, Matrix4x4.Translate(offset));
        }

        private static List<Vector2Int> CollectWalls(PlaceholderRegions.RegionSpec spec, int startX, int startY, bool[,] visited)
        {
            var block = new List<Vector2Int>();
            var open = new Stack<Vector2Int>();
            open.Push(new Vector2Int(startX, startY));
            visited[startX, startY] = true;
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (open.Count > 0)
            {
                Vector2Int cell = open.Pop();
                block.Add(cell);
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (TryGetSymbol(spec, next.x, next.y, out char symbol) && symbol == WallSymbol && !visited[next.x, next.y])
                    {
                        visited[next.x, next.y] = true;
                        open.Push(next);
                    }
                }
            }

            return block;
        }

        private static RectInt BoundsOf(List<Vector2Int> block)
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (Vector2Int cell in block)
            {
                minX = Math.Min(minX, cell.x);
                minY = Math.Min(minY, cell.y);
                maxX = Math.Max(maxX, cell.x);
                maxY = Math.Max(maxY, cell.y);
            }

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        // 벽 다섯 칸과 아래 줄 가운데의 문.
        private static bool IsHomeHouse(PlaceholderRegions.RegionSpec spec, RectInt rect)
        {
            if (rect.width != HomeWidthCells || rect.height != HomeHeightCells)
            {
                return false;
            }

            var door = new Vector2Int(rect.xMin + HomeWidthCells / 2, rect.yMin);
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    char symbol = SymbolAt(spec, x, y);
                    PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
                    bool isDoor = marker != null && marker.Kind == PlaceholderRegions.MarkerKind.Portal && marker.Ground == DoorSymbol;
                    if (new Vector2Int(x, y) == door ? !isDoor : symbol != WallSymbol)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool IsNeighborHouse(PlaceholderRegions.RegionSpec spec, RectInt rect)
        {
            if (rect.width != HouseWidthCells || rect.height != HouseHeightCells
                || SymbolAt(spec, rect.xMin, rect.yMax - 1) != WallSymbol)
            {
                return false;
            }

            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    char symbol = SymbolAt(spec, x, y);
                    PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
                    bool isBlockingMarker = marker != null && PlaceholderRegions.IsBlockingMarker(marker.Kind)
                        && marker.Kind != PlaceholderRegions.MarkerKind.Gate;
                    if (symbol != WallSymbol && !isBlockingMarker)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // 이웃 여덟 칸 가운데 같은 땅인 칸의 비트. 지도 밖은 가장 가까운 안쪽 칸과 같다고 본다 (가장자리로 나가는 길이 둥글게 끝나지 않게).
        private static int Mask(PlaceholderRegions.RegionSpec spec, int x, int y, Func<char, bool> isSame)
        {
            return Mask((nextX, nextY) => SameAt(spec, nextX, nextY, isSame), x, y);
        }

        // 위와 같되 같은 땅인지를 칸으로 묻는다 (밭의 테두리는 지도의 글자가 아니라 그 단계에 열린 칸의 모음으로 센다).
        private static int Mask(Func<int, int, bool> isSameAt, int x, int y)
        {
            int mask = 0;
            mask |= isSameAt(x, y + 1) ? North : 0;
            mask |= isSameAt(x + 1, y + 1) ? NorthEast : 0;
            mask |= isSameAt(x + 1, y) ? East : 0;
            mask |= isSameAt(x + 1, y - 1) ? SouthEast : 0;
            mask |= isSameAt(x, y - 1) ? South : 0;
            mask |= isSameAt(x - 1, y - 1) ? SouthWest : 0;
            mask |= isSameAt(x - 1, y) ? West : 0;
            mask |= isSameAt(x - 1, y + 1) ? NorthWest : 0;

            int result = mask;
            result &= HasBoth(mask, North, East) ? ~0 : ~NorthEast;
            result &= HasBoth(mask, South, East) ? ~0 : ~SouthEast;
            result &= HasBoth(mask, South, West) ? ~0 : ~SouthWest;
            result &= HasBoth(mask, North, West) ? ~0 : ~NorthWest;
            return result;
        }

        private static bool HasBoth(int mask, int first, int second)
        {
            return (mask & first) != 0 && (mask & second) != 0;
        }

        private static bool SameAt(PlaceholderRegions.RegionSpec spec, int x, int y, Func<char, bool> isSame)
        {
            int clampedX = Mathf.Clamp(x, 0, spec.Rows[0].Length - 1);
            int clampedY = Mathf.Clamp(y, 0, spec.Rows.Length - 1);
            char symbol = SymbolAt(spec, clampedX, clampedY);
            PlaceholderRegions.MarkerSpec marker = PlaceholderRegions.FindMarker(spec, symbol);
            return isSame(marker != null ? marker.Ground : symbol);
        }

        private static char SymbolAt(PlaceholderRegions.RegionSpec spec, int x, int y)
        {
            return spec.Rows[spec.Rows.Length - 1 - y][x];
        }

        private static bool TryGetSymbol(PlaceholderRegions.RegionSpec spec, int x, int y, out char symbol)
        {
            if (x < 0 || y < 0 || y >= spec.Rows.Length || x >= spec.Rows[0].Length)
            {
                symbol = default;
                return false;
            }

            symbol = SymbolAt(spec, x, y);
            return true;
        }

        private static Tilemap CreateLayer(Transform grid, string name, int sortingOrder, bool individual)
        {
            var layerObject = new GameObject(name);
            layerObject.transform.SetParent(grid, false);
            var tilemap = layerObject.AddComponent<Tilemap>();
            var renderer = layerObject.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;

            // 키 큰 층은 타일마다 칸의 자리(발)로 고양이와 앞뒤를 가린다 (2D 렌더러의 정렬 축).
            renderer.mode = individual ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;
            return tilemap;
        }

        // Region.SwapPaintedTiles 는 짝을 앞에서부터 차례로 Tilemap.SwapTile 한다. 앞의 짝의 to 가 뒤의 짝의 from 과 같으면
        // 이미 바꾼 칸이 다시 바뀐다 (사슬). 수가 다르면 런타임은 바꾸지 않고 경고만 한다. 둘 다 빌드에서 막는다.
        private static void ValidateSwapSet(string name, List<TileBase[]> set)
        {
            for (int a = 0; a < set.Count; a++)
            {
                for (int b = 0; b < set.Count; b++)
                {
                    if (a == b)
                    {
                        continue;
                    }

                    TileBase[] from = set[a];
                    TileBase[] to = set[b];
                    if (from.Length != to.Length)
                    {
                        throw new InvalidOperationException("그림 표의 " + name + " 줄끼리 그림 수가 다르다: " + from.Length + " != " + to.Length);
                    }

                    for (int i = 0; i < to.Length; i++)
                    {
                        for (int j = i + 1; j < from.Length; j++)
                        {
                            if (to[i] != null && from[j] == to[i] && from[i] != to[i])
                            {
                                throw new InvalidOperationException(
                                    "그림 표의 " + name + " 줄에 사슬이 있다: " + i + " 번의 to 가 " + j + " 번의 from 과 같다 (" + to[i].name + ")");
                            }
                        }
                    }
                }
            }
        }

        private static KeyValuePair<TileBase, TileBase[]> Row(TileBase terrain, TileBase[] painted)
        {
            return new KeyValuePair<TileBase, TileBase[]>(terrain, painted);
        }

        private static IEnumerable<Season> Seasons()
        {
            return new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };
        }

        // 마을 폴더의 그림 SPR_… 에서 빌더가 만든 TILE_ (바닥 타일과 서는 소품).
        private static TileBase VillageTile(string spriteName)
        {
            return LoadRequiredAsset<TileBase>(PaintedArtBuilder.TilePath(VillageFolder + "/" + spriteName + ".png"));
        }

        /// <summary>그 계절의 밭 테두리 조각 (SPR_Tile_SoilRim&lt;계절&gt;_&lt;마스크 세 자리&gt; 의 TILE_).</summary>
        internal static TileBase SoilRimTile(Season season, int mask)
        {
            return EdgeTile(SoilRimFamily + season, mask);
        }

        // 가장자리 조각 SPR_Tile_<땅>_<마스크 세 자리> 의 TILE_ (땅은 PathEdge, WaterEdge, SoilRim<계절>).
        private static TileBase EdgeTile(string family, int mask)
        {
            string name = "SPR_Tile_" + family + "_" + mask.ToString("000", System.Globalization.CultureInfo.InvariantCulture);
            return LoadRequiredAsset<TileBase>(PaintedArtBuilder.TilePath(VillageFolder + "/Edges/" + name + ".png"));
        }
    }
}
