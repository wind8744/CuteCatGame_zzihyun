using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭의 둥근 테두리 (M10g S3, 설계 §2 의 4) 를 실제 게임 씬에서 본다: 보이는 테두리가 밭의 단계와 그 날의 계절을 따르는가.
    /// 켠 첫 순간 (저장한 단계와 계절), 넓힌 그 호출 안, 날짜가 계절을 넘는 순간, 마을에 다녀온 뒤, 넓어지지 않는 마을의 밭.
    /// 보이는 층은 열린 흙의 바깥 줄에만 그 계절의 조각을 두고, 갈린 흙의 덧그림보다 위·덮개와 작물과 고양이보다 아래다.
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class FarmSoilRimTests : SceneTestBase
    {
        private const string FarmRegionId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageRegionId = PlayModeTestHelpers.VillageRegionId;
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string GridPath = "Grid/";
        private const string RimLayerPrefix = "PaintedSoilRim";
        private const string MarksLayerName = "PaintedMarks";
        private const string CropsLayerName = "FarmCrops";
        private const string RimTilePrefix = "TILE_SoilRim";
        private const string TilledTileName = "TILE_SoilTilled";
        private const string WeedTilePrefix = "TILE_Weeds_";

        // 조각의 이름 (열린 흙인 이웃의 마스크, 세 자리): 바깥 모서리 넷과 변 넷. 북쪽이 y + 1 이다.
        private const string TopLeft = "028";
        private const string Top = "124";
        private const string TopRight = "112";
        private const string Left = "031";
        private const string Right = "241";
        private const string BottomLeft = "007";
        private const string Bottom = "199";
        private const string BottomRight = "193";

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int NothingHarvested = 0;
        private const int NoCoins = 0;

        // 계절의 첫날들 (한 계절은 28 일).
        private const int FirstSummerDay = 29;
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;

        // 단계마다 열린 흙: 농장은 6 × 3 → 10 × 3 → 10 × 4, 마을은 넓어지지 않는 4 × 2.
        private static readonly RectInt[] s_farmOpen = { new RectInt(5, 10, 6, 3), new RectInt(5, 10, 10, 3), new RectInt(5, 9, 10, 4) };
        private static readonly RectInt[] s_villageOpen = { new RectInt(16, 4, 4, 2) };

        // 밭 아래의 큰길 (표지판 아래). 처음의 밭의 왼쪽 위 모서리, 1 단계에 열리는 칸 가운데 처음의 밭에 붙은 칸.
        private readonly Vector2Int _belowSign = new Vector2Int(15, 8);
        private readonly Vector2Int _fieldCorner = new Vector2Int(5, 12);
        private readonly Vector2Int _lockedBesideField = new Vector2Int(11, 11);

        [UnityTest]
        public IEnumerator Rim_AtEachLevel_RingsTheOpenSoilInTheCallThatExpands()
        {
            yield return LoadFarm(BaseLevel, SeededDay);
            AssertFarmRim(BaseLevel, Season.Spring);

            // 넓힌 그 호출 안에서 둘레가 선다 (덮개가 걷히는 것과 같은 프레임).
            Assert.IsTrue(Farm.Expand());
            AssertFarmRim(FirstLevel, Season.Spring);

            Assert.IsTrue(Farm.Expand());
            AssertFarmRim(MaxLevel, Season.Spring);
        }

        [UnityTest]
        public IEnumerator Rim_OnRelaunch_IsTheSavedLevelAndSeasonAtOnce([Values(BaseLevel, FirstLevel, MaxLevel)] int level)
        {
            // 넓힌 밭을 가을에 저장한 것: 켠 그 자리에서 (한 프레임도 더 기다리지 않고) 그 단계의 둘레가 가을의 풀색이다.
            yield return LoadFarm(level, FirstAutumnDay);

            Assert.AreEqual(level, Farm.Level, "전제: 저장한 단계로 켜졌다");
            AssertFarmRim(level, Season.Autumn);
        }

        [UnityTest]
        public IEnumerator Rim_FollowsTheSeasonOfTheDay_OnTheLayersNotDrawnToo()
        {
            yield return LoadFarm(BaseLevel, FirstSummerDay);
            AssertFarmRim(BaseLevel, Season.Summer);

            // 날짜가 계절을 넘는 그 자리에서 바뀐다. 한 계절 안의 날에는 그대로다.
            Cycle.SetTime(FirstAutumnDay, SeededMinute);
            AssertFarmRim(BaseLevel, Season.Autumn);
            Cycle.SetTime(FirstAutumnDay + 1, SeededMinute);
            AssertFarmRim(BaseLevel, Season.Autumn);

            // 가을에 넓히면 새 둘레가 처음부터 가을이다 (보이지 않던 층도 계절을 따라와 있었다). 그 뒤의 계절도 따른다.
            Assert.IsTrue(Farm.Expand());
            AssertFarmRim(FirstLevel, Season.Autumn);
            Cycle.SetTime(FirstWinterDay, SeededMinute);
            AssertFarmRim(FirstLevel, Season.Winter);
            Assert.IsTrue(Farm.Expand());
            AssertFarmRim(MaxLevel, Season.Winter);
        }

        [UnityTest]
        public IEnumerator Rim_VillageField_IsItsOwnRing_AndTheFarmKeepsItsLevelOnTheWayBack()
        {
            yield return LoadFarm(FirstLevel, FirstWinterDay);
            AssertFarmRim(FirstLevel, Season.Winter);

            // 마을의 밭은 넓어지지 않는다: 농장의 단계가 몇이든 하나뿐인 둘레가 그 계절로 보인다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            yield return null;
            AssertRim(VillageRegionId, s_villageOpen, BaseLevel, Season.Winter);

            // 마을에 있는 동안 넓혀도 마을의 둘레는 그대로고, 돌아온 농장은 새로 뜬 지역인데도 그 단계다.
            Assert.IsTrue(Farm.Expand());
            AssertRim(VillageRegionId, s_villageOpen, BaseLevel, Season.Winter);
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            AssertFarmRim(MaxLevel, Season.Winter);
        }

        [UnityTest]
        public IEnumerator Rim_LiesOverTilledSoil_AndUnderCoversCropsAndTheCat()
        {
            // 처음의 밭의 모서리 칸을 갈아 둔 밭 (작물은 그 칸에 심겨 있다).
            string farm = PlayModeTestHelpers.FarmLevelJson(
                BaseLevel, NothingHarvested, PlayModeTestHelpers.PlotJson(FarmRegionId, _fieldCorner.x, _fieldCorner.y, "Catnip", 1, 0));
            yield return LoadGameOnDay(
                true, SeededDay, SeededMinute, FarmRegionId, _belowSign, farm,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), PlayModeTestHelpers.EconomyJson(NoCoins));

            Region region = World.CurrentRegion;
            TilemapRenderer rim = RimRenderer(region, BaseLevel);
            Assert.IsTrue(rim.enabled, "전제: 처음의 밭의 둘레가 보인다");
            var corner = new Vector3Int(_fieldCorner.x, _fieldCorner.y, 0);

            // 같은 칸에 갈린 흙의 덧그림과 테두리가 함께 있고 테두리가 위다: 갈린 흙도 둥글게 깎여 보인다.
            Tilemap marks = Layer(region, MarksLayerName);
            Assert.AreEqual(TilledTileName, marks.GetTile(corner).name, "전제: 모서리 칸이 갈려 있다");
            Assert.AreEqual(RimTilePrefix + Season.Spring + "_" + TopLeft, rim.GetComponent<Tilemap>().GetTile(corner).name);
            Assert.Greater(rim.sortingOrder, marks.GetComponent<TilemapRenderer>().sortingOrder, "갈린 흙의 덧그림이 테두리를 덮는다");

            // 작물, 잠긴 칸의 덮개, 고양이는 테두리의 위다.
            Tilemap crops = Layer(region, CropsLayerName);
            Assert.IsNotNull(crops.GetTile(corner), "전제: 모서리 칸에 작물이 있다");
            Assert.Less(rim.sortingOrder, crops.GetComponent<TilemapRenderer>().sortingOrder, "테두리가 작물을 덮는다");
            StringAssert.StartsWith(WeedTilePrefix, DecorTileNameAt(_lockedBesideField), "전제: 밭 옆의 잠긴 칸에 덮개가 있다");
            Assert.Less(rim.sortingOrder, Layer(region, DecorLayerName).GetComponent<TilemapRenderer>().sortingOrder, "테두리가 덮개를 덮는다");
            var cat = Player.GetComponentInChildren<SortingGroup>();
            Assert.IsNotNull(cat, "고양이의 정렬 묶음이 없다");
            Assert.AreEqual(rim.sortingLayerID, cat.sortingLayerID, "정렬 층이 다르면 순서가 뜻이 없다");
            Assert.Less(rim.sortingOrder, cat.sortingOrder, "테두리가 고양이를 덮는다");
        }

        // 그 단계의 밭을 그 날에 표지판 아래에서 [정지] 로 켠다. 가방은 시작 물품이다.
        private IEnumerator LoadFarm(int level, int day)
        {
            yield return LoadGameOnDay(
                true, day, SeededMinute, FarmRegionId, _belowSign,
                PlayModeTestHelpers.FarmLevelJson(level, NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(NoCoins));
        }

        private void AssertFarmRim(int level, Season season)
        {
            AssertRim(FarmRegionId, s_farmOpen, level, season);
        }

        // 지금 지역의 테두리: 그 단계의 층만 그리고, 층마다 (그리지 않는 층도) 제 단계에 열린 흙의 바깥 줄에 그 계절의 조각이 있다.
        private void AssertRim(string regionId, RectInt[] openByLevel, int level, Season season)
        {
            Region region = World.CurrentRegion;
            Assert.AreEqual(regionId, region.Id, "테두리를 볼 지역");
            for (int i = 0; i < openByLevel.Length; i++)
            {
                TilemapRenderer renderer = RimRenderer(region, i);
                string where = regionId + " " + i + " 단계의 층 (" + season + ", 밭 " + level + " 단계)";
                Assert.AreEqual(i == level, renderer.enabled, where + ": 그리는가");
                AssertRing(renderer.GetComponent<Tilemap>(), openByLevel[i], season, where);
            }

            Assert.IsNull(region.transform.Find(GridPath + RimLayerPrefix + openByLevel.Length), regionId + " 에 끝 단계 다음의 테두리 층이 있다");
        }

        // 그 층에 놓인 타일이 그 사각형의 바깥 줄의 조각 그대로인지: 바깥 줄의 칸마다 자리에 맞는 그 계절의 조각, 안쪽 칸과 사각형 밖에는 없다.
        private static void AssertRing(Tilemap layer, RectInt open, Season season, string where)
        {
            int expected = 0;
            foreach (Vector2Int cell in open.allPositionsWithin)
            {
                string piece = PieceAt(open, cell);
                TileBase tile = layer.GetTile(new Vector3Int(cell.x, cell.y, 0));
                if (piece == null)
                {
                    Assert.IsNull(tile, where + ": 안쪽 칸에 테두리가 있다 " + cell);
                    continue;
                }

                expected++;
                Assert.AreEqual(RimTilePrefix + season + "_" + piece, tile != null ? tile.name : null, where + ": 바깥 줄의 칸 " + cell);
            }

            int placed = 0;
            layer.CompressBounds();
            foreach (Vector3Int cell in layer.cellBounds.allPositionsWithin)
            {
                placed += layer.HasTile(cell) ? 1 : 0;
            }

            Assert.AreEqual(expected, placed, where + ": 열린 흙의 바깥 줄 밖에 테두리가 있다");
        }

        // 사각형 안의 칸에 얹는 조각. 안쪽 칸이면 null.
        private static string PieceAt(RectInt open, Vector2Int cell)
        {
            bool isLeft = cell.x == open.xMin;
            bool isRight = cell.x == open.xMax - 1;
            bool isBottom = cell.y == open.yMin;
            bool isTop = cell.y == open.yMax - 1;
            if (isTop)
            {
                return isLeft ? TopLeft : isRight ? TopRight : Top;
            }

            if (isBottom)
            {
                return isLeft ? BottomLeft : isRight ? BottomRight : Bottom;
            }

            return isLeft ? Left : isRight ? Right : null;
        }

        private static TilemapRenderer RimRenderer(Region region, int level)
        {
            return Layer(region, RimLayerPrefix + level).GetComponent<TilemapRenderer>();
        }

        private static Tilemap Layer(Region region, string name)
        {
            Transform layer = region.transform.Find(GridPath + name);
            Assert.IsNotNull(layer, region.name + " 에 층이 없다: " + name);
            return layer.GetComponent<Tilemap>();
        }
    }
}
