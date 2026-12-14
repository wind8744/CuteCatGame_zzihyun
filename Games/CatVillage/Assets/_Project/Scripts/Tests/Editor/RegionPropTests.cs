using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빈 풀밭을 채우는 소품(M10b S4h: 꽃 덤불, 돌, 가로등, 벤치, 들꽃)이 지도의 뜻대로 서는지 본다.
    /// 앞의 넷은 칸을 막고 키 큰 층에 서며, 들꽃은 걸을 수 있고 표시 층에 깔린다. 소품이 놀이에 쓰는 칸을 막거나 걸을 수 있는 땅을 섬으로 끊지 않는다.
    /// 지도(PlaceholderRegions)와 실제 프리팹을 함께 본다. 여기가 깨지면 지도를 고치고 Rebuild Placeholder World 를 다시 돌린다.
    /// </summary>
    public sealed class RegionPropTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string GridPath = "Grid/";
        private const string ObstaclesLayerName = "Obstacles";

        private static readonly string[] s_outdoorRegionIds =
        {
            PlaceholderRegions.VillageId, PlaceholderRegions.FarmId, PlaceholderRegions.RanchId,
        };

        // 칸을 막는 소품의 글자와 그 칸의 키 큰 층 타일 (봄).
        private static readonly char[] s_standingSymbols =
        {
            PlaceholderRegions.FlowerBushSymbol, PlaceholderRegions.RockSymbol, PlaceholderRegions.LampSymbol, PlaceholderRegions.BenchSymbol,
        };

        private static readonly string[] s_standingTileNames = { "TILE_FlowerBush_Spring", "TILE_Rock", "TILE_Lamp", "TILE_Bench" };

        private static readonly Vector2Int[] s_steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        [Test]
        public void Props_StandingProps_BlockTheirCellsAndFlowerPatchesStayWalkable(
            [ValueSource(nameof(s_outdoorRegionIds))] string regionId)
        {
            PlaceholderRegions.RegionSpec spec = FindSpec(regionId);
            Region region = Object.Instantiate(LoadPrefab(spec.PrefabName));
            try
            {
                Tilemap obstacles = Layer(region, ObstaclesLayerName);
                Tilemap tall = Layer(region, PaintedRegions.TallLayerName);
                Tilemap marks = Layer(region, PaintedRegions.MarksLayerName);
                int standing = 0;
                int patches = 0;
                ForEachCell(spec, (cell, symbol) =>
                {
                    int kind = System.Array.IndexOf(s_standingSymbols, symbol);
                    if (kind >= 0)
                    {
                        standing++;
                        Assert.IsFalse(region.WalkGrid.IsWalkable(cell), regionId + " 의 소품 칸을 걸을 수 있다: " + cell + " '" + symbol + "'");
                        Assert.IsNotNull(obstacles.GetTile(ToCell(cell)), regionId + " 의 소품 칸에 장애물 타일이 없다: " + cell);
                        Assert.AreEqual(s_standingTileNames[kind], tall.GetTile(ToCell(cell)).name, regionId + " 의 소품 그림 " + cell);
                    }
                    else if (symbol == PlaceholderRegions.FlowerPatchSymbol)
                    {
                        patches++;
                        Assert.IsTrue(region.WalkGrid.IsWalkable(cell), regionId + " 의 들꽃 칸을 걸을 수 없다: " + cell);
                        Assert.IsNull(obstacles.GetTile(ToCell(cell)), regionId + " 의 들꽃 칸에 장애물 타일이 있다: " + cell);
                        Assert.IsNull(tall.GetTile(ToCell(cell)), regionId + " 의 들꽃이 키 큰 층에 있다 (고양이를 가린다): " + cell);
                        Assert.AreEqual("TILE_FlowerPatch_Spring", marks.GetTile(ToCell(cell)).name, regionId + " 의 들꽃 그림 " + cell);
                    }
                });

                Assert.Greater(standing, 0, regionId + " 에 칸을 막는 소품이 없다");
                Assert.Greater(patches, 0, regionId + " 에 들꽃이 없다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Props_SeasonSwap_RecolorsFlowerBushAndHidesFlowerPatchInWinter()
        {
            PlaceholderRegions.RegionSpec spec = FindSpec(PlaceholderRegions.VillageId);
            Vector2Int bush = FirstCell(spec, PlaceholderRegions.FlowerBushSymbol);
            Vector2Int patch = FirstCell(spec, PlaceholderRegions.FlowerPatchSymbol);
            Vector2Int rock = FirstCell(spec, PlaceholderRegions.RockSymbol);
            Region region = Object.Instantiate(LoadPrefab(spec.PrefabName));
            try
            {
                region.SwapTerrainTile(PlaceholderTile("TILE_Grass"), PlaceholderTile("TILE_GrassWinter"));
                region.SwapTerrainTile(PlaceholderTile("TILE_Tree"), PlaceholderTile("TILE_TreeWinter"));

                Assert.AreEqual("TILE_FlowerBush_Winter", Layer(region, PaintedRegions.TallLayerName).GetTile(ToCell(bush)).name);
                Assert.AreEqual("TILE_Rock", Layer(region, PaintedRegions.TallLayerName).GetTile(ToCell(rock)).name, "돌은 사철 같다");
                var winterPatch = (Tile)Layer(region, PaintedRegions.MarksLayerName).GetTile(ToCell(patch));
                Assert.AreEqual("TILE_FlowerPatch_Winter", winterPatch.name);
                Assert.IsFalse(region.WalkGrid.IsWalkable(bush), "계절이 바뀌어도 꽃 덤불은 칸을 막는다");
                Assert.IsTrue(region.WalkGrid.IsWalkable(patch), "계절이 바뀌어도 들꽃 칸은 걷는다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Regions_WalkableCells_FormOneConnectedPiece([ValueSource(nameof(s_outdoorRegionIds))] string regionId)
        {
            PlaceholderRegions.RegionSpec spec = FindSpec(regionId);
            Region region = Object.Instantiate(LoadPrefab(spec.PrefabName));
            try
            {
                // 지도와 프리팹의 걷기 격자가 같아야 하고, 그 걸을 수 있는 칸이 상하좌우로 한 덩어리여야 한다.
                WalkGrid fromSpec = PlaceholderRegions.CreateWalkGrid(spec);
                WalkGrid fromPrefab = region.WalkGrid;
                var walkable = new List<Vector2Int>();
                ForEachCell(spec, (cell, symbol) =>
                {
                    Assert.AreEqual(fromSpec.IsWalkable(cell), fromPrefab.IsWalkable(cell), regionId + " 의 지도와 프리팹이 다르다: " + cell);
                    if (fromSpec.IsWalkable(cell))
                    {
                        walkable.Add(cell);
                    }
                });

                HashSet<Vector2Int> reached = Flood(fromPrefab, walkable[0]);
                foreach (Vector2Int cell in walkable)
                {
                    Assert.IsTrue(reached.Contains(cell), regionId + " 의 걸을 수 있는 칸이 섬이다: " + cell);
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Props_StayClearOfGameplayCells([ValueSource(nameof(s_outdoorRegionIds))] string regionId)
        {
            PlaceholderRegions.RegionSpec spec = FindSpec(regionId);
            WalkGrid grid = PlaceholderRegions.CreateWalkGrid(spec);
            Vector2Int spawn = FindSpawnCell(spec, spec.DefaultSpawnId);
            HashSet<Vector2Int> reached = Flood(grid, spawn);

            // 놀이에 쓰는 칸: 채집 자리, 주민의 바깥 일과 칸, 야생 애완동물의 칸, 목장 동물과 산출물의 칸.
            foreach (KeyValuePair<Vector2Int, string> used in GameplayCells(regionId))
            {
                char symbol = SymbolAt(spec, used.Key);
                Assert.IsFalse(PlaceholderRegions.IsOutdoorPropSymbol(symbol), regionId + " 의 " + used.Value + " 에 소품이 있다: " + used.Key);
                Assert.IsTrue(reached.Contains(used.Key), regionId + " 의 " + used.Value + " 에 기본 스폰에서 닿지 않는다: " + used.Key);
            }

            // 마커(출입구, 막힌 길, 스폰, 시설) 둘레 여덟 칸에는 칸을 막는 소품을 두지 않는다. 다가가 서는 자리를 빼앗지 않는다.
            foreach (PlaceholderRegions.MarkerSpec marker in spec.Markers)
            {
                Vector2Int cell = FirstCell(spec, marker.Symbol);
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var next = new Vector2Int(cell.x + dx, cell.y + dy);
                        if (InBounds(spec, next))
                        {
                            Assert.Less(System.Array.IndexOf(s_standingSymbols, SymbolAt(spec, next)), 0,
                                regionId + " 의 마커 '" + marker.Symbol + "' " + cell + " 옆에 칸을 막는 소품이 있다: " + next);
                        }
                    }
                }
            }

            // 밭은 흙의 둘레 어디서나 다가갈 수 있어야 한다: 흙 칸은 모두 닿는다 (넓히면 열리는 칸도).
            foreach (Vector2Int soil in PlaceholderRegions.FindAllSoilCells(spec))
            {
                Assert.IsTrue(reached.Contains(soil), regionId + " 의 흙에 닿지 않는다: " + soil);
            }
        }

        private static IEnumerable<KeyValuePair<Vector2Int, string>> GameplayCells(string regionId)
        {
            foreach (PlaceholderWilds.SpotSpec spot in PlaceholderWilds.CreateSpots())
            {
                if (spot.RegionId == regionId)
                {
                    yield return new KeyValuePair<Vector2Int, string>(spot.Cell, "채집 자리");
                }
            }

            foreach (PlaceholderResidents.ResidentSpec resident in PlaceholderResidents.CreateSpecs())
            {
                if (resident.RegionId != regionId)
                {
                    continue;
                }

                for (int i = 0; i < resident.SlotCells.Count; i++)
                {
                    if (!resident.SlotIndoors[i])
                    {
                        yield return new KeyValuePair<Vector2Int, string>(resident.SlotCells[i], resident.Id + " 의 일과 칸");
                    }
                }
            }

            foreach (PlaceholderPets.PetSpec pet in PlaceholderPets.CreateSpecs())
            {
                if (pet.RegionId == regionId)
                {
                    yield return new KeyValuePair<Vector2Int, string>(pet.WildCell, pet.Id + " 의 칸");
                }
            }

            if (regionId == PlaceholderRegions.RanchId)
            {
                foreach (PlaceholderRanch.SpotSpec spot in PlaceholderRanch.CreateSpots())
                {
                    yield return new KeyValuePair<Vector2Int, string>(spot.AnimalCell, "동물의 칸");
                    yield return new KeyValuePair<Vector2Int, string>(spot.ProductCell, "산출물의 칸");
                }
            }
        }

        private static HashSet<Vector2Int> Flood(WalkGrid grid, Vector2Int start)
        {
            var reached = new HashSet<Vector2Int> { start };
            var open = new Stack<Vector2Int>();
            open.Push(start);
            while (open.Count > 0)
            {
                Vector2Int cell = open.Pop();
                foreach (Vector2Int step in s_steps)
                {
                    Vector2Int next = cell + step;
                    if (grid.IsWalkable(next) && reached.Add(next))
                    {
                        open.Push(next);
                    }
                }
            }

            return reached;
        }

        private static PlaceholderRegions.RegionSpec FindSpec(string regionId)
        {
            foreach (PlaceholderRegions.RegionSpec spec in PlaceholderRegions.CreateSpecs())
            {
                if (spec.Id == regionId)
                {
                    return spec;
                }
            }

            Assert.Fail("지역이 없다: " + regionId);
            return null;
        }

        private static void ForEachCell(PlaceholderRegions.RegionSpec spec, System.Action<Vector2Int, char> visit)
        {
            for (int y = 0; y < spec.Rows.Length; y++)
            {
                for (int x = 0; x < spec.Rows[0].Length; x++)
                {
                    var cell = new Vector2Int(x, y);
                    visit(cell, SymbolAt(spec, cell));
                }
            }
        }

        private static Vector2Int FirstCell(PlaceholderRegions.RegionSpec spec, char symbol)
        {
            for (int y = 0; y < spec.Rows.Length; y++)
            {
                for (int x = 0; x < spec.Rows[0].Length; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (SymbolAt(spec, cell) == symbol)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail(spec.Id + " 의 지도에 '" + symbol + "' 가 없다");
            return default;
        }

        private static Vector2Int FindSpawnCell(PlaceholderRegions.RegionSpec spec, string spawnId)
        {
            foreach (PlaceholderRegions.MarkerSpec marker in spec.Markers)
            {
                if (marker.Kind == PlaceholderRegions.MarkerKind.Spawn && marker.SpawnId == spawnId)
                {
                    return FirstCell(spec, marker.Symbol);
                }
            }

            Assert.Fail(spec.Id + " 에 스폰이 없다: " + spawnId);
            return default;
        }

        private static bool InBounds(PlaceholderRegions.RegionSpec spec, Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < spec.Rows[0].Length && cell.y < spec.Rows.Length;
        }

        // 지도의 맨 윗줄이 북쪽이고 칸 좌표는 왼쪽 아래가 (0, 0) 이다.
        private static char SymbolAt(PlaceholderRegions.RegionSpec spec, Vector2Int cell)
        {
            return spec.Rows[spec.Rows.Length - 1 - cell.y][cell.x];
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

        private static TileBase PlaceholderTile(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/" + name + ".asset");
            Assert.IsNotNull(tile, name);
            return tile;
        }

        private static Vector3Int ToCell(Vector2Int cell)
        {
            return new Vector3Int(cell.x, cell.y, 0);
        }
    }
}
