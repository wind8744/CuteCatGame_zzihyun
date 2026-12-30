using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 경제 에셋(값, 재화 상한, 오프라인 하루, 출하 상자와 가게 좌판의 자리, 임시 그림)이 제품 결정과 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class EconomyAssetTests
    {
        private const string CatalogAssetPath = "Assets/_Project/Data/SO_ItemCatalog_Main.asset";
        private const string GameSettingsAssetPath = "Assets/_Project/Data/SO_GameSettings_Main.asset";
        private const string DaySettingsAssetPath = "Assets/_Project/Data/SO_DaySettings_Main.asset";
        private const string WorldAssetPath = "Assets/_Project/Data/SO_World_Main.asset";
        private const string CoinIconAssetPath = "Assets/_Project/Art/Sprites/Items/SPR_Icon_Coin.png";
        private const string TilesFolder = "Assets/_Project/Art/Tiles/";
        private const string AssetExtension = ".asset";

        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string GrassTileName = "TILE_Grass";
        private const string ShippingBinTileName = "TILE_ShippingBin";
        private const string ShopStallTileName = "TILE_ShopStall";
        private const string ShippingBinSpriteName = "SPR_Tile_ShippingBin";
        private const string ShopStallSpriteName = "SPR_Tile_ShopStall";

        // 상자와 좌판의 컴포넌트. 이 픽스처는 두 타입의 멤버를 쓰지 않으므로 이름으로 찾아 Interactable 로 다룬다.
        private const string ShippingBinTypeName = "CatGames.CatVillage.Gameplay.ShippingBin";
        private const string SeedShopTypeName = "CatGames.CatVillage.Gameplay.SeedShop";
        private const string ShippingBinObjectName = "ShippingBin";
        private const string SeedShopObjectName = "SeedShop";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromHomeSpawnId = "FromHome";
        private const string UnknownItemId = "Ghost";

        private const int ItemCount = 62;

        // 카탈로그의 끝 여섯은 공방의 가공품 셋, 그것을 쓰는 요리 둘 (M11b), 집들이 깔개 (M10h) 다. 다른 가구 스물넷은 그 앞에서 끝난다.
        private const int TailCount = 6;

        // 카탈로그의 끝에 놓인 축제 가구의 수와, 그 바로 앞에 놓인 도감의 기념 가구의 수.
        private const int FestivalCount = 8;
        private const int TrophyCount = 8;

        private const int SeedCount = 6;
        private const int MaxCoins = 999999;
        private const int AwayDaySeconds = 1800;
        private const int MaxAwayDays = 3;

        // 재화 상한이 에셋 파일에 쓰인 모양. 뒤에 값이 붙는다.
        private const string MaxCoinsFieldPrefix = "_maxCoins: ";

        // 칸 좌표는 빌더의 지도(PlaceholderRegions)에서 왼쪽 아래를 (0, 0) 으로 센 값이다.
        // 출하 상자는 Farm 의 집 오른쪽 옆, 가게 좌판은 Village 의 왼쪽 집 앞 길가다.
        private const int BinCellX = 24;
        private const int BinCellY = 4;
        private const int StallCellX = 5;
        private const int StallCellY = 13;

        // PlayerController 와 같은 값: 막힌 칸을 탭했을 때 걸을 수 있는 칸을 찾는 최대 거리와, 대상에 닿았다고 보는 거리 (칸).
        private const int MaxSnapRadius = 4;
        private const int InteractRange = 1;

        // 씨앗의 파는 값은 사는 값을 이 수로 나눈 몫이다 (절반, 나머지는 버린다).
        private const int SeedSellDivisor = 2;

        [Test]
        public void Catalog_Prices_MatchProductDecisions()
        {
            string[] ids =
            {
                "CatnipSeeds", "CarrotSeeds", "PumpkinSeeds", "Catnip", "Carrot", "Pumpkin",
                "TomatoSeeds", "RadishSeeds", "CabbageSeeds", "Tomato", "Radish", "Cabbage",
                "FishingRod",
                "Minnow", "Carp", "Catfish", "Trout", "Smelt",
                "Dandelion", "Clover", "Berry", "Acorn", "Mushroom", "Pinecone",
                "Egg", "Milk",
                "FishSkewer", "Salad", "HotPot", "Pudding", "CatnipCookie", "CarrotCake",
                "Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree",
                "TrophyCrops", "TrophyFish", "TrophyForage", "TrophyRanch",
                "TrophyDishes", "TrophyFurniture", "TrophyPets", "TrophyResidents",
                "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
                "Cheese", "PickledEgg", "AgedCheese", "CheeseOmelet", "EggSalad",
                "WelcomeRug",
            };
            int[] buyPrices =
            {
                10, 20, 40, 0, 0, 0, 30, 15, 50, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0,
                0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0,
                0,
            };
            int[] sellPrices =
            {
                5, 10, 20, 25, 60, 130, 15, 7, 25, 100, 35, 170, 0,
                3, 7, 9, 8, 4, 8, 10, 15, 12, 18, 10,
                30, 80,
                13, 65, 80, 165, 120, 345,
                75, 150, 100, 125, 95, 16, 148, 58,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                150, 70, 300, 315, 360,
                0,
            };

            // 가구의 끝의 여덟은 축제 가구, 그 앞의 여덟은 도감의 기념 가구다 (그 뒤의 여섯은 공방의 가공품과 그 요리, 집들이 깔개다). 둘 다 사지도 팔지도 못한다
            // (기념 가구는 출하하고 다시 받아 재화를 불릴 수 없고, 축제 가구는 표가 재화로 새지 않는다).
            var rewardIds = new HashSet<string>();
            for (int i = ItemCount - TailCount - FestivalCount - TrophyCount; i < ItemCount - TailCount - FestivalCount; i++)
            {
                rewardIds.Add(ids[i]);
            }

            for (int i = ItemCount - TailCount - FestivalCount; i < ItemCount - TailCount; i++)
            {
                rewardIds.Add(ids[i]);
            }

            // 맨 끝의 집들이 깔개도 사지도 팔지도 못한다: 선물로만 받는다 (M10h).
            rewardIds.Add(ids[ItemCount - 1]);

            Assert.AreEqual(TrophyCount + FestivalCount + 1, rewardIds.Count, "전제: 기념 가구와 축제 가구와 선물 가구의 수");

            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            for (int i = 0; i < ItemCount; i++)
            {
                Assert.IsTrue(catalog.TryGetItem(ids[i], out ItemDefinition item), "아이템을 찾지 못했다: " + ids[i]);
                Assert.AreEqual(buyPrices[i], item.BuyPrice, ids[i] + " 의 사는 값");
                Assert.AreEqual(sellPrices[i], item.SellPrice, ids[i] + " 의 파는 값");
            }

            // 도구는 사지도 팔지도 못하고, 씨앗은 산 값의 절반(나머지는 버린다)에 팔리고, 수확물은 사지 못한다. 가구도 사지 못하고 (가게의 값은 아이템에 없다) 판다. 기념 가구만은 파는 값도 없다. 아이템이 늘어도 종류가 값의 방향을 정한다.
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                switch (item.Kind)
                {
                    case ItemKind.FishingRod:
                        Assert.AreEqual(0, item.BuyPrice, "도구에 사는 값이 있다: " + item.Id);
                        Assert.AreEqual(0, item.SellPrice, "도구에 파는 값이 있다: " + item.Id);
                        break;
                    case ItemKind.Seed:
                        Assert.AreEqual(item.BuyPrice / SeedSellDivisor, item.SellPrice, "씨앗의 파는 값이 사는 값의 절반이 아니다: " + item.Id);
                        Assert.Greater(item.SellPrice, 0, "씨앗에 파는 값이 없다: " + item.Id);

                        // 되팔아 재화를 벌 수 없다.
                        Assert.Less(item.SellPrice, item.BuyPrice, "씨앗의 파는 값이 사는 값보다 작지 않다: " + item.Id);
                        break;
                    case ItemKind.Produce:
                        Assert.AreEqual(0, item.BuyPrice, "수확물에 사는 값이 있다: " + item.Id);
                        break;
                    case ItemKind.Furniture:
                        Assert.AreEqual(0, item.BuyPrice, "가구에 사는 값이 있다: " + item.Id);
                        if (rewardIds.Contains(item.Id))
                        {
                            Assert.AreEqual(0, item.SellPrice, "받기만 하는 가구에 파는 값이 있다: " + item.Id);
                        }
                        else
                        {
                            Assert.Greater(item.SellPrice, 0, "가구에 파는 값이 없다: " + item.Id);
                        }

                        break;
                }
            }
        }

        [Test]
        public void Catalog_GetSellPrice_ReturnsPriceOrZero()
        {
            string[] produceIds = { "Catnip", "Carrot", "Pumpkin" };
            int[] sellPrices = { 25, 60, 130 };

            // 값이 없는 아이템(도구)과 목록에 없는 id. 던지지 않고 0 이다.
            string[] pricelessIds = { "FishingRod", "Hoe", UnknownItemId, string.Empty, null };

            ItemCatalog catalog = LoadCatalog();

            for (int i = 0; i < produceIds.Length; i++)
            {
                Assert.AreEqual(sellPrices[i], catalog.GetSellPrice(produceIds[i]), produceIds[i] + " 의 파는 값");
            }

            foreach (string id in pricelessIds)
            {
                string label = id == null ? "null" : "\"" + id + "\"";
                Assert.AreEqual(0, catalog.GetSellPrice(id), label + " 의 파는 값");
            }
        }

        [TestCase("CatnipSeeds", 5)]
        [TestCase("CarrotSeeds", 10)]
        [TestCase("PumpkinSeeds", 20)]
        [TestCase("TomatoSeeds", 15)]
        [TestCase("RadishSeeds", 7)]
        [TestCase("CabbageSeeds", 25)]
        public void Catalog_SeedSellPrice_IsHalfOfBuyPrice(string seedId, int sellPrice)
        {
            ItemCatalog catalog = LoadCatalog();

            // 출하 상자가 값을 묻는 길이다. 씨앗도 수확물과 같은 함수로 답한다.
            Assert.AreEqual(sellPrice, catalog.GetSellPrice(seedId), seedId + " 의 파는 값");
            Assert.IsTrue(catalog.TryGetItem(seedId, out ItemDefinition seed), "아이템을 찾지 못했다: " + seedId);
            Assert.AreEqual(seed.BuyPrice / SeedSellDivisor, sellPrice, seedId + " 의 파는 값이 사는 값의 절반이 아니다");
        }

        [Test]
        public void Catalog_BuyableItems_AreSixSeedsInCatalogOrder()
        {
            // 가게의 줄은 카탈로그의 순서대로, 사는 값이 있는 아이템 가운데 그 계절의 것이다. 목록을 따로 두지 않는다.
            string[] expectedIds =
            {
                "CatnipSeeds", "CarrotSeeds", "PumpkinSeeds", "TomatoSeeds", "RadishSeeds", "CabbageSeeds",
            };

            ItemCatalog catalog = LoadCatalog();

            var buyableIds = new List<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                if (item.BuyPrice <= 0)
                {
                    continue;
                }

                Assert.AreEqual(ItemKind.Seed, item.Kind, "가게가 씨앗이 아닌 것을 판다: " + item.Id);
                buyableIds.Add(item.Id);
            }

            CollectionAssert.AreEqual(expectedIds, buyableIds);
        }

        [Test]
        public void Catalog_ProducePrice_ExceedsSeedPriceForEveryCrop()
        {
            ItemCatalog catalog = LoadCatalog();

            int seedCount = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition seed = RequireItem(catalog, i);
                if (seed.Kind != ItemKind.Seed)
                {
                    continue;
                }

                seedCount++;
                Assert.IsTrue(seed.Crop != null, "씨앗에 작물이 없다: " + seed.Id);
                Assert.IsTrue(seed.Crop.Produce != null, "작물에 수확물이 없다: " + seed.Crop.Id);

                // 한 번 심어 거둔 것을 팔면 같은 씨앗을 다시 사고도 남는다. 아니면 씨앗과 재화가 함께 바닥난다.
                int earned = seed.Crop.Produce.SellPrice * seed.Crop.HarvestCount;
                Assert.Greater(
                    earned,
                    seed.BuyPrice,
                    seed.Id + " 를 심어 거둔 값이 씨앗 값보다 크지 않다: " + Text(earned) + " <= " + Text(seed.BuyPrice));
            }

            Assert.AreEqual(SeedCount, seedCount, "씨앗의 수가 다르다");
        }

        [Test]
        public void GameSettings_MaxCoins_MatchesProductDecision()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(GameSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + GameSettingsAssetPath);

            Assert.AreEqual(MaxCoins, settings.MaxCoins);

            // 값이 파일에도 쓰여 있어야 한다. 없으면 위의 단언은 에셋이 아니라 코드의 기본값을 본 것이다.
            StringAssert.Contains(
                MaxCoinsFieldPrefix + Text(MaxCoins),
                File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), GameSettingsAssetPath)),
                "재화 상한이 에셋 파일에 쓰여 있지 않다: " + GameSettingsAssetPath);
        }

        [Test]
        public void DaySettings_AwayValues_MatchProductDecision()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(DaySettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + DaySettingsAssetPath);

            // 앱을 꺼 둔 동안의 하루는 30분이다. 깨어 있는 하루보다 길어야 잠깐 자리를 비운 것으로 날이 넘어가지 않는다.
            int awakeDaySeconds = Mathf.RoundToInt(
                (settings.BedtimeMinute - settings.WakeMinute) * settings.SecondsPerGameMinute);
            Assert.AreEqual(AwayDaySeconds, settings.AwayDaySeconds);
            Assert.Greater(settings.AwayDaySeconds, awakeDaySeconds, "오프라인 하루가 깨어 있는 하루보다 짧다");
            Assert.AreEqual(MaxAwayDays, settings.MaxAwayDays);
        }

        [Test]
        public void Farm_ShippingBin_IsOneBlockedInteractableBesideHouse()
        {
            AssertSingleBlockedInteractable(
                FarmId, ShippingBinTypeName, ShippingBinObjectName, BinCell(), ShippingBinTileName);
        }

        [Test]
        public void Village_SeedShop_IsOneBlockedInteractableBesideRoad()
        {
            AssertSingleBlockedInteractable(
                VillageId, SeedShopTypeName, SeedShopObjectName, StallCell(), ShopStallTileName);
        }

        [Test]
        public void Regions_BinAndShop_ExistOnlyInTheirRegion()
        {
            WorldDefinition world = LoadWorld();
            System.Type binType = RequireInteractableType(ShippingBinTypeName);
            System.Type shopType = RequireInteractableType(SeedShopTypeName);

            // 출하 상자는 Farm 에, 가게 좌판은 Village 에 하나씩이고 실내에는 없다.
            string[] regionIds = { FarmId, VillageId, HomeId };
            int[] binCounts = { 1, 0, 0 };
            int[] shopCounts = { 0, 1, 0 };
            for (int i = 0; i < regionIds.Length; i++)
            {
                Region region = InstantiateRegion(world, regionIds[i]);
                try
                {
                    Assert.AreEqual(
                        binCounts[i],
                        region.GetComponentsInChildren(binType, true).Length,
                        regionIds[i] + " 의 출하 상자 수");
                    Assert.AreEqual(
                        shopCounts[i],
                        region.GetComponentsInChildren(shopType, true).Length,
                        regionIds[i] + " 의 가게 좌판 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Regions_BlockedInteractables_CanBeReachedAndAreAwayFromPortalsAndSoil()
        {
            WorldDefinition world = LoadWorld();
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            int checkedCount = 0;

            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    Assert.IsTrue(
                        region.TryGetDefaultSpawnPosition(out Vector3 defaultPosition),
                        regionId + " 에 기본 스폰 지점이 없다");
                    Vector2Int start = region.WorldToCell(defaultPosition);

                    foreach (Interactable interactable in region.GetComponentsInChildren<Interactable>(true))
                    {
                        Vector2Int cell = region.WorldToCell(interactable.transform.position);
                        string label = regionId + "/" + interactable.name + " " + cell;
                        checkedCount++;

                        // 대상을 탭하면 고양이는 그 옆의 걸을 수 있는 칸에 선다. 그 칸이 포털이면 닿기 전에 지역이 바뀐다.
                        int reachableNeighbours = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                var neighbour = new Vector2Int(cell.x + dx, cell.y + dy);
                                if (neighbour == cell)
                                {
                                    continue;
                                }

                                Assert.IsFalse(
                                    region.TryGetPortalAt(neighbour, out _),
                                    "상호작용 대상의 옆 칸에 포털이 있다: " + label + " 옆 " + neighbour);

                                // 걸을 수 없는 칸은 길이 없다.
                                if (pathfinder.TryFindPath(region.WalkGrid, start, neighbour, path))
                                {
                                    reachableNeighbours++;
                                }
                            }
                        }

                        Assert.Greater(
                            reachableNeighbours, 0, "기본 스폰 " + start + " 에서 상호작용 대상의 옆까지 갈 수 없다: " + label);

                        // 흙 칸의 탭은 밭일이 먼저 가져간다. 대상이 흙 위에 있으면 탭이 닿지 않을 때가 생긴다.
                        Assert.IsFalse(definition.IsSoil(cell, definition.MaxSoilLevel), "상호작용 대상이 흙 칸에 있다: " + label);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }

            Assert.Greater(checkedCount, 0, "상호작용 대상을 하나도 보지 못했다");
        }

        [Test]
        public void Regions_KnownStandingCells_AreUnchangedByNewObstacles()
        {
            // 기존 테스트가 기대는 길과 서는 칸. 상자와 좌판을 놓은 뒤에도 칸 하나까지 같아야 한다.
            // 새 게임의 스폰은 가게 옆 (7, 12) 이고 (M10b S6), 길과 서는 칸은 테스트가 저장으로 놓는 옛 시작 칸 (7, 2) 에서 본다.
            var villageSpawnCell = new Vector2Int(7, 12);
            var villageStartCell = new Vector2Int(7, 2);
            var villageRoadCell = new Vector2Int(7, 5);
            Vector2Int[] villageRoadPath = { new Vector2Int(7, 3), new Vector2Int(7, 4), new Vector2Int(7, 5) };
            var villageSoilCell = new Vector2Int(16, 4);
            var villageSoilStandCell = new Vector2Int(15, 3);
            var stallStandCell = new Vector2Int(5, 12);
            var farmEntryCell = new Vector2Int(1, 8);
            var farmSoilCell = new Vector2Int(5, 10);
            var farmSoilStandCell = new Vector2Int(4, 9);
            var farmHomeDoorstepCell = new Vector2Int(22, 2);
            var binStandCell = new Vector2Int(24, 3);

            WorldDefinition world = LoadWorld();
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();

            Region village = InstantiateRegion(world, VillageId);
            try
            {
                RequireSpawnCell(village, StartSpawnId, villageSpawnCell);
                Vector2Int start = villageStartCell;
                Assert.IsTrue(village.WalkGrid.IsWalkable(start), "Village 의 옛 시작 칸 " + start + " 을 걸을 수 없다");

                Assert.IsTrue(
                    pathfinder.TryFindPath(village.WalkGrid, start, villageRoadCell, path),
                    "Village 의 " + start + " 에서 " + villageRoadCell + " 까지 길이 없다");
                CollectionAssert.AreEqual(villageRoadPath, path, "Village 의 곧은 길이 달라졌다");

                Assert.AreEqual(
                    villageSoilStandCell,
                    FindFirstCellInReach(pathfinder, path, village, start, villageSoilCell),
                    "Village 의 밭 " + villageSoilCell + " 앞에 서는 칸");
                Assert.AreEqual(
                    stallStandCell, FindStandingCell(village, StallCell(), start), "좌판을 탭했을 때 서는 칸");
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }

            Region farm = InstantiateRegion(world, FarmId);
            try
            {
                Vector2Int entry = RequireSpawnCell(farm, FromVillageSpawnId, farmEntryCell);
                Vector2Int doorstep = RequireSpawnCell(farm, FromHomeSpawnId, farmHomeDoorstepCell);

                Assert.AreEqual(
                    farmSoilStandCell,
                    FindFirstCellInReach(pathfinder, path, farm, entry, farmSoilCell),
                    "Farm 의 밭 " + farmSoilCell + " 앞에 서는 칸");
                Assert.AreEqual(binStandCell, FindStandingCell(farm, BinCell(), doorstep), "상자를 탭했을 때 서는 칸");
            }
            finally
            {
                Object.DestroyImmediate(farm.gameObject);
            }
        }

        [Test]
        public void Art_CoinIconAndObstacleTiles_ExistAndDiffer()
        {
            var coin = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconAssetPath);
            Assert.IsTrue(coin != null, "스프라이트로 불러오지 못했다: " + CoinIconAssetPath);

            Sprite binSprite = RequireTileSprite(ShippingBinTileName);
            Sprite stallSprite = RequireTileSprite(ShopStallTileName);

            Assert.AreEqual(ShippingBinSpriteName, binSprite.name);
            Assert.AreEqual(ShopStallSpriteName, stallSprite.name);
            Assert.AreNotSame(binSprite, stallSprite, "상자와 좌판의 타일이 같은 스프라이트를 쓴다");
        }

        private static Vector2Int BinCell()
        {
            return new Vector2Int(BinCellX, BinCellY);
        }

        private static Vector2Int StallCell()
        {
            return new Vector2Int(StallCellX, StallCellY);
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

        private static ItemDefinition RequireItem(ItemCatalog catalog, int index)
        {
            ItemDefinition item = catalog.GetItem(index);
            Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + Text(index));
            return item;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegion(WorldDefinition world, string regionId)
        {
            return Object.Instantiate(RequireRegion(world, regionId).Prefab);
        }

        private static System.Type RequireInteractableType(string typeName)
        {
            System.Type type = typeof(Interactable).Assembly.GetType(typeName);
            Assert.IsNotNull(type, "게임의 런타임 어셈블리에 타입이 없다: " + typeName);
            Assert.IsTrue(typeof(Interactable).IsAssignableFrom(type), typeName + " 이 Interactable 이 아니다");
            return type;
        }

        // 그 지역에 그 타입의 대상이 정확히 하나 있고, 침대처럼 칸 하나를 막고 서 있는지 본다.
        private static void AssertSingleBlockedInteractable(
            string regionId, string typeName, string objectName, Vector2Int cell, string obstacleTileName)
        {
            System.Type type = RequireInteractableType(typeName);
            Region region = InstantiateRegion(LoadWorld(), regionId);
            try
            {
                Component[] found = region.GetComponentsInChildren(type, true);
                Assert.AreEqual(1, found.Length, regionId + " 의 " + objectName + " 수");
                Component target = found[0];
                Assert.AreEqual(objectName, target.name);
                Assert.AreEqual(cell, region.WorldToCell(target.transform.position), objectName + " 의 칸");

                // 막힌 칸이라 탭하면 옆 칸까지 걸어가서 상호작용한다.
                Assert.IsFalse(region.WalkGrid.IsWalkable(cell), objectName + " 의 칸을 걸을 수 있다: " + cell);
                Assert.IsTrue(
                    region.TryGetInteractableAt(cell, out Interactable registered),
                    objectName + " 이 Region 의 상호작용 목록에 없다");
                Assert.AreSame(target, registered, objectName + " 의 칸에 다른 대상이 있다");

                AssertTileName(region, ObstaclesPath, cell, obstacleTileName);
                AssertTileName(region, GroundPath, cell, GrassTileName);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        private static void AssertTileName(Region region, string tilemapPath, Vector2Int cell, string tileName)
        {
            Transform child = region.transform.Find(tilemapPath);
            Assert.IsTrue(child != null, region.Id + " 의 프리팹에 오브젝트가 없다: " + tilemapPath);
            Tilemap tilemap = child.GetComponent<Tilemap>();
            Assert.IsTrue(tilemap != null, region.Id + " 의 " + tilemapPath + " 에 Tilemap 이 없다");

            string label = region.Id + " 의 " + tilemapPath + " " + cell;
            TileBase tile = tilemap.GetTile(new Vector3Int(cell.x, cell.y, 0));
            Assert.IsTrue(tile != null, "타일이 없다: " + label);
            Assert.AreEqual(tileName, tile.name, label);
        }

        private static Vector2Int RequireSpawnCell(Region region, string spawnId, Vector2Int expectedCell)
        {
            Assert.IsTrue(
                region.TryGetSpawnPosition(spawnId, out Vector3 position),
                region.Id + " 에 스폰 지점이 없다: " + spawnId);
            Vector2Int cell = region.WorldToCell(position);
            Assert.AreEqual(expectedCell, cell, region.Id + " 의 스폰 " + spawnId + " 의 칸");
            return cell;
        }

        // 밭 칸까지 걸어가는 길에서 처음으로 그 칸에 닿는 칸 (M10d S5 에 지운 탭 길의 걸음을 대표 자리로 쓴다).
        private static Vector2Int FindFirstCellInReach(
            GridPathfinder pathfinder, List<Vector2Int> path, Region region, Vector2Int start, Vector2Int target)
        {
            Assert.IsTrue(
                pathfinder.TryFindPath(region.WalkGrid, start, target, path),
                region.Id + " 의 " + start + " 에서 " + target + " 까지 길이 없다");
            foreach (Vector2Int cell in path)
            {
                if (Mathf.Max(Mathf.Abs(cell.x - target.x), Mathf.Abs(cell.y - target.y)) <= InteractRange)
                {
                    return cell;
                }
            }

            Assert.Fail(region.Id + " 의 " + start + " 에서 " + target + " 까지의 길에 닿는 칸이 없다");
            return start;
        }

        // 막힌 칸에서 가장 가깝고, 같으면 고양이에게 더 가까운 걸을 수 있는 칸 (M10d S5 에 지운 탭 길의 걸음을 대표 자리로 쓴다).
        private static Vector2Int FindStandingCell(Region region, Vector2Int blockedCell, Vector2Int catCell)
        {
            Assert.IsTrue(
                GridPathfinder.TryFindNearestWalkable(
                    region.WalkGrid, blockedCell, catCell, MaxSnapRadius, out Vector2Int standingCell),
                region.Id + " 의 " + blockedCell + " 옆에 설 수 있는 칸이 없다");
            return standingCell;
        }

        private static Sprite RequireTileSprite(string tileName)
        {
            string path = TilesFolder + tileName + AssetExtension;
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            Assert.IsTrue(tile != null, "에셋이 없다: " + path);
            Assert.AreEqual(tileName, tile.name);
            Assert.IsInstanceOf<Tile>(tile, tileName + " 이 Tile 이 아니다");
            Sprite sprite = ((Tile)tile).sprite;
            Assert.IsTrue(sprite != null, tileName + " 에 스프라이트가 없다");
            return sprite;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
