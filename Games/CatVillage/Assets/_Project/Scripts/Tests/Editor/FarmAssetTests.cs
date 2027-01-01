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
    /// 빌더가 만든 농사 에셋(아이템, 작물, 설정, 지역의 흙 칸과 밭 그림 층)이 제품 결정과 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class FarmAssetTests
    {
        private const string CatalogAssetPath = "Assets/_Project/Data/SO_ItemCatalog_Main.asset";
        private const string SettingsAssetPath = "Assets/_Project/Data/SO_GameSettings_Main.asset";

        private const string WorldAssetPath = "Assets/_Project/Data/SO_World_Main.asset";
        private const string SoilTileAssetPath = "Assets/_Project/Art/Tiles/TILE_Soil.asset";
        private const string CropTilesFolder = "Assets/_Project/Art/Painted/Village/";
        private const string AssetExtension = ".asset";
        // Application.dataPath 아래의 폴더. PNG 를 임포트를 거치지 않고 파일로 읽는다.
        private const string TileSpritesFolder = "_Project/Art/Sprites/Tiles";
        private const string TilledSpriteFileName = "SPR_Tile_SoilTilled.png";
        private const string WateredSpriteFileName = "SPR_Tile_SoilWatered.png";

        private const string IconNamePrefix = "SPR_Icon_";
        private const string RetiredItemAssetPrefix = "Assets/_Project/Data/SO_Item_";
        private const string MetaExtension = ".meta";
        private const string ActionIconsPath = "Assets/_Project/Art/UI/ATL_ActionIcons.png";
        private const string CropTileNamePrefix = "TILE_Crop";
        private const string CropSpriteNamePrefix = "SPR_Tile_Crop";

        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string FarmSoilPath = "Grid/FarmSoil";
        private const string FarmCropsPath = "Grid/FarmCrops";
        private const int FarmSoilSortingOrder = 2;

        // 고양이·시설과 같은 순서다 (M10f 고침 6). 앞뒤는 타일의 앵커의 y 가 정하고, 칸의 가운데 (고양이의 발) 보다 조금만 아래다.
        private const int FarmCropsSortingOrder = 9;
        private const float CropLineLowest = 0.4f;
        private const float CropLineHighest = 0.49f;

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string UnknownRegionId = "Moon";
        private const string UnknownId = "Ghost";

        private const int ItemCount = 62;

        // 낚싯대가 카탈로그에 놓인 자리와 그 id.
        private const int FishingRodIndex = 12;
        private const string FishingRodId = "FishingRod";
        private const int SeedCropCount = 6;
        private const int StageTileCount = 24;
        private const int StageCount = 4;
        private const int BagSlotCount = 12;
        private const float AutoSaveSeconds = 30f;

        // 넓히지 않은 밭의 단계.
        private const int BaseSoilLevel = 0;

        // 흙 칸. 빌더의 지도에서 왼쪽 아래를 (0, 0) 으로 센 값이다: Farm 은 x 3..8, y 7..9, Village 는 x 9..12, y 3..4.
        private const int FarmSoilCellCount = 18;
        private const int FarmSoilMinX = 5;
        private const int FarmSoilMaxX = 10;
        private const int FarmSoilMinY = 10;
        private const int FarmSoilMaxY = 12;
        private const int VillageSoilCellCount = 8;
        private const int VillageSoilMinX = 16;
        private const int VillageSoilMaxX = 19;
        private const int VillageSoilMinY = 4;
        private const int VillageSoilMaxY = 5;

        // LoadImage 가 PNG 의 크기로 바꾼다. 처음 크기는 의미가 없다.
        private const int ScratchTextureSize = 2;
        private const int ColorChannelCount = 3;

        [Test]
        public void Catalog_Items_MatchProductDecisions()
        {
            // 목록의 순서가 새 게임의 가방에 시작 물품이 놓이는 순서다.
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
            ItemKind[] kinds =
            {
                ItemKind.Seed, ItemKind.Seed, ItemKind.Seed,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.Seed, ItemKind.Seed, ItemKind.Seed,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.FishingRod,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.Produce, ItemKind.Produce,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture, ItemKind.Furniture,
                ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce, ItemKind.Produce,
                ItemKind.Furniture,
            };
            int[] maxStacks =
            {
                99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 1,
                99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99,
                99, 99,
                99, 99, 99, 99, 99, 99,
                99, 99, 99, 99, 99, 99, 99, 99,
                99, 99, 99, 99, 99, 99, 99, 99,
                99, 99, 99, 99, 99, 99, 99, 99,
                99, 99, 99, 99, 99,
                99,
            };
            int[] startingCounts =
            {
                6, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0,
                0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0,
                0,
            };

            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            var icons = new HashSet<Sprite>();
            for (int i = 0; i < ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                Assert.AreEqual(ids[i], item.Id, "카탈로그의 순서나 id 가 다르다: " + Text(i));
                Assert.AreEqual(kinds[i], item.Kind, ids[i] + " 의 종류");
                Assert.AreEqual(maxStacks[i], item.MaxStack, ids[i] + " 의 최대 묶음");
                Assert.AreEqual(startingCounts[i], item.StartingCount, ids[i] + " 의 시작 수량");

                Assert.IsTrue(item.Icon != null, ids[i] + " 에 아이콘이 없다");
                Assert.AreEqual(IconNamePrefix + ids[i], item.Icon.name);
                icons.Add(item.Icon);

                // 씨앗만 작물을 가리킨다.
                Assert.AreEqual(item.Kind == ItemKind.Seed, item.Crop != null, ids[i] + " 의 작물 참조");
            }

            Assert.AreEqual(ItemCount, icons.Count, "아이콘이 서로 다른 에셋이 아니다");
        }

        [Test]
        public void Catalog_RetiredFarmTools_AreGoneButActionArtStays()
        {
            // M11 S7 (§9 171): 괭이와 물뿌리개는 아이템이 아니다. 카탈로그가 모르고 (최대 묶음 0 = 모르는 아이템), 에셋과 .meta 가 없다.
            ItemCatalog catalog = LoadCatalog();
            foreach (string id in new[] { "Hoe", "WateringCan" })
            {
                Assert.IsFalse(catalog.TryGetItem(id, out ItemDefinition _), "없앤 아이템이 카탈로그에 있다: " + id);
                Assert.AreEqual(0, catalog.GetMaxStack(id), "없앤 아이템에 최대 묶음이 있다: " + id);
                Assert.IsTrue(InventorySaveCodec.IsRetiredFarmTool(id), "가방의 저장 옮김이 없앤 아이템을 모른다: " + id);

                // 에셋도, 아이콘 그림 둘 (임시 그림과 새 그림) 도 없다 (R2, §9 178).
                string[] paths =
                {
                    RetiredItemAssetPrefix + id + AssetExtension,
                    PlaceholderFarming.RetiredIconPath(id),
                    PaintedIcons.SpritePath(id),
                };
                foreach (string path in paths)
                {
                    Assert.IsTrue(AssetDatabase.LoadMainAssetAtPath(path) == null, "없앤 아이템의 에셋이 남았다: " + path);
                    Assert.IsFalse(File.Exists(path), "없앤 아이템의 파일이 남았다: " + path);
                    Assert.IsFalse(File.Exists(path + MetaExtension), "없앤 아이템의 .meta 가 남았다: " + path);
                }

                Assert.IsFalse(PaintedIcons.IsPainted(id), "없앤 아이템에 새 아이콘이 있다고 한다: " + id);
            }

            // 종류의 번호 1 과 2 (괭이, 물뿌리개) 를 쓰는 아이템이 없다. 에셋에 남으면 이름 없는 종류로 읽힌다.
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                Assert.IsTrue(System.Enum.IsDefined(typeof(ItemKind), item.Kind), item.Id + " 의 종류가 없는 번호다: " + ((int)item.Kind));
                Assert.IsFalse(InventorySaveCodec.IsRetiredFarmTool(item.Id), "없앤 아이템의 id 를 다시 쓴다: " + item.Id);
            }

            // 동작 버튼의 그림은 남긴다 (갈기와 물의 그림이 그 도구의 모양이다).
            var names = new HashSet<string>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionIconsPath))
            {
                if (asset is Sprite)
                {
                    names.Add(asset.name);
                }
            }

            CollectionAssert.Contains(names, "SPR_Action_Hoe");
            CollectionAssert.Contains(names, "SPR_Action_Water");
        }

        [Test]
        public void Catalog_FishingRod_IsUnstackableStarterToolWithoutPrice()
        {
            ItemCatalog catalog = LoadCatalog();

            ItemDefinition rod = RequireItem(catalog, FishingRodIndex);

            Assert.AreEqual(FishingRodId, rod.Id);
            Assert.AreEqual(ItemKind.FishingRod, rod.Kind);
            Assert.AreEqual(1, rod.MaxStack, "낚싯대는 쌓이지 않는다");
            Assert.AreEqual(1, rod.StartingCount, "낚싯대는 새 게임에 하나 들어 있다");
            Assert.AreEqual(0, rod.BuyPrice, "낚싯대에 사는 값이 있다");
            Assert.AreEqual(0, rod.SellPrice, "낚싯대에 파는 값이 있다");
            Assert.IsTrue(rod.Crop == null, "낚싯대가 작물을 가리킨다");
            Assert.IsTrue(rod.Icon != null, "낚싯대에 아이콘이 없다");
            Assert.AreEqual(IconNamePrefix + FishingRodId, rod.Icon.name);
        }

        [Test]
        public void Catalog_Crops_MatchProductDecisions()
        {
            string[] cropIds = { "Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage" };
            int[] daysToGrow = { 2, 3, 4, 4, 2, 5 };

            List<CropDefinition> crops = LoadSeedCrops(LoadCatalog());

            for (int i = 0; i < SeedCropCount; i++)
            {
                CropDefinition crop = crops[i];
                Assert.AreEqual(cropIds[i], crop.Id);
                Assert.AreEqual(daysToGrow[i], crop.DaysToGrow, cropIds[i] + " 의 일수");
                Assert.AreEqual(1, crop.HarvestCount, cropIds[i] + " 의 수확량");

                // 작물 하나가 수확물 하나를 낸다. 수확물의 아이템 id 는 작물 id 와 같은 글자다.
                Assert.IsTrue(crop.Produce != null, cropIds[i] + " 에 수확물이 없다");
                Assert.AreEqual(crop.Id, crop.Produce.Id);
                Assert.AreEqual(ItemKind.Produce, crop.Produce.Kind, cropIds[i] + " 의 수확물의 종류");
            }
        }

        [Test]
        public void Catalog_StageTiles_AreDistinctTilesNamedByStage()
        {
            // 작물마다 단계 그림이 넷이다 (씨앗, 새싹, 자라는 중, 다 자람). 배열의 자리가 곧 단계다.
            CropStage[] stages = { CropStage.Seed, CropStage.Sprout, CropStage.Growing, CropStage.Mature };
            Assert.AreEqual(StageCount, stages.Length);

            List<CropDefinition> crops = LoadSeedCrops(LoadCatalog());

            var tiles = new HashSet<TileBase>();
            var sprites = new HashSet<Sprite>();
            foreach (CropDefinition crop in crops)
            {
                foreach (CropStage stage in stages)
                {
                    // 성장일로는 닿지 않는 자리(일수가 2 인 작물의 Growing)까지 배선과 순서를 본다.
                    string suffix = crop.Id + "_" + stage.ToString();
                    string tileName = CropTileNamePrefix + suffix;
                    TileBase stageTile = crop.GetTileForStage(stage);
                    Assert.IsTrue(stageTile != null, "단계 타일이 비어 있다: " + tileName);
                    Assert.AreEqual(tileName, stageTile.name);
                    Assert.AreEqual(CropTilesFolder + tileName + AssetExtension, AssetDatabase.GetAssetPath(stageTile));

                    Assert.IsInstanceOf<Tile>(stageTile, tileName + " 이 Tile 이 아니다");
                    Sprite sprite = ((Tile)stageTile).sprite;
                    Assert.IsTrue(sprite != null, tileName + " 에 스프라이트가 없다");
                    Assert.AreEqual(CropSpriteNamePrefix + suffix, sprite.name);

                    tiles.Add(stageTile);
                    sprites.Add(sprite);
                }

                // 배열의 길이는 4 다. 범위 밖의 단계는 던지지 않고 null 이다.
                Assert.IsTrue(crop.GetTileForStage((CropStage)StageCount) == null, crop.Id + " 에 다섯째 단계 타일이 있다");
                Assert.IsTrue(crop.GetTileForStage((CropStage)(-1)) == null, crop.Id + " 의 음수 단계가 타일을 돌려준다");
            }

            Assert.AreEqual(StageTileCount, tiles.Count, "단계 타일이 서로 다른 에셋이 아니다");
            Assert.AreEqual(StageTileCount, sprites.Count, "단계 스프라이트가 서로 다른 에셋이 아니다");
        }

        [Test]
        public void CropTiles_OldPlaceholders_AreGone()
        {
            // 작물의 단계 타일은 새 그림의 것뿐이다 (M10f). 같은 이름의 임시 타일이 남으면 어느 것이 쓰이는지 알 수 없다.
            string[] retired = PlaceholderFarming.CreateRetiredCropFiles();
            Assert.AreEqual(2 * StageTileCount, retired.Length, "지운 임시 작물 파일의 수 (타일과 그림)");
            foreach (string path in retired)
            {
                Assert.IsFalse(File.Exists(path), "안 쓰는 임시 작물 파일이 남았다: " + path);
                Assert.IsFalse(File.Exists(path + MetaExtension), "안 쓰는 임시 작물 파일의 .meta 가 남았다: " + path);
            }
        }

        [Test]
        public void Catalog_GetStageTile_ReturnsTileOfGrowthStage()
        {
            List<CropDefinition> crops = LoadSeedCrops(LoadCatalog());

            foreach (CropDefinition crop in crops)
            {
                // 심기 전(-1)부터 다 자란 다음 날까지 전부 본다.
                for (int growthDays = -1; growthDays <= crop.DaysToGrow + 1; growthDays++)
                {
                    string label = crop.Id + " 의 성장일 " + Text(growthDays);
                    TileBase expected = crop.GetTileForStage(CropDefinition.GetStage(growthDays, crop.DaysToGrow));
                    Assert.IsTrue(expected != null, label + " 의 단계 타일이 비어 있다");
                    Assert.AreSame(expected, crop.GetStageTile(growthDays), label);
                }
            }
        }

        [Test]
        public void Catalog_StartingItems_FillFirstTwoSlots()
        {
            ItemCatalog catalog = LoadCatalog();
            GameSettings settings = LoadSettings();
            var bag = new Inventory(settings.BagSlotCount);

            // 새 게임의 가방이 채워지는 것과 같은 걸음: 카탈로그의 순서대로, 시작 수량이 있는 아이템만 넣는다.
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);

                // 낚싯대는 주인이 맨 끝 칸에 따로 놓는다.
                if (item.Kind == ItemKind.FishingRod)
                {
                    continue;
                }

                if (item.StartingCount > 0)
                {
                    Assert.IsTrue(
                        bag.TryAdd(item.Id, item.StartingCount, item.MaxStack), "시작 물품이 가방에 들어가지 않는다: " + item.Id);
                }
            }

            // 새 게임의 시작 물품은 봄의 두 가지 씨앗 여섯 개씩이다 (M11 S7: 괭이와 물뿌리개가 없다). 첫 수확물은 칸 2 에 놓인다.
            Assert.AreEqual(BagSlotCount, bag.SlotCount);
            AssertSlot(bag, 0, "CatnipSeeds", 6);
            AssertSlot(bag, 1, "CarrotSeeds", 6);
            AssertSlot(bag, 2, string.Empty, 0);
            AssertSlot(bag, 3, string.Empty, 0);
            AssertSlot(bag, 4, string.Empty, 0);
            AssertSlot(bag, 5, string.Empty, 0);
            AssertSlot(bag, 6, string.Empty, 0);
            AssertSlot(bag, 7, string.Empty, 0);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
        }

        [Test]
        public void Catalog_Ids_AreUniqueAscii()
        {
            ItemCatalog catalog = LoadCatalog();

            // id 는 저장 파일에 들어간다. 수확물의 아이템 id 는 작물 id 와 같은 글자라 종류 안에서만 겹치지 않으면 된다.
            var itemIds = new HashSet<string>();
            var cropIds = new HashSet<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                Assert.IsTrue(IsAsciiLettersAndDigits(item.Id), "아이템 id 가 비었거나 영어·숫자가 아니다: " + item.Id);
                Assert.IsTrue(itemIds.Add(item.Id), "아이템 id 가 겹친다: " + item.Id);

                if (item.Crop != null)
                {
                    string cropId = item.Crop.Id;
                    Assert.IsTrue(IsAsciiLettersAndDigits(cropId), "작물 id 가 비었거나 영어·숫자가 아니다: " + cropId);
                    Assert.IsTrue(cropIds.Add(cropId), "작물 id 가 겹친다: " + cropId);
                }
            }

            Assert.AreEqual(ItemCount, itemIds.Count);
            Assert.AreEqual(SeedCropCount, cropIds.Count);
        }

        [Test]
        public void Catalog_Lookups_FindEveryItemAndRejectUnknown()
        {
            ItemCatalog catalog = LoadCatalog();

            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "아이템을 찾지 못했다: " + item.Id);
                Assert.AreSame(item, found, item.Id);
                Assert.AreEqual(item.MaxStack, catalog.GetMaxStack(item.Id), item.Id + " 의 최대 묶음");
                Assert.Greater(catalog.GetMaxStack(item.Id), 0, item.Id + " 의 최대 묶음");
            }

            foreach (CropDefinition crop in LoadSeedCrops(catalog))
            {
                Assert.IsTrue(catalog.TryGetCrop(crop.Id, out CropDefinition found), "작물을 찾지 못했다: " + crop.Id);
                Assert.AreSame(crop, found, crop.Id);
                Assert.AreEqual(crop.DaysToGrow, catalog.GetDaysToGrow(crop.Id), crop.Id + " 의 일수");
                Assert.Greater(catalog.GetDaysToGrow(crop.Id), 0, crop.Id + " 의 일수");
            }

            string[] unknownIds = { UnknownId, string.Empty, null };
            foreach (string id in unknownIds)
            {
                string label = id == null ? "null" : "\"" + id + "\"";
                Assert.IsFalse(catalog.TryGetItem(id, out _), label + " 로 아이템을 찾았다");
                Assert.AreEqual(0, catalog.GetMaxStack(id), label + " 의 최대 묶음");
                Assert.IsFalse(catalog.TryGetCrop(id, out _), label + " 로 작물을 찾았다");
                Assert.AreEqual(0, catalog.GetDaysToGrow(id), label + " 의 일수");
            }
        }

        [Test]
        public void GameSettings_Values_MatchProductDecisions()
        {
            GameSettings settings = LoadSettings();

            // 주기 저장은 실제 시간 30초마다 하고, 가방은 핫바 열두 칸이다.
            Assert.AreEqual(AutoSaveSeconds, settings.AutoSaveSeconds);
            Assert.AreEqual(BagSlotCount, settings.BagSlotCount);
            Assert.Greater(settings.NoticeSeconds, 0f);
        }

        [Test]
        public void Regions_SoilCells_MatchMapCounts()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition farm = RequireRegion(world, FarmId);
            RegionDefinition village = RequireRegion(world, VillageId);
            RegionDefinition home = RequireRegion(world, HomeId);

            // 농사는 지도의 흙 타일에서만 짓는다. 밭은 Farm 과 Village 에 있고 실내에는 없다.
            // 넓히지 않은 밭(0 단계)의 흙이다. 넓히면 열리는 칸은 FarmExpansionAssetTests 가 본다.
            Assert.AreEqual(FarmSoilCellCount, farm.GetSoilCellCount(BaseSoilLevel));
            AssertSoilBlock(farm, FarmSoilMinX, FarmSoilMaxX, FarmSoilMinY, FarmSoilMaxY);
            Assert.AreEqual(VillageSoilCellCount, village.GetSoilCellCount(BaseSoilLevel));
            AssertSoilBlock(village, VillageSoilMinX, VillageSoilMaxX, VillageSoilMinY, VillageSoilMaxY);
            Assert.AreEqual(0, home.GetSoilCellCount(home.MaxSoilLevel));
        }

        [Test]
        public void Regions_SoilCells_MatchSoilTilesOfPrefab()
        {
            WorldDefinition world = LoadWorld();
            var soilTile = AssetDatabase.LoadAssetAtPath<TileBase>(SoilTileAssetPath);
            Assert.IsTrue(soilTile != null, "에셋이 없다: " + SoilTileAssetPath);

            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    // 지역 정의에 구운 칸 목록과 프리팹에 칠한 흙 타일이 같은 지도에서 나왔는지 본다.
                    Tilemap ground = RequireTilemap(region, GroundPath);
                    ground.CompressBounds();
                    BoundsInt bounds = ground.cellBounds;
                    var painted = new List<Vector2Int>();
                    for (int y = bounds.yMin; y < bounds.yMax; y++)
                    {
                        for (int x = bounds.xMin; x < bounds.xMax; x++)
                        {
                            if (ground.GetTile(new Vector3Int(x, y, 0)) == soilTile)
                            {
                                painted.Add(new Vector2Int(x, y));
                            }
                        }
                    }

                    // 프리팹에 칠한 흙은 끝 단계까지의 모든 흙이다: 넓히면 열리는 칸도 처음부터 흙으로 그려 두고, 잠긴 동안은 덮개가 가린다 (M11 S3).
                    List<Vector2Int> baked = GetSoilCells(definition, definition.MaxSoilLevel);
                    CollectionAssert.AllItemsAreUnique(baked, regionId + " 의 흙 칸 목록에 같은 칸이 두 번 있다");
                    CollectionAssert.AreEquivalent(painted, baked, regionId + " 의 흙 칸 목록이 프리팹의 흙 타일과 다르다");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Regions_SoilCells_AreWalkableReachableAndAwayFromPortals()
        {
            WorldDefinition world = LoadWorld();
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            int checkedCells = 0;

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

                    // 넓히면 열리는 칸도 열린 뒤에는 흙이다. 같은 규칙을 지킨다.
                    foreach (Vector2Int cell in GetSoilCells(definition, definition.MaxSoilLevel))
                    {
                        string label = regionId + " " + cell;
                        checkedCells++;

                        Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "흙 칸을 걸을 수 없다: " + label);
                        Assert.IsTrue(
                            pathfinder.TryFindPath(region.WalkGrid, start, cell, path),
                            "기본 스폰 " + start + " 에서 흙 칸까지 갈 수 없다: " + label);

                        // 고양이는 흙 칸이나 그 옆 칸에 서서 밭일을 한다. 그 칸이 포털이면 일하러 갔다가 지역이 바뀐다.
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                var near = new Vector2Int(cell.x + dx, cell.y + dy);
                                Assert.IsFalse(
                                    region.TryGetPortalAt(near, out _), "흙 칸이나 그 옆 칸에 포털이 있다: " + label + " 옆 " + near);
                            }
                        }

                        // 흙 칸의 탭은 밭일이 먼저 가져간다. 상호작용 대상이 그 칸에 있으면 탭이 닿지 않을 때가 생긴다.
                        Assert.IsFalse(region.TryGetInteractableAt(cell, out _), "흙 칸에 상호작용 대상이 있다: " + label);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }

            Assert.Greater(checkedCells, 0, "흙 칸을 하나도 보지 못했다");
        }

        [Test]
        public void Regions_FarmLayers_AreEmptyAndSortedAboveObstacles()
        {
            WorldDefinition world = LoadWorld();

            string[] regionIds = { VillageId, FarmId, HomeId };
            foreach (string regionId in regionIds)
            {
                RegionDefinition definition = RequireRegion(world, regionId);
                Region region = Object.Instantiate(definition.Prefab);
                try
                {
                    Tilemap obstacles = RequireTilemap(region, ObstaclesPath);
                    Tilemap farmSoil = RequireTilemap(region, FarmSoilPath);
                    Tilemap farmCrops = RequireTilemap(region, FarmCropsPath);

                    // 흙은 장애물 위, 고양이 아래에 그린다. 작물은 고양이와 한 순서에서 타일마다 앞뒤를 가린다.
                    int obstaclesOrder = RequireRenderer(obstacles, regionId).sortingOrder;
                    int soilOrder = RequireRenderer(farmSoil, regionId).sortingOrder;
                    int cropsOrder = RequireRenderer(farmCrops, regionId).sortingOrder;
                    Assert.AreEqual(FarmSoilSortingOrder, soilOrder, regionId + " 의 " + FarmSoilPath);
                    Assert.AreEqual(FarmCropsSortingOrder, cropsOrder, regionId + " 의 " + FarmCropsPath);
                    Assert.AreEqual(TilemapRenderer.Mode.Individual, RequireRenderer(farmCrops, regionId).mode, regionId + " 의 작물이 한 덩이로 정렬된다");
                    Assert.That(farmCrops.tileAnchor.y, Is.InRange(CropLineLowest, CropLineHighest), regionId + " 의 작물의 줄");
                    Assert.Less(obstaclesOrder, soilOrder, regionId + " 의 밭 그림이 장애물 아래에 그려진다");

                    // 지역 프리팹은 밭 상태를 갖지 않는다. 타일은 플레이 중에만 칠한다.
                    Assert.AreEqual(0, farmSoil.GetUsedTilesCount(), regionId + " 의 " + FarmSoilPath + " 에 타일이 있다");
                    Assert.AreEqual(0, farmCrops.GetUsedTilesCount(), regionId + " 의 " + FarmCropsPath + " 에 타일이 있다");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void World_IsSoil_AnswersForEveryRegion()
        {
            // 칸 좌표는 빌더의 지도에서 왼쪽 아래를 (0, 0) 으로 센 값이다.
            var farmSoilCell = new Vector2Int(5, 10);
            var farmGrassCell = new Vector2Int(4, 10);
            var villageSoilCell = new Vector2Int(16, 4);
            var homeFloorCell = new Vector2Int(4, 3);

            WorldDefinition world = LoadWorld();

            Assert.IsTrue(world.IsSoil(FarmId, farmSoilCell, BaseSoilLevel), "Farm 의 흙 칸");
            Assert.IsFalse(world.IsSoil(FarmId, farmGrassCell, world.MaxSoilLevel), "Farm 의 풀밭");
            Assert.IsTrue(world.IsSoil(VillageId, villageSoilCell, BaseSoilLevel), "Village 의 흙 칸");
            Assert.IsFalse(world.IsSoil(HomeId, homeFloorCell, world.MaxSoilLevel), "Home 의 바닥");
            Assert.IsFalse(world.IsSoil(UnknownRegionId, farmSoilCell, world.MaxSoilLevel), "월드에 없는 지역");
        }

        [Test]
        public void World_TryGetMovedSoil_MovesEveryPreviousFieldCellOntoCurrentSoil()
        {
            // 지도를 넓히기 전(M10b S4g)의 밭: Farm x 3–8, y 7–9 와 Village x 9–12, y 3–4. 옛 저장의 기록이 이 칸을 갖는다.
            var previousFields = new[]
            {
                (FarmId, new RectInt(3, 7, 6, 3)),
                (VillageId, new RectInt(9, 3, 4, 2)),
            };

            WorldDefinition world = LoadWorld();
            foreach ((string regionId, RectInt field) in previousFields)
            {
                var moved = new HashSet<Vector2Int>();
                for (int y = field.yMin; y < field.yMax; y++)
                {
                    for (int x = field.xMin; x < field.xMax; x++)
                    {
                        var previous = new Vector2Int(x, y);
                        // 처음부터 열린 흙과 겹치지 않는다. 넓히면 열리는 칸과는 겹칠 수 있다 (Farm 의 (5..8, 9)): 예전 지도의 저장은
                        // 버전 1 이고, 버전 1 은 넓히면 열리는 칸을 흙으로 읽지 않아 옮겨 읽는다 (FarmSaveCodecTests).
                        Assert.IsFalse(
                            world.IsSoil(regionId, previous, BaseSoilLevel), regionId + " 의 예전 흙 칸이 지금도 흙이다: " + previous);
                        Assert.IsTrue(world.TryGetMovedSoil(regionId, previous, out Vector2Int cell), regionId + " 의 예전 흙 칸이 옮겨지지 않았다: " + previous);
                        Assert.IsTrue(
                            world.IsSoil(regionId, cell, BaseSoilLevel),
                            regionId + " 의 옮겨 간 칸이 처음부터 열린 흙이 아니다: " + previous + " -> " + cell);
                        Assert.IsTrue(moved.Add(cell), regionId + " 의 두 칸이 한 칸으로 옮겨졌다: " + cell);
                    }
                }
            }

            Assert.IsFalse(world.TryGetMovedSoil(FarmId, new Vector2Int(FarmSoilMinX, FarmSoilMinY), out _), "지금의 흙 칸은 옮기지 않는다");
            Assert.IsFalse(world.TryGetMovedSoil(HomeId, new Vector2Int(4, 3), out _), "집에는 옮긴 흙이 없다");
            Assert.IsFalse(world.TryGetMovedSoil(UnknownRegionId, new Vector2Int(3, 7), out _), "월드에 없는 지역");
        }

        [Test]
        public void SoilTiles_WateredSprite_IsDarkerThanTilled()
        {
            // 물 준 흙은 갈린 흙보다 어둡게 보여야 한다. 그림의 색을 고칠 때 이 차이를 지킨다.
            float tilled = ReadAverageBrightness(TilledSpriteFileName);
            float watered = ReadAverageBrightness(WateredSpriteFileName);

            Assert.Less(watered, tilled, "물 준 흙의 그림이 갈린 흙보다 어둡지 않다");
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }

        private static GameSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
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

        // 씨앗 아이템이 가리키는 작물을 카탈로그의 순서로 모은다. 작물 목록은 따로 없다.
        private static List<CropDefinition> LoadSeedCrops(ItemCatalog catalog)
        {
            var crops = new List<CropDefinition>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                if (item.Kind != ItemKind.Seed)
                {
                    continue;
                }

                Assert.IsTrue(item.Crop != null, "씨앗에 작물이 없다: " + item.Id);
                crops.Add(item.Crop);
            }

            Assert.AreEqual(SeedCropCount, crops.Count, "씨앗의 수가 다르다");
            return crops;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
        }

        // 밭이 그 단계일 때 열려 있는 흙 칸.
        private static List<Vector2Int> GetSoilCells(RegionDefinition definition, int level)
        {
            var cells = new List<Vector2Int>();
            int count = definition.GetSoilCellCount(level);
            for (int i = 0; i < count; i++)
            {
                cells.Add(definition.GetSoilCell(i));
            }

            return cells;
        }

        // 사각형 안의 모든 칸이 그 지역의 처음부터 열린 흙인지 본다.
        private static void AssertSoilBlock(RegionDefinition definition, int minX, int maxX, int minY, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var cell = new Vector2Int(x, y);
                    Assert.IsTrue(
                        definition.IsSoil(cell, BaseSoilLevel), definition.Id + " 의 흙이어야 하는 칸이 흙이 아니다: " + cell);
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

        private static TilemapRenderer RequireRenderer(Tilemap tilemap, string regionId)
        {
            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            Assert.IsTrue(renderer != null, regionId + " 의 " + tilemap.name + " 에 TilemapRenderer 가 없다");
            return renderer;
        }

        private static void AssertSlot(Inventory bag, int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, bag.GetItemId(index), "칸 " + Text(index) + " 의 아이템");
            Assert.AreEqual(count, bag.GetCount(index), "칸 " + Text(index) + " 의 수량");
        }

        private static bool IsAsciiLettersAndDigits(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            foreach (char c in text)
            {
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    return false;
                }
            }

            return true;
        }

        // PNG 파일을 직접 읽어 모든 픽셀의 RGB 평균(0~255)을 낸다. 임포트 설정(압축, 색 공간)을 거치지 않은 원본 값이다.
        private static float ReadAverageBrightness(string fileName)
        {
            string path = Path.Combine(Application.dataPath, TileSpritesFolder, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

            var texture = new Texture2D(ScratchTextureSize, ScratchTextureSize);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 를 읽지 못했다: " + path);
                Color32[] pixels = texture.GetPixels32();
                Assert.Greater(pixels.Length, 0, "PNG 에 픽셀이 없다: " + path);

                long total = 0L;
                for (int i = 0; i < pixels.Length; i++)
                {
                    total += pixels[i].r + pixels[i].g + pixels[i].b;
                }

                return total / (float)(pixels.Length * ColorChannelCount);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
