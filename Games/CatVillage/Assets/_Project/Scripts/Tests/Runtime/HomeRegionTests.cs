using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    public sealed class HomeRegionTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string UnknownRegionId = "Moon";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromHomeSpawnId = "FromHome";
        private const string BedSideSpawnId = "BedSide";
        private const string WorldSectionId = "world";

        [UnityTest]
        public IEnumerator FarmDoor_WalkOnto_EntersHomeAtEntry()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            RegionPortal door = FindPortalTo(HomeRegionId);

            yield return WalkToCell(World.CurrentRegion.WorldToCell(door.transform.position));

            // 걷기의 시작이나 끝이 아니라 결과(지역이 바뀌고 전환이 끝남)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == HomeRegionId && !World.IsTransitioning, "Home 으로 들어가 전환이 끝남");

            AssertAtSpawn(FromFarmSpawnId);
            StringAssert.Contains(
                "\"_regionId\":\"" + HomeRegionId + "\"", PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));
        }

        [UnityTest]
        public IEnumerator HomeExit_WalkOnto_ReturnsToFarmBelowDoor()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            RegionPortal exit = FindPortalTo(FarmRegionId);

            yield return WalkToCell(World.CurrentRegion.WorldToCell(exit.transform.position));
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == FarmRegionId && !World.IsTransitioning, "Farm 으로 나가 전환이 끝남");

            // 문 바로 아래 칸에 선다. 나오자마자 문을 다시 밟지 않는다.
            AssertAtSpawn(FromHomeSpawnId);
            Assert.AreEqual(new Vector2Int(22, 2), PlayerCell);
            Assert.IsFalse(World.CurrentRegion.TryGetPortalAt(PlayerCell, out RegionPortal _), "나온 자리에 포털이 있다");
        }

        [UnityTest]
        public IEnumerator Home_BedCell_IsNotWalkable()
        {
            yield return LoadGame();
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            Region home = World.CurrentRegion;
            Bed bed = home.GetComponentInChildren<Bed>();
            Assert.IsNotNull(bed, "Home 에 침대가 없다");

            Vector2Int bedCell = home.WorldToCell(bed.transform.position);

            Assert.IsFalse(home.WalkGrid.IsWalkable(bedCell), "침대 칸을 걸을 수 있다");
            Assert.IsTrue(home.TryGetInteractableAt(bedCell, out Interactable found), "침대 칸에서 상호작용 대상을 찾지 못했다");
            Assert.AreSame(bed, found);
        }

        [UnityTest]
        public IEnumerator WarpTo_UnknownRegion_LogsErrorAndReturnsFalse()
        {
            yield return LoadGame();
            Region before = World.CurrentRegion;

            LogAssert.Expect(LogType.Error, new Regex("월드에 없는 지역이다: " + UnknownRegionId));
            Assert.IsFalse(World.WarpTo(UnknownRegionId, StartSpawnId));

            Assert.AreSame(before, World.CurrentRegion, "실패한 호출이 지역을 바꿨다");
        }

        [UnityTest]
        public IEnumerator WarpTo_DuringTransition_LogsErrorAndReturnsFalse()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position), false);
            yield return PlayModeTestHelpers.WaitUntil(() => World.IsTransitioning, "지역 전환 시작");

            LogAssert.Expect(LogType.Error, new Regex("지역 전환 중에는 옮길 수 없다: " + HomeRegionId));
            Assert.IsFalse(World.WarpTo(HomeRegionId, BedSideSpawnId));

            // 끼어든 호출이 전환을 망가뜨리지 않는다.
            yield return PlayModeTestHelpers.WaitUntil(() => !World.IsTransitioning, "지역 전환이 끝남");
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            AssertAtSpawn(FromVillageSpawnId);
        }

        private void AssertAtSpawn(string spawnId)
        {
            Assert.IsTrue(
                World.CurrentRegion.TryGetSpawnPosition(spawnId, out Vector3 spawn),
                "지역 " + World.CurrentRegion.Id + " 에 스폰 지점이 없다: " + spawnId);
            Assert.AreEqual(World.CurrentRegion.WorldToCell(spawn), PlayerCell);
        }

        // 지금 지역에서 대상 지역으로 이어지는 포털을 고른다 (Farm 에는 포털이 둘이다).
        private RegionPortal FindPortalTo(string targetRegionId)
        {
            RegionPortal[] portals = World.CurrentRegion.GetComponentsInChildren<RegionPortal>();
            for (int i = 0; i < portals.Length; i++)
            {
                if (portals[i].TargetRegionId == targetRegionId)
                {
                    return portals[i];
                }
            }

            Assert.Fail("지역 " + World.CurrentRegion.Id + " 에 " + targetRegionId + " 로 가는 포털이 없다");
            return null;
        }
    }
}
