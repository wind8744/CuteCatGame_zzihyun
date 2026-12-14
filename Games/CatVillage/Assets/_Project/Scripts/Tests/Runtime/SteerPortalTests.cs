using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 포털을 조종으로 지난다 (M10d S1): 모든 지역의 모든 포털에 대해, 포털 칸 바로 안쪽 칸에서 스틱을 포털 쪽으로 밀면 그 포털의 지역으로 넘어간다.
    /// 포털은 지역마다 다 보므로 문 하나를 양쪽(가는 쪽, 돌아오는 쪽)으로 지난다. 닫힌 문(막힌 칸)은 이 인스턴스에서 열고 지난다.
    /// 넘어간 뒤 민 쪽이 열려 있으면 스틱을 민 채로 새 지역에서 이어 걷는다.
    /// </summary>
    public sealed class SteerPortalTests : SteerTestBase
    {
        // 넘어간 뒤 이어 걷는지 지켜보는 실제 시간 (초).
        private const float KeepWalkingSeconds = 0.3f;

        // 다음 포털을 시작하기 전에 스틱을 놓고 넘기는 프레임.
        private const int ReleaseFrames = 3;

        [UnityTest]
        public IEnumerator EveryPortal_SteeredInto_CrossesToTargetRegionAndKeepsWalking()
        {
            yield return LoadGame();
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            int crossed = 0;
            for (int r = 0; r < world.RegionCount; r++)
            {
                RegionDefinition definition = world.GetRegion(r);
                RegionPortal[] portals = definition.Prefab.GetComponentsInChildren<RegionPortal>(true);
                for (int p = 0; p < portals.Length; p++)
                {
                    yield return CrossPortal(definition, p);
                    crossed++;
                }
            }

            Assert.Greater(crossed, 0, "지난 포털이 없다");
        }

        // 그 지역의 p 번째 포털을 조종으로 지난다.
        private IEnumerator CrossPortal(RegionDefinition definition, int portalIndex)
        {
            SpawnPoint[] spawns = definition.Prefab.GetComponentsInChildren<SpawnPoint>(true);
            Assert.Greater(spawns.Length, 0, definition.Id + " 에 스폰이 없다");
            Assert.IsTrue(World.WarpTo(definition.Id, spawns[0].Id), definition.Id + " 로 옮기지 못했다");
            yield return null;

            Region region = World.CurrentRegion;
            RegionPortal portal = region.GetComponentsInChildren<RegionPortal>(true)[portalIndex];
            string label = definition.Id + "/" + portal.name + " → " + portal.TargetRegionId;
            Vector2Int portalCell = region.WorldToCell(portal.transform.position);
            if (!region.WalkGrid.IsWalkable(portalCell))
            {
                Assert.IsTrue(region.OpenPortalTo(portal.TargetRegionId), label + ": 닫힌 문을 열지 못했다");
            }

            Assert.IsTrue(TryFindApproach(region, portalCell, out Vector2Int inside), label + ": 포털 칸의 안쪽 칸이 없다");
            Vector2Int direction = portalCell - inside;
            StandAt(inside);
            ReleaseStick();
            yield return null;
            yield return null;

            HoldStick(direction);
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion != null && World.CurrentRegion.Id == portal.TargetRegionId && !World.IsTransitioning,
                label + ": 스틱을 민 채로 포털을 지나 전환이 끝남");

            Region arrived = World.CurrentRegion;
            Vector2Int arrivalCell = PlayerCell;
            Assert.IsTrue(arrived.WalkGrid.IsWalkable(arrivalCell), label + ": 도착한 칸을 걸을 수 없다");
            Assert.IsFalse(arrived.TryGetPortalAt(arrivalCell, out _), label + ": 도착한 칸이 포털이다 (되돌아 들어간다)");

            if (IsOpenRun(arrivalCell, direction, 1))
            {
                Vector2 arrivedAt = BodyPosition;
                yield return PlayModeTestHelpers.WaitForRealSeconds(KeepWalkingSeconds);
                Assert.Greater(
                    Vector2.Dot(BodyPosition - arrivedAt, direction), WalkedCells * 0.5f,
                    label + ": 넘어간 뒤 민 채인 스틱으로 이어 걷지 않았다");
            }

            ReleaseStick();
            for (int i = 0; i < ReleaseFrames; i++)
            {
                yield return null;
            }
        }

        // 포털 칸의 가로·세로 이웃 가운데 걸을 수 있고 포털이 아닌 칸.
        private static bool TryFindApproach(Region region, Vector2Int portalCell, out Vector2Int inside)
        {
            Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = 0; i < sides.Length; i++)
            {
                Vector2Int cell = portalCell + sides[i];
                if (region.WalkGrid.IsWalkable(cell) && !region.TryGetPortalAt(cell, out _))
                {
                    inside = cell;
                    return true;
                }
            }

            inside = default;
            return false;
        }
    }
}
