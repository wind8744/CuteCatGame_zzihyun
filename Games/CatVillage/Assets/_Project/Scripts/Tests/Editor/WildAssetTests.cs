using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 낚시와 채집의 에셋(물고기·채집물의 정의, 설정, 지역의 물 칸, 찌와 느낌표)이 제품 결정과 주사위의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class WildAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string SeasonSettingsAssetPath = DataFolder + "/SO_SeasonSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string WildAssetPrefix = DataFolder + "/SO_Wild_";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string BobberSpritePath = "Assets/_Project/Art/Sprites/Wilds/SPR_Fishing_Bobber.png";
        private const string AlertSpritePath = "Assets/_Project/Art/Sprites/Wilds/SPR_Fishing_Alert.png";
        private const string IconNamePrefix = "SPR_Icon_";

        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string GrassTileName = "TILE_Grass";
        private const string WaterTileName = "TILE_Water";

        private const string SeedField = "_seed";
        private const string ForageAppearPercentField = "_forageAppearPercent";
        private const string ForageItemsField = "_forageItems";
        private const string FishField = "_fish";
        private const string MinWaitSecondsField = "_minWaitSeconds";
        private const string RainWaitPercentField = "_rainWaitPercent";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string UnknownRegionId = "Moon";
        private const string AnyRegion = "";
        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";

        private const string MinnowId = "Minnow";
        private const string CarpId = "Carp";
        private const string CatfishId = "Catfish";
        private const string TroutId = "Trout";
        private const string SmeltId = "Smelt";
        private const string DandelionId = "Dandelion";
        private const string CloverId = "Clover";
        private const string BerryId = "Berry";
        private const string AcornId = "Acorn";
        private const string MushroomId = "Mushroom";
        private const string PineconeId = "Pinecone";

        // 표에서 "나지 않는다"를 적는 자리.
        private const string Nothing = null;

        // 제품 결정의 수치.
        private const int Seed = 612;
        private const int ForageAppearPercent = 60;
        private const float MinWaitSeconds = 4f;
        private const float MaxWaitSeconds = 10f;
        private const float BiteSeconds = 1.2f;
        private const int RainWaitPercent = 75;
        private const int CastRange = 2;
        private const int MinForageCellY = 2;

        private const int FishCount = 5;
        private const int ForageItemCount = 6;
        private const int WildItemCount = 11;
        private const int ForageSpotCount = 8;
        private const int MinKindsPerSeason = 2;
        private const int FishWeightCommon = 60;
        private const int FishWeightLocal = 40;
        private const int ForageWeight = 1;
        private const int WildMaxStack = 99;

        // 물 칸. 빌더의 지도에서 왼쪽 아래를 (0, 0) 으로 센 값이다 (M10b S4g):
        // Village 는 x 17..22, y 15..17 에 그 아래 줄 x 18..21, y 14 를 더한 연못, Farm 은 x 18..21, y 11..13.
        private const int VillageWaterCellCount = 22;
        private const int VillageWaterMinX = 17;
        private const int VillageWaterMaxX = 22;
        private const int VillageWaterMinY = 15;
        private const int VillageWaterMaxY = 17;
        private const int VillageWaterBottomMinX = 18;
        private const int VillageWaterBottomMaxX = 21;
        private const int VillageWaterBottomY = 14;
        private const int FarmWaterCellCount = 12;
        private const int FarmWaterMinX = 18;
        private const int FarmWaterMaxX = 21;
        private const int FarmWaterMinY = 11;
        private const int FarmWaterMaxY = 13;

        // 계절의 길이와 하루가 시작하는 분, 기존 테스트가 시계를 맞춰 두는 날과 분.
        private const int DaysPerSeason = 28;
        private const int WakeMinute = 360;
        private const int SeededDay = 1;
        private const int SeededMinute = 600;

        // 날 1, 분 600 의 기다림 (주사위 58). 비 오는 날은 3/4 이다.
        private const float SeededClearWaitSeconds = 7.515f;
        private const float SeededRainWaitSeconds = 5.636f;
        private const float WaitTolerance = 0.001f;

        private const float PixelsPerUnit = 16f;
        private const float SpriteSize = 16f;

        [Test]
        public void Settings_Numbers_MatchDecisions()
        {
            WildSettings settings = LoadSettings();

            Assert.AreEqual(MaxWaitSeconds, settings.MaxWaitSeconds, "가장 긴 기다림");
            Assert.AreEqual(BiteSeconds, settings.BiteSeconds, "입질의 길이");
            Assert.AreEqual(ForageSpotCount, settings.ForageSpotCount, "채집 자리의 수");

            var serialized = new SerializedObject(settings);
            Assert.AreEqual(FishCount, RequireProperty(serialized, FishField).arraySize, "물고기의 수");
            Assert.AreEqual(ForageItemCount, RequireProperty(serialized, ForageItemsField).arraySize, "채집물의 수");
            Assert.AreEqual(Seed, RequireProperty(serialized, SeedField).intValue, "씨앗");
            Assert.AreEqual(
                ForageAppearPercent, RequireProperty(serialized, ForageAppearPercentField).intValue, "채집물이 날 확률");
            Assert.AreEqual(MinWaitSeconds, RequireProperty(serialized, MinWaitSecondsField).floatValue, "가장 짧은 기다림");
            Assert.AreEqual(RainWaitPercent, RequireProperty(serialized, RainWaitPercentField).intValue, "비 오는 날의 기다림");
        }

        [Test]
        public void Fish_Table_MatchesDecisions()
        {
            // 이 순서가 주사위로 고르는 순서다. 계절은 봄, 여름, 가을, 겨울.
            string[] ids = { MinnowId, CarpId, CatfishId, TroutId, SmeltId };
            bool[][] inSeason =
            {
                new[] { true, true, true, false },
                new[] { true, false, true, false },
                new[] { false, true, false, false },
                new[] { false, false, true, true },
                new[] { false, false, false, true },
            };
            string[] regionIds = { AnyRegion, FarmId, VillageId, VillageId, AnyRegion };
            int[] weights = { FishWeightCommon, FishWeightLocal, FishWeightLocal, FishWeightLocal, FishWeightCommon };

            List<WildItemDefinition> fish = LoadWildList(FishField);

            Assert.AreEqual(FishCount, fish.Count);
            for (int i = 0; i < FishCount; i++)
            {
                AssertWild(fish[i], ids[i], inSeason[i], regionIds[i], weights[i]);
            }
        }

        [Test]
        public void Forage_Table_MatchesDecisions()
        {
            string[] ids = { DandelionId, CloverId, BerryId, AcornId, MushroomId, PineconeId };
            bool[][] inSeason =
            {
                new[] { true, false, false, false },
                new[] { true, true, false, false },
                new[] { false, true, false, false },
                new[] { false, false, true, false },
                new[] { false, false, true, true },
                new[] { false, false, false, true },
            };

            List<WildItemDefinition> forage = LoadWildList(ForageItemsField);

            // 채집물은 어디서나 나고 (자리가 지역을 정한다) 무게가 전부 같다.
            Assert.AreEqual(ForageItemCount, forage.Count);
            for (int i = 0; i < ForageItemCount; i++)
            {
                AssertWild(forage[i], ids[i], inSeason[i], AnyRegion, ForageWeight);
            }
        }

        [TestCase(Season.Spring, VillageId)]
        [TestCase(Season.Spring, FarmId)]
        [TestCase(Season.Summer, VillageId)]
        [TestCase(Season.Summer, FarmId)]
        [TestCase(Season.Autumn, VillageId)]
        [TestCase(Season.Autumn, FarmId)]
        [TestCase(Season.Winter, VillageId)]
        [TestCase(Season.Winter, FarmId)]
        public void Fish_EverySeasonAndPond_HasAtLeastOne(Season season, string regionId)
        {
            WildSettings settings = LoadSettings();
            int day = FirstDayOf(season);
            Assert.AreEqual(season, LoadSeasonSettings().GetSeason(day), "준비: 그 계절의 첫날");

            // 아무것도 안 잡히는 낚시는 없다.
            ItemDefinition fish = settings.PickFish(regionId, season, day, WakeMinute);

            Assert.IsTrue(fish != null, season + " 의 " + regionId + " 연못에서 잡히는 물고기가 없다");
        }

        [TestCase(Season.Spring)]
        [TestCase(Season.Summer)]
        [TestCase(Season.Autumn)]
        [TestCase(Season.Winter)]
        public void Fish_EverySeason_HasAtLeastTwoKinds(Season season)
        {
            Assert.GreaterOrEqual(CountInSeason(LoadWildList(FishField), season), MinKindsPerSeason, season + " 의 물고기");
        }

        [TestCase(Season.Spring)]
        [TestCase(Season.Summer)]
        [TestCase(Season.Autumn)]
        [TestCase(Season.Winter)]
        public void Forage_EverySeason_HasAtLeastTwoKinds(Season season)
        {
            Assert.GreaterOrEqual(
                CountInSeason(LoadWildList(ForageItemsField), season), MinKindsPerSeason, season + " 의 채집물");
        }

        [Test]
        public void ForageSpots_PreviousCells_MoveToTheSameNumberedSpot()
        {
            string[] regionIds = ExpectedSpotRegionIds();
            Vector2Int[] cells = ExpectedSpotCells();

            // 지도를 넓히기 전(M10b S4g)의 자리 여덟, 같은 순서. 옛 저장의 채집 기록이 이 칸에 있다.
            Vector2Int[] previous =
            {
                new Vector2Int(1, 11), new Vector2Int(10, 12), new Vector2Int(16, 6), new Vector2Int(22, 2),
                new Vector2Int(1, 10), new Vector2Int(11, 10), new Vector2Int(10, 4), new Vector2Int(18, 6),
            };

            WildSettings settings = LoadSettings();
            Assert.AreEqual(ForageSpotCount, previous.Length, "전제: 옛 자리의 수");
            for (int i = 0; i < ForageSpotCount; i++)
            {
                string label = "자리 " + Text(i);
                Assert.IsTrue(settings.TryGetMovedForageSpot(regionIds[i], previous[i], out Vector2Int moved), label + " 의 옛 칸을 옮기지 못했다");
                Assert.AreEqual(cells[i], moved, label + " 의 옮긴 칸");
            }

            // 지금의 자리는 옮겨지지 않는다 (옛 칸과 겹치지 않는다).
            for (int i = 0; i < ForageSpotCount; i++)
            {
                Assert.IsFalse(settings.TryGetMovedForageSpot(regionIds[i], cells[i], out _), "지금 자리가 옛 칸으로도 적혀 있다: " + Text(i));
            }

            Assert.IsFalse(settings.TryGetMovedForageSpot(null, previous[0], out _));
        }

        [Test]
        public void ForageSpots_Table_MatchesDecisions()
        {
            string[] regionIds = ExpectedSpotRegionIds();
            Vector2Int[] cells = ExpectedSpotCells();

            WildSettings settings = LoadSettings();

            // 자리의 번호가 주사위의 입력이다. 순서가 바뀌면 모든 날의 채집물이 바뀐다.
            Assert.AreEqual(ForageSpotCount, settings.ForageSpotCount);
            for (int i = 0; i < ForageSpotCount; i++)
            {
                string label = "자리 " + Text(i);
                Assert.AreEqual(regionIds[i], settings.GetForageRegionId(i), label + " 의 지역");
                Assert.AreEqual(cells[i], settings.GetForageCell(i), label + " 의 칸");
                Assert.IsTrue(settings.TryFindForageSpot(regionIds[i], cells[i], out int found), label + " 를 찾지 못했다");
                Assert.AreEqual(i, found, label + " 의 번호");

                // 핫바의 판에 가리지 않는 줄이다.
                Assert.GreaterOrEqual(cells[i].y, MinForageCellY, label + " 가 핫바에 가리는 줄에 있다");
            }

            // 자리가 아닌 칸, 다른 지역의 같은 칸, 지역이 없는 물음.
            AssertNotSpot(settings, VillageId, new Vector2Int(2, 11));
            AssertNotSpot(settings, FarmId, cells[0]);
            AssertNotSpot(settings, VillageId, cells[ForageSpotCount - 1]);
            AssertNotSpot(settings, null, cells[0]);
            AssertNotSpot(settings, string.Empty, cells[0]);
        }

        [Test]
        public void ForageSpots_InRegionPrefabs_AreWalkableGrassAwayFromSoilPortalsAndResidents()
        {
            string[] spotRegionIds = ExpectedSpotRegionIds();
            Vector2Int[] spotCells = ExpectedSpotCells();
            string[] residentIds = { MochiId, NabiId, KkamiId };
            WildSettings settings = LoadSettings();
            WorldDefinition world = LoadWorld();
            Assert.AreEqual(ForageSpotCount, settings.ForageSpotCount, "준비: 자리의 수");

            int checkedSpots = 0;
            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    for (int i = 0; i < ForageSpotCount; i++)
                    {
                        if (spotRegionIds[i] != regionId)
                        {
                            continue;
                        }

                        Vector2Int cell = spotCells[i];
                        string label = "자리 " + Text(i) + " (" + regionId + " " + cell + ")";
                        checkedSpots++;

                        // 실내에는 자리가 없다. 자리는 풀밭이고 그 위를 걸을 수 있다 (장애물이 아니다).
                        Assert.IsFalse(definition.IsIndoor, label + " 가 실내에 있다");
                        Assert.IsTrue(region.WalkGrid.IsWalkable(cell), label + " 를 걸을 수 없다");
                        AssertTileName(region, GroundPath, cell, GrassTileName);
                        Assert.IsTrue(GetTile(region, ObstaclesPath, cell) == null, label + " 에 장애물이 있다");

                        // 밭, 물, 포털, 상호작용 대상의 칸과 겹치면 탭의 뜻이 둘이 된다.
                        Assert.IsFalse(definition.IsSoil(cell, definition.MaxSoilLevel), label + " 가 흙이다");
                        Assert.IsFalse(definition.IsWater(cell), label + " 가 물이다");
                        Assert.IsFalse(region.TryGetPortalAt(cell, out _), label + " 가 포털이다");
                        Assert.IsFalse(region.TryGetInteractableAt(cell, out _), label + " 에 상호작용 대상이 있다");

                        // 주민이 서는 칸의 탭은 대화여야 한다.
                        foreach (string residentId in residentIds)
                        {
                            ResidentDefinition resident = LoadResident(residentId);
                            if (resident.RegionId != regionId)
                            {
                                continue;
                            }

                            for (int slot = 0; slot < resident.SlotCount; slot++)
                            {
                                Assert.AreNotEqual(
                                    resident.GetSlotCell(slot), cell, label + " 가 " + residentId + " 의 일과 칸이다");
                            }
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }

            Assert.AreEqual(ForageSpotCount, checkedSpots, "보지 못한 자리가 있다");
        }

        [Test]
        public void Regions_WaterCells_MatchTheMap()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition village = RequireRegion(world, VillageId);
            RegionDefinition farm = RequireRegion(world, FarmId);
            RegionDefinition home = RequireRegion(world, HomeId);

            // 낚시는 지도의 물 타일에서만 한다. 연못은 Village 와 Farm 에 있고 실내에는 없다.
            Assert.AreEqual(VillageWaterCellCount, village.WaterCellCount);
            AssertWaterBlock(village, VillageWaterMinX, VillageWaterMaxX, VillageWaterMinY, VillageWaterMaxY);
            AssertWaterBlock(village, VillageWaterBottomMinX, VillageWaterBottomMaxX, VillageWaterBottomY, VillageWaterBottomY);
            Assert.AreEqual(FarmWaterCellCount, farm.WaterCellCount);
            AssertWaterBlock(farm, FarmWaterMinX, FarmWaterMaxX, FarmWaterMinY, FarmWaterMaxY);
            Assert.AreEqual(0, home.WaterCellCount);

            // 같은 칸이라도 지역마다 답이 다르다.
            var farmOnlyWaterCell = new Vector2Int(FarmWaterMinX, FarmWaterMinY);
            Assert.IsFalse(world.IsWater(VillageId, farmOnlyWaterCell), "Village 의 " + farmOnlyWaterCell);
            Assert.IsTrue(world.IsWater(FarmId, farmOnlyWaterCell), "Farm 의 " + farmOnlyWaterCell);
            Assert.IsFalse(world.IsWater(HomeId, farmOnlyWaterCell), "Home 의 " + farmOnlyWaterCell);
            Assert.IsFalse(world.IsWater(UnknownRegionId, farmOnlyWaterCell), "월드에 없는 지역");

            // 지역 정의에 구운 칸 목록과 프리팹에 칠한 물 타일이 같은 지도에서 나왔는지 본다.
            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    Tilemap obstacles = RequireTilemap(region, ObstaclesPath);
                    obstacles.CompressBounds();
                    BoundsInt bounds = obstacles.cellBounds;
                    var painted = new List<Vector2Int>();
                    for (int y = bounds.yMin; y < bounds.yMax; y++)
                    {
                        for (int x = bounds.xMin; x < bounds.xMax; x++)
                        {
                            TileBase tile = obstacles.GetTile(new Vector3Int(x, y, 0));
                            if (tile != null && tile.name == WaterTileName)
                            {
                                painted.Add(new Vector2Int(x, y));
                            }
                        }
                    }

                    List<Vector2Int> baked = GetWaterCells(definition);
                    CollectionAssert.AllItemsAreUnique(baked, regionId + " 의 물 칸 목록에 같은 칸이 두 번 있다");
                    CollectionAssert.AreEquivalent(painted, baked, regionId + " 의 물 칸 목록이 프리팹의 물 타일과 다르다");

                    // 물은 장애물이다. 걸어 들어갈 수 없다.
                    foreach (Vector2Int cell in baked)
                    {
                        Assert.IsFalse(region.WalkGrid.IsWalkable(cell), regionId + " 의 물 칸을 걸을 수 있다: " + cell);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void WaterCells_EveryCell_HasWalkableCellInStraightLineWithinCastRange()
        {
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            WorldDefinition world = LoadWorld();
            int checkedCells = 0;

            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    // 물가에서 낚싯대가 닿는 거리 안에 모든 물 칸이 있어야 어느 물 칸을 탭해도 던질 수 있다.
                    foreach (Vector2Int cell in GetWaterCells(definition))
                    {
                        checkedCells++;
                        bool hasShore = false;
                        foreach (Vector2Int direction in directions)
                        {
                            for (int distance = 1; distance <= CastRange; distance++)
                            {
                                hasShore |= region.WalkGrid.IsWalkable(cell + direction * distance);
                            }
                        }

                        Assert.IsTrue(
                            hasShore, "물 칸에서 직선으로 " + Text(CastRange) + "칸 안에 걸을 수 있는 칸이 없다: " + regionId + " " + cell);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }

            Assert.AreEqual(VillageWaterCellCount + FarmWaterCellCount, checkedCells, "본 물 칸의 수");
        }

        [TestCase(VillageId, 1, 360, MinnowId)]
        [TestCase(FarmId, 1, 600, CarpId)]
        [TestCase(FarmId, 1, 602, MinnowId)]
        [TestCase(FarmId, 2, 600, MinnowId)]
        [TestCase(VillageId, 29, 600, CatfishId)]
        [TestCase(VillageId, 57, 601, TroutId)]
        [TestCase(FarmId, 57, 601, CarpId)]
        [TestCase(VillageId, 85, 602, TroutId)]
        public void PickFish_SeededMoments_MatchTable(string regionId, int day, int minuteOfDay, string expectedId)
        {
            WildSettings settings = LoadSettings();
            Season season = LoadSeasonSettings().GetSeason(day);

            ItemDefinition fish = settings.PickFish(regionId, season, day, minuteOfDay);

            Assert.IsTrue(fish != null, "물고기가 없다");
            Assert.AreEqual(expectedId, fish.Id);

            // 같은 순간에 다시 던지면 같은 물고기다 (저장되는 난수 상태가 없다).
            Assert.AreSame(fish, settings.PickFish(regionId, season, day, minuteOfDay));
        }

        [Test]
        public void GetForageItem_ListedDays_MatchTable()
        {
            // 줄마다 자리 0~7 에 그날 난 것. 봄의 첫 나흘, 비 오는 날 12, 여름·가을·겨울의 첫날이다.
            int[] days = { 1, 2, 3, 4, 12, 29, 57, 85 };
            string[][] expected =
            {
                new[] { DandelionId, DandelionId, CloverId, DandelionId, Nothing, Nothing, DandelionId, Nothing },
                new[] { Nothing, Nothing, DandelionId, Nothing, CloverId, Nothing, DandelionId, DandelionId },
                new[] { DandelionId, DandelionId, CloverId, Nothing, Nothing, Nothing, CloverId, CloverId },
                new[] { Nothing, CloverId, Nothing, CloverId, DandelionId, CloverId, Nothing, DandelionId },
                new[] { DandelionId, DandelionId, DandelionId, Nothing, Nothing, Nothing, Nothing, DandelionId },
                new[] { BerryId, CloverId, Nothing, BerryId, BerryId, Nothing, CloverId, Nothing },
                new[] { Nothing, AcornId, Nothing, MushroomId, AcornId, AcornId, AcornId, Nothing },
                new[] { PineconeId, MushroomId, Nothing, Nothing, PineconeId, PineconeId, MushroomId, MushroomId },
            };

            WildSettings settings = LoadSettings();
            SeasonSettings seasons = LoadSeasonSettings();

            for (int row = 0; row < days.Length; row++)
            {
                Season season = seasons.GetSeason(days[row]);
                for (int spot = 0; spot < ForageSpotCount; spot++)
                {
                    ItemDefinition item = settings.GetForageItem(spot, days[row], season);
                    string actual = item != null ? item.Id : Nothing;
                    Assert.AreEqual(expected[row][spot], actual, "날 " + Text(days[row]) + " 의 자리 " + Text(spot));
                }
            }
        }

        [TestCase(Weather.Clear, SeededClearWaitSeconds)]
        [TestCase(Weather.Snow, SeededClearWaitSeconds)]
        [TestCase(Weather.Rain, SeededRainWaitSeconds)]
        public void GetWaitSeconds_ClearSnowAndRain_FollowRollAndRainPercent(Weather weather, float expectedSeconds)
        {
            WildSettings settings = LoadSettings();

            float seconds = settings.GetWaitSeconds(SeededDay, SeededMinute, weather);

            // 비 오는 날만 짧다. 눈은 맑은 날과 같다.
            Assert.AreEqual(expectedSeconds, seconds, WaitTolerance);
            Assert.Greater(seconds, 0f);
            Assert.LessOrEqual(seconds, settings.MaxWaitSeconds);
        }

        [Test]
        public void WildItems_InCatalog_AreProduceWithSellPriceAndDistinctIcons()
        {
            string[] ids =
            {
                MinnowId, CarpId, CatfishId, TroutId, SmeltId,
                DandelionId, CloverId, BerryId, AcornId, MushroomId, PineconeId,
            };
            int[] sellPrices = { 3, 7, 9, 8, 4, 8, 10, 15, 12, 18, 10 };

            ItemCatalog catalog = LoadCatalog();

            // 물고기와 채집물은 수확물과 같은 종류다. 그래서 출하와 선물의 코드가 그대로다.
            var icons = new HashSet<Sprite>();
            for (int i = 0; i < WildItemCount; i++)
            {
                Assert.IsTrue(catalog.TryGetItem(ids[i], out ItemDefinition item), "카탈로그에 없다: " + ids[i]);
                Assert.AreEqual(ItemKind.Produce, item.Kind, ids[i] + " 의 종류");
                Assert.AreEqual(WildMaxStack, item.MaxStack, ids[i] + " 의 최대 묶음");
                Assert.AreEqual(0, item.StartingCount, ids[i] + " 의 시작 수량");
                Assert.AreEqual(0, item.BuyPrice, ids[i] + " 의 사는 값");
                Assert.AreEqual(sellPrices[i], item.SellPrice, ids[i] + " 의 파는 값");
                Assert.IsTrue(item.Crop == null, ids[i] + " 가 작물을 가리킨다");

                Assert.IsTrue(item.Icon != null, ids[i] + " 에 아이콘이 없다");
                Assert.AreEqual(IconNamePrefix + ids[i], item.Icon.name);
                icons.Add(item.Icon);

                // 정의가 가리키는 아이템이 카탈로그의 그 아이템이다.
                string wildPath = WildAssetPrefix + ids[i] + AssetExtension;
                var wild = AssetDatabase.LoadAssetAtPath<WildItemDefinition>(wildPath);
                Assert.IsTrue(wild != null, "에셋이 없다: " + wildPath);
                Assert.AreSame(item, wild.Item, wildPath + " 의 아이템");
            }

            Assert.AreEqual(WildItemCount, icons.Count, "아이콘이 서로 다른 에셋이 아니다");
        }

        [Test]
        public void GetForageItem_SpotOutOfRange_ReturnsNull()
        {
            WildSettings settings = LoadSettings();

            Assert.IsTrue(settings.GetForageItem(-1, SeededDay, Season.Spring) == null, "자리 -1");
            Assert.IsTrue(settings.GetForageItem(ForageSpotCount, SeededDay, Season.Spring) == null, "자리 8");
        }

        [Test]
        public void Lookups_Called_DoNotAllocate()
        {
            WildSettings settings = LoadSettings();
            WorldDefinition world = LoadWorld();
            Vector2Int[] spotCells = ExpectedSpotCells();
            Vector2Int lastSpotCell = spotCells[ForageSpotCount - 1];
            var lastWaterCell = new Vector2Int(FarmWaterMaxX, FarmWaterMaxY);

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool isSpot = false;
            ItemDefinition forage = null;
            ItemDefinition fish = null;
            float seconds = 0f;
            bool isWater = false;
            TestDelegate measured = () =>
            {
                isSpot = settings.TryFindForageSpot(FarmId, lastSpotCell, out _);
                forage = settings.GetForageItem(0, SeededDay, Season.Spring);
                fish = settings.PickFish(FarmId, Season.Spring, SeededDay, SeededMinute);
                seconds = settings.GetWaitSeconds(SeededDay, SeededMinute, Weather.Rain);
                isWater = world.IsWater(FarmId, lastWaterCell);
            };
            measured();
            Assert.IsTrue(isSpot, "준비: 마지막 자리를 찾아야 한다");
            Assert.IsTrue(forage != null, "준비: 날 1 의 자리 0 에 난 것이 있어야 한다");
            Assert.IsTrue(fish != null, "준비: 잡히는 물고기가 있어야 한다");
            Assert.Greater(seconds, 0f, "준비: 기다림");
            Assert.IsTrue(isWater, "준비: Farm 의 마지막 물 칸");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [TestCase(MochiId, BerryId, CarpId, "Pumpkin")]
        [TestCase(NabiId, DandelionId, PineconeId, "Catnip")]
        [TestCase(KkamiId, MushroomId, SmeltId, "Carrot")]
        public void Residents_LikedGifts_IncludeNewWildItems(
            string residentId, string firstLikedId, string secondLikedId, string lovedId)
        {
            string[] wildIds =
            {
                MinnowId, CarpId, CatfishId, TroutId, SmeltId,
                DandelionId, CloverId, BerryId, AcornId, MushroomId, PineconeId,
            };

            ResidentDefinition resident = LoadResident(residentId);

            // 주민마다 새 아이템 둘을 좋아하고 나머지 아홉은 보통이다.
            foreach (string wildId in wildIds)
            {
                bool isLiked = wildId == firstLikedId || wildId == secondLikedId;
                GiftTaste expected = isLiked ? GiftTaste.Liked : GiftTaste.Neutral;
                Assert.AreEqual(expected, resident.GetTaste(wildId), residentId + " 에게 " + wildId);
            }

            // 아주 좋아하는 것은 그대로다.
            Assert.AreEqual(GiftTaste.Loved, resident.GetTaste(lovedId), residentId + " 에게 " + lovedId);
        }

        [Test]
        public void Sprites_BobberAndAlert_ExistAtSixteenPixelsPerUnit()
        {
            string[] paths = { BobberSpritePath, AlertSpritePath };

            var sprites = new HashSet<Sprite>();
            foreach (string path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsTrue(sprite != null, "스프라이트로 불러오지 못했다: " + path);

                // 16픽셀이 1칸이다. 찌는 물 칸 하나를, 느낌표는 그 위의 한 칸을 차지한다.
                Assert.AreEqual(SpriteSize, sprite.rect.width, path + " 의 너비");
                Assert.AreEqual(SpriteSize, sprite.rect.height, path + " 의 높이");
                Assert.AreEqual(PixelsPerUnit, sprite.pixelsPerUnit, path + " 의 pixelsPerUnit");
                sprites.Add(sprite);
            }

            Assert.AreEqual(paths.Length, sprites.Count, "찌와 느낌표가 같은 에셋이다");
        }

        // 채집 자리의 지역. 번호 순서다 (제품 결정의 표).
        private static string[] ExpectedSpotRegionIds()
        {
            return new[] { VillageId, VillageId, VillageId, VillageId, FarmId, FarmId, FarmId, FarmId };
        }

        // 채집 자리의 칸. 번호 순서다 (제품 결정의 표).
        private static Vector2Int[] ExpectedSpotCells()
        {
            return new[]
            {
                new Vector2Int(2, 19), new Vector2Int(21, 19), new Vector2Int(11, 4), new Vector2Int(31, 6),
                new Vector2Int(2, 12), new Vector2Int(14, 13), new Vector2Int(12, 5), new Vector2Int(26, 10),
            };
        }

        private static int FirstDayOf(Season season)
        {
            return (int)season * DaysPerSeason + 1;
        }

        private static WildSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WildSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static SeasonSettings LoadSeasonSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(SeasonSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SeasonSettingsAssetPath);
            return settings;
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }

        private static WorldDefinition LoadWorld()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            return world;
        }

        private static ResidentDefinition LoadResident(string id)
        {
            string path = ResidentAssetPrefix + id + AssetExtension;
            var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsTrue(resident != null, "주민 정의가 없다: " + path);
            return resident;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string fieldName)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            Assert.IsNotNull(property, serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + fieldName);
            return property;
        }

        // 설정의 목록 필드(물고기나 채집물)를 에셋에 적힌 순서로 읽는다. 목록은 공개된 길이 없이 고르는 함수만 쓰므로 직렬화 필드로 읽는다.
        private static List<WildItemDefinition> LoadWildList(string fieldName)
        {
            SerializedProperty property = RequireProperty(new SerializedObject(LoadSettings()), fieldName);
            var wilds = new List<WildItemDefinition>();
            for (int i = 0; i < property.arraySize; i++)
            {
                var wild = property.GetArrayElementAtIndex(i).objectReferenceValue as WildItemDefinition;
                Assert.IsTrue(wild != null, fieldName + " 의 자리가 비어 있다: " + Text(i));
                wilds.Add(wild);
            }

            return wilds;
        }

        private static void AssertWild(WildItemDefinition wild, string id, bool[] inSeason, string regionId, int weight)
        {
            Assert.IsTrue(wild.Item != null, id + " 의 정의에 아이템이 없다");
            Assert.AreEqual(id, wild.Item.Id, "순서나 id 가 다르다");
            Assert.AreEqual(WildAssetPrefix + id + AssetExtension, AssetDatabase.GetAssetPath(wild));
            Assert.AreEqual(regionId, wild.RegionId, id + " 의 지역");
            Assert.AreEqual(weight, wild.Weight, id + " 의 무게");
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                Assert.AreEqual(inSeason[i], wild.IsInSeason(season), id + " 의 " + season);
            }

            // 계절의 자리는 넷이다. 범위 밖의 계절은 던지지 않고 false 다.
            Assert.IsFalse(wild.IsInSeason((Season)GameCalendar.SeasonCount), id + " 가 다섯째 계절에 난다");
            Assert.IsFalse(wild.IsInSeason((Season)(-1)), id + " 가 음수 계절에 난다");

            // 지역이 정해지지 않은 것은 어디서나 나고, 정해진 것은 그 지역에서만 난다.
            bool isAnywhere = regionId.Length == 0;
            Assert.AreEqual(isAnywhere || regionId == VillageId, wild.IsFoundIn(VillageId), id + " 가 Village 에서 나는가");
            Assert.AreEqual(isAnywhere || regionId == FarmId, wild.IsFoundIn(FarmId), id + " 가 Farm 에서 나는가");
            Assert.AreEqual(isAnywhere, wild.IsFoundIn(null), id + " 가 지역 없는 물음에 나는가");
        }

        private static int CountInSeason(List<WildItemDefinition> wilds, Season season)
        {
            int count = 0;
            foreach (WildItemDefinition wild in wilds)
            {
                if (wild.IsInSeason(season))
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertNotSpot(WildSettings settings, string regionId, Vector2Int cell)
        {
            string label = (regionId ?? "null") + " " + cell;
            Assert.IsFalse(settings.TryFindForageSpot(regionId, cell, out int index), "자리가 아닌데 찾았다: " + label);
            Assert.AreEqual(-1, index, "찾지 못했을 때의 번호: " + label);
        }

        private static List<Vector2Int> GetWaterCells(RegionDefinition definition)
        {
            var cells = new List<Vector2Int>();
            for (int i = 0; i < definition.WaterCellCount; i++)
            {
                cells.Add(definition.GetWaterCell(i));
            }

            return cells;
        }

        // 사각형 안의 모든 칸이 그 지역의 물인지 본다.
        private static void AssertWaterBlock(RegionDefinition definition, int minX, int maxX, int minY, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var cell = new Vector2Int(x, y);
                    Assert.IsTrue(definition.IsWater(cell), definition.Id + " 의 물이어야 하는 칸이 물이 아니다: " + cell);
                }
            }
        }

        private static Tilemap RequireTilemap(Region region, string path)
        {
            Transform child = region.transform.Find(path);
            Assert.IsTrue(child != null, region.Id + " 의 프리팹에 오브젝트가 없다: " + path);
            Tilemap tilemap = child.GetComponent<Tilemap>();
            Assert.IsTrue(tilemap != null, region.Id + " 의 " + path + " 에 Tilemap 이 없다");
            return tilemap;
        }

        private static TileBase GetTile(Region region, string tilemapPath, Vector2Int cell)
        {
            return RequireTilemap(region, tilemapPath).GetTile(new Vector3Int(cell.x, cell.y, 0));
        }

        private static void AssertTileName(Region region, string tilemapPath, Vector2Int cell, string tileName)
        {
            string label = region.Id + " 의 " + tilemapPath + " " + cell;
            TileBase tile = GetTile(region, tilemapPath, cell);
            Assert.IsTrue(tile != null, "타일이 없다: " + label);
            Assert.AreEqual(tileName, tile.name, label);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
