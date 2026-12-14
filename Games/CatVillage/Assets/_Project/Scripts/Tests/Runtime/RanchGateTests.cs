using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 농장의 막힌 길과 목장 지역을 Game 씬에서 확인한다: 의뢰를 완수하기 전에는 문이 닫혀 있어 목장에 걸어서 들어갈 수 없고,
    /// 완수한 뒤에는 농장이 뜰 때마다 그 인스턴스의 문이 열린다. 목장은 바깥 지역이라 계절의 색과 날씨가 그대로 적용된다.
    /// 걸어가는 테스트만 [8배속] 이고 나머지는 [정지] 다.
    /// </summary>
    public sealed class RanchGateTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FromVillageSpawnId = "FromVillage";
        private const string GateClosedTileName = "TILE_GateClosed";
        private const string PortalTileName = "TILE_Portal";
        private const string GrassTileName = "TILE_Grass";

        // Foraging 아래의 채집물 그림의 수.
        private const int SpotRendererCount = 4;

        private const int FirstDay = 1;

        // 닫힌 문 쪽으로 스틱을 민 채 지켜보는 실제 시간 (초).
        private const float GateWatchSeconds = 0.3f;

        // Farm 의 큰길 동쪽 끝이 목장으로 가는 문이고, 그 앞이 목장에서 돌아오는 자리다. 큰길 끝 너머의 (25, 8) 에서 걷기 시작한다.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _gate = new Vector2Int(29, 8);
        private readonly Vector2Int _besideGate = new Vector2Int(28, 8);
        private readonly Vector2Int _farmRoad = new Vector2Int(25, 8);

        // Ranch 의 포털과 그 옆의 스폰 FromFarm, 길 위의 칸 둘, 길 밖의 풀 한 칸.
        private readonly Vector2Int _ranchPortal = new Vector2Int(0, 7);
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _ranchRoadNear = new Vector2Int(3, 7);
        private readonly Vector2Int _ranchRoadFar = new Vector2Int(5, 7);
        private readonly Vector2Int _ranchGrass = new Vector2Int(2, 9);

        [UnityTest]
        public IEnumerator NewGame_FarmGate_IsBlockedAndShowsClosedTile()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            Assert.IsFalse(Ranch.IsOpen, "새 게임인데 축사가 열려 있다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "닫힌 문의 칸을 걸을 수 있다");
            Assert.AreEqual(GateClosedTileName, TerrainTileNameAt(ObstaclesLayerName, _gate), "닫힌 문의 장애물 타일");
        }

        [UnityTest]
        public IEnumerator SteerIntoGate_WhenLocked_StaysInFarm()
        {
            yield return LoadWild(false, FarmRegionId, _farmRoad, FirstDay, SeededMinute, null);
            Time.timeScale = FastTimeScale;
            Assert.IsFalse(Ranch.IsOpen, "전제: 의뢰를 완수하지 않았다");

            // 문 앞까지 걸어가 닫힌 문 쪽으로 스틱을 민 채 둔다 (M10d S4a: 탭 길은 "문을 탭하면 문 앞까지 걷는다" 였다).
            yield return WalkToCell(_besideGate);
            HoldStick(_gate - _besideGate);
            yield return PlayModeTestHelpers.WaitForRealSeconds(GateWatchSeconds);
            ReleaseStick();
            yield return null;

            Assert.AreEqual(_besideGate, PlayerCell, "닫힌 문을 밀고 지나갔다");
            Assert.IsFalse(World.IsTransitioning, "닫힌 문 앞에서 지역 전환이 시작됐다");
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
        }

        [UnityTest]
        public IEnumerator CompletedQuest_EnterFarm_GateIsOpenAndShowsPortalTile()
        {
            yield return LoadFarmCompleted(true, _farmRoad);

            Assert.IsTrue(Ranch.IsOpen, "의뢰를 완수한 저장인데 축사가 열리지 않았다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "열린 문의 칸을 걸을 수 없다");
            Assert.IsNull(TerrainTileNameAt(ObstaclesLayerName, _gate), "열린 문에 장애물 타일이 남아 있다");
            Assert.AreEqual(PortalTileName, TerrainTileNameAt(GroundLayerName, _gate), "열린 문의 바닥 타일");
        }

        [UnityTest]
        public IEnumerator WalkThroughGate_WhenOpen_EntersRanchAtFromFarm()
        {
            yield return LoadFarmCompleted(false, _farmRoad);
            Time.timeScale = FastTimeScale;

            yield return WalkToCell(_gate);
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.RanchRegionId && !World.IsTransitioning,
                "Ranch 로 넘어가 전환이 끝남");

            Assert.AreEqual(_ranchSpawn, PlayerCell, "목장에 들어선 칸");
        }

        [UnityTest]
        public IEnumerator WalkIntoRanchPortal_ReturnsToFarmNextToOpenGate()
        {
            yield return LoadRanch(false, _ranchRoadNear, FirstDay, null, null);
            Time.timeScale = FastTimeScale;

            yield return WalkToCell(_ranchPortal);
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == FarmRegionId && !World.IsTransitioning, "Farm 으로 넘어가 전환이 끝남");

            // 새로 뜬 Farm 인스턴스는 닫힌 프리팹에서 왔다. 들어서자마자 다시 열려 있어야 한다.
            Assert.AreEqual(_besideGate, PlayerCell, "목장에서 돌아온 칸");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "새 Farm 인스턴스의 문이 닫혀 있다");
        }

        [UnityTest]
        public IEnumerator CompleteInVillage_ThenEnterFarm_GateIsOpen()
        {
            // 아이템은 다 냈고 재화만 남았다. 필요한 재화를 전부 갖고 있어 한 번에 나간다.
            yield return LoadQuest(
                true,
                null,
                PlayModeTestHelpers.QuestCoins,
                PlayModeTestHelpers.QuestJson(
                    PlayModeTestHelpers.QuestCatnip,
                    PlayModeTestHelpers.QuestCarrot,
                    PlayModeTestHelpers.QuestMinnow,
                    PlayModeTestHelpers.QuestClover,
                    0,
                    0));
            Assert.IsFalse(Ranch.IsOpen, "전제: 아직 완수 전이다");

            Assert.IsTrue(Quests.Deliver(), "남은 재화를 내지 못했다");
            Assert.IsTrue(Quests.IsComplete, "다 찼는데 완수되지 않았다");
            Assert.IsTrue(Ranch.IsOpen, "완수했는데 축사가 열리지 않았다");

            // 완수는 Village 에서 일어난다. Farm 은 그 뒤에 뜨고, 뜰 때 문이 열린다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "완수한 뒤에 들어선 Farm 의 문이 닫혀 있다");
        }

        [UnityTest]
        public IEnumerator Load_SavedInRanch_ContinuesThereWithoutResidentsOrForage()
        {
            yield return LoadRanch(true, _ranchRoadFar, FirstDay, null, null);

            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_ranchRoadFar, PlayerCell, "저장된 칸");

            // 주민은 전부 Village 의 것이고, 목장에는 채집 자리가 없다.
            Assert.IsFalse(IsResidentVisible(MochiId), "목장에 주민이 보인다: " + MochiId);
            Assert.IsFalse(IsResidentVisible(NabiId), "목장에 주민이 보인다: " + NabiId);
            Assert.IsFalse(IsResidentVisible(KkamiId), "목장에 주민이 보인다: " + KkamiId);
            for (int i = 0; i < SpotRendererCount; i++)
            {
                Assert.IsFalse(SpotRenderer(i).gameObject.activeInHierarchy, "목장에 채집물의 그림이 켜져 있다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Load_SavedOnGateCell_PlacesNextToGate()
        {
            // 지역 전환의 페이드 사이에 저장되면 고양이의 칸이 문 칸으로 적힌다. 불러올 때 문은 아직 닫힌 프리팹이다.
            yield return LoadFarmCompleted(true, _gate);

            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_besideGate, PlayerCell, "문 칸의 저장은 문 앞 칸에 놓인다");
            Assert.IsFalse(World.IsTransitioning, "불러오자마자 지역 전환이 시작됐다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "고양이를 놓은 뒤에 문이 열려 있어야 한다");

            // 한 프레임 뒤에도 그대로다.
            yield return null;
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.IsFalse(World.IsTransitioning, "불러온 뒤에 지역 전환이 시작됐다");
        }

        [UnityTest]
        public IEnumerator Ranch_InAutumn_GroundIsNotTheSpringTile()
        {
            yield return LoadRanch(true, _ranchSpawn, PlayModeTestHelpers.FirstAutumnDay, null, null);

            string autumnTile = TerrainTileNameAt(GroundLayerName, _ranchGrass);
            Assert.IsNotNull(autumnTile, "목장의 풀 칸에 바닥 타일이 없다");
            Assert.AreNotEqual(GrassTileName, autumnTile, "가을의 목장에 봄의 풀이 깔려 있다");

            Cycle.SetTime(FirstDay, SeededMinute);

            Assert.AreEqual(GrassTileName, TerrainTileNameAt(GroundLayerName, _ranchGrass), "봄의 목장의 풀");
        }

        [UnityTest]
        public IEnumerator Ranch_OnRainyDay_ShowsRainOverlay()
        {
            yield return LoadRanch(true, _ranchSpawn, PlayModeTestHelpers.FirstRainyDay, null, null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            // 바깥 지역이라 떨어지는 무늬가 켜진다.
            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "비 오는 날의 목장에 무늬가 보이지 않는다");
        }

        // 의뢰를 완수한 저장을 심고 Farm 의 그 칸에서 시작한다 (날 1 10:00, 진짜 시작 가방).
        private IEnumerator LoadFarmCompleted(bool isFrozen, Vector2Int catCell)
        {
            yield return LoadWild(
                isFrozen,
                FarmRegionId,
                catCell,
                FirstDay,
                SeededMinute,
                null,
                "quest",
                PlayModeTestHelpers.CompletedQuestJson(FirstDay));
        }
    }
}
