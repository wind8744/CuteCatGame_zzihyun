using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 카탈로그와 주민 정의가 계절의 제품 결정과 맞는지 확인한다: 작물 여섯의 심을 수 있는 계절, 새 작물 셋의 수치,
    /// 계절마다 가게가 파는 씨앗, 새 수확물의 선물 취향, 새 그림. 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class CropSeasonAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string ItemIconsFolder = "Assets/_Project/Art/Sprites/Items";
        private const string CropTilesFolder = "Assets/_Project/Art/Painted/Village";
        private const string AssetExtension = ".asset";
        private const string PngExtension = ".png";

        // Application.dataPath 아래의 폴더. PNG 를 임포트를 거치지 않고 파일로 읽는다.
        private const string AssetsPrefix = "Assets/";
        private const string CropSpriteFilesFolder = "_Project/Art/Painted/Village";

        private const string IconNamePrefix = "SPR_Icon_";
        private const string CropTileNamePrefix = "TILE_Crop";
        private const string CropSpriteNamePrefix = "SPR_Tile_Crop";
        private const string SeedsSuffix = "Seeds";

        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string PumpkinId = "Pumpkin";
        private const string TomatoId = "Tomato";
        private const string RadishId = "Radish";
        private const string CabbageId = "Cabbage";
        private const string UnknownId = "Ghost";

        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";

        // 3번의 기대 목록을 한 글자열로 적을 때의 구분 글자.
        private const char IdSeparator = ',';

        private const int ItemCount = 61;
        private const int SeedCount = 6;
        private const int MaxShopRows = 3;
        private const int SeedMaxStack = 99;

        // 씨앗의 파는 값은 사는 값을 이 수로 나눈 몫이다 (절반, 나머지는 버린다).
        private const int SeedSellDivisor = 2;
        private const int NewCropStageTileCount = 12;
        private const int AllCropStageTileCount = 24;

        [TestCase(CatnipId, true, true, false, false)]
        [TestCase(CarrotId, true, false, true, false)]
        [TestCase(PumpkinId, false, false, true, false)]
        [TestCase(TomatoId, false, true, false, false)]
        [TestCase(RadishId, false, false, false, true)]
        [TestCase(CabbageId, false, false, true, true)]
        public void Catalog_CropSeasons_MatchProductDecision(
            string cropId, bool inSpring, bool inSummer, bool inAutumn, bool inWinter)
        {
            CropDefinition crop = RequireCrop(LoadCatalog(), cropId);

            Assert.AreEqual(inSpring, crop.CanGrowIn(Season.Spring), cropId + " 의 봄");
            Assert.AreEqual(inSummer, crop.CanGrowIn(Season.Summer), cropId + " 의 여름");
            Assert.AreEqual(inAutumn, crop.CanGrowIn(Season.Autumn), cropId + " 의 가을");
            Assert.AreEqual(inWinter, crop.CanGrowIn(Season.Winter), cropId + " 의 겨울");
        }

        [TestCase(TomatoId, 4, 30, 100)]
        [TestCase(RadishId, 2, 15, 35)]
        [TestCase(CabbageId, 5, 50, 170)]
        public void Catalog_NewCrop_MatchesDesignTable(string cropId, int daysToGrow, int buyPrice, int sellPrice)
        {
            ItemCatalog catalog = LoadCatalog();
            string seedId = cropId + SeedsSuffix;

            Assert.IsTrue(catalog.TryGetItem(seedId, out ItemDefinition seed), "씨앗이 카탈로그에 없다: " + seedId);
            Assert.AreEqual(ItemKind.Seed, seed.Kind, seedId + " 의 종류");
            Assert.AreEqual(SeedMaxStack, seed.MaxStack, seedId + " 의 최대 묶음");
            Assert.AreEqual(0, seed.StartingCount, seedId + " 의 시작 수량");
            Assert.AreEqual(buyPrice, seed.BuyPrice, seedId + " 의 사는 값");

            // 씨앗은 산 값의 절반에 팔린다 (나머지는 버린다).
            Assert.AreEqual(buyPrice / SeedSellDivisor, seed.SellPrice, seedId + " 의 파는 값");

            CropDefinition crop = RequireCrop(catalog, cropId);
            Assert.AreSame(crop, seed.Crop, seedId + " 가 가리키는 작물");
            Assert.AreEqual(daysToGrow, crop.DaysToGrow, cropId + " 의 일수");
            Assert.AreEqual(1, crop.HarvestCount, cropId + " 의 수확량");

            // 수확물의 아이템 id 는 작물 id 와 같은 글자다.
            Assert.IsTrue(crop.Produce != null, cropId + " 에 수확물이 없다");
            Assert.AreEqual(cropId, crop.Produce.Id);
            Assert.AreEqual(ItemKind.Produce, crop.Produce.Kind, cropId + " 의 수확물의 종류");
            Assert.AreEqual(sellPrice, crop.Produce.SellPrice, cropId + " 의 파는 값");
            Assert.AreEqual(0, crop.Produce.BuyPrice, cropId + " 의 수확물의 사는 값");
            Assert.AreEqual(0, crop.Produce.StartingCount, cropId + " 의 수확물의 시작 수량");
        }

        [TestCase(Season.Spring, "CatnipSeeds,CarrotSeeds")]
        [TestCase(Season.Summer, "CatnipSeeds,TomatoSeeds")]
        [TestCase(Season.Autumn, "CarrotSeeds,PumpkinSeeds,CabbageSeeds")]
        [TestCase(Season.Winter, "RadishSeeds,CabbageSeeds")]
        public void Catalog_ItemsSoldInSeason_MatchDesignTable(Season season, string expectedIds)
        {
            // 가게의 줄은 카탈로그의 순서대로, 그 계절에 파는 아이템이다.
            List<string> soldIds = CollectSoldIds(LoadCatalog(), season);

            CollectionAssert.AreEqual(expectedIds.Split(IdSeparator), soldIds, season + " 의 가게");
        }

        [Test]
        public void Catalog_EverySeason_SellsOneToThreeSeeds()
        {
            ItemCatalog catalog = LoadCatalog();

            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                int soldCount = CollectSoldIds(catalog, season).Count;
                Assert.GreaterOrEqual(soldCount, 1, season + " 에 가게가 파는 것이 없다");
                Assert.LessOrEqual(soldCount, MaxShopRows, season + " 에 파는 것이 가게 창의 줄보다 많다");
            }
        }

        // 밭을 넓힐 때의 덤 (§9 176): 그 계절에 가게가 파는 씨앗 가운데 가장 싼 것. 봄·여름 캣닙 10, 가을 당근 20, 겨울 무 15.
        [TestCase(Season.Spring, CatnipId)]
        [TestCase(Season.Summer, CatnipId)]
        [TestCase(Season.Autumn, CarrotId)]
        [TestCase(Season.Winter, RadishId)]
        public void Catalog_CheapestSeedSoldIn_IsTheLowestPricedRowOfThatSeasonsShop(Season season, string expectedCropId)
        {
            ItemCatalog catalog = LoadCatalog();

            ItemDefinition cheapest = catalog.FindCheapestSeedSoldIn(season);

            Assert.IsNotNull(cheapest, season + " 에 덤으로 줄 씨앗이 없다");
            Assert.AreEqual(expectedCropId + SeedsSuffix, cheapest.Id);
            Assert.AreEqual(ItemKind.Seed, cheapest.Kind);
            Assert.IsTrue(cheapest.Crop.CanGrowIn(season), "덤으로 받은 씨앗을 그 계절에 심을 수 없다");
            foreach (string soldId in CollectSoldIds(catalog, season))
            {
                Assert.IsTrue(catalog.TryGetItem(soldId, out ItemDefinition sold));
                Assert.GreaterOrEqual(sold.BuyPrice, cheapest.BuyPrice, season + " 의 가게에 더 싼 것이 있다: " + soldId);
            }
        }

        [Test]
        public void Catalog_EverySeed_IsSoldExactlyInItsCropSeasons()
        {
            ItemCatalog catalog = LoadCatalog();
            Assert.AreEqual(ItemCount, catalog.ItemCount, "전제: 카탈로그의 아이템 수");

            int seedCount = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                bool isSeed = item.Kind == ItemKind.Seed;
                if (isSeed)
                {
                    seedCount++;
                    Assert.IsTrue(item.Crop != null, "씨앗에 작물이 없다: " + item.Id);
                }

                for (int seasonIndex = 0; seasonIndex < GameCalendar.SeasonCount; seasonIndex++)
                {
                    var season = (Season)seasonIndex;

                    // 도구와 수확물은 어느 계절에도 팔리지 않는다.
                    bool expected = isSeed && item.Crop.CanGrowIn(season);
                    Assert.AreEqual(expected, item.IsSoldIn(season), item.Id + " 를 " + season + " 에 파는가");
                }
            }

            Assert.AreEqual(SeedCount, seedCount, "씨앗의 수가 다르다");
        }

        [Test]
        public void Catalog_CanGrowIn_AnswersByCropId()
        {
            ItemCatalog catalog = LoadCatalog();

            Assert.IsTrue(catalog.CanGrowIn(PumpkinId, Season.Autumn), "가을의 호박");
            Assert.IsFalse(catalog.CanGrowIn(PumpkinId, Season.Spring), "봄의 호박");

            // 목록에 없는 작물과 빈 id 는 던지지 않고 false 다.
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                Assert.IsFalse(catalog.CanGrowIn(UnknownId, season), "모르는 작물, " + season);
                Assert.IsFalse(catalog.CanGrowIn(string.Empty, season), "빈 id, " + season);
                Assert.IsFalse(catalog.CanGrowIn(null, season), "null, " + season);
            }
        }

        [Test]
        public void Catalog_ProfitPerDay_RisesWithGrowTime()
        {
            // 하루 벌이가 작은 것부터. 오래 걸리는 작물일수록 하루 벌이가 크다.
            string[] cropIds = { CatnipId, RadishId, CarrotId, TomatoId, PumpkinId, CabbageId };

            ItemCatalog catalog = LoadCatalog();

            float previous = 0f;
            for (int i = 0; i < cropIds.Length; i++)
            {
                float profitPerDay = ProfitPerDay(catalog, cropIds[i]);
                Assert.Greater(profitPerDay, previous, cropIds[i] + " 의 하루 벌이가 앞의 작물보다 크지 않다");
                previous = profitPerDay;
            }

            // 기존 셋의 일수와 값은 그대로다.
            AssertCropNumbers(catalog, CatnipId, 2, 10, 25);
            AssertCropNumbers(catalog, CarrotId, 3, 20, 60);
            AssertCropNumbers(catalog, PumpkinId, 4, 40, 130);
        }

        [TestCase(TomatoId, MochiId)]
        [TestCase(RadishId, NabiId)]
        [TestCase(CabbageId, KkamiId)]
        public void Residents_NewProduce_IsLikedByExactlyOneResident(string produceId, string likerId)
        {
            string[] residentIds = { MochiId, NabiId, KkamiId };
            string[] lovedIds = { PumpkinId, CatnipId, CarrotId };

            for (int i = 0; i < residentIds.Length; i++)
            {
                ResidentDefinition resident = LoadResident(residentIds[i]);
                GiftTaste expected = residentIds[i] == likerId ? GiftTaste.Liked : GiftTaste.Neutral;
                Assert.AreEqual(expected, resident.GetTaste(produceId), residentIds[i] + " 에게 " + produceId);

                // 아주 좋아하는 것은 그대로다.
                Assert.AreEqual(GiftTaste.Loved, resident.GetTaste(lovedIds[i]), residentIds[i] + " 에게 " + lovedIds[i]);
            }
        }

        [Test]
        public void Art_NewCropPictures_ExistAndDifferFromAll()
        {
            string[] newCropIds = { TomatoId, RadishId, CabbageId };
            string[] allCropIds = { CatnipId, CarrotId, PumpkinId, TomatoId, RadishId, CabbageId };
            CropStage[] stages = { CropStage.Seed, CropStage.Sprout, CropStage.Growing, CropStage.Mature };

            // 새 아이콘 여섯 (씨앗 봉투 셋, 수확물 셋).
            foreach (string cropId in newCropIds)
            {
                RequireIcon(cropId + SeedsSuffix);
                RequireIcon(cropId);
            }

            // 새 단계 타일 열둘.
            int newTileCount = 0;
            foreach (string cropId in newCropIds)
            {
                foreach (CropStage stage in stages)
                {
                    string suffix = cropId + "_" + stage.ToString();
                    string path = CropTilesFolder + "/" + CropTileNamePrefix + suffix + AssetExtension;
                    Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    Assert.IsTrue(tile != null, "단계 타일이 없다: " + path);
                    Assert.IsTrue(tile.sprite != null, "단계 타일에 스프라이트가 없다: " + path);
                    Assert.AreEqual(CropSpriteNamePrefix + suffix, tile.sprite.name);
                    newTileCount++;
                }
            }

            Assert.AreEqual(NewCropStageTileCount, newTileCount);

            // 아이콘 PNG 쉰이 서로 다르다. 같은 그림이 둘이면 핫바와 가게에서 아이템을 구분할 수 없다.
            ItemCatalog catalog = LoadCatalog();
            var iconFiles = new List<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                // 아이콘의 자리는 카탈로그가 안다: 화풍 그림만 있는 아이템은 임시 그림이 없다 (M11b S16).
                iconFiles.Add(AssetDatabase.GetAssetPath(RequireItem(catalog, i).Icon).Substring(AssetsPrefix.Length));
            }

            Assert.AreEqual(ItemCount, iconFiles.Count);
            AssertFilesDiffer(iconFiles);

            // 작물 타일 PNG 스물넷도 서로 다르다.
            var tileFiles = new List<string>();
            foreach (string cropId in allCropIds)
            {
                foreach (CropStage stage in stages)
                {
                    tileFiles.Add(
                        CropSpriteFilesFolder + "/" + CropSpriteNamePrefix + cropId + "_" + stage.ToString() + PngExtension);
                }
            }

            Assert.AreEqual(AllCropStageTileCount, tileFiles.Count);
            AssertFilesDiffer(tileFiles);
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }

        private static ResidentDefinition LoadResident(string id)
        {
            string path = ResidentAssetPrefix + id + AssetExtension;
            var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsTrue(resident != null, "주민 정의가 없다: " + path);
            return resident;
        }

        private static ItemDefinition RequireItem(ItemCatalog catalog, int index)
        {
            ItemDefinition item = catalog.GetItem(index);
            Assert.IsTrue(item != null, "카탈로그에 빈 자리가 있다");
            return item;
        }

        private static CropDefinition RequireCrop(ItemCatalog catalog, string cropId)
        {
            Assert.IsTrue(catalog.TryGetCrop(cropId, out CropDefinition crop), "작물이 카탈로그에 없다: " + cropId);
            return crop;
        }

        private static void RequireIcon(string itemId)
        {
            string path = ItemIconsFolder + "/" + IconNamePrefix + itemId + PngExtension;
            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.IsTrue(icon != null, "아이콘이 없다: " + path);
            Assert.AreEqual(IconNamePrefix + itemId, icon.name);
        }

        // 카탈로그의 순서로, 그 계절에 가게가 파는 아이템의 id.
        private static List<string> CollectSoldIds(ItemCatalog catalog, Season season)
        {
            var soldIds = new List<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                if (item.IsSoldIn(season))
                {
                    soldIds.Add(item.Id);
                }
            }

            return soldIds;
        }

        // (파는 값 - 씨앗 값) / 일수.
        private static float ProfitPerDay(ItemCatalog catalog, string cropId)
        {
            CropDefinition crop = RequireCrop(catalog, cropId);
            Assert.IsTrue(catalog.TryGetItem(cropId + SeedsSuffix, out ItemDefinition seed), "씨앗이 없다: " + cropId);
            Assert.Greater(crop.DaysToGrow, 0, cropId + " 의 일수");
            return (crop.Produce.SellPrice - seed.BuyPrice) / (float)crop.DaysToGrow;
        }

        private static void AssertCropNumbers(ItemCatalog catalog, string cropId, int daysToGrow, int buyPrice, int sellPrice)
        {
            CropDefinition crop = RequireCrop(catalog, cropId);
            Assert.IsTrue(catalog.TryGetItem(cropId + SeedsSuffix, out ItemDefinition seed), "씨앗이 없다: " + cropId);
            Assert.AreEqual(daysToGrow, crop.DaysToGrow, cropId + " 의 일수");
            Assert.AreEqual(buyPrice, seed.BuyPrice, cropId + " 의 씨앗 값");
            Assert.AreEqual(sellPrice, crop.Produce.SellPrice, cropId + " 의 파는 값");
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
    }
}
