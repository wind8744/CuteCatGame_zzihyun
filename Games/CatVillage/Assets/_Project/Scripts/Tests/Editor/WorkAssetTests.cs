using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 일꾼의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// 채집 일꾼의 하루치는 주사위를 따로 돌려 얻은 표와 글자 그대로 견준다 (런타임의 같은 함수로 다시 계산하지 않는다).
    /// 집의 일꾼 게시판은 벽이던 칸 하나에 놓이고 다른 지역에는 없다.
    /// </summary>
    public sealed class WorkAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_WorkSettings_Main.asset";
        private const string WildSettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string SeasonSettingsAssetPath = DataFolder + "/SO_SeasonSettings_Main.asset";
        private const string RanchSettingsAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";

        private const int MinFriendshipLevel = 2;
        private const int WorkerCount = 3;
        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";

        // 에셋에 든 일: 물 주기, 동물 돌보기, 낚시와 채집, 공방. 이 순서가 하루치의 순서다 (공방은 그 아침에 목장이 가져온 것을 쓴다). 창의 줄은 채우는 순서다.
        private const int JobCount = 4;
        private const string WaterJobId = "Water";
        private const string RanchJobId = "Ranch";
        private const string GatherJobId = "Gather";
        private const string AtelierJobId = "Atelier";
        private const int WaterWage = 30;
        private const int RanchWage = 60;
        private const int GatherWage = 40;
        private const int AtelierWage = 50;
        private const int MaxWage = 999;

        // 받는 상자: 자고 끈 뒤 상한(사흘)까지 비우면 아침이 넷이고, 아침마다 채집 자리 열과 축사의 동물이다 (셋 → 다섯 → 여덟).
        // 끝 단계의 축사에서도 넘치지 않는다 (M11 R2: 60 → 80). 공방 일꾼이 칸마다 꺼내고 바로 넣는 순간의 하나까지 73 이다 (M11b S12).
        private const int CrateCapacity = 80;
        private const int MaxAwayDays = 3;
        private const int FourMorningsOfHaul = 52;
        private const int FourMorningsOfHaulAtFirstLevel = 60;
        private const int FourMorningsOfHaulAtLastLevel = 72;
        private const int FourMorningsPeakAtLastLevel = 73;
        private const int BaseBarnLevel = 0;
        private const int FirstBarnLevel = 1;
        private const int LastBarnLevel = 2;
        private const int LastAtelierLevel = 2;
        private const string AtelierSettingsAssetPath = DataFolder + "/SO_AtelierSettings_Main.asset";
        private const string GatheredStandInId = "Gathered";

        // 채집 일꾼의 하루치: 앞의 여섯 자리가 물고기, 뒤의 넷이 마을의 채집 자리다.
        private const int GatherSlotCount = 10;
        private const int FishSlotCount = 6;
        private const int MinHaul = 6;
        private const int MaxHaul = 10;

        private const int DaysPerSeason = 28;
        private const int FirstYearDays = 112;
        private const int ThirdDay = 3;
        private const int FirstSummerDay = 29;
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;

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

        // 나지 않은 자리.
        private const string Nothing = "";

        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";

        // 집의 걸을 수 있는 칸의 수 (바닥 34 + 포털). 게시판은 벽이던 칸에 놓여 이 수를 바꾸지 않는다.
        private const int HomeWalkableCellCount = 35;

        // 막힌 칸을 탭했을 때 설 칸을 찾는 반경. PlayerController 의 값과 같다.
        private const int MaxSnapRadius = 4;

        // Application.dataPath 아래의 타일 그림 파일.
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string WorkBoardTileName = "WorkBoard";
        private const string PngExtension = ".png";

        [Test]
        public void Settings_Exists_WithMinLevelTwoAndWorkersInRosterOrder()
        {
            WorkSettings settings = LoadSettings();

            Assert.AreEqual(MinFriendshipLevel, settings.MinFriendshipLevel, "호감도의 문턱");
            Assert.AreEqual(WorkerCount, settings.WorkerCount, "주민의 수");
            Assert.AreEqual(MochiId, settings.GetWorkerId(0));
            Assert.AreEqual(NabiId, settings.GetWorkerId(1));
            Assert.AreEqual(KkamiId, settings.GetWorkerId(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWorkerId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWorkerId(WorkerCount));
        }

        [Test]
        public void Settings_Jobs_MatchDesignTable()
        {
            WorkSettings settings = LoadSettings();

            Assert.AreEqual(JobCount, settings.JobCount, "일의 수");
            Assert.AreEqual(WorkJob.Water, settings.GetJob(0), "일 0 의 종류");
            Assert.AreEqual(WaterWage, settings.GetWage(0), "일 0 의 일당");
            Assert.AreEqual(WaterJobId, settings.GetJobId(0), "일 0 의 id");
            Assert.AreEqual(WorkJob.Ranch, settings.GetJob(1), "일 1 의 종류");
            Assert.AreEqual(RanchWage, settings.GetWage(1), "일 1 의 일당");
            Assert.AreEqual(RanchJobId, settings.GetJobId(1), "일 1 의 id");
            Assert.AreEqual(WorkJob.Gather, settings.GetJob(2), "일 2 의 종류");
            Assert.AreEqual(GatherWage, settings.GetWage(2), "일 2 의 일당");
            Assert.AreEqual(GatherJobId, settings.GetJobId(2), "일 2 의 id");
            Assert.AreEqual(WorkJob.Atelier, settings.GetJob(3), "일 3 의 종류");
            Assert.AreEqual(AtelierWage, settings.GetWage(3), "일 3 의 일당");
            Assert.AreEqual(AtelierJobId, settings.GetJobId(3), "일 3 의 id");
            Assert.AreEqual(0, settings.IndexOfJob(WorkJob.Water), "물 주기의 번호");
            Assert.AreEqual(1, settings.IndexOfJob(WorkJob.Ranch), "동물 돌보기의 번호");
            Assert.AreEqual(2, settings.IndexOfJob(WorkJob.Gather), "낚시와 채집의 번호");
            Assert.AreEqual(3, settings.IndexOfJob(WorkJob.Atelier), "공방의 번호");

            // 값은 에셋에 적힌다. 번호를 바꾸지 않는다.
            Assert.AreEqual(3, (int)WorkJob.Atelier);

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJob(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJob(JobCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWage(JobCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJobId(JobCount));
        }

        [Test]
        public void Settings_FillOrder_IsWaterRanchAtelierGatherAndNotTheDaysOrder()
        {
            WorkSettings settings = LoadSettings();
            WorkJob[] expected = { WorkJob.Water, WorkJob.Ranch, WorkJob.Atelier, WorkJob.Gather };

            Assert.AreEqual(settings.JobCount, expected.Length, "채우는 순서에는 모든 일이 한 번씩 있다 (창의 줄이기도 하다)");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(settings.IndexOfJob(expected[i]), settings.GetFillJob(i), "채우는 순서 " + Text(i));
            }

            Assert.AreEqual(-1, settings.GetFillJob(-1));
            Assert.AreEqual(-1, settings.GetFillJob(expected.Length));

            // 공방만 재료를 대는 일이 있고, 그것은 목장이다.
            Assert.AreEqual(settings.IndexOfJob(WorkJob.Ranch), settings.GetSupplierJob(settings.IndexOfJob(WorkJob.Atelier)));
            Assert.AreEqual(-1, settings.GetSupplierJob(settings.IndexOfJob(WorkJob.Water)));
            Assert.AreEqual(-1, settings.GetSupplierJob(settings.IndexOfJob(WorkJob.Ranch)));
            Assert.AreEqual(-1, settings.GetSupplierJob(settings.IndexOfJob(WorkJob.Gather)));
        }

        [Test]
        public void Settings_Wages_ArePositiveAndAtMost999()
        {
            WorkSettings settings = LoadSettings();

            Assert.Greater(settings.JobCount, 0, "일이 하나도 없다");
            for (int i = 0; i < settings.JobCount; i++)
            {
                Assert.GreaterOrEqual(settings.GetWage(i), 1, "일 " + Text(i) + " 의 일당");
                Assert.LessOrEqual(settings.GetWage(i), MaxWage, "일 " + Text(i) + " 의 일당");
            }
        }

        [Test]
        public void Settings_CrateCapacity_HoldsFourMorningsOfHaul()
        {
            WorkSettings settings = LoadSettings();
            var ranch = AssetDatabase.LoadAssetAtPath<RanchSettings>(RanchSettingsAssetPath);
            Assert.IsTrue(ranch != null, "에셋이 없다: " + RanchSettingsAssetPath);

            int haul = (MaxAwayDays + 1) * (settings.GatherSlotCount + ranch.GetAnimalCount(BaseBarnLevel));
            int firstLevelHaul = (MaxAwayDays + 1) * (settings.GatherSlotCount + ranch.GetAnimalCount(FirstBarnLevel));
            int lastLevelHaul = (MaxAwayDays + 1) * (settings.GatherSlotCount + ranch.GetAnimalCount(LastBarnLevel));

            Assert.AreEqual(CrateCapacity, settings.CrateCapacity, "받는 상자의 상한");
            Assert.AreEqual(FourMorningsOfHaul, haul, "네 아침의 하루치");
            Assert.GreaterOrEqual(settings.CrateCapacity, haul, "자고 끈 뒤 사흘을 비우면 빈 상자가 넘친다");

            // 넓힌 축사에서도 같다 (M11 R2). 끝 단계가 가장 많다.
            Assert.AreEqual(FourMorningsOfHaulAtFirstLevel, firstLevelHaul, "축사 1 의 네 아침의 하루치");
            Assert.GreaterOrEqual(settings.CrateCapacity, firstLevelHaul, "축사 1 에서 사흘을 비우면 빈 상자가 넘친다");
            Assert.AreEqual(FourMorningsOfHaulAtLastLevel, lastLevelHaul, "축사 2 의 네 아침의 하루치");
            Assert.AreEqual(ranch.AnimalCount, ranch.GetAnimalCount(LastBarnLevel), "전제: 2 단계가 축사의 끝 단계다 (모든 동물이 있다)");
            Assert.GreaterOrEqual(settings.CrateCapacity, lastLevelHaul, "끝 단계의 축사에서 사흘을 비우면 빈 상자가 넘친다");
        }

        [Test]
        public void Settings_CrateCapacity_HoldsFourMorningsWithTheAtelierWorkerAtEveryLevel()
        {
            // 에셋의 동물·설비·상자로 네 아침을 실제 규칙 (AtelierShift) 으로 돈다. 떠날 때 일꾼이 맡는 칸은 전부 다 되어 있다 (가장 많이 드는 때).
            // 빌더의 검증이 쓰는 순간 최고치를 상한으로 줘도 한 번도 막히지 않아야 그 수가 정말 "넘지 않는 수" 다.
            WorkSettings settings = LoadSettings();
            var ranch = AssetDatabase.LoadAssetAtPath<RanchSettings>(RanchSettingsAssetPath);
            var atelier = AssetDatabase.LoadAssetAtPath<AtelierSettings>(AtelierSettingsAssetPath);
            Assert.IsTrue(ranch != null && atelier != null, "에셋이 없다");

            int highest = 0;
            for (int barn = BaseBarnLevel; barn <= LastBarnLevel; barn++)
            {
                for (int level = 0; level <= LastAtelierLevel; level++)
                {
                    string where = "축사 " + Text(barn) + ", 공방 " + Text(level);
                    int peak = PlaceholderWork.FindCratePeak(MaxAwayDays + 1, barn, level);
                    highest = Math.Max(highest, peak);
                    Assert.LessOrEqual(peak, settings.CrateCapacity, "순간 최고치가 상자를 넘는다: " + where);

                    int settled = RunFourMornings(settings, ranch, atelier, barn, level, peak, where);
                    Assert.LessOrEqual(settled, peak, where);
                    if (barn == LastBarnLevel && level == LastAtelierLevel)
                    {
                        Assert.AreEqual(FourMorningsOfHaulAtLastLevel, settled, "끝 단계의 네 아침 뒤의 상자");
                    }
                }
            }

            Assert.AreEqual(FourMorningsPeakAtLastLevel, highest, "모든 단계의 순간 최고치");
        }

        [Test]
        public void Settings_GatherSlots_AreSixFishThenFourSpots()
        {
            WorkSettings settings = LoadSettings();
            string[] fishIds = { MinnowId, CarpId, CatfishId, TroutId, SmeltId };

            Assert.AreEqual(GatherSlotCount, settings.GatherSlotCount, "하루치 자리의 수");
            for (int slot = 0; slot < FishSlotCount; slot++)
            {
                ItemDefinition item = settings.GetGatherItem(slot, ThirdDay, Season.Spring);
                Assert.IsTrue(item != null, "물고기가 없다: 자리 " + Text(slot));
                Assert.Contains(item.Id, fishIds, "물고기가 아니다: 자리 " + Text(slot));
            }
        }

        [Test]
        public void GatherItem_DayThree_MatchesIndependentTable()
        {
            string[] expected =
            {
                MinnowId, CarpId, MinnowId, MinnowId, MinnowId, MinnowId, DandelionId, DandelionId, CloverId, Nothing,
            };

            AssertHaul(LoadSettings(), ThirdDay, Season.Spring, expected);
        }

        [Test]
        public void GatherItem_ForageSlots_AreTheVillageSpotsOfThatDay()
        {
            WorkSettings settings = LoadSettings();
            var wild = AssetDatabase.LoadAssetAtPath<WildSettings>(WildSettingsAssetPath);
            Assert.IsTrue(wild != null, "에셋이 없다: " + WildSettingsAssetPath);

            // 같은 표다: 채집 일꾼의 뒤쪽 자리는 그날 마을의 채집 자리 0~3 에 난 것 그대로다.
            for (int day = 1; day <= DaysPerSeason; day++)
            {
                for (int slot = FishSlotCount; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition expected = wild.GetForageItem(slot - FishSlotCount, day, Season.Spring);
                    ItemDefinition actual = settings.GetGatherItem(slot, day, Season.Spring);
                    Assert.AreSame(expected, actual, "날 " + Text(day) + " 의 자리 " + Text(slot));
                }
            }
        }

        [Test]
        public void GatherItem_FirstDayOfEachLaterSeason_MatchesIndependentTable()
        {
            WorkSettings settings = LoadSettings();
            string[] summer =
            {
                MinnowId, MinnowId, CatfishId, MinnowId, CatfishId, MinnowId, BerryId, CloverId, Nothing, BerryId,
            };
            string[] autumn =
            {
                MinnowId, MinnowId, MinnowId, MinnowId, TroutId, CarpId, Nothing, AcornId, Nothing, MushroomId,
            };
            string[] winter =
            {
                SmeltId, SmeltId, SmeltId, SmeltId, SmeltId, SmeltId, PineconeId, MushroomId, Nothing, Nothing,
            };

            AssertHaul(settings, FirstSummerDay, Season.Summer, summer);
            AssertHaul(settings, FirstAutumnDay, Season.Autumn, autumn);
            AssertHaul(settings, FirstWinterDay, Season.Winter, winter);
        }

        [Test]
        public void GatherItem_EveryDayOfFirstYear_BringsSixToTenAndFishSlotsAreNeverEmpty()
        {
            WorkSettings settings = LoadSettings();
            SeasonSettings seasons = LoadSeasonSettings();

            int fewest = int.MaxValue;
            int most = 0;
            for (int day = 1; day <= FirstYearDays; day++)
            {
                Season season = seasons.GetSeason(day);
                int haul = 0;
                for (int slot = 0; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition item = settings.GetGatherItem(slot, day, season);
                    if (item != null)
                    {
                        haul++;
                    }
                    else
                    {
                        Assert.GreaterOrEqual(slot, FishSlotCount, "물고기의 자리가 비었다: 날 " + Text(day) + " 의 자리 " + Text(slot));
                    }
                }

                fewest = Math.Min(fewest, haul);
                most = Math.Max(most, haul);
            }

            Assert.AreEqual(MinHaul, fewest, "하루치가 가장 적은 날의 수");
            Assert.AreEqual(MaxHaul, most, "하루치가 가장 많은 날의 수");
        }

        [Test]
        public void GatherItem_OutOfRangeSlot_ReturnsNull()
        {
            WorkSettings settings = LoadSettings();

            Assert.IsTrue(settings.GetGatherItem(-1, ThirdDay, Season.Spring) == null, "자리 -1");
            Assert.IsTrue(settings.GetGatherItem(GatherSlotCount, ThirdDay, Season.Spring) == null, "자리 10");
        }

        [Test]
        public void GatherItem_EveryItemOfFirstYear_IsProduceInCatalog()
        {
            WorkSettings settings = LoadSettings();
            SeasonSettings seasons = LoadSeasonSettings();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);

            for (int day = 1; day <= FirstYearDays; day++)
            {
                Season season = seasons.GetSeason(day);
                for (int slot = 0; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition item = settings.GetGatherItem(slot, day, season);
                    if (item == null)
                    {
                        continue;
                    }

                    // 상자의 것은 가방을 거쳐 출하·선물·요리에 쓴다. 카탈로그에 있는 수확물이어야 한다.
                    Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");
                    Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없는 아이템이다: " + item.Id);
                    Assert.AreSame(item, found, "카탈로그의 것과 다른 에셋이다: " + item.Id);
                }
            }
        }

        [Test]
        public void Home_WorkBoard_IsBlockedInteractableAtDesignCell()
        {
            var boardCell = new Vector2Int(4, 6);
            var standCell = new Vector2Int(4, 5);
            var doorCell = new Vector2Int(4, 1);

            Region home = InstantiateRegion(HomeId);
            try
            {
                // 게시판은 화덕처럼 벽의 칸 하나를 막고 서 있다. 고양이는 그 앞 칸에 서서 쓴다.
                Assert.IsFalse(home.WalkGrid.IsWalkable(boardCell), "게시판의 칸을 걸을 수 있다: " + boardCell);
                Assert.IsTrue(home.TryGetInteractableAt(boardCell, out Interactable found), "게시판의 칸에 상호작용 대상이 없다: " + boardCell);
                Assert.IsInstanceOf<WorkBoard>(found, "게시판의 칸에 있는 것이 일꾼 게시판이 아니다");

                Assert.IsTrue(
                    GridPathfinder.TryFindNearestWalkable(home.WalkGrid, boardCell, doorCell, MaxSnapRadius, out Vector2Int standing),
                    "게시판 옆에 설 수 있는 칸이 없다");
                Assert.AreEqual(standCell, standing, "게시판을 탭했을 때 서는 칸");

                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(home.WalkGrid, doorCell, standCell, path),
                    "문 앞 " + doorCell + " 에서 게시판 앞 " + standCell + " 까지 길이 없다");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Home_WalkableCellCount_IsStillThirtyFive()
        {
            Region home = InstantiateRegion(HomeId);
            try
            {
                WalkGrid grid = home.WalkGrid;
                int walkable = 0;
                for (int i = 0; i < grid.CellCount; i++)
                {
                    if (grid.IsWalkable(grid.FromIndex(i)))
                    {
                        walkable++;
                    }
                }

                Assert.AreEqual(HomeWalkableCellCount, walkable, "집의 걸을 수 있는 칸의 수");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Regions_WorkBoard_ExistsOnlyInHome()
        {
            string[] regionIds = { VillageId, FarmId, HomeId, RanchId };
            int[] boardCounts = { 0, 0, 1, 0 };

            for (int i = 0; i < regionIds.Length; i++)
            {
                Region region = InstantiateRegion(regionIds[i]);
                try
                {
                    Assert.AreEqual(
                        boardCounts[i], region.GetComponentsInChildren<WorkBoard>(true).Length, regionIds[i] + " 의 일꾼 게시판 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Art_WorkBoardTile_DiffersFromWallStoveBedFloorAndBoards()
        {
            // 게시판과, 그것이 놓이는 벽, 같은 방의 화덕과 침대와 바닥, 같은 모양의 다른 대상(의뢰 게시판, 좌판, 출하 상자).
            string[] otherTileNames = { "InnerWall", "Stove", "Bed", "Floor", "QuestBoard", "ShopStall", "ShippingBin" };
            string boardFile = TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + WorkBoardTileName + PngExtension;

            foreach (string otherTileName in otherTileNames)
            {
                var files = new List<string>
                {
                    boardFile,
                    TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + otherTileName + PngExtension,
                };

                AssertFilesDiffer(files);
            }
        }

        // Application.dataPath 아래의 파일들이 전부 있고 바이트가 서로 다르다.
        private static void AssertFilesDiffer(List<string> relativePaths)
        {
            var seen = new Dictionary<string, string>();
            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(Application.dataPath, relativePath);
                Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);
                string content = Convert.ToBase64String(File.ReadAllBytes(path));
                if (seen.TryGetValue(content, out string same))
                {
                    Assert.Fail("그림 둘이 같다: " + same + ", " + relativePath);
                }

                seen.Add(content, relativePath);
            }
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegion(string regionId)
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return Object.Instantiate(definition.Prefab);
        }

        // 그날의 자리 0 부터의 id 가 표와 글자 그대로 같은지 본다. 나지 않은 자리는 빈 글자다.
        private static void AssertHaul(WorkSettings settings, int day, Season season, string[] expected)
        {
            Assert.AreEqual(GatherSlotCount, expected.Length, "준비: 표의 자리 수");
            Assert.AreEqual(season, LoadSeasonSettings().GetSeason(day), "준비: 날 " + Text(day) + " 의 계절");
            for (int slot = 0; slot < expected.Length; slot++)
            {
                ItemDefinition item = settings.GetGatherItem(slot, day, season);
                string actual = item != null ? item.Id : Nothing;
                Assert.AreEqual(expected[slot], actual, "날 " + Text(day) + " 의 자리 " + Text(slot));
            }
        }

        // 상한이 capacity 인 빈 상자로 네 아침을 돈다: 채집 자리 전부와 동물마다 하나가 든 뒤 공방 일꾼이 일한다. 어느 것도 막히면 실패한다. 끝난 뒤의 상자의 수를 돌려준다.
        private static int RunFourMornings(
            WorkSettings settings, RanchSettings ranch, AtelierSettings atelier, int barnLevel, int atelierLevel, int capacity, string where)
        {
            var stations = new AtelierStation[atelier.StationCount];
            var ingredientIds = new string[atelier.StationCount];
            for (int i = 0; i < stations.Length; i++)
            {
                StationDefinition definition = atelier.GetStation(i);
                int[] slotCounts = { definition.GetSlotCount(1), definition.GetSlotCount(LastAtelierLevel) };
                stations[i] = new AtelierStation(definition.Id, definition.Product.Id, definition.Nights, slotCounts);
                ingredientIds[i] = definition.WorkerLoads ? definition.Ingredient.Id : null;
            }

            var ledger = new AtelierLedger(stations, LastAtelierLevel);
            ledger.SetLevel(atelierLevel);
            for (int i = 0; i < stations.Length; i++)
            {
                for (int slot = 0; ingredientIds[i] != null && slot < ledger.GetCapacity(i); slot++)
                {
                    ledger.AddRestored(i, stations[i].ProductId, ThirdDay);
                }
            }

            var crate = new WorkRoster(settings.JobCount, settings.WorkerCount, capacity);
            for (int morning = 0; morning <= MaxAwayDays; morning++)
            {
                int day = ThirdDay + morning;
                Assert.AreEqual(GatherSlotCount, crate.AddToCrate(GatheredStandInId, GatherSlotCount), "채집물이 막혔다: " + where);
                for (int animal = 0; animal < ranch.GetAnimalCount(barnLevel); animal++)
                {
                    Assert.AreEqual(1, crate.AddToCrate(ranch.GetAnimal(animal).Product.Id, 1), "산출물이 막혔다: " + where);
                }

                AtelierShift.Run(ledger, ingredientIds, crate, day);
                for (int i = 0; i < stations.Length; i++)
                {
                    Assert.AreEqual(0, ledger.CountReady(i, day), "다 된 것을 꺼낼 자리가 없었다: " + where + ", 아침 " + Text(morning));
                }
            }

            return crate.CrateCount;
        }

        private static WorkSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WorkSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static SeasonSettings LoadSeasonSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(SeasonSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SeasonSettingsAssetPath);
            return settings;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
