using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 바깥 지역의 그림 층(M10b S4, PaintedRegions)이 지도대로 칠해졌고, 지역이 지형 타일을 바꾸면 그림 층도 함께 바뀌는지 실제 프리팹으로 본다.
    /// 그림의 내용이 아니라 배치 규칙(층, 순서, 변형, 가장자리, 덤불, 집, 짝지어 바꾸기)을 본다.
    /// 여기가 깨지면 에셋이 아니라 빌더를 고치고 Build Painted Art → Rebuild Placeholder World 를 다시 돌린다.
    /// </summary>
    public sealed class PaintedRegionAssetTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string VillageFolder = "Assets/_Project/Art/Painted/Village/";
        private const string PlaceholderTilesFolder = "Assets/_Project/Art/Tiles/";
        private const string GridPath = "Grid/";
        private const int CharacterOrder = 9;

        private static readonly string[] s_outdoorPrefabs = { "P_Region_Village", "P_Region_Farm", "P_Region_Ranch" };
        private static readonly string[] s_terrainLayers = { "Ground", "Obstacles", "FarmSoil" };

        // 마을의 칸 (PlaceholderRegions.CreateVillageSpec). Vector2Int 는 const 가 될 수 없어 인스턴스의 readonly 필드로 둔다.
        // 지도를 넓힌 뒤(M10b S4g)의 마을에는 밭 아래 두 줄 안에 나무가 없어 "밭을 가릴 나무" 칸은 보지 않는다.
        private readonly Vector2Int _pathWestEnd = new Vector2Int(1, 10);
        private readonly Vector2Int _portal = new Vector2Int(39, 10);
        private readonly Vector2Int _cornerTree = new Vector2Int(0, 0);
        private readonly Vector2Int _treeBelowGrass = new Vector2Int(27, 7);
        private readonly Vector2Int _treeBehindBush = new Vector2Int(27, 6);
        private readonly Vector2Int _soil = new Vector2Int(16, 4);
        private readonly Vector2Int _booth = new Vector2Int(33, 17);
        private readonly Vector2Int[] _houseAnchors = { new Vector2Int(5, 18), new Vector2Int(31, 18) };
        private readonly Vector2Int[] _belowPortal = { new Vector2Int(39, 9), new Vector2Int(39, 8) };

        // 농장의 집: 3 × 2 덩어리 (21..23, 3..4) 의 아래 줄 가운데가 문이다.
        private readonly RectInt _homeBlock = new RectInt(21, 3, 3, 2);
        private readonly Vector2Int _homeDoor = new Vector2Int(22, 3);

        [Test]
        public void OutdoorRegions_PaintedLayers_DrawInsteadOfTerrainLayers([ValueSource(nameof(s_outdoorPrefabs))] string prefabName)
        {
            Region region = LoadPrefab(prefabName);
            foreach (string name in s_terrainLayers)
            {
                Assert.IsFalse(Renderer(region, name).enabled, prefabName + " 의 지형 층이 보인다: " + name);
            }

            Assert.AreEqual(0, Renderer(region, PaintedRegions.GroundLayerName).sortingOrder);
            Assert.AreEqual(1, Renderer(region, PaintedRegions.EdgesLayerName).sortingOrder);
            Assert.AreEqual(2, Renderer(region, PaintedRegions.MarksLayerName).sortingOrder);
            TilemapRenderer tall = Renderer(region, PaintedRegions.TallLayerName);
            Assert.AreEqual(CharacterOrder, tall.sortingOrder, "키 큰 층은 고양이와 같은 순서여야 앞뒤가 섞인다");
            Assert.AreEqual(TilemapRenderer.Mode.Individual, tall.mode, "키 큰 층은 타일마다 앞뒤를 가려야 한다");

            // 걸을 수 있는 칸이 있는 곳(바닥 타일이 있는 칸)은 모두 그림 바닥이 있다.
            Tilemap ground = Layer(region, "Ground");
            Tilemap painted = Layer(region, PaintedRegions.GroundLayerName);
            ground.CompressBounds();
            foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
            {
                if (ground.HasTile(cell))
                {
                    Assert.IsTrue(painted.HasTile(cell), prefabName + " 의 그림 바닥이 빈 칸: " + cell);
                }
            }
        }

        [Test]
        public void PaintedRegions_VisibleLayers_DrawOnlyPaintedArt([ValueSource(nameof(s_outdoorPrefabs))] string prefabName)
        {
            // M10g §2 의 1: 16 px 임시 타일은 칸의 뜻으로만 남고 보이는 층에는 없다. 계절과 밭의 상태로 바뀔 그림은 그림 표가 갖는다.
            Region region = LoadPrefab(prefabName);
            int drawn = 0;
            foreach (TilemapRenderer renderer in region.GetComponentsInChildren<TilemapRenderer>(true))
            {
                if (!renderer.enabled)
                {
                    continue;
                }

                var tilemap = renderer.GetComponent<Tilemap>();
                tilemap.CompressBounds();
                foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                {
                    Sprite sprite = tilemap.GetSprite(cell);
                    if (sprite == null)
                    {
                        Assert.IsFalse(tilemap.HasTile(cell), prefabName + "/" + renderer.name + " 의 타일에 그림이 없다 " + cell);
                        continue;
                    }

                    drawn++;
                    StringAssert.StartsWith(
                        PaintedArtBuilder.PaintedFolder + "/", AssetDatabase.GetAssetPath(sprite), prefabName + "/" + renderer.name + " 의 그림 " + cell);
                }
            }

            Assert.Greater(drawn, 0, prefabName + " 에 그리는 타일이 없다");
        }

        [Test]
        public void Farm_Home_IsOnePictureStandingOnTheDoorLine()
        {
            Region region = LoadPrefab("P_Region_Farm");
            Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
            var anchor = new Vector2Int(_homeBlock.xMin, _homeBlock.yMax - 1);
            foreach (Vector2Int cell in _homeBlock.allPositionsWithin)
            {
                TileBase tile = tall.GetTile(ToCell(cell));
                if (cell == anchor)
                {
                    Assert.AreEqual("TILE_House_Home", tile != null ? tile.name : null, "집 " + cell);
                }
                else
                {
                    Assert.IsNull(tile, "집의 칸에 다른 그림이 서 있다 " + cell);
                }
            }

            // 발은 문 칸의 아랫변의 가로 가운데다: 문 앞의 고양이는 앞, 문 칸에 든 고양이는 뒤다.
            Vector3 feet = new Vector3(anchor.x + 0.5f, anchor.y + 0.5f, 0f) + (Vector3)tall.GetTransformMatrix(ToCell(anchor)).GetColumn(3);
            Assert.AreEqual(_homeDoor.x + 0.5f, feet.x, 0.001f, "집의 발 x");
            Assert.AreEqual(_homeDoor.y, feet.y, 0.001f, "집의 발 y");

            // 문 칸의 바닥은 풀과 아래에서 온 길의 끝이고, 칸의 뜻(문)은 숨긴 층에 그대로다.
            Assert.AreEqual(
                PaintedRegions.GrassTile(Season.Spring, PaintedRegions.VariantIndex(_homeDoor.x, _homeDoor.y)),
                Layer(region, PaintedRegions.GroundLayerName).GetTile(ToCell(_homeDoor)));
            Assert.AreEqual("TILE_PathEdge_016", Layer(region, PaintedRegions.EdgesLayerName).GetTile(ToCell(_homeDoor)).name);
            Assert.AreEqual("TILE_Door", Layer(region, "Ground").GetTile(ToCell(_homeDoor)).name);
        }

        [Test]
        public void OutdoorRegions_OutsideBorder_IsGrassWithBushRowAndPathThrough([ValueSource(nameof(s_outdoorPrefabs))] string prefabName)
        {
            // M10d R3: 카메라가 지역 밖을 보일 때 바탕색이 아니라 풀과 덤불 한 줄이 보인다. 걷기·카메라 경계(숨긴 지형 층)는 그대로다.
            Region region = LoadPrefab(prefabName);
            Tilemap ground = Layer(region, "Ground");
            Tilemap painted = Layer(region, PaintedRegions.GroundLayerName);
            Tilemap edges = Layer(region, PaintedRegions.EdgesLayerName);
            Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
            ground.CompressBounds();
            BoundsInt inside = ground.cellBounds;
            Assert.AreEqual(Vector3Int.zero, inside.min, prefabName + " 의 지형 층이 바깥으로 넓어졌다");
            int margin = PaintedRegions.OutsideMargin;
            for (int y = inside.yMin - margin; y < inside.yMax + margin; y++)
            {
                for (int x = inside.xMin - margin; x < inside.xMax + margin; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (inside.Contains(cell))
                    {
                        continue;
                    }

                    Assert.IsTrue(painted.GetTile(cell).name.StartsWith("TILE_GrassSpring", System.StringComparison.Ordinal), prefabName + " 바깥 풀 " + cell);
                    bool isTouching = x >= inside.xMin - 1 && x <= inside.xMax && y >= inside.yMin - 1 && y <= inside.yMax;
                    bool isPath = edges.HasTile(cell);
                    if (isTouching && !isPath)
                    {
                        Assert.AreEqual("TILE_Bush_Spring", tall.GetTile(cell).name, prefabName + " 바깥 덤불 줄 " + cell);
                    }
                    else if (!isTouching)
                    {
                        Assert.IsNull(tall.GetTile(cell), prefabName + " 덤불 줄 바깥에 서는 것이 있다 " + cell);
                    }
                }
            }
        }

        [Test]
        public void Village_PortalPath_ContinuesOutsideBorder()
        {
            Region region = LoadPrefab("P_Region_Village");
            Tilemap edges = Layer(region, PaintedRegions.EdgesLayerName);
            for (int step = 1; step <= PaintedRegions.OutsideMargin; step++)
            {
                var outside = new Vector2Int(_portal.x + step, _portal.y);
                Assert.AreEqual("TILE_PathEdge_068", edges.GetTile(ToCell(outside)).name, "출입구 바깥의 길 " + outside);
                Assert.IsNull(Layer(region, PaintedRegions.TallLayerName).GetTile(ToCell(outside)), "출입구 바깥 길에 덤불이 있다 " + outside);
            }
        }

        [Test]
        public void HomeRegion_HasNoPaintedLayers_AndDrawsTerrainLayers()
        {
            Region region = LoadPrefab("P_Region_Home");
            Assert.IsNull(region.transform.Find(GridPath + PaintedRegions.GroundLayerName), "실내에 그림 층이 있다");
            Assert.IsTrue(Renderer(region, "Ground").enabled);
            Assert.IsTrue(Renderer(region, "Obstacles").enabled);
        }

        [Test]
        public void Village_Grass_UsesSeededVariantPerCell()
        {
            Region region = LoadPrefab("P_Region_Village");
            Tilemap painted = Layer(region, PaintedRegions.GroundLayerName);
            int variantsSeen = 0;
            var seen = new bool[3];
            foreach (Vector2Int cell in new[] { new Vector2Int(1, 1), new Vector2Int(2, 2), new Vector2Int(5, 9), new Vector2Int(14, 4), new Vector2Int(20, 8) })
            {
                int variant = PaintedRegions.VariantIndex(cell.x, cell.y);
                Assert.AreEqual(PaintedRegions.GrassTile(Season.Spring, variant), painted.GetTile(ToCell(cell)), "풀 칸 " + cell);
                if (!seen[variant])
                {
                    seen[variant] = true;
                    variantsSeen++;
                }
            }

            Assert.Greater(variantsSeen, 1, "몇 칸만 봐도 변형이 둘 이상 섞여야 한다");
        }

        [Test]
        public void Village_PathAndPortal_UseEdgePiecesAndPawMark()
        {
            Region region = LoadPrefab("P_Region_Village");
            Tilemap edges = Layer(region, PaintedRegions.EdgesLayerName);

            // 길의 서쪽 끝: 동쪽만 길 (E 4). 출입구: 서쪽이 길, 동쪽은 지도 밖이라 자신과 같다 (E 4 + W 64).
            Assert.AreEqual("TILE_PathEdge_004", edges.GetTile(ToCell(_pathWestEnd)).name);
            Assert.AreEqual("TILE_PathEdge_068", edges.GetTile(ToCell(_portal)).name);
            Assert.AreEqual("TILE_PortalPaw", Layer(region, PaintedRegions.MarksLayerName).GetTile(ToCell(_portal)).name);
            Assert.AreEqual("TILE_Soil", Layer(region, PaintedRegions.GroundLayerName).GetTile(ToCell(_soil)).name);
        }

        [Test]
        public void Village_TallLayer_PlacesTreesBushesAndHouses()
        {
            Region region = LoadPrefab("P_Region_Village");
            Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
            Assert.AreEqual("TILE_Tree_Spring", tall.GetTile(ToCell(_cornerTree)).name);

            // 잎이 출입구를 가릴 나무는 덤불이다.
            foreach (Vector2Int cell in _belowPortal)
            {
                Assert.AreEqual("TILE_Bush_Spring", tall.GetTile(ToCell(cell)).name, "출입구 아래 " + cell);
            }

            // 바로 위가 걷는 칸이면 덤불이다 (큰 나무면 그 칸의 고양이를 가린다). 그 뒤 줄의 나무는 큰 나무로 남는다.
            Assert.AreEqual("TILE_Bush_Spring", tall.GetTile(ToCell(_treeBelowGrass)).name);
            Assert.AreEqual("TILE_Tree_Spring", tall.GetTile(ToCell(_treeBehindBush)).name);

            // 집은 덩어리의 왼쪽 위 칸 하나에 놓이고, 발이 아래 줄의 가로 가운데로 옮겨진다.
            foreach (Vector2Int anchor in _houseAnchors)
            {
                Assert.AreEqual("TILE_House_Pink", tall.GetTile(ToCell(anchor)).name, "집 " + anchor);
                // 칸 한 변이 1 유닛이고 타일의 기준점이 칸 가운데다 (프리팹 에셋이라 월드 좌표 대신 칸 좌표로 센다).
                Vector3 feet = new Vector3(anchor.x + 0.5f, anchor.y + 0.5f, 0f) + (Vector3)tall.GetTransformMatrix(ToCell(anchor)).GetColumn(3);
                Assert.AreEqual(anchor.x + 2f, feet.x, 0.001f, "집의 발 x");
                Assert.AreEqual(anchor.y - 0.5f + PaintedRegions.HouseSortLift, feet.y, 0.001f, "집의 발 y");
            }

            Assert.AreEqual("TILE_FestivalBooth_Closed", tall.GetTile(ToCell(_booth)).name);
        }

        [Test]
        public void SwapTerrainTile_SeasonAndBooth_SwapsPaintedTilesInPairs()
        {
            Region region = Object.Instantiate(LoadPrefab("P_Region_Village"));
            try
            {
                region.SwapTerrainTile(PlaceholderTile("TILE_Grass"), PlaceholderTile("TILE_GrassWinter"));
                region.SwapTerrainTile(PlaceholderTile("TILE_Tree"), PlaceholderTile("TILE_TreeWinter"));
                region.SwapTerrainTile(PlaceholderTile("TILE_FestivalBoothClosed"), PlaceholderTile("TILE_FestivalBoothOpen"));

                Tilemap ground = Layer(region, PaintedRegions.GroundLayerName);
                Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
                for (int x = 1; x < 4; x++)
                {
                    var cell = new Vector2Int(x, 1);
                    Assert.AreEqual(PaintedRegions.GrassTile(Season.Winter, PaintedRegions.VariantIndex(x, 1)), ground.GetTile(ToCell(cell)), "풀 " + cell);
                }

                Assert.AreEqual("TILE_Tree_Winter", tall.GetTile(ToCell(_cornerTree)).name);
                Assert.AreEqual("TILE_Bush_Winter", tall.GetTile(ToCell(_treeBelowGrass)).name);
                Assert.AreEqual("TILE_FestivalBooth_Open", tall.GetTile(ToCell(_booth)).name);
                Assert.AreEqual("TILE_Soil", ground.GetTile(ToCell(_soil)).name, "흙은 계절이 없다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void SetFarmTiles_TilledSoil_DrawsPaintedSoilAndClears()
        {
            Region region = Object.Instantiate(LoadPrefab("P_Region_Village"));
            try
            {
                region.SetFarmTiles(_soil, PlaceholderTile("TILE_SoilTilled"), null);
                Tilemap marks = Layer(region, PaintedRegions.MarksLayerName);
                Assert.AreEqual(VillageTile("TILE_SoilTilled"), marks.GetTile(ToCell(_soil)));
                Assert.AreEqual("TILE_SoilTilled", Layer(region, "FarmSoil").GetTile(ToCell(_soil)).name, "밭의 흙 층은 임시 타일 그대로다");

                region.SetFarmTiles(_soil, null, null);
                Assert.IsNull(marks.GetTile(ToCell(_soil)));
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void OpenPortalTo_FarmGate_ClearsPaintedGate()
        {
            Region region = Object.Instantiate(LoadPrefab("P_Region_Farm"));
            try
            {
                var gate = new Vector2Int(29, 8);
                Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
                TileBase closed = tall.GetTile(ToCell(gate));
                Assert.AreEqual("TILE_Gate_Closed", closed != null ? closed.name : null, "닫힌 문의 그림");
                Assert.AreEqual(PaintedRegions.GateFeetDrop, tall.GetTransformMatrix(ToCell(gate)).GetColumn(3).y, 0.001f, "닫힌 문의 발 (발자국을 덮는다)");

                Assert.IsTrue(region.OpenPortalTo("Ranch"));
                Assert.IsNull(tall.GetTile(ToCell(gate)), "연 문이 그림 층에 남아 있다");
                Assert.AreEqual("TILE_PortalPaw", Layer(region, PaintedRegions.MarksLayerName).GetTile(ToCell(gate)).name);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        private static Region LoadPrefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
            Assert.IsNotNull(prefab, "프리팹이 없다: " + name);
            return prefab.GetComponent<Region>();
        }

        private static Tilemap Layer(Region region, string name)
        {
            Transform layer = region.transform.Find(GridPath + name);
            Assert.IsNotNull(layer, region.name + " 에 층이 없다: " + name);
            return layer.GetComponent<Tilemap>();
        }

        private static TilemapRenderer Renderer(Region region, string name)
        {
            return Layer(region, name).GetComponent<TilemapRenderer>();
        }

        private static TileBase PlaceholderTile(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderTilesFolder + name + ".asset");
            Assert.IsNotNull(tile, name);
            return tile;
        }

        private static TileBase VillageTile(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(VillageFolder + name + ".asset");
            Assert.IsNotNull(tile, name);
            return tile;
        }

        private static Vector3Int ToCell(Vector2Int cell)
        {
            return new Vector3Int(cell.x, cell.y, 0);
        }
    }
}
