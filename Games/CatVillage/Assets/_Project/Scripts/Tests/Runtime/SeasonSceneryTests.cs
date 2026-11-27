using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 계절에 맞춰 바깥 지역의 풀과 나무 타일만 바뀌는지 Game 씬에서 확인한다: 봄은 프리팹 그대로이고, 지역에 들어올 때와
    /// 날짜가 바뀔 때 그 계절의 타일이 되고, 실내는 건드리지 않고, 걸을 수 있는 칸과 밭의 그림은 그대로다. 전부 [정지] 다.
    /// </summary>
    public sealed class SeasonSceneryTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromHomeSpawnId = "FromHome";

        private const string CatnipCropId = "Catnip";

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다. 계절의 타일은 봄의 이름 뒤에 계절이 붙는다.
        private const string GrassTileName = "TILE_Grass";
        private const string TreeTileName = "TILE_Tree";
        private const string SummerSuffix = "Summer";
        private const string AutumnSuffix = "Autumn";
        private const string WinterSuffix = "Winter";
        private const string PathTileName = "TILE_Path";
        private const string SoilTileName = "TILE_Soil";
        private const string WallTileName = "TILE_Wall";
        private const string FloorTileName = "TILE_Floor";
        private const string WateredTileName = "TILE_SoilWatered";
        private const string CatnipSeedTileName = "TILE_CropCatnip_Seed";

        private const int FirstDay = 1;
        private const int LastSpringDay = 28;
        private const int SixthWinterDay = 90;
        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 저장의 물 표시.
        private const int Watered = 1;

        // Village 와 Farm 의 풀 (G) 과 구석의 나무 (T). 두 지역에서 같은 칸이다. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _grass = new Vector2Int(1, 1);
        private readonly Vector2Int _tree = new Vector2Int(0, 0);

        // Village 의 길, 맨흙, 집의 벽, 스폰 Start.
        private readonly Vector2Int _path = new Vector2Int(1, 7);
        private readonly Vector2Int _soil = new Vector2Int(9, 3);
        private readonly Vector2Int _wall = new Vector2Int(3, 10);
        private readonly Vector2Int _start = new Vector2Int(5, 3);

        // Home 의 바닥과 침대 옆.
        private readonly Vector2Int _floor = new Vector2Int(2, 2);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator NewGame_Village_ShowsSpringGrassAndTrees()
        {
            yield return LoadGameFrozen();

            AssertSeasonTiles(string.Empty, "새 게임");
        }

        [UnityTest]
        public IEnumerator SetTime_EachSeason_SwapsOnlyGrassAndTreeTiles()
        {
            yield return LoadGameFrozen();

            Cycle.SetTime(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
            AssertSeasonTiles(SummerSuffix, "봄에서 여름");

            // 길, 맨흙, 집은 사철 같다. 벽 아래의 바닥은 풀이라 함께 바뀐다.
            Assert.AreEqual(PathTileName, TerrainTileNameAt(GroundLayerName, _path), "길");
            Assert.AreEqual(SoilTileName, TerrainTileNameAt(GroundLayerName, _soil), "맨흙");
            Assert.AreEqual(WallTileName, TerrainTileNameAt(ObstaclesLayerName, _wall), "벽");
            Assert.AreEqual(GrassTileName + SummerSuffix, TerrainTileNameAt(GroundLayerName, _wall), "벽 아래의 바닥");

            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            AssertSeasonTiles(AutumnSuffix, "여름에서 가을");

            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);
            AssertSeasonTiles(WinterSuffix, "가을에서 겨울");

            Cycle.SetTime(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);
            AssertSeasonTiles(string.Empty, "겨울에서 봄");

            // 어느 계절에서 어느 계절로도 바뀐다 (언제나 봄에서 바꾸는 것이 아니다).
            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);
            AssertSeasonTiles(WinterSuffix, "봄에서 겨울");
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedInWinter_ShowsWinterTiles()
        {
            yield return LoadVillageOnDay(SixthWinterDay);

            AssertSeasonTiles(WinterSuffix, "겨울의 저장을 불러온 직후");
        }

        [UnityTest]
        public IEnumerator WarpTo_OtherOutdoorRegion_AppliesSeasonToNewInstance()
        {
            yield return LoadVillageOnDay(PlayModeTestHelpers.FirstAutumnDay);

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            AssertSeasonTiles(AutumnSuffix, "새로 뜬 Farm");

            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");
            yield return null;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(GrassTileName + AutumnSuffix, TerrainTileNameAt(GroundLayerName, _grass), "다시 뜬 Village 의 풀");
        }

        [UnityTest]
        public IEnumerator EnterHome_AnySeason_LeavesIndoorTilesAsBuilt()
        {
            yield return LoadGameOnDay(
                true, PlayModeTestHelpers.FirstWinterDay, MidMorningMinute, HomeRegionId, _bedSide, null, null, null);
            Assert.AreEqual(FloorTileName, TerrainTileNameAt(GroundLayerName, _floor), "겨울의 집 바닥");

            // 집 안에서 계절이 바뀐다.
            Cycle.SetTime(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);
            Assert.AreEqual(FloorTileName, TerrainTileNameAt(GroundLayerName, _floor), "계절이 바뀐 뒤의 집 바닥");

            // 나가면 그날의 계절이다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;
            Assert.AreEqual(GrassTileName, TerrainTileNameAt(GroundLayerName, _grass), "봄에 나온 Farm 의 풀");
        }

        [UnityTest]
        public IEnumerator SeasonSwap_Village_KeepsWalkGridAndFarmLayers()
        {
            string farm = PlayModeTestHelpers.FarmJson(
                0, PlayModeTestHelpers.PlotJson(VillageRegionId, _soil.x, _soil.y, CatnipCropId, 0, Watered));
            yield return LoadGameOnDay(true, FirstDay, MidMorningMinute, VillageRegionId, _start, farm, null, null);

            // 캐시된 격자를 거치지 않고 타일맵에서 직접 적는다: 칸마다 바닥 타일과 장애물 타일이 있는가.
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            var hadGround = new bool[grid.Width * grid.Height];
            var hadObstacle = new bool[grid.Width * grid.Height];
            for (int i = 0; i < hadGround.Length; i++)
            {
                Vector2Int cell = CellOf(grid, i);
                hadGround[i] = TerrainTileNameAt(GroundLayerName, cell) != null;
                hadObstacle[i] = TerrainTileNameAt(ObstaclesLayerName, cell) != null;
            }

            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _soil), "전제: 밭의 흙 그림");
            Assert.AreEqual(CatnipSeedTileName, FarmTileNameAt(FarmCropsLayerName, _soil), "전제: 밭의 작물 그림");

            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);

            Assert.AreEqual(GrassTileName + WinterSuffix, TerrainTileNameAt(GroundLayerName, _grass), "전제: 타일이 바뀌었다");
            for (int i = 0; i < hadGround.Length; i++)
            {
                Vector2Int cell = CellOf(grid, i);
                bool hasGround = TerrainTileNameAt(GroundLayerName, cell) != null;
                bool hasObstacle = TerrainTileNameAt(ObstaclesLayerName, cell) != null;
                Assert.AreEqual(hadGround[i], hasGround, "바닥 타일이 생기거나 사라졌다: " + cell);
                Assert.AreEqual(hadObstacle[i], hasObstacle, "장애물 타일이 생기거나 사라졌다: " + cell);

                // 캐시된 격자가 바뀐 타일맵과 여전히 맞는다.
                Assert.AreEqual(hasGround && !hasObstacle, grid.IsWalkable(cell), "걸을 수 있는 칸이 타일맵과 다르다: " + cell);
            }

            Assert.IsTrue(grid.IsWalkable(_grass), "풀을 걸을 수 없게 됐다");
            Assert.IsFalse(grid.IsWalkable(_tree), "나무를 걸을 수 있게 됐다");
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _soil), "밭의 흙 그림이 바뀌었다");
            Assert.AreEqual(CatnipSeedTileName, FarmTileNameAt(FarmCropsLayerName, _soil), "밭의 작물 그림이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeasonOutdoors_SwapsTilesInPlace()
        {
            yield return LoadVillageOnDay(LastSpringDay);
            Region regionBefore = World.CurrentRegion;
            Assert.AreEqual(GrassTileName, TerrainTileNameAt(GroundLayerName, _grass), "전제: 봄의 풀");

            // 침대가 아닌 곳의 잠 요청은 테스트만의 길이다. Village 에 그대로 있다.
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "잠든 자리의 지역이 아니다");
            Assert.IsTrue(regionBefore == World.CurrentRegion, "지역을 다시 띄웠다");
            Assert.AreEqual(GrassTileName + SummerSuffix, TerrainTileNameAt(GroundLayerName, _grass), "그 자리에서 여름의 풀로 바뀌지 않았다");
            yield return DismissSummary();
        }

        // [정지] 로, 그날 10:00 의 Village 의 Start 에서 시작한다. 밭과 가방은 새 게임의 것이다.
        private IEnumerator LoadVillageOnDay(int day)
        {
            yield return LoadGameOnDay(true, day, MidMorningMinute, VillageRegionId, _start, null, null, null);
        }

        // 지금 지역의 풀 (G), 나무 (T), 나무 아래의 바닥이 그 계절의 타일이다. suffix 가 비어 있으면 봄이다.
        private void AssertSeasonTiles(string suffix, string step)
        {
            Assert.AreEqual(GrassTileName + suffix, TerrainTileNameAt(GroundLayerName, _grass), step + ": 풀");
            Assert.AreEqual(GrassTileName + suffix, TerrainTileNameAt(GroundLayerName, _tree), step + ": 나무 아래의 바닥");
            Assert.AreEqual(TreeTileName + suffix, TerrainTileNameAt(ObstaclesLayerName, _tree), step + ": 나무");
        }

        // 격자의 범위를 왼쪽 아래부터 줄마다 센 index 번째 칸.
        private static Vector2Int CellOf(WalkGrid grid, int index)
        {
            return new Vector2Int(grid.Origin.x + index % grid.Width, grid.Origin.y + index / grid.Width);
        }
    }
}
