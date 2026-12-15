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
    /// 축사 넓히기의 데이터를 에셋에서 확인한다 (M11 S4): 넓히는 값과 그 수가 동물이 오는 단계의 수와 같은가, 넓히기를 사는 표지판이
    /// 축사 건물의 바로 옆에 서고 길·동물의 자리·포털을 막지 않는가. 빌더의 검증이 틀린 표를 막는지도 본다.
    /// 동물의 자리와 단계의 표는 RanchAssetTests 가 본다.
    /// </summary>
    public sealed class RanchExpansionAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_ExpansionSettings_Main.asset";
        private const string RanchSettingsAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string GrassTileName = "TILE_Grass";
        private const string RanchId = "Ranch";

        private const char GrassSymbol = 'g';
        private const char BarnSymbol = 'H';
        private const char FlowerSymbol = '*';

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;

        // 축사를 넓히는 값 (설계 §2.2, 2 단계는 §9 175 에서 9,000 → 7,000).
        private const int FirstLevelPrice = 3000;
        private const int SecondLevelPrice = 7000;

        // 단계마다 있는 동물의 수.
        private const int BaseAnimalCount = 3;
        private const int FirstLevelAnimalCount = 5;
        private const int SecondLevelAnimalCount = 8;

        // 표지판이 포털, 그리고 동물과 산출물의 칸에서 떨어져 있어야 하는 칸 수 (체비쇼프 거리).
        private const int MinPortalDistance = 2;
        private const int MinAnimalDistance = 3;

        // 표지판의 칸: 축사 건물(x 12–15, y 11–12)의 왼쪽 아래 모서리의 대각선 (R1: 벽에서 한 칸 뗐다). 건물의 모서리가 오른쪽 위이고 왼쪽에 서서 쓴다.
        private static readonly Vector2Int s_ranchSign = new Vector2Int(11, 10);
        private static readonly Vector2Int s_barnCorner = new Vector2Int(12, 11);
        private static readonly Vector2Int s_leftOfSign = new Vector2Int(10, 10);

        // 축사의 문의 칸: 건물 아랫줄. 새 동물이 여기서 나와 그 아래 칸에 내려선다.
        private static readonly Vector2Int s_ranchDoor = new Vector2Int(13, 11);
        private const int MaxDoorDistance = 3;

        [Test]
        public void ExpansionSettings_RanchPrices_MatchDesignAndAnimalLevels()
        {
            ExpansionSettings settings = LoadSettings();
            RanchSettings ranch = LoadRanchSettings();

            // 값의 수가 축사의 끝 단계다. 동물이 오는 가장 높은 단계와 같아야 값을 치른 만큼 동물이 오고, 값 없이는 아무도 오지 않는다.
            int maxAnimalLevel = BaseLevel;
            for (int i = 0; i < ranch.AnimalCount; i++)
            {
                maxAnimalLevel = Mathf.Max(maxAnimalLevel, ranch.GetAnimalLevel(i));
            }

            Assert.AreEqual(SecondLevel, settings.RanchLevelCount);
            Assert.AreEqual(maxAnimalLevel, settings.RanchLevelCount, "값의 수와 동물이 오는 단계의 수");
            Assert.AreEqual(FirstLevelPrice, settings.GetRanchPrice(FirstLevel));
            Assert.AreEqual(SecondLevelPrice, settings.GetRanchPrice(SecondLevel));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetRanchPrice(BaseLevel), "처음의 단계에는 값이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetRanchPrice(SecondLevel + 1));

            // 단계마다 적어도 한 마리가 온다.
            Assert.Greater(ranch.GetAnimalCount(FirstLevel), ranch.GetAnimalCount(BaseLevel), "축사 1 에 오는 동물이 없다");
            Assert.Greater(ranch.GetAnimalCount(SecondLevel), ranch.GetAnimalCount(FirstLevel), "축사 2 에 오는 동물이 없다");
        }

        [Test]
        public void ExpansionSettings_RanchSign_StandsBesideTheBarnAwayFromAnimalsAndPortals()
        {
            ExpansionSettings settings = LoadSettings();
            RanchSettings ranch = LoadRanchSettings();
            Assert.AreEqual(s_ranchSign, settings.RanchSignCell);
            Assert.AreEqual(RanchId, ranch.RegionId, "축사의 표지판은 목장 지역에 선다");

            PlaceholderRegions.RegionSpec spec = FindSpec(PlaceholderRegions.CreateSpecs(), RanchId);
            Vector2Int sign = settings.RanchSignCell;
            Assert.AreEqual(GrassSymbol, SymbolAt(spec, sign), "표지판의 칸의 글자");
            Assert.AreEqual(BarnSymbol, SymbolAt(spec, s_barnCorner), "표지판의 오른쪽 위는 축사 건물의 모서리다");
            Assert.AreEqual(GrassSymbol, SymbolAt(spec, s_leftOfSign), "표지판의 왼쪽은 서서 쓰는 풀이다");

            // 벽에 붙지 않는다: 네 방향의 바로 옆 어디도 건물이 아니다 (R1).
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                Assert.AreNotEqual(BarnSymbol, SymbolAt(spec, sign + side), "표지판이 건물의 벽에 붙어 있다: " + side);
            }

            // 문은 건물의 아랫줄이고 그 앞은 빈 풀이며, 표지판 곁의 화면 안이다 (새 동물이 고양이가 보는 곳에서 나온다).
            Assert.AreEqual(s_ranchDoor, settings.RanchDoorCell);
            Assert.AreEqual(BarnSymbol, SymbolAt(spec, s_ranchDoor), "문의 칸은 축사 건물이다");
            Assert.AreEqual(GrassSymbol, SymbolAt(spec, s_ranchDoor + Vector2Int.down), "문 앞의 칸은 빈 풀이다");
            Assert.LessOrEqual(Chebyshev(sign, s_ranchDoor), MaxDoorDistance, "문이 표지판에서 멀다");

            // 동물과 산출물의 어느 칸과도 세 칸 이상 떨어져 있다: 표지판의 곁이면서 동물이나 산출물의 곁인 칸이 없다.
            for (int i = 0; i < ranch.AnimalCount; i++)
            {
                Assert.GreaterOrEqual(Chebyshev(sign, ranch.GetAnimalCell(i)), MinAnimalDistance, "동물의 칸에 너무 가깝다: " + i);
                Assert.GreaterOrEqual(Chebyshev(sign, ranch.GetProductCell(i)), MinAnimalDistance, "산출물의 칸에 너무 가깝다: " + i);
            }

            Region region = Object.Instantiate(RequireRegion(RanchId).Prefab);
            try
            {
                // 프리팹에서는 걷는 빈 풀이다. 표지판은 Game 씬의 것이고, 서 있는 동안만 그 칸을 막는다.
                var position = new Vector3Int(sign.x, sign.y, 0);
                TileBase tile = RequireTilemap(region, GroundPath).GetTile(position);
                Assert.IsTrue(tile != null && tile.name == GrassTileName, "표지판의 칸의 바닥이 풀이 아니다");
                Assert.IsTrue(RequireTilemap(region, ObstaclesPath).GetTile(position) == null, "표지판의 칸에 장애물이 있다");
                Assert.IsTrue(region.WalkGrid.IsWalkable(sign), "표지판의 칸을 걸을 수 없다 (다 넓힌 뒤에는 걷는 풀이다)");
                Assert.IsFalse(region.TryGetInteractableAt(sign, out _), "표지판의 칸에 프리팹의 상호작용 대상이 있다");
                Assert.IsFalse(region.WalkGrid.IsWalkable(s_barnCorner), "건물의 모서리를 걸을 수 있다");

                foreach (RegionPortal portal in region.GetComponentsInChildren<RegionPortal>(true))
                {
                    Vector2Int portalCell = region.WorldToCell(portal.transform.position);
                    Assert.GreaterOrEqual(Chebyshev(sign, portalCell), MinPortalDistance, "포털에 너무 가깝다: " + portalCell);
                }

                // 표지판이 선 뒤에도 기본 스폰에서 모든 동물과 산출물의 칸, 그리고 표지판 옆의 서는 칸까지 길이 있다.
                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Ranch 에 기본 스폰 지점이 없다");
                Vector2Int start = region.WorldToCell(spawn);
                region.WalkGrid.SetWalkable(sign, false);
                var pathfinder = new GridPathfinder();
                var path = new List<Vector2Int>();
                for (int i = 0; i < ranch.AnimalCount; i++)
                {
                    Assert.IsTrue(
                        pathfinder.TryFindPath(region.WalkGrid, start, ranch.GetAnimalCell(i), path), "표지판이 동물의 칸으로 가는 길을 막는다: " + i);
                    Assert.IsTrue(
                        pathfinder.TryFindPath(region.WalkGrid, start, ranch.GetProductCell(i), path), "표지판이 산출물의 칸으로 가는 길을 막는다: " + i);
                }

                Assert.IsTrue(pathfinder.TryFindPath(region.WalkGrid, start, s_leftOfSign, path), "표지판 옆의 서는 칸까지 길이 없다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Builder_CurrentTables_PassValidation()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            Assert.DoesNotThrow(() => PlaceholderRanch.Validate(specs));
            Assert.DoesNotThrow(() => PlaceholderExpansion.Validate(specs));
            Assert.AreEqual(s_ranchSign, PlaceholderExpansion.RanchSignCell);
            Assert.AreEqual(s_ranchDoor, PlaceholderExpansion.RanchDoorCell);
            CollectionAssert.AreEqual(
                new[] { FirstLevelPrice, SecondLevelPrice }, PlaceholderExpansion.CreateRanchPrices(), "축사를 넓히는 값의 표");
            Assert.AreEqual(SecondLevel, PlaceholderRanch.FindMaxLevel());
            Assert.AreEqual(PlaceholderRanch.FindMaxLevel(), PlaceholderExpansion.CreateRanchPrices().Length, "값의 수와 자리의 표의 단계의 수");
            Assert.AreEqual(BaseAnimalCount, PlaceholderRanch.CountSpotsAt(BaseLevel));
            Assert.AreEqual(FirstLevelAnimalCount, PlaceholderRanch.CountSpotsAt(FirstLevel));
            Assert.AreEqual(SecondLevelAnimalCount, PlaceholderRanch.CountSpotsAt(SecondLevel));
            Assert.AreEqual(SecondLevelAnimalCount, PlaceholderRanch.AnimalPoolSize, "동물 오브젝트의 수");
        }

        [TestCase("OnRoad")]
        [TestCase("OnFlower")]
        [TestCase("OnBarn")]
        [TestCase("AgainstBarnWall")]
        [TestCase("AwayFromBarn")]
        [TestCase("BesideAnimal")]
        [TestCase("UnderClock")]
        [TestCase("Boxed")]
        [TestCase("OutsideMap")]
        public void Builder_BadRanchSign_IsRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.RegionSpec ranch = FindSpec(specs, RanchId);
            Assert.DoesNotThrow(() => PlaceholderExpansion.ValidateRanchSign(specs, s_ranchSign), "준비: 고치기 전의 표는 맞다");
            Vector2Int cell = s_ranchSign;
            switch (kind)
            {
                case "OnRoad":
                    cell = new Vector2Int(14, 7);
                    break;
                case "OnFlower":
                    // 들꽃은 걷는 칸이지만 빈 풀이 아니다.
                    cell = new Vector2Int(14, 9);
                    Assert.AreEqual(FlowerSymbol, SymbolAt(ranch, cell), "준비: 그 칸은 들꽃이다");
                    break;
                case "OnBarn":
                    cell = s_barnCorner;
                    break;
                case "AgainstBarnWall":
                    // 건물의 아랫줄 바로 왼쪽 (R1 전의 자리). 빈 풀이고 동물과도 멀지만 벽에 붙어 판이 벽에 묻힌다.
                    cell = new Vector2Int(11, 11);
                    Assert.AreEqual(GrassSymbol, SymbolAt(ranch, cell), "준비: 그 칸은 빈 풀이다");
                    break;
                case "AwayFromBarn":
                    // 빈 풀이지만 건물에서 세 칸이다.
                    cell = new Vector2Int(11, 8);
                    Assert.AreEqual(GrassSymbol, SymbolAt(ranch, cell), "준비: 그 칸은 빈 풀이다");
                    break;
                case "BesideAnimal":
                    // 건물의 오른쪽 아래 모서리의 대각선. 소 (17, 9) 의 곁이라 한 칸에서 둘이 함께 잡힌다.
                    cell = new Vector2Int(16, 10);
                    Assert.AreEqual(GrassSymbol, SymbolAt(ranch, cell), "준비: 그 칸은 빈 풀이다");
                    break;
                case "UnderClock":
                    // 건물의 바로 위. 시계의 판에 가리는 줄이다.
                    cell = new Vector2Int(13, 13);
                    Assert.AreEqual(GrassSymbol, SymbolAt(ranch, cell), "준비: 그 칸은 빈 풀이다");
                    break;
                case "Boxed":
                    // 네 옆이 모두 나무면 서서 쓸 자리가 없다.
                    Repaint(ranch, new Vector2Int(s_ranchSign.x, s_ranchSign.y + 1), 'T');
                    Repaint(ranch, s_leftOfSign, 'T');
                    Repaint(ranch, new Vector2Int(s_ranchSign.x, s_ranchSign.y - 1), 'T');
                    Repaint(ranch, new Vector2Int(s_ranchSign.x + 1, s_ranchSign.y), 'T');
                    break;
                case "OutsideMap":
                    cell = new Vector2Int(-1, 11);
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            Assert.Throws<InvalidOperationException>(() => PlaceholderExpansion.ValidateRanchSign(specs, cell));
        }

        [TestCase(13, 10, TestName = "Builder_BadRanchDoor_IsRejected(NotBarn)")]
        [TestCase(13, 12, TestName = "Builder_BadRanchDoor_IsRejected(UpperRowOfBarn)")]
        [TestCase(15, 11, TestName = "Builder_BadRanchDoor_IsRejected(FarFromSign)")]
        [TestCase(-1, 11, TestName = "Builder_BadRanchDoor_IsRejected(OutsideMap)")]
        public void Builder_BadRanchDoor_IsRejected(int x, int y)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            Assert.DoesNotThrow(
                () => PlaceholderExpansion.ValidateRanchDoor(specs, s_ranchDoor, s_ranchSign), "준비: 고치기 전의 표는 맞다");

            // 풀 위의 칸, 건물의 윗줄 (그 앞이 건물이다), 표지판에서 네 칸인 건물의 오른쪽 끝, 지도 밖.
            Assert.Throws<InvalidOperationException>(
                () => PlaceholderExpansion.ValidateRanchDoor(specs, new Vector2Int(x, y), s_ranchSign));
        }

        [Test]
        public void Builder_RanchDoorInFrontOfTheSign_IsRejected()
        {
            // 문 앞의 칸에 표지판이 서 있으면 새 동물이 내려설 자리가 없다.
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            Assert.Throws<InvalidOperationException>(
                () => PlaceholderExpansion.ValidateRanchDoor(specs, s_ranchDoor, s_ranchDoor + Vector2Int.down));
        }

        [TestCase("Decreasing")]
        [TestCase("Skipping")]
        [TestCase("FirstNotBase")]
        public void Builder_BadAnimalLevels_AreRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRanch.AnimalSpec[] animals = PlaceholderRanch.CreateAnimals();
            PlaceholderRanch.SpotSpec[] spots = PlaceholderRanch.CreateSpots();
            Assert.DoesNotThrow(() => PlaceholderRanch.ValidateSpots(spots, animals, specs), "준비: 고치기 전의 표는 맞다");
            switch (kind)
            {
                case "Decreasing":
                    // 1 단계의 동물 뒤에 처음부터 있는 동물이 온다: 있는 동물의 번호가 앞에서부터 이어지지 않는다.
                    spots[FirstLevelAnimalCount - 1] = WithLevel(spots[FirstLevelAnimalCount - 1], BaseLevel);
                    break;
                case "Skipping":
                    // 1 단계에 오는 동물이 없다: 값을 치르고도 아무도 오지 않는다.
                    spots[BaseAnimalCount] = WithLevel(spots[BaseAnimalCount], SecondLevel);
                    spots[BaseAnimalCount + 1] = WithLevel(spots[BaseAnimalCount + 1], SecondLevel);
                    break;
                case "FirstNotBase":
                    spots[0] = WithLevel(spots[0], FirstLevel);
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            Assert.Throws<InvalidOperationException>(() => PlaceholderRanch.ValidateSpots(spots, animals, specs));
        }

        private static PlaceholderRanch.SpotSpec WithLevel(PlaceholderRanch.SpotSpec spot, int level)
        {
            return new PlaceholderRanch.SpotSpec(spot.AnimalId, spot.AnimalCell, spot.ProductCell, level);
        }

        private static ExpansionSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static RanchSettings LoadRanchSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RanchSettings>(RanchSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + RanchSettingsAssetPath);
            return settings;
        }

        private static RegionDefinition RequireRegion(string regionId)
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
        }

        private static Tilemap RequireTilemap(Region region, string path)
        {
            Transform found = region.transform.Find(path);
            Assert.IsNotNull(found, "지역에 타일맵이 없다: " + path);
            return found.GetComponent<Tilemap>();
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

        // 지도의 그 칸의 글자. 줄은 위에서 아래로 적혀 있다.
        private static char SymbolAt(PlaceholderRegions.RegionSpec spec, Vector2Int cell)
        {
            return spec.Rows[spec.Rows.Length - 1 - cell.y][cell.x];
        }

        // 지도의 그 칸의 글자를 바꾼다 (메모리의 표만).
        private static void Repaint(PlaceholderRegions.RegionSpec spec, Vector2Int cell, char symbol)
        {
            int row = spec.Rows.Length - 1 - cell.y;
            char[] line = spec.Rows[row].ToCharArray();
            line[cell.x] = symbol;
            spec.Rows[row] = new string(line);
        }

        private static int Chebyshev(Vector2Int a, Vector2Int b)
        {
            return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }
    }
}
