using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class WorldAssetTests
    {
        private const string WorldAssetPath = "Assets/_Project/Data/SO_World_Main.asset";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";
        private const string StartSpawnId = "Start";
        private const string BedSideSpawnId = "BedSide";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromHomeSpawnId = "FromHome";
        private const int RegionCount = 4;

        // 가장 긴 가로 화면의 가로 ÷ 세로 (iPhone 19.5:9).
        private const float WidestScreenAspect = 19.5f / 9f;

        [Test]
        public void World_ContainsVillageFarmAndHome()
        {
            WorldDefinition world = LoadWorld();

            Assert.AreEqual(RegionCount, world.RegionCount);
            RequireRegion(world, VillageId);
            RequireRegion(world, FarmId);
            RequireRegion(world, HomeId);
            RequireRegion(world, RanchId);
        }

        [Test]
        public void World_StartIsVillageStart()
        {
            WorldDefinition world = LoadWorld();
            Assert.IsNotNull(world.StartRegion, "시작 지역이 비어 있다");
            Assert.AreEqual(VillageId, world.StartRegion.Id);
            Assert.AreEqual(StartSpawnId, world.StartSpawnId);
            Assert.IsNotNull(world.StartRegion.Prefab, "시작 지역의 프리팹이 비어 있다");
            Region region = Object.Instantiate(world.StartRegion.Prefab);
            try
            {
                Assert.IsTrue(
                    region.TryGetSpawnPosition(world.StartSpawnId, out _),
                    "시작 지역에 스폰 지점이 없다: " + world.StartSpawnId);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void World_HomeRegionAndWakeSpawn_Exist()
        {
            WorldDefinition world = LoadWorld();
            Assert.IsNotNull(world.HomeRegion, "집 지역이 비어 있다");
            Assert.AreEqual(HomeId, world.HomeRegion.Id);
            Assert.AreEqual(BedSideSpawnId, world.WakeSpawnId);
            Assert.IsNotNull(world.HomeRegion.Prefab, "집 지역의 프리팹이 비어 있다");
            Region region = Object.Instantiate(world.HomeRegion.Prefab);
            try
            {
                Assert.IsTrue(
                    region.TryGetSpawnPosition(world.WakeSpawnId, out Vector3 wake),
                    "집 지역에 스폰 지점이 없다: " + world.WakeSpawnId);
                Vector2Int wakeCell = region.WorldToCell(wake);
                Assert.IsTrue(region.WalkGrid.IsWalkable(wakeCell), "깨어나는 칸을 걸을 수 없다: " + wakeCell);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void EveryPortal_TargetsExistingRegionAndSpawn()
        {
            WorldDefinition world = LoadWorld();
            var regions = new Dictionary<string, Region>();
            try
            {
                InstantiateRegions(world, regions);
                int portalCount = 0;
                foreach (KeyValuePair<string, Region> pair in regions)
                {
                    Region region = pair.Value;
                    foreach (RegionPortal portal in region.GetComponentsInChildren<RegionPortal>(true))
                    {
                        string label = pair.Key + "/" + portal.name;
                        portalCount++;

                        // 프리팹에 놓였지만 Region 의 목록에서 빠진 포털은 밟아도 아무 일이 없다. 그런 포털도 여기서 잡는다.
                        Vector2Int cell = region.WorldToCell(portal.transform.position);
                        Assert.IsTrue(
                            region.TryGetPortalAt(cell, out RegionPortal registered),
                            label + " 이 Region 의 포털 목록에 없다");
                        Assert.AreSame(portal, registered, label + " 의 칸에 다른 포털이 있다");

                        Assert.IsTrue(
                            world.TryGetRegion(portal.TargetRegionId, out _),
                            label + " 의 대상 지역이 월드에 없다: " + portal.TargetRegionId);
                        Assert.IsTrue(
                            regions[portal.TargetRegionId].TryGetSpawnPosition(portal.TargetSpawnId, out _),
                            label + " 의 대상 스폰이 없다: " + portal.TargetRegionId + "/" + portal.TargetSpawnId);
                    }
                }

                Assert.Greater(portalCount, 0, "포털을 하나도 찾지 못했다");
            }
            finally
            {
                DestroyRegions(regions);
            }
        }

        [Test]
        public void EveryPortalTarget_IsNotAPortalCell()
        {
            WorldDefinition world = LoadWorld();
            var regions = new Dictionary<string, Region>();
            try
            {
                InstantiateRegions(world, regions);
                int portalCount = 0;
                foreach (KeyValuePair<string, Region> pair in regions)
                {
                    foreach (RegionPortal portal in pair.Value.GetComponentsInChildren<RegionPortal>(true))
                    {
                        string label = pair.Key + "/" + portal.name;
                        portalCount++;

                        Assert.IsTrue(
                            world.TryGetRegion(portal.TargetRegionId, out _),
                            label + " 의 대상 지역이 월드에 없다: " + portal.TargetRegionId);
                        Region target = regions[portal.TargetRegionId];
                        Assert.IsTrue(
                            target.TryGetSpawnPosition(portal.TargetSpawnId, out Vector3 arrival),
                            label + " 의 대상 스폰이 없다: " + portal.TargetRegionId + "/" + portal.TargetSpawnId);

                        // 도착한 칸이 포털이면 넘어오자마자 되돌아간다.
                        Vector2Int arrivalCell = target.WorldToCell(arrival);
                        Assert.IsFalse(
                            target.TryGetPortalAt(arrivalCell, out _),
                            label + " 의 도착 칸에 포털이 있다: " + portal.TargetRegionId + " " + arrivalCell);
                    }
                }

                Assert.Greater(portalCount, 0, "포털을 하나도 찾지 못했다");
            }
            finally
            {
                DestroyRegions(regions);
            }
        }

        [Test]
        public void EveryRegion_DefaultSpawnIsWalkable()
        {
            WorldDefinition world = LoadWorld();
            var regions = new Dictionary<string, Region>();
            try
            {
                InstantiateRegions(world, regions);
                foreach (KeyValuePair<string, Region> pair in regions)
                {
                    Region region = pair.Value;
                    Assert.IsTrue(
                        region.TryGetDefaultSpawnPosition(out Vector3 position),
                        pair.Key + " 에 기본 스폰 지점이 없다");
                    Vector2Int cell = region.WorldToCell(position);
                    Assert.IsTrue(
                        region.WalkGrid.IsWalkable(cell),
                        pair.Key + " 의 기본 스폰 칸을 걸을 수 없다: " + cell);
                }
            }
            finally
            {
                DestroyRegions(regions);
            }
        }

        [Test]
        public void EveryRegion_SpawnsAndPortalsAreReachableFromDefaultSpawn()
        {
            WorldDefinition world = LoadWorld();
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            var regions = new Dictionary<string, Region>();
            try
            {
                InstantiateRegions(world, regions);
                foreach (KeyValuePair<string, Region> pair in regions)
                {
                    Region region = pair.Value;
                    Assert.IsTrue(
                        region.TryGetDefaultSpawnPosition(out Vector3 defaultPosition),
                        pair.Key + " 에 기본 스폰 지점이 없다");
                    Vector2Int start = region.WorldToCell(defaultPosition);

                    foreach (SpawnPoint spawn in region.GetComponentsInChildren<SpawnPoint>(true))
                    {
                        string label = pair.Key + "/" + spawn.name;
                        Assert.IsTrue(
                            region.TryGetSpawnPosition(spawn.Id, out _),
                            label + " 이 Region 의 스폰 목록에 없다");
                        Vector2Int cell = region.WorldToCell(spawn.transform.position);
                        Assert.IsTrue(
                            pathfinder.TryFindPath(region.WalkGrid, start, cell, path),
                            label + " 까지 기본 스폰 " + start + " 에서 갈 수 없다: " + cell);
                    }

                    foreach (RegionPortal portal in region.GetComponentsInChildren<RegionPortal>(true))
                    {
                        string label = pair.Key + "/" + portal.name;
                        Vector2Int cell = region.WorldToCell(portal.transform.position);
                        if (!region.WalkGrid.IsWalkable(cell))
                        {
                            // 닫힌 문은 프리팹에서 막힌 칸이다. 열렸을 때 닿을 수 있도록 그 옆 칸까지는 길이 있어야 한다.
                            Assert.IsTrue(
                                HasReachableNeighbour(pathfinder, region.WalkGrid, start, cell, path),
                                label + " 의 옆 칸까지 기본 스폰 " + start + " 에서 갈 수 없다: " + cell);
                            continue;
                        }

                        Assert.IsTrue(
                            pathfinder.TryFindPath(region.WalkGrid, start, cell, path),
                            label + " 까지 기본 스폰 " + start + " 에서 갈 수 없다: " + cell);
                    }
                }
            }
            finally
            {
                DestroyRegions(regions);
            }
        }

        [Test]
        public void Home_IsIndoorWithOneBedNextToWakeSpawn()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsNotNull(world);
            Assert.IsTrue(world.TryGetRegion("Home", out RegionDefinition home));
            Assert.IsTrue(home.IsIndoor);
            Region region = Object.Instantiate(home.Prefab);
            try
            {
                Bed[] beds = region.GetComponentsInChildren<Bed>(true);
                Assert.AreEqual(1, beds.Length);
                Vector2Int bedCell = region.WorldToCell(beds[0].transform.position);
                Assert.IsFalse(region.WalkGrid.IsWalkable(bedCell));
                Assert.IsTrue(region.TryGetInteractableAt(bedCell, out Interactable found));
                Assert.AreSame(beds[0], found);
                Assert.IsTrue(region.TryGetSpawnPosition(world.WakeSpawnId, out Vector3 wake));
                Vector2Int wakeCell = region.WorldToCell(wake);
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(wakeCell.x - bedCell.x), Mathf.Abs(wakeCell.y - bedCell.y)), 1);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Home_BedNeighbours_AreNotPortals()
        {
            WorldDefinition world = LoadWorld();
            Region region = InstantiateRegion(world, HomeId);
            try
            {
                Bed[] beds = region.GetComponentsInChildren<Bed>(true);
                Assert.Greater(beds.Length, 0, "Home 에 침대가 없다");
                foreach (Bed bed in beds)
                {
                    // 침대를 탭하면 고양이는 침대 옆의 걸을 수 있는 칸에 선다. 그 칸이 포털이면 잠들기 전에 지역이 바뀐다.
                    Vector2Int bedCell = region.WorldToCell(bed.transform.position);
                    int walkableNeighbours = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var neighbour = new Vector2Int(bedCell.x + dx, bedCell.y + dy);
                            if (neighbour == bedCell || !region.WalkGrid.IsWalkable(neighbour))
                            {
                                continue;
                            }

                            walkableNeighbours++;
                            Assert.IsFalse(
                                region.TryGetPortalAt(neighbour, out _),
                                "침대 옆 칸에 포털이 있다: " + neighbour);
                        }
                    }

                    Assert.Greater(walkableNeighbours, 0, "침대 옆에 설 수 있는 칸이 없다: " + bedCell);
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void FarmAndHome_AreConnectedByDoors()
        {
            // 칸 좌표는 빌더의 지도(PlaceholderRegions)에서 왼쪽 아래를 (0, 0) 으로 센 값이다.
            var farmDoorCell = new Vector2Int(22, 3);
            var farmOutsideCell = new Vector2Int(22, 2);
            var homeDoorCell = new Vector2Int(4, 0);

            WorldDefinition world = LoadWorld();
            var regions = new Dictionary<string, Region>();
            try
            {
                regions.Add(FarmId, InstantiateRegion(world, FarmId));
                regions.Add(HomeId, InstantiateRegion(world, HomeId));
                Region farm = regions[FarmId];
                Region home = regions[HomeId];

                Assert.IsTrue(farm.TryGetPortalAt(farmDoorCell, out RegionPortal farmDoor), "Farm 의 집 문 칸에 포털이 없다");
                Assert.AreEqual(HomeId, farmDoor.TargetRegionId);
                Assert.AreEqual(FromFarmSpawnId, farmDoor.TargetSpawnId);

                Assert.IsTrue(home.TryGetPortalAt(homeDoorCell, out RegionPortal homeDoor), "Home 의 문 칸에 포털이 없다");
                Assert.AreEqual(FarmId, homeDoor.TargetRegionId);
                Assert.AreEqual(FromHomeSpawnId, homeDoor.TargetSpawnId);

                Assert.IsTrue(
                    farm.TryGetSpawnPosition(FromHomeSpawnId, out Vector3 outside),
                    "Farm 에 스폰 지점이 없다: " + FromHomeSpawnId);
                Assert.AreEqual(farmOutsideCell, farm.WorldToCell(outside));
            }
            finally
            {
                DestroyRegions(regions);
            }
        }

        [TestCase(VillageId)]
        [TestCase(FarmId)]
        [TestCase(RanchId)]
        public void OutdoorRegion_IsLargerThanOneScreenBothWays_SoTheCameraFollows(string regionId)
        {
            // 지도가 화면보다 크지 않으면 카메라가 가운데에 멈춰 고양이만 움직인다 (M10b S4g, 사용자 결정 B).
            // 화면은 가장 긴 가로 화면(iPhone 19.5:9)으로 잰다. 세로 화면은 가로가 더 좁으니 함께 지켜진다.
            float screenHeight = PlaceholderScenes.CameraOrthographicSize * 2f;
            float screenWidth = screenHeight * WidestScreenAspect;

            WorldDefinition world = LoadWorld();
            Region region = Object.Instantiate(RequireRegion(world, regionId).Prefab);
            try
            {
                Assert.Greater(region.WalkGrid.Width, screenWidth, regionId + " 의 가로가 한 화면보다 넓지 않다");
                Assert.Greater(region.WalkGrid.Height, screenHeight, regionId + " 의 세로가 한 화면보다 높지 않다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void OnlyHome_IsIndoor()
        {
            WorldDefinition world = LoadWorld();

            Assert.IsFalse(RequireRegion(world, VillageId).IsIndoor, "Village 는 바깥 지역이다");
            Assert.IsFalse(RequireRegion(world, FarmId).IsIndoor, "Farm 은 바깥 지역이다");
            Assert.IsTrue(RequireRegion(world, HomeId).IsIndoor, "Home 은 실내 지역이다");
            Assert.IsFalse(RequireRegion(world, RanchId).IsIndoor, "Ranch 는 바깥 지역이다");
        }

        private static WorldDefinition LoadWorld()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsNotNull(world, "에셋이 없다: " + WorldAssetPath);
            return world;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsNotNull(definition.Prefab, "지역의 프리팹이 비어 있다: " + regionId);
            Assert.AreEqual(regionId, definition.Prefab.Id, "지역 정의와 프리팹의 id 가 다르다");
            return definition;
        }

        private static Region InstantiateRegion(WorldDefinition world, string regionId)
        {
            return Object.Instantiate(RequireRegion(world, regionId).Prefab);
        }

        // WorldDefinition 은 지역을 id 로만 내준다. 지역이 늘면 여기서 실패하므로 아래 목록을 함께 고친다.
        private static void InstantiateRegions(WorldDefinition world, Dictionary<string, Region> regions)
        {
            Assert.AreEqual(RegionCount, world.RegionCount, "월드의 지역 수가 이 테스트가 아는 목록과 다르다");
            regions.Add(VillageId, InstantiateRegion(world, VillageId));
            regions.Add(FarmId, InstantiateRegion(world, FarmId));
            regions.Add(HomeId, InstantiateRegion(world, HomeId));
            regions.Add(RanchId, InstantiateRegion(world, RanchId));
        }

        // 그 칸의 이웃 여덟 칸 가운데 기본 스폰에서 걸어갈 수 있는 칸이 하나라도 있으면 true.
        private static bool HasReachableNeighbour(
            GridPathfinder pathfinder, WalkGrid grid, Vector2Int start, Vector2Int cell, List<Vector2Int> path)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var neighbour = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (neighbour == cell)
                    {
                        continue;
                    }

                    if (pathfinder.TryFindPath(grid, start, neighbour, path))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void DestroyRegions(Dictionary<string, Region> regions)
        {
            foreach (Region region in regions.Values)
            {
                Object.DestroyImmediate(region.gameObject);
            }

            regions.Clear();
        }
    }
}
