using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭 넓히기의 데이터를 에셋에서 확인한다 (M11 S2): 처음의 흙 26 칸이 M10d 그대로인가, 단계마다의 칸 수 (26 → 38 → 48),
    /// 넓히면 열리는 칸의 자리와 순서, 그 칸이 지금 지도에서 빈 풀인가, 넓히는 값. 빌더의 검증이 틀린 표를 막는지도 본다.
    /// </summary>
    public sealed class FarmExpansionAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_ExpansionSettings_Main.asset";
        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string GrassTileName = "TILE_Grass";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;

        // 단계마다 모든 지역의 흙 칸의 수 (설계 §1-3).
        private const int BaseSoilCount = 26;
        private const int FirstLevelSoilCount = 38;
        private const int SecondLevelSoilCount = 48;

        // 지역마다: Farm 18 → 30 → 40, Village 는 언제나 8.
        private const int FarmBaseSoilCount = 18;
        private const int FarmFirstLevelSoilCount = 30;
        private const int FarmSecondLevelSoilCount = 40;
        private const int VillageSoilCount = 8;

        // 밭을 넓히는 값 (사용자 결정 §9 174).
        private const int FirstLevelPrice = 2000;
        private const int SecondLevelPrice = 6000;

        // 지도의 빈 풀과 들꽃의 글자.
        private const char GrassSymbol = 'g';
        private const char FlowerSymbol = '*';

        // M10d 의 흙: Farm 6 × 3 (x 5–10, y 10–12), Village 4 × 2 (x 16–19, y 4–5).
        private static readonly RectInt s_farmBase = new RectInt(5, 10, 6, 3);
        private static readonly RectInt s_villageBase = new RectInt(16, 4, 4, 2);

        // 넓히면 열리는 흙 (설계 §2.3): 1 단계는 오른쪽 4 × 3, 2 단계는 아래 한 줄 10 × 1.
        private static readonly RectInt s_farmFirst = new RectInt(11, 10, 4, 3);
        private static readonly RectInt s_farmSecond = new RectInt(5, 9, 10, 1);

        // 1 단계의 자리에 있던 들꽃이 옮겨 간 칸.
        private static readonly Vector2Int s_movedFlower = new Vector2Int(16, 10);

        [Test]
        public void Regions_BaseSoilCells_AreTheM10dTwentySixInTheSameOrder()
        {
            WorldDefinition world = LoadWorld();

            // 넓히기가 생겨도 처음의 흙은 칸도 순서도 그대로다 (y 오름차순, 같은 y 안에서는 x 오름차순).
            CollectionAssert.AreEqual(CellsOf(s_farmBase), OpenCells(RequireRegion(world, FarmId), BaseLevel), "Farm 의 처음의 흙");
            CollectionAssert.AreEqual(
                CellsOf(s_villageBase), OpenCells(RequireRegion(world, VillageId), BaseLevel), "Village 의 처음의 흙");
            Assert.AreEqual(BaseSoilCount, world.GetSoilCellCount(BaseLevel));
        }

        [Test]
        public void World_SoilCellCount_GrowsByLevel()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition farm = RequireRegion(world, FarmId);
            RegionDefinition village = RequireRegion(world, VillageId);

            Assert.AreEqual(SecondLevel, world.MaxSoilLevel, "밭의 끝 단계");
            Assert.AreEqual(BaseSoilCount, world.GetSoilCellCount(BaseLevel));
            Assert.AreEqual(FirstLevelSoilCount, world.GetSoilCellCount(FirstLevel));
            Assert.AreEqual(SecondLevelSoilCount, world.GetSoilCellCount(SecondLevel));

            Assert.AreEqual(FarmBaseSoilCount, farm.GetSoilCellCount(BaseLevel));
            Assert.AreEqual(FarmFirstLevelSoilCount, farm.GetSoilCellCount(FirstLevel));
            Assert.AreEqual(FarmSecondLevelSoilCount, farm.GetSoilCellCount(SecondLevel));

            // 끝 단계를 넘겨 물어도 모든 단계의 칸에서 멈춘다. 음수는 처음의 흙만이다.
            Assert.AreEqual(FarmSecondLevelSoilCount, farm.GetSoilCellCount(int.MaxValue));
            Assert.AreEqual(FarmBaseSoilCount, farm.GetSoilCellCount(-1));

            // Village 의 밭은 넓어지지 않는다. 실내와 목장에는 어느 단계에도 흙이 없다.
            Assert.AreEqual(BaseLevel, village.MaxSoilLevel);
            Assert.AreEqual(VillageSoilCount, village.GetSoilCellCount(SecondLevel));
            Assert.AreEqual(0, RequireRegion(world, HomeId).GetSoilCellCount(SecondLevel));
            Assert.AreEqual(0, RequireRegion(world, RanchId).GetSoilCellCount(SecondLevel));
        }

        [Test]
        public void Farm_ExpansionSoil_IsRightBlockThenBottomRow()
        {
            RegionDefinition farm = RequireRegion(LoadWorld(), FarmId);

            var expected = new List<Vector2Int>(CellsOf(s_farmBase));
            expected.AddRange(CellsOf(s_farmFirst));
            CollectionAssert.AreEqual(expected, OpenCells(farm, FirstLevel), "1 단계까지 열린 칸과 그 순서");

            expected.AddRange(CellsOf(s_farmSecond));
            List<Vector2Int> all = OpenCells(farm, SecondLevel);
            CollectionAssert.AreEqual(expected, all, "2 단계까지 열린 칸과 그 순서");
            CollectionAssert.AllItemsAreUnique(all, "한 칸이 두 번 들어 있다");

            // 다 넓히면 10 × 4 한 덩어리다 (x 5–14, y 9–12).
            CollectionAssert.AreEquivalent(CellsOf(new RectInt(5, 9, 10, 4)), all);
        }

        [Test]
        public void Farm_SoilLevel_AnswersTheOpeningLevelOfEachCell()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition farm = RequireRegion(world, FarmId);

            AssertLevel(farm, s_farmBase, BaseLevel);
            AssertLevel(farm, s_farmFirst, FirstLevel);
            AssertLevel(farm, s_farmSecond, SecondLevel);

            // 덩어리 바로 밖은 어느 단계에도 흙이 아니다.
            var outside = new[] { new Vector2Int(4, 9), new Vector2Int(15, 12), new Vector2Int(5, 8), new Vector2Int(11, 13) };
            foreach (Vector2Int cell in outside)
            {
                Assert.AreEqual(RegionDefinition.NotSoil, farm.GetSoilLevel(cell), "밭 밖의 칸: " + cell);
                Assert.IsFalse(farm.IsSoil(cell, SecondLevel), "밭 밖의 칸: " + cell);
            }

            // 월드의 답은 지역의 답과 같고, 같은 좌표라도 다른 지역이면 다르다.
            var firstStageCell = new Vector2Int(11, 10);
            Assert.AreEqual(FirstLevel, world.GetSoilLevel(FarmId, firstStageCell));
            Assert.AreEqual(RegionDefinition.NotSoil, world.GetSoilLevel(VillageId, firstStageCell));
            Assert.AreEqual(RegionDefinition.NotSoil, world.GetSoilLevel("Moon", firstStageCell), "월드에 없는 지역");
            Assert.IsFalse(world.IsSoil(FarmId, firstStageCell, BaseLevel), "잠긴 칸이 0 단계에서 흙이다");
            Assert.IsTrue(world.IsSoil(FarmId, firstStageCell, FirstLevel));
            Assert.IsFalse(world.IsSoil(FarmId, new Vector2Int(5, 9), FirstLevel), "2 단계의 칸이 1 단계에서 흙이다");
            Assert.IsTrue(world.IsSoil(FarmId, new Vector2Int(5, 9), SecondLevel));
        }

        [Test]
        public void Farm_ExpansionCells_AreEmptyGrassOnTheMapAndInThePrefab()
        {
            RegionDefinition farm = RequireRegion(LoadWorld(), FarmId);
            PlaceholderRegions.RegionSpec spec = FindSpec(PlaceholderRegions.CreateSpecs(), FarmId);
            var expansion = new List<Vector2Int>(CellsOf(s_farmFirst));
            expansion.AddRange(CellsOf(s_farmSecond));

            Region region = Object.Instantiate(farm.Prefab);
            try
            {
                Tilemap ground = RequireTilemap(region, GroundPath);
                Tilemap obstacles = RequireTilemap(region, ObstaclesPath);
                foreach (Vector2Int cell in expansion)
                {
                    // 화면은 아직 그대로다 (S2): 열리기 전의 칸은 걷는 빈 풀이고, 들꽃·소품·시설·포털이 없다.
                    Assert.AreEqual(GrassSymbol, SymbolAt(spec, cell), "지도의 글자: " + cell);
                    var position = new Vector3Int(cell.x, cell.y, 0);
                    TileBase tile = ground.GetTile(position);
                    Assert.IsTrue(tile != null && tile.name == GrassTileName, "바닥이 풀이 아니다: " + cell);
                    Assert.IsTrue(obstacles.GetTile(position) == null, "장애물이 있다: " + cell);
                    Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "걸을 수 없다: " + cell);
                    Assert.IsFalse(region.TryGetInteractableAt(cell, out _), "상호작용 대상이 있다: " + cell);
                    Assert.IsFalse(farm.IsWater(cell), "물이다: " + cell);
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }

            // 1 단계의 자리에 있던 들꽃 하나는 밭 밖으로 옮겼다.
            Assert.AreEqual(FlowerSymbol, SymbolAt(spec, s_movedFlower), "옮긴 들꽃");
            Assert.AreEqual(RegionDefinition.NotSoil, farm.GetSoilLevel(s_movedFlower), "옮긴 들꽃이 밭 안이다");
        }

        [Test]
        public void ExpansionSettings_FarmPrices_MatchDecisionAndMapLevels()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);

            // 값의 수가 밭의 끝 단계다. 지도의 단계의 수와 같아야 값을 치른 만큼 칸이 열린다.
            Assert.AreEqual(LoadWorld().MaxSoilLevel, settings.FarmLevelCount);
            Assert.AreEqual(FirstLevelPrice, settings.GetFarmPrice(FirstLevel));
            Assert.AreEqual(SecondLevelPrice, settings.GetFarmPrice(SecondLevel));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetFarmPrice(BaseLevel), "처음의 단계에는 값이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetFarmPrice(SecondLevel + 1));
        }

        [Test]
        public void Builder_CurrentTables_PassValidation()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            Assert.DoesNotThrow(() => PlaceholderRegions.Validate(specs));
            Assert.DoesNotThrow(() => PlaceholderExpansion.Validate(specs));
            Assert.AreEqual(SecondLevel, PlaceholderRegions.FindMaxSoilLevel(specs));
            CollectionAssert.AreEqual(
                new[] { FirstLevelPrice, SecondLevelPrice }, PlaceholderExpansion.CreateFarmPrices(), "밭을 넓히는 값의 표");
        }

        [TestCase("OnBaseSoil")]
        [TestCase("OnRoad")]
        [TestCase("OnFlower")]
        [TestCase("OnTree")]
        [TestCase("OutsideMap")]
        [TestCase("Overlapping")]
        [TestCase("EmptyRect")]
        [TestCase("Indoor")]
        public void Builder_BadExpansionSoil_IsRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.RegionSpec farm = FindSpec(specs, FarmId);
            switch (kind)
            {
                case "OnBaseSoil":
                    farm.ExpansionSoil = new[] { new RectInt(10, 10, 2, 1), s_farmSecond };
                    break;
                case "OnRoad":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(5, 8, 10, 1) };
                    break;
                case "OnFlower":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(16, 10, 1, 1) };
                    break;
                case "OnTree":
                    farm.ExpansionSoil = new[] { new RectInt(11, 10, 4, 4), s_farmSecond };
                    break;
                case "OutsideMap":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(30, 9, 2, 1) };
                    break;
                case "Overlapping":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(11, 9, 4, 2) };
                    break;
                case "EmptyRect":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(5, 9, 0, 1) };
                    break;
                case "Indoor":
                    FindSpec(specs, HomeId).ExpansionSoil = new[] { new RectInt(3, 3, 1, 1) };
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            Assert.Throws<InvalidOperationException>(() => PlaceholderRegions.Validate(specs));
        }

        [Test]
        public void Builder_PriceCountDifferentFromMapLevels_IsRejected()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            // 지도에서 2 단계를 빼면 값은 둘인데 열리는 단계는 하나다.
            FindSpec(specs, FarmId).ExpansionSoil = new[] { s_farmFirst };

            Assert.DoesNotThrow(() => PlaceholderRegions.Validate(specs), "준비: 지도만으로는 맞는 표다");
            Assert.Throws<InvalidOperationException>(() => PlaceholderExpansion.Validate(specs));
        }

        private static WorldDefinition LoadWorld()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            return world;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
        }

        private static PlaceholderRegions.RegionSpec FindSpec(PlaceholderRegions.RegionSpec[] specs, string regionId)
        {
            foreach (PlaceholderRegions.RegionSpec spec in specs)
            {
                if (spec.Id == regionId)
                {
                    return spec;
                }
            }

            Assert.Fail("지도가 없다: " + regionId);
            return null;
        }

        // 밭이 그 단계일 때 열려 있는 칸. 지역 정의의 순서 그대로다.
        private static List<Vector2Int> OpenCells(RegionDefinition definition, int level)
        {
            var cells = new List<Vector2Int>();
            int count = definition.GetSoilCellCount(level);
            for (int i = 0; i < count; i++)
            {
                cells.Add(definition.GetSoilCell(i));
            }

            return cells;
        }

        // 사각형의 칸. y 오름차순, 같은 y 안에서는 x 오름차순이다 (빌더가 지도를 훑는 순서).
        private static List<Vector2Int> CellsOf(RectInt rect)
        {
            var cells = new List<Vector2Int>();
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }

        private static void AssertLevel(RegionDefinition definition, RectInt rect, int level)
        {
            foreach (Vector2Int cell in CellsOf(rect))
            {
                Assert.AreEqual(level, definition.GetSoilLevel(cell), "칸이 열리는 단계: " + cell);
                Assert.IsFalse(definition.IsSoil(cell, level - 1), "그 앞 단계에서는 잠겨 있어야 한다: " + cell);
                Assert.IsTrue(definition.IsSoil(cell, level), "그 단계에서 흙이어야 한다: " + cell);
                Assert.IsTrue(definition.IsSoil(cell, SecondLevel), "끝 단계에서 흙이어야 한다: " + cell);
            }
        }

        // 지도의 글자. 맨 윗줄이 북쪽이고 칸 좌표는 왼쪽 아래가 (0, 0) 이다.
        private static char SymbolAt(PlaceholderRegions.RegionSpec spec, Vector2Int cell)
        {
            return spec.Rows[spec.Rows.Length - 1 - cell.y][cell.x];
        }

        private static Tilemap RequireTilemap(Region region, string path)
        {
            Transform child = region.transform.Find(path);
            Assert.IsTrue(child != null, region.Id + " 의 프리팹에 오브젝트가 없다: " + path);
            Tilemap tilemap = child.GetComponent<Tilemap>();
            Assert.IsTrue(tilemap != null, region.Id + " 의 " + path + " 에 Tilemap 이 없다");
            return tilemap;
        }
    }
}
