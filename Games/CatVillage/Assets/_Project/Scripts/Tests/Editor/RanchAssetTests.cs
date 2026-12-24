using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 의뢰와 목장의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class RanchAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string IconNamePrefix = "SPR_Icon_";

        private const string EggId = "Egg";
        private const string MilkId = "Milk";

        // 카탈로그의 아이템 수와 축사의 산출물이 놓인 자리 (요리 여섯의 바로 앞).
        private const int ItemCount = 61;
        private const int EggIndex = 24;
        private const int MilkIndex = 25;

        private const int EggSellPrice = 30;
        private const int MilkSellPrice = 80;
        private const int ProductMaxStack = 99;

        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string QuestAssetPath = DataFolder + "/SO_Quest_Barn.asset";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";

        // 의뢰 묶음 하나: 줄마다 아이템과 수, 그리고 재화. 게시판 창의 줄은 넷이다.
        private const string QuestId = "Barn";
        private const int QuestCoins = 500;
        private const int QuestCropKeepFromDay = 5;
        private const int QuestWildKeepFromDay = 4;
        private const int QuestRowCount = 4;

        // 게시판은 Village 의 왼쪽 집 벽 (6, 17) 에 있고 고양이는 그 아래 (6, 16) 에 선다.
        private const int BoardCellX = 6;
        private const int BoardCellY = 17;
        private const int BesideBoardCellY = 16;
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string QuestBoardTileName = "TILE_QuestBoard";

        // 게시판이 벽의 자리에 놓여 Village 의 걸을 수 있는 칸은 게시판과 상관없다 (빈 풀밭을 소품으로 채운 뒤(M10b S4h)에 잰 값).
        private const int VillageWalkableCellCount = 631;

        // 지역은 넷이다: Village, Farm, Home, Ranch.
        private const string RanchId = "Ranch";
        private const int RegionCount = 4;
        private const string WildSettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string AnimalAssetPrefix = DataFolder + "/SO_Animal_";
        private const string GroundPath = "Grid/Ground";
        private const string GateClosedTileName = "TILE_GateClosed";
        private const string PortalTileName = "TILE_Portal";
        private const string GrassTileName = "TILE_Grass";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromRanchSpawnId = "FromRanch";
        private const string UnknownRegionId = "Nowhere";

        // Farm 의 큰길 동쪽 끝 (29, 8) 이 목장으로 가는 문이고, 그 앞 (28, 8) 이 목장에서 돌아오는 자리다.
        // 문은 나무가 있던 칸이라 닫힌 프리팹의 걸을 수 있는 칸은 문이 없을 때와 같고, 문이 열린 인스턴스는 한 칸 많다.
        // 걸을 수 있는 칸의 수는 빈 풀밭을 소품으로 채운 뒤(M10b S4h)에 잰 값이다.
        private const int GateCellX = 29;
        private const int BesideGateCellX = 28;
        private const int GateCellY = 8;
        private const int FarmWalkableCellCount = 347;
        private const int OpenFarmWalkableCellCount = 348;

        // Ranch 의 포털 (0, 7) 과 그 옆의 기본 스폰 (1, 7).
        private const int RanchPortalCellX = 0;
        private const int RanchSpawnCellX = 1;
        private const int RanchRoadCellY = 7;
        private const int RanchWalkableCellCount = 216;

        // 동물은 셋이다: 닭 둘과 소 하나. 번호가 저장 순서다.
        private const string ChickenId = "Chicken";
        private const string CowId = "Cow";
        private const string AnimalSpriteNamePrefix = "SPR_Animal_";
        private const string PaintedAnimalSpritePrefix = "SPR_Animal";
        private const string PaintedAnimalSpriteSuffix = "_Stand";
        // 모든 단계의 동물을 합친 수와, 축사의 단계마다 있는 동물의 수 (M11: 3 → 5 → 8).
        private const int AnimalCount = 8;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;
        private const int BaseAnimalCount = 3;
        private const int FirstLevelAnimalCount = 5;
        // 보이는 키 (칸. 사용자 결정 §9 181): 닭은 0.7 칸의 고양이보다 작고 소는 크다.
        private const float ChickenHeight = 0.5f;
        private const float CowHeight = 0.95f;

        // 탭해야 하는 칸은 핫바의 판과 시계의 판에 가리지 않는 줄에 있고, 포털에서 두 칸 이상 떨어져 있다.
        // 카메라가 지도 끝에서 멈추므로 아래 끝 세 줄과 위 끝 두 줄이 가린다.
        private const int MinRanchCellY = 3;
        private const int TopCoveredRows = 2;
        private const int MinPortalDistance = 2;

        // Application.dataPath 아래의 그림 파일.
        private const string RanchSpriteFilesFolder = "_Project/Art/Sprites/Ranch";
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string PngExtension = ".png";

        [Test]
        public void Catalog_EggAndMilk_AreProduceAtDesignIndexesWithPrices()
        {
            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            AssertProduct(catalog, EggIndex, EggId, EggSellPrice);
            AssertProduct(catalog, MilkIndex, MilkId, MilkSellPrice);
        }

        [TestCase("Mochi", GiftTaste.Liked, GiftTaste.Liked)]
        [TestCase("Nabi", GiftTaste.Liked, GiftTaste.Neutral)]
        [TestCase("Kkami", GiftTaste.Neutral, GiftTaste.Liked)]
        public void Residents_Tastes_IncludeAnimalGoods(string residentId, GiftTaste eggTaste, GiftTaste milkTaste)
        {
            string path = ResidentAssetPrefix + residentId + AssetExtension;
            ResidentDefinition resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsTrue(resident != null, "주민 정의가 없다: " + path);

            Assert.AreEqual(eggTaste, resident.GetTaste(EggId), residentId + " 에게 " + EggId);
            Assert.AreEqual(milkTaste, resident.GetTaste(MilkId), residentId + " 에게 " + MilkId);
        }

        [Test]
        public void Quest_Barn_MatchesDesignTable()
        {
            QuestDefinition quest = LoadQuest();
            string[] itemIds = { "Catnip", "Carrot", "Minnow", "Clover" };
            int[] counts = { 10, 10, 5, 5 };
            int[] keepFromDays = { QuestCropKeepFromDay, QuestCropKeepFromDay, QuestWildKeepFromDay, QuestWildKeepFromDay };

            Assert.AreEqual(QuestId, quest.Id);
            Assert.AreEqual(itemIds.Length, quest.EntryCount, "의뢰의 줄 수");
            for (int i = 0; i < itemIds.Length; i++)
            {
                ItemDefinition item = quest.GetItem(i);
                Assert.IsTrue(item != null, "의뢰의 줄에 아이템이 없다: " + itemIds[i]);
                Assert.AreEqual(itemIds[i], item.Id, "의뢰의 줄 순서나 아이템이 다르다");
                Assert.AreEqual(counts[i], quest.GetCount(i), itemIds[i] + " 의 필요 수");
                Assert.AreEqual(keepFromDays[i], quest.GetKeepFromDay(i), "게시판을 보기만 한 사람의 상자가 남기기 시작하는 날: " + itemIds[i]);
            }

            Assert.AreEqual(QuestCoins, quest.Coins, "의뢰의 재화");
        }

        [Test]
        public void Quest_WildGoods_AreKeptByTheDayTheGuideShowsTheBoard()
        {
            // 안내는 그날부터 들의 것을 모으라 한다. 상자가 하루라도 늦게 남기면 모으다 말고 농장에 온 사람의 것을 다 판다 (고침 7).
            QuestDefinition quest = LoadQuest();
            WildSettings wild = AssetDatabase.LoadAssetAtPath<WildSettings>(PlaceholderWorldBuilder.DataFolder + "/SO_WildSettings_Main.asset");
            GuideSettings guide = AssetDatabase.LoadAssetAtPath<GuideSettings>(PlaceholderGuide.SettingsAssetPath);
            int boardDay = 0;
            for (int i = 0; i < guide.GoalCount; i++)
            {
                boardDay = guide.GetGoal(i).Kind == GuideGoalKind.SeeBoard ? guide.GetGoal(i).FromDay : boardDay;
            }

            Assert.Greater(boardDay, 0, "전제: 게시판을 보이는 날이 있다");
            int wilds = 0;
            for (int i = 0; i < quest.EntryCount; i++)
            {
                if (wild.TryFindWild(quest.GetItem(i).Id, out _, out _))
                {
                    wilds++;
                    Assert.LessOrEqual(quest.GetKeepFromDay(i), boardDay, quest.GetItem(i).Id);
                }
            }

            Assert.Greater(wilds, 0, "전제: 의뢰에 들의 것이 있다");
        }

        [TestCase(new[] { 5, 5, 4, 4 }, true)]
        [TestCase(new[] { 0, 0, 0, 0 }, true)]
        [TestCase(new[] { 5, 5, 5, 4 }, false, TestName = "ValidateQuest_FishKeptTooLate_Throws")]
        [TestCase(new[] { 5, 5, 4, 5 }, false, TestName = "ValidateQuest_ForageKeptTooLate_Throws")]
        [TestCase(new[] { -1, 5, 4, 4 }, false, TestName = "ValidateQuest_NegativeDay_Throws")]
        [TestCase(new[] { 5, 5, 4 }, false, TestName = "ValidateQuest_MissingDay_Throws")]
        public void ValidateQuest_KeepingDays(int[] keepFromDays, bool isValid)
        {
            PlaceholderRanch.QuestSpec real = PlaceholderRanch.CreateQuest();
            var spec = new PlaceholderRanch.QuestSpec(real.Id, real.ItemIds, real.Counts, real.Coins, keepFromDays);
            TestDelegate validate = () => PlaceholderRanch.ValidateQuest(spec, PlaceholderRanch.CreateProducts());
            if (isValid)
            {
                Assert.DoesNotThrow(validate);
            }
            else
            {
                Assert.Throws<InvalidOperationException>(validate);
            }
        }

        [Test]
        public void Quest_Items_AreCatalogProduceAndNotAnimalGoods()
        {
            QuestDefinition quest = LoadQuest();
            ItemCatalog catalog = LoadCatalog();

            Assert.LessOrEqual(quest.EntryCount, QuestRowCount, "의뢰의 줄이 게시판 창의 줄보다 많다");
            for (int i = 0; i < quest.EntryCount; i++)
            {
                ItemDefinition item = quest.GetItem(i);
                Assert.IsTrue(item != null, "의뢰의 줄에 아이템이 없다");
                Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없는 아이템이다: " + item.Id);
                Assert.AreSame(found, item, item.Id + " 가 카탈로그의 것과 다른 에셋이다");
                Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");

                // 축사의 산출물은 의뢰를 완수해야 얻는다. 의뢰가 그것을 달라고 하면 끝낼 수 없다.
                Assert.AreNotEqual(EggId, item.Id);
                Assert.AreNotEqual(MilkId, item.Id);
            }
        }

        [Test]
        public void Village_QuestBoard_IsBlockedInteractableAtDesignCell()
        {
            var boardCell = new Vector2Int(BoardCellX, BoardCellY);
            var standingCell = new Vector2Int(BoardCellX, BesideBoardCellY);
            Region region = InstantiateRegion(VillageId);
            try
            {
                QuestBoard[] boards = region.GetComponentsInChildren<QuestBoard>(true);
                Assert.AreEqual(1, boards.Length, "Village 의 게시판 수");
                Assert.AreEqual(boardCell, region.WorldToCell(boards[0].transform.position), "게시판의 칸");

                // 막힌 칸의 대상이다. 고양이는 옆 칸에 서서 쓴다.
                Assert.IsFalse(region.WalkGrid.IsWalkable(boardCell), "게시판의 칸은 걸을 수 없어야 한다");
                Assert.IsTrue(region.TryGetInteractableAt(boardCell, out Interactable found), "게시판의 칸에 상호작용 대상이 없다");
                Assert.AreSame(boards[0], found);

                Transform obstacles = region.transform.Find(ObstaclesPath);
                Assert.IsTrue(obstacles != null, "Village 의 프리팹에 오브젝트가 없다: " + ObstaclesPath);
                TileBase tile = obstacles.GetComponent<Tilemap>().GetTile(new Vector3Int(BoardCellX, BoardCellY, 0));
                Assert.IsTrue(tile != null, "게시판의 칸에 장애물 타일이 없다");
                Assert.AreEqual(QuestBoardTileName, tile.name);

                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Village 에 기본 스폰 지점이 없다");
                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(region.WalkGrid, region.WorldToCell(spawn), standingCell, path),
                    "기본 스폰에서 게시판 아래 칸까지 길이 없다");

                // 옆 칸이 포털이면 다가가다 지역이 바뀐다.
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var neighbour = new Vector2Int(boardCell.x + dx, boardCell.y + dy);
                        Assert.IsFalse(region.TryGetPortalAt(neighbour, out _), "게시판의 옆 칸에 포털이 있다: " + neighbour);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Regions_QuestBoard_ExistsOnlyInVillage()
        {
            string[] regionIds = { VillageId, FarmId, HomeId };
            int[] boardCounts = { 1, 0, 0 };
            for (int i = 0; i < regionIds.Length; i++)
            {
                Region region = InstantiateRegion(regionIds[i]);
                try
                {
                    Assert.AreEqual(
                        boardCounts[i], region.GetComponentsInChildren<QuestBoard>(true).Length, regionIds[i] + " 의 게시판 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Village_WalkableCellCount_IsUnchanged()
        {
            Region region = InstantiateRegion(VillageId);
            try
            {
                Assert.AreEqual(VillageWalkableCellCount, CountWalkableCells(region.WalkGrid), "Village 의 걸을 수 있는 칸");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void World_ContainsRanch_OutdoorWithoutSoilWaterOrInteractables()
        {
            WorldDefinition world = LoadWorld();
            Assert.AreEqual(RegionCount, world.RegionCount, "월드의 지역 수");
            Assert.IsTrue(world.TryGetRegion(RanchId, out RegionDefinition ranch), "지역이 없다: " + RanchId);

            // 바깥이라 계절의 색과 날씨가 그대로 적용된다. 밭일, 낚시, 채집의 탭이 걸릴 것이 없다.
            Assert.IsFalse(ranch.IsIndoor, "Ranch 는 바깥 지역이다");
            Assert.AreEqual(0, ranch.GetSoilCellCount(ranch.MaxSoilLevel), "Ranch 의 흙 칸");
            Assert.AreEqual(0, ranch.WaterCellCount, "Ranch 의 물 칸");

            var wilds = AssetDatabase.LoadAssetAtPath<WildSettings>(WildSettingsAssetPath);
            Assert.IsTrue(wilds != null, "에셋이 없다: " + WildSettingsAssetPath);
            for (int i = 0; i < wilds.ForageSpotCount; i++)
            {
                Assert.AreNotEqual(RanchId, wilds.GetForageRegionId(i), "Ranch 에 채집 자리가 있다: 자리 " + i);
            }

            // 동물과 산출물은 프리팹이 아니라 Game 씬의 것이다.
            Region region = InstantiateRegion(RanchId);
            try
            {
                Assert.AreEqual(0, region.GetComponentsInChildren<Interactable>(true).Length, "Ranch 의 프리팹에 상호작용 대상이 있다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Ranch_Prefab_Has107WalkableCellsAndOnePortalToFarm()
        {
            var portalCell = new Vector2Int(RanchPortalCellX, RanchRoadCellY);
            var spawnCell = new Vector2Int(RanchSpawnCellX, RanchRoadCellY);
            Region region = InstantiateRegion(RanchId);
            try
            {
                Assert.AreEqual(RanchWalkableCellCount, CountWalkableCells(region.WalkGrid), "Ranch 의 걸을 수 있는 칸");

                RegionPortal[] portals = region.GetComponentsInChildren<RegionPortal>(true);
                Assert.AreEqual(1, portals.Length, "Ranch 의 포털 수");
                Assert.AreEqual(portalCell, region.WorldToCell(portals[0].transform.position), "Ranch 의 포털의 칸");
                Assert.IsTrue(region.TryGetPortalAt(portalCell, out RegionPortal registered), "Ranch 의 포털이 Region 의 목록에 없다");
                Assert.AreSame(portals[0], registered);
                Assert.AreEqual(FarmId, registered.TargetRegionId);
                Assert.AreEqual(FromRanchSpawnId, registered.TargetSpawnId);
                Assert.IsTrue(region.WalkGrid.IsWalkable(portalCell), "Ranch 의 포털은 언제나 열려 있어야 한다");

                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Ranch 에 기본 스폰 지점이 없다");
                Assert.AreEqual(spawnCell, region.WorldToCell(spawn), "Ranch 의 기본 스폰의 칸");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Farm_Gate_IsBlockedPortalToRanchAtDesignCell()
        {
            var gateCell = new Vector2Int(GateCellX, GateCellY);
            Region region = InstantiateRegion(FarmId);
            try
            {
                Assert.IsTrue(region.TryGetPortalAt(gateCell, out RegionPortal gate), "Farm 의 문 칸에 포털이 없다");
                Assert.AreEqual(RanchId, gate.TargetRegionId);
                Assert.AreEqual(FromFarmSpawnId, gate.TargetSpawnId);

                // 프리팹은 닫힌 채다. 그 칸에 도착할 길이 없어 포털이 쓰이지 않는다.
                Assert.IsFalse(region.WalkGrid.IsWalkable(gateCell), "닫힌 문의 칸은 걸을 수 없어야 한다");
                Assert.AreEqual(GateClosedTileName, TileNameAt(region, ObstaclesPath, gateCell), "문 칸의 장애물 타일");
                Assert.AreEqual(PortalTileName, TileNameAt(region, GroundPath, gateCell), "문 칸의 바닥 타일");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Farm_WalkableCellCount_IsUnchanged()
        {
            var besideGate = new Vector2Int(BesideGateCellX, GateCellY);
            Region region = InstantiateRegion(FarmId);
            try
            {
                Assert.AreEqual(FarmWalkableCellCount, CountWalkableCells(region.WalkGrid), "Farm 의 걸을 수 있는 칸");
                Assert.IsTrue(region.WalkGrid.IsWalkable(besideGate), "문 앞의 칸을 걸을 수 없다");
                Assert.IsTrue(region.TryGetSpawnPosition(FromRanchSpawnId, out Vector3 spawn), "Farm 에 스폰 지점이 없다: " + FromRanchSpawnId);
                Assert.AreEqual(besideGate, region.WorldToCell(spawn), FromRanchSpawnId + " 스폰의 칸");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Region_OpenPortalTo_AfterWalkGridBuilt_MakesGateWalkableAndReachable()
        {
            var gateCell = new Vector2Int(GateCellX, GateCellY);
            Region region = InstantiateRegion(FarmId);
            try
            {
                // 격자를 먼저 만들어 둔다. 문을 열면 이미 만든 격자의 그 칸이 고쳐져야 한다.
                Assert.IsFalse(region.WalkGrid.IsWalkable(gateCell), "전제: 닫힌 문의 칸은 걸을 수 없다");

                Assert.IsTrue(region.OpenPortalTo(RanchId), "목장으로 가는 포털을 열지 못했다");

                Assert.IsTrue(region.WalkGrid.IsWalkable(gateCell), "문을 열었는데 그 칸을 걸을 수 없다");
                Assert.AreEqual(OpenFarmWalkableCellCount, CountWalkableCells(region.WalkGrid), "문이 열린 Farm 의 걸을 수 있는 칸");
                Assert.IsNull(TileNameAt(region, ObstaclesPath, gateCell), "문을 열었는데 장애물 타일이 남아 있다");

                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Farm 에 기본 스폰 지점이 없다");
                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(region.WalkGrid, region.WorldToCell(spawn), gateCell, path),
                    "기본 스폰에서 열린 문까지 길이 없다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Region_OpenPortalTo_BeforeWalkGridBuilt_MakesGateWalkable()
        {
            var gateCell = new Vector2Int(GateCellX, GateCellY);
            Region region = InstantiateRegion(FarmId);
            try
            {
                // 격자를 읽기 전에 연다. 격자는 처음 읽을 때 타일에서 만들어진다.
                Assert.IsTrue(region.OpenPortalTo(RanchId), "목장으로 가는 포털을 열지 못했다");

                Assert.IsTrue(region.WalkGrid.IsWalkable(gateCell), "문을 열었는데 그 칸을 걸을 수 없다");
                Assert.IsTrue(region.OpenPortalTo(RanchId), "이미 열린 문을 다시 열면 true 여야 한다");
                Assert.IsTrue(region.WalkGrid.IsWalkable(gateCell), "다시 열었더니 문이 닫혔다");
                Assert.AreEqual(OpenFarmWalkableCellCount, CountWalkableCells(region.WalkGrid), "문이 열린 Farm 의 걸을 수 있는 칸");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Region_OpenPortalTo_UnknownTarget_ReturnsFalseAndChangesNothing()
        {
            var gateCell = new Vector2Int(GateCellX, GateCellY);
            Region farm = InstantiateRegion(FarmId);
            try
            {
                Assert.AreEqual(FarmWalkableCellCount, CountWalkableCells(farm.WalkGrid), "전제: 닫힌 Farm 의 걸을 수 있는 칸");

                Assert.IsFalse(farm.OpenPortalTo(UnknownRegionId), "없는 지역으로 가는 포털을 열었다");
                Assert.IsFalse(farm.OpenPortalTo(null), "지역 id 없이 포털을 열었다");

                Assert.AreEqual(FarmWalkableCellCount, CountWalkableCells(farm.WalkGrid), "아무것도 열지 않았는데 걸을 수 있는 칸이 바뀌었다");
                Assert.AreEqual(GateClosedTileName, TileNameAt(farm, ObstaclesPath, gateCell), "문 칸의 장애물 타일");
            }
            finally
            {
                Object.DestroyImmediate(farm.gameObject);
            }

            // Village 에는 목장으로 가는 포털이 없다.
            Region village = InstantiateRegion(VillageId);
            try
            {
                Assert.IsFalse(village.OpenPortalTo(RanchId), "Village 에서 목장으로 가는 포털을 열었다");
                Assert.AreEqual(VillageWalkableCellCount, CountWalkableCells(village.WalkGrid), "Village 의 걸을 수 있는 칸");
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }
        }

        [Test]
        public void FarmAndRanch_AreConnectedBothWays()
        {
            var besideGate = new Vector2Int(BesideGateCellX, GateCellY);
            var ranchSpawnCell = new Vector2Int(RanchSpawnCellX, RanchRoadCellY);
            Region farm = InstantiateRegion(FarmId);
            Region ranch = null;
            try
            {
                ranch = InstantiateRegion(RanchId);

                Assert.IsTrue(farm.TryGetSpawnPosition(FromRanchSpawnId, out Vector3 farmArrival), "Farm 에 스폰 지점이 없다: " + FromRanchSpawnId);
                Assert.AreEqual(besideGate, farm.WorldToCell(farmArrival), "목장에서 돌아오는 칸");
                Assert.IsTrue(ranch.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 ranchArrival), "Ranch 에 스폰 지점이 없다: " + FromFarmSpawnId);
                Assert.AreEqual(ranchSpawnCell, ranch.WorldToCell(ranchArrival), "목장에 들어서는 칸");

                // 도착한 칸이 포털이면 넘어오자마자 되돌아간다.
                Assert.IsFalse(farm.TryGetPortalAt(besideGate, out _), "Farm 의 도착 칸에 포털이 있다");
                Assert.IsFalse(ranch.TryGetPortalAt(ranchSpawnCell, out _), "Ranch 의 도착 칸에 포털이 있다");
            }
            finally
            {
                Object.DestroyImmediate(farm.gameObject);
                if (ranch != null)
                {
                    Object.DestroyImmediate(ranch.gameObject);
                }
            }
        }

        [Test]
        public void Settings_Animals_MatchDesignTable()
        {
            RanchSettings settings = LoadSettings();

            // 앞의 셋은 M7a 의 자리 그대로다 (번호가 저장 순서라 바꾸지 않는다). 뒤의 다섯은 M11 이 끝에 붙였다: 축사 1 에 닭 +1, 소 +1, 축사 2 에 닭 +1, 소 +2.
            string[] animalIds = { ChickenId, ChickenId, CowId, ChickenId, CowId, ChickenId, CowId, CowId };
            Vector2Int[] animalCells =
            {
                new Vector2Int(5, 10), new Vector2Int(8, 10), new Vector2Int(17, 9), new Vector2Int(5, 12), new Vector2Int(20, 7),
                new Vector2Int(8, 12), new Vector2Int(17, 5), new Vector2Int(20, 5),
            };
            Vector2Int[] productCells =
            {
                new Vector2Int(5, 9), new Vector2Int(8, 9), new Vector2Int(17, 8), new Vector2Int(5, 11), new Vector2Int(20, 6),
                new Vector2Int(8, 11), new Vector2Int(17, 4), new Vector2Int(20, 4),
            };
            int[] levels = { BaseLevel, BaseLevel, BaseLevel, FirstLevel, FirstLevel, SecondLevel, SecondLevel, SecondLevel };

            Assert.AreEqual(RanchId, settings.RegionId);
            Assert.AreEqual(AnimalCount, settings.AnimalCount, "동물의 수");
            for (int i = 0; i < AnimalCount; i++)
            {
                AnimalDefinition animal = settings.GetAnimal(i);
                Assert.IsTrue(animal != null, "자리에 동물이 없다: " + i);
                Assert.AreEqual(animalIds[i], animal.Id, "동물의 순서나 종이 다르다: " + i);
                Assert.AreEqual(animalCells[i], settings.GetAnimalCell(i), "동물의 칸: " + i);
                Assert.AreEqual(productCells[i], settings.GetProductCell(i), "산출물의 칸: " + i);
                Assert.AreEqual(levels[i], settings.GetAnimalLevel(i), "동물이 오는 단계: " + i);
            }
        }

        [Test]
        public void Settings_AnimalCount_GrowsThreeFiveEightWithTheBarnLevel()
        {
            RanchSettings settings = LoadSettings();

            Assert.AreEqual(BaseAnimalCount, settings.GetAnimalCount(BaseLevel), "넓히지 않은 축사");
            Assert.AreEqual(FirstLevelAnimalCount, settings.GetAnimalCount(FirstLevel), "축사 1");
            Assert.AreEqual(AnimalCount, settings.GetAnimalCount(SecondLevel), "축사 2");
            Assert.AreEqual(AnimalCount, settings.GetAnimalCount(SecondLevel + 1), "끝 단계를 넘는 수는 전부다");
            Assert.AreEqual(0, settings.GetAnimalCount(BaseLevel - 1), "음수 단계에는 아무도 없다");

            // 단계는 번호를 따라 줄지 않는다. 그래서 어느 단계에서든 있는 동물은 앞에서부터 이어진 번호다 (일꾼과 저장이 그 앞쪽만 센다).
            for (int i = 1; i < settings.AnimalCount; i++)
            {
                Assert.GreaterOrEqual(settings.GetAnimalLevel(i), settings.GetAnimalLevel(i - 1), "단계가 번호를 따라 줄었다: " + i);
                Assert.LessOrEqual(settings.GetAnimalLevel(i), settings.GetAnimalLevel(i - 1) + 1, "단계를 건너뛰었다: " + i);
            }

            Assert.AreEqual(BaseLevel, settings.GetAnimalLevel(0), "첫 동물은 처음부터 있다");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => settings.GetAnimalLevel(AnimalCount));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => settings.GetAnimalLevel(-1));
        }

        [Test]
        public void Animals_ChickenAndCow_HaveSpriteProductAndHeight()
        {
            ItemCatalog catalog = LoadCatalog();

            AssertAnimal(catalog, ChickenId, EggId, ChickenHeight);
            AssertAnimal(catalog, CowId, MilkId, CowHeight);
        }

        [Test]
        public void Settings_Cells_AreWalkableGrassAwayFromPortalsInTappableRows()
        {
            RanchSettings settings = LoadSettings();
            Region region = InstantiateRegion(RanchId);
            try
            {
                var cells = new List<Vector2Int>();
                for (int i = 0; i < settings.AnimalCount; i++)
                {
                    cells.Add(settings.GetAnimalCell(i));
                    cells.Add(settings.GetProductCell(i));
                }

                Assert.AreEqual(AnimalCount * 2, cells.Count, "동물과 산출물의 칸 수");
                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Ranch 에 기본 스폰 지점이 없다");
                Vector2Int start = region.WorldToCell(spawn);
                RegionPortal[] portals = region.GetComponentsInChildren<RegionPortal>(true);
                var pathfinder = new GridPathfinder();
                var path = new List<Vector2Int>();
                for (int i = 0; i < cells.Count; i++)
                {
                    Vector2Int cell = cells[i];
                    Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "걸을 수 없는 칸이다: " + cell);
                    Assert.AreEqual(GrassTileName, TileNameAt(region, GroundPath, cell), "풀이 아닌 칸이다: " + cell);
                    Assert.AreEqual(i, cells.IndexOf(cell), "같은 칸이 둘이다: " + cell);

                    // 핫바의 판과 시계의 판에 가리지 않는 줄.
                    Assert.GreaterOrEqual(cell.y, MinRanchCellY, "핫바에 가리는 줄이다: " + cell);
                    Assert.LessOrEqual(cell.y, region.WalkGrid.Height - 1 - TopCoveredRows, "시계에 가리는 줄이다: " + cell);

                    foreach (RegionPortal portal in portals)
                    {
                        Vector2Int portalCell = region.WorldToCell(portal.transform.position);
                        int distance = Mathf.Max(Mathf.Abs(cell.x - portalCell.x), Mathf.Abs(cell.y - portalCell.y));
                        Assert.GreaterOrEqual(distance, MinPortalDistance, "포털 " + portalCell + " 에 너무 가깝다: " + cell);
                    }

                    Assert.IsTrue(
                        pathfinder.TryFindPath(region.WalkGrid, start, cell, path),
                        "기본 스폰 " + start + " 에서 갈 수 없다: " + cell);
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Settings_ProductCells_AreNextToTheirAnimal()
        {
            RanchSettings settings = LoadSettings();

            Assert.AreEqual(AnimalCount, settings.AnimalCount, "동물의 수");
            for (int i = 0; i < settings.AnimalCount; i++)
            {
                Vector2Int animalCell = settings.GetAnimalCell(i);
                Vector2Int productCell = settings.GetProductCell(i);
                int distance = Mathf.Max(Mathf.Abs(productCell.x - animalCell.x), Mathf.Abs(productCell.y - animalCell.y));
                Assert.AreEqual(1, distance, "산출물의 칸이 동물의 옆 칸이 아니다: " + animalCell + ", " + productCell);
            }
        }

        [Test]
        public void RanchArt_Files_DifferFromEachOtherAndFromBaseTiles()
        {
            // 임시 그림 다섯 장과 (산출물 둘의 아이콘은 화풍 그림이라 PaintedIconAssetTests 가, 동물과 하트의 화풍 그림은 PaintedCreatureAssetTests 가 본다), 그것이 놓이는 둘레의 기존 타일 다섯 장. 게시판은 벽과, 닫힌 문은 풀·나무·울타리·포털과 달라야 구분된다.
            var files = new List<string>
            {
                RanchSpriteFilesFolder + "/" + AnimalSpriteNamePrefix + ChickenId + PngExtension,
                RanchSpriteFilesFolder + "/" + AnimalSpriteNamePrefix + CowId + PngExtension,
                RanchSpriteFilesFolder + "/SPR_Ranch_Heart" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_QuestBoard" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_GateClosed" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_Wall" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_Tree" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_Grass" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_Fence" + PngExtension,
                TileSpriteFilesFolder + "/SPR_Tile_Portal" + PngExtension,
            };

            AssertFilesDiffer(files);
        }

        // 축사의 산출물은 수확물과 같은 종류다: 출하하고 선물한다. 사지 못하고, 가방에 없이 시작하고, 작물을 가리키지 않는다.
        private static void AssertProduct(ItemCatalog catalog, int index, string id, int sellPrice)
        {
            ItemDefinition item = catalog.GetItem(index);
            Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + id);
            Assert.AreEqual(id, item.Id, "카탈로그의 순서나 id 가 다르다");
            Assert.AreEqual(ItemKind.Produce, item.Kind, id + " 의 종류");
            Assert.AreEqual(ProductMaxStack, item.MaxStack, id + " 의 최대 묶음");
            Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");
            Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
            Assert.AreEqual(sellPrice, item.SellPrice, id + " 의 파는 값");
            Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
            Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
            Assert.AreEqual(IconNamePrefix + id, item.Icon.name);

            Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition found), "아이템을 찾지 못했다: " + id);
            Assert.AreSame(item, found, id);
        }

        // 동물의 종: 그림, 산출물(카탈로그의 그 아이템), 보이는 키.
        private static void AssertAnimal(ItemCatalog catalog, string animalId, string productId, float height)
        {
            string path = AnimalAssetPrefix + animalId + AssetExtension;
            var animal = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(path);
            Assert.IsTrue(animal != null, "에셋이 없다: " + path);

            Assert.AreEqual(animalId, animal.Id);
            Assert.IsTrue(animal.Sprite != null, animalId + " 에 그림이 없다");
            Assert.AreEqual(PaintedAnimalSpritePrefix + animalId + PaintedAnimalSpriteSuffix, animal.Sprite.name);
            Assert.IsTrue(animal.Product != null, animalId + " 에 산출물이 없다");
            Assert.IsTrue(catalog.TryGetItem(productId, out ItemDefinition product), "카탈로그에 없는 아이템이다: " + productId);
            Assert.AreSame(product, animal.Product, animalId + " 의 산출물이 카탈로그의 " + productId + " 가 아니다");
            Assert.AreEqual(height, animal.Height, animalId + " 의 키");
        }

        // 지역 인스턴스의 그 층에서 그 칸의 타일 이름. 타일이 없으면 null.
        private static string TileNameAt(Region region, string layerPath, Vector2Int cell)
        {
            Transform layer = region.transform.Find(layerPath);
            Assert.IsTrue(layer != null, region.Id + " 의 프리팹에 오브젝트가 없다: " + layerPath);
            TileBase tile = layer.GetComponent<Tilemap>().GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : null;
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

        private static int CountWalkableCells(WalkGrid grid)
        {
            int count = 0;
            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid.IsWalkable(grid.FromIndex(i)))
                {
                    count++;
                }
            }

            return count;
        }

        // 지역 프리팹을 띄운다. 부른 쪽이 finally 에서 DestroyImmediate 한다.
        private static Region InstantiateRegion(string regionId)
        {
            WorldDefinition world = LoadWorld();
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "지역이 없다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, regionId + " 에 프리팹이 없다");
            return Object.Instantiate(definition.Prefab);
        }

        private static WorldDefinition LoadWorld()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            return world;
        }

        private static RanchSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RanchSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static QuestDefinition LoadQuest()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestAssetPath);
            Assert.IsTrue(quest != null, "에셋이 없다: " + QuestAssetPath);
            return quest;
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }
    }
}
