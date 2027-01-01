using System;
using System.Collections.Generic;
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
    /// 빌더가 만든 요리와 레시피의 에셋, 집의 화덕이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class CookingAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string RecipeAssetPrefix = DataFolder + "/SO_Recipe_";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string IconNamePrefix = "SPR_Icon_";

        // Application.dataPath 아래의 그림 파일.
        private const string AssetsPrefix = "Assets/";
        private const string PngExtension = ".png";

        // 카탈로그의 아이템 수와 요리가 놓인 자리 (가구 스물넷의 바로 앞 여섯과, 가공품을 쓰는 맨 끝 둘. 가구는 기본 여덟, 도감의 기념 가구 여덟, 축제 가구 여덟이다).
        private const int ItemCount = 62;

        // 요리 둘의 뒤에 놓인 것: 선물로만 받는 집들이 깔개 (M10h).
        private const int TrailingGiftCount = 1;
        private const int FirstDishIndex = 26;
        private const int DishCount = 8;
        private const int FirstDishCount = 6;
        private const int GoodsCount = 3;
        private const int FurnitureCount = 25;
        private const int DishMaxStack = 99;

        private const string FishSkewerId = "FishSkewer";
        private const string SaladId = "Salad";
        private const string HotPotId = "HotPot";
        private const string PuddingId = "Pudding";
        private const string CatnipCookieId = "CatnipCookie";
        private const string CarrotCakeId = "CarrotCake";
        private const string CheeseOmeletId = "CheeseOmelet";
        private const string EggSaladId = "EggSalad";
        private const string EggId = "Egg";
        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string MilkId = "Milk";
        private const string UnknownItemId = "Ghost";

        // 요리의 값은 재료 값의 합의 이 범위(%) 안이다.
        private const int MinPricePercent = 130;
        private const int MaxPricePercent = 160;
        private const int PercentScale = 100;

        // 요리 창의 한 줄에 놓이는 재료 칸의 수.
        private const int MaxIngredientLines = 3;

        // 축사의 산출물을 쓰지 않는 레시피와 쓰는 레시피의 수의 아래쪽.
        private const int MinRecipesPerGroup = 2;

        // M11b S18 의 리뷰 뒤에 1.5 에서 낮췄다 (사용자 결정 2026-12-18).
        private const float FedSpeedMultiplier = 1.3f;

        // 먹기 전에 한 번 더 묻는 값의 문턱과 그 확인이 살아 있는 실제 시간 (초).
        private const int EatConfirmSellPrice = 100;
        private const float EatConfirmSeconds = 3f;

        // TestCase 의 글자 하나에 여러 id 를 적을 때의 구분자.
        private const char IdSeparator = ',';

        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";
        private const string BedSideSpawnId = "BedSide";
        private const string FromFarmSpawnId = "FromFarm";

        // 집의 걸을 수 있는 칸의 수 (바닥 34 + 포털). 화덕은 벽이던 칸에 놓여 이 수를 바꾸지 않는다.
        private const int HomeWalkableCellCount = 35;

        // 막힌 칸을 탭했을 때 설 칸을 찾는 반경. PlayerController 의 값과 같다.
        private const int MaxSnapRadius = 4;

        // Application.dataPath 아래의 타일 그림 파일.
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string StoveTileName = "Stove";

        [Test]
        public void Catalog_Dishes_AreEightProduceWithPrices()
        {
            string[] ids = CreateDishIds();
            int[] sellPrices = { 13, 65, 80, 165, 120, 345, 315, 360 };

            ItemCatalog catalog = LoadCatalog();

            // 요리는 수확물과 같은 종류다. 그래서 출하와 선물의 코드가 그대로다.
            Assert.AreEqual(ItemCount, catalog.ItemCount);
            Assert.AreEqual(ItemCount, FirstDishIndex + DishCount + FurnitureCount + GoodsCount, "전제: 첫 요리 뒤에는 가구와 공방의 가공품과 요리뿐이다");
            for (int i = 0; i < DishCount; i++)
            {
                string id = ids[i];
                ItemDefinition item = catalog.GetItem(DishIndex(i));
                Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + id);
                Assert.AreEqual(id, item.Id, "카탈로그의 순서나 id 가 다르다");
                Assert.AreEqual(ItemKind.Produce, item.Kind, id + " 의 종류");
                Assert.AreEqual(DishMaxStack, item.MaxStack, id + " 의 최대 묶음");
                Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");
                Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
                Assert.AreEqual(sellPrices[i], item.SellPrice, id + " 의 파는 값");
                Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
                Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
                Assert.AreEqual(IconNamePrefix + id, item.Icon.name);
            }
        }

        [Test]
        public void Recipes_Table_MatchesDesign()
        {
            string[] resultIds = CreateDishIds();
            string[][] ingredientIds =
            {
                new[] { "Minnow" },
                new[] { "Catnip", "Clover" },
                new[] { "Trout", "Mushroom" },
                new[] { EggId, MilkId },
                new[] { "Catnip", EggId },
                new[] { "Carrot", EggId, MilkId },
                new[] { CheeseId, EggId },
                new[] { PickledEggId, "Cabbage" },
            };
            int[][] counts =
            {
                new[] { 3 },
                new[] { 1, 2 },
                new[] { 2, 2 },
                new[] { 1, 1 },
                new[] { 2, 1 },
                new[] { 2, 1, 1 },
                new[] { 1, 2 },
                new[] { 1, 1 },
            };

            CookingSettings settings = LoadSettings();

            // 목록의 순서가 요리 창의 줄 순서다.
            Assert.AreEqual(DishCount, settings.RecipeCount);
            for (int i = 0; i < DishCount; i++)
            {
                string path = RecipeAssetPrefix + resultIds[i] + AssetExtension;
                var asset = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(path);
                Assert.IsTrue(asset != null, "에셋이 없다: " + path);

                RecipeDefinition recipe = settings.GetRecipe(i);
                Assert.AreSame(asset, recipe, "요리의 수치가 가리키는 레시피나 그 순서가 다르다: " + path);
                Assert.IsTrue(recipe.Result != null, "레시피에 결과가 없다: " + path);
                Assert.AreEqual(resultIds[i], recipe.Result.Id, "레시피의 결과");

                Assert.AreEqual(ingredientIds[i].Length, recipe.IngredientCount, resultIds[i] + " 의 재료 줄 수");
                for (int line = 0; line < ingredientIds[i].Length; line++)
                {
                    ItemDefinition ingredient = recipe.GetIngredient(line);
                    Assert.IsTrue(ingredient != null, resultIds[i] + " 의 재료가 비어 있다");
                    Assert.AreEqual(ingredientIds[i][line], ingredient.Id, resultIds[i] + " 의 재료나 그 순서가 다르다");
                    Assert.AreEqual(counts[i][line], recipe.GetCount(line), resultIds[i] + " 의 " + ingredient.Id + " 의 수");
                }
            }
        }

        [Test]
        public void Recipes_SellPrice_Is130To160PercentOfIngredients()
        {
            CookingSettings settings = LoadSettings();

            for (int i = 0; i < settings.RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                int ingredientValue = 0;
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    ingredientValue += recipe.GetIngredient(line).SellPrice * recipe.GetCount(line);
                }

                string id = recipe.Result.Id;
                Assert.Greater(ingredientValue, 0, id + " 의 재료 값의 합");

                // 요리는 언제나 재료를 그대로 파는 것보다 비싸다. 그 덤은 정해진 범위 안이다.
                Assert.Greater(recipe.Result.SellPrice, ingredientValue, id + " 가 재료보다 싸거나 같다");
                int percent = recipe.Result.SellPrice * PercentScale / ingredientValue;
                Assert.GreaterOrEqual(percent, MinPricePercent, id + " 의 값의 배율 (%)");
                Assert.LessOrEqual(percent, MaxPricePercent, id + " 의 값의 배율 (%)");
            }
        }

        [Test]
        public void Recipes_Ingredients_AreDistinctProduceAndNeverDishes()
        {
            CookingSettings settings = LoadSettings();

            for (int i = 0; i < settings.RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                string id = recipe.Result.Id;
                Assert.GreaterOrEqual(recipe.IngredientCount, 1, id + " 의 재료 줄 수");
                Assert.LessOrEqual(recipe.IngredientCount, MaxIngredientLines, id + " 의 재료 줄 수");

                var seen = new HashSet<string>();
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    ItemDefinition ingredient = recipe.GetIngredient(line);
                    Assert.IsTrue(ingredient != null, id + " 의 재료가 비어 있다");
                    Assert.AreEqual(ItemKind.Produce, ingredient.Kind, id + " 의 재료 " + ingredient.Id + " 의 종류");

                    // 재료는 가게가 팔지 않는다. 재화로 재료를 사서 요리로 불리는 고리가 없다.
                    Assert.AreEqual(0, ingredient.BuyPrice, id + " 의 재료 " + ingredient.Id + " 의 사는 값");

                    // 요리가 재료가 되면 값이 곱으로 불어나는 사슬이 생긴다.
                    Assert.IsFalse(settings.IsDish(ingredient.Id), id + " 의 재료가 요리다: " + ingredient.Id);
                    Assert.IsTrue(seen.Add(ingredient.Id), id + " 에 같은 재료가 두 줄이다: " + ingredient.Id);
                    Assert.GreaterOrEqual(recipe.GetCount(line), 1, id + " 의 " + ingredient.Id + " 의 수");
                }
            }
        }

        [TestCase(Season.Spring, FishSkewerId)]
        [TestCase(Season.Summer, SaladId)]
        [TestCase(Season.Autumn, FishSkewerId)]
        [TestCase(Season.Winter, HotPotId)]
        public void Recipes_EverySeason_HasOneFromThatSeasonWithoutAnimalGoods(Season season, string expectedDishId)
        {
            CookingSettings settings = LoadSettings();

            // 축사를 되살리기 전에도 그 계절에 나는 것만으로 만들 수 있는 요리.
            var dishIds = new List<string>();
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                if (UsesAnimalGoods(recipe))
                {
                    continue;
                }

                bool allInSeason = true;
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    allInSeason &= IsFoundInSeason(recipe.GetIngredient(line).Id, season);
                }

                if (allInSeason)
                {
                    dishIds.Add(recipe.Result.Id);
                }
            }

            Assert.GreaterOrEqual(dishIds.Count, 1, season + " 에 축사의 산출물 없이 만드는 요리가 없다");
            CollectionAssert.Contains(dishIds, expectedDishId, season + " 의 요리");

            // 겨울에는 낚시와 채집이 줄어든다. 남는 하나가 무엇인지까지 고정한다.
            if (season == Season.Winter)
            {
                CollectionAssert.AreEqual(new[] { HotPotId }, dishIds, "겨울의 요리");
            }
        }

        [Test]
        public void Recipes_TwoWithoutAndTwoWithAnimalGoods()
        {
            CookingSettings settings = LoadSettings();

            int withAnimalGoods = 0;
            int withoutAnimalGoods = 0;
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                if (UsesAnimalGoods(RequireRecipe(settings, i)))
                {
                    withAnimalGoods++;
                }
                else
                {
                    withoutAnimalGoods++;
                }
            }

            Assert.GreaterOrEqual(withoutAnimalGoods, MinRecipesPerGroup, "달걀·우유를 쓰지 않는 레시피의 수");
            Assert.GreaterOrEqual(withAnimalGoods, MinRecipesPerGroup, "달걀·우유를 쓰는 레시피의 수");
        }

        [Test]
        public void Settings_IsDish_TrueOnlyForRecipeResults()
        {
            ItemCatalog catalog = LoadCatalog();
            CookingSettings settings = LoadSettings();

            Assert.AreEqual(ItemCount, catalog.ItemCount, "전제: 카탈로그의 아이템 수");
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = catalog.GetItem(i);
                Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + i);
                Assert.AreEqual(
                    Array.IndexOf(CreateDishIds(), item.Id) >= 0, settings.IsDish(item.Id), item.Id + " 가 요리인가");
            }

            Assert.IsFalse(settings.IsDish(null), "null");
            Assert.IsFalse(settings.IsDish(string.Empty), "빈 글자");
            Assert.IsFalse(settings.IsDish(UnknownItemId), "모르는 id");
        }

        [Test]
        public void Settings_FedSpeedMultiplier_IsOnePointThree()
        {
            Assert.AreEqual(FedSpeedMultiplier, LoadSettings().FedSpeedMultiplier);
        }

        [Test]
        public void Settings_EatConfirm_IsHundredCoinsAndThreeSeconds()
        {
            CookingSettings settings = LoadSettings();

            Assert.AreEqual(EatConfirmSellPrice, settings.EatConfirmSellPrice);
            Assert.AreEqual(EatConfirmSeconds, settings.EatConfirmSeconds);
        }

        [TestCase(FishSkewerId, false)]
        [TestCase(SaladId, false)]
        [TestCase(HotPotId, false)]
        [TestCase(PuddingId, true)]
        [TestCase(CatnipCookieId, true)]
        [TestCase(CarrotCakeId, true)]
        [TestCase(CheeseOmeletId, true)]
        [TestCase(EggSaladId, true)]
        public void Dishes_AtOrAboveConfirmPrice_AreTheExpensiveOnes(string dishId, bool needsConfirm)
        {
            Assert.IsTrue(LoadCatalog().TryGetItem(dishId, out ItemDefinition dish), "카탈로그에 요리가 없다: " + dishId);

            Assert.AreEqual(needsConfirm, dish.SellPrice >= LoadSettings().EatConfirmSellPrice, dishId + " 를 먹기 전에 묻는가");
        }

        [TestCase("Mochi", PuddingId, FishSkewerId + "," + CarrotCakeId)]
        [TestCase("Nabi", CatnipCookieId, SaladId)]
        [TestCase("Kkami", HotPotId, CarrotCakeId)]
        public void Residents_Tastes_IncludeDishes(string residentId, string lovedDishId, string likedDishIds)
        {
            ResidentDefinition resident = LoadResident(residentId);
            string[] liked = likedDishIds.Split(IdSeparator);

            // 아주 좋아하는 요리 하나, 좋아하는 요리 하나나 둘, 나머지는 보통이다.
            foreach (string dishId in CreateDishIds())
            {
                GiftTaste expected = GiftTaste.Neutral;
                if (dishId == lovedDishId)
                {
                    expected = GiftTaste.Loved;
                }
                else if (Array.IndexOf(liked, dishId) >= 0)
                {
                    expected = GiftTaste.Liked;
                }

                Assert.AreEqual(expected, resident.GetTaste(dishId), residentId + " 에게 " + dishId);
            }

            // 요리가 생기기 전의 아주 좋아하는 것은 그대로다.
            string oldLovedId = GetOldLovedId(residentId);
            Assert.AreEqual(GiftTaste.Loved, resident.GetTaste(oldLovedId), residentId + " 에게 " + oldLovedId);
        }

        [Test]
        public void Residents_LovedGiftLines_NameNoItem()
        {
            string[] residentIds = { "Mochi", "Nabi", "Kkami" };
            string[] lines =
            {
                "My favorite! My tummy loves you!",
                "Wheee! You're the best!",
                "This... H-how did you know?",
            };

            ItemCatalog catalog = LoadCatalog();

            for (int i = 0; i < residentIds.Length; i++)
            {
                string line = LoadResident(residentIds[i]).GetGiftLine(GiftTaste.Loved);
                Assert.AreEqual(lines[i], line, residentIds[i] + " 의 아주 좋아함의 대사");

                // 수확물과 요리가 같은 대사를 듣는다. 어느 아이템의 이름도 부르지 않는다.
                for (int item = 0; item < catalog.ItemCount; item++)
                {
                    string itemId = catalog.GetItem(item).Id;
                    Assert.Less(
                        line.IndexOf(itemId, StringComparison.OrdinalIgnoreCase), 0,
                        residentIds[i] + " 의 대사에 아이템의 이름이 있다: " + itemId);
                }
            }
        }

        [Test]
        public void Art_DishIcons_ExistAndDifferFromEveryItemIcon()
        {
            foreach (string dishId in CreateDishIds())
            {
                // 요리의 아이콘은 화풍 그림이다 (M11b S16).
                Assert.IsTrue(File.Exists(PaintedIcons.SpritePath(dishId)), "그림 파일이 없다: " + PaintedIcons.SpritePath(dishId));
            }

            // 카탈로그의 모든 아이콘이 서로 다르다. 같은 그림이 둘이면 핫바와 요리 창에서 아이템을 구분할 수 없다.
            ItemCatalog catalog = LoadCatalog();
            var iconFiles = new List<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                iconFiles.Add(AssetDatabase.GetAssetPath(catalog.GetItem(i).Icon).Substring(AssetsPrefix.Length));
            }

            Assert.AreEqual(ItemCount, iconFiles.Count);
            AssertFilesDiffer(iconFiles);
        }

        [Test]
        public void Home_Stove_IsBlockedInteractableAtDesignCell()
        {
            var stoveCell = new Vector2Int(6, 6);
            var standCell = new Vector2Int(6, 5);
            var doorCell = new Vector2Int(4, 1);

            Region home = InstantiateRegion(HomeId);
            try
            {
                // 화덕은 침대처럼 칸 하나를 막고 서 있다. 고양이는 그 앞 칸에 서서 쓴다.
                Assert.IsFalse(home.WalkGrid.IsWalkable(stoveCell), "화덕의 칸을 걸을 수 있다: " + stoveCell);
                Assert.IsTrue(home.TryGetInteractableAt(stoveCell, out Interactable found), "화덕의 칸에 상호작용 대상이 없다: " + stoveCell);
                Assert.IsInstanceOf<Stove>(found, "화덕의 칸에 있는 것이 화덕이 아니다");

                Assert.IsTrue(
                    GridPathfinder.TryFindNearestWalkable(home.WalkGrid, stoveCell, doorCell, MaxSnapRadius, out Vector2Int standing),
                    "화덕 옆에 설 수 있는 칸이 없다");
                Assert.AreEqual(standCell, standing, "화덕을 탭했을 때 서는 칸");

                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(home.WalkGrid, doorCell, standCell, path),
                    "문 앞 " + doorCell + " 에서 화덕 앞 " + standCell + " 까지 길이 없다");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Home_WalkableCellCount_IsUnchanged()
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
        public void Regions_Stove_ExistsOnlyInHome()
        {
            string[] regionIds = { VillageId, FarmId, HomeId, RanchId };
            int[] stoveCounts = { 0, 0, 1, 0 };

            for (int i = 0; i < regionIds.Length; i++)
            {
                Region region = InstantiateRegion(regionIds[i]);
                try
                {
                    Assert.AreEqual(
                        stoveCounts[i], region.GetComponentsInChildren<Stove>(true).Length, regionIds[i] + " 의 화덕 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Home_BedSpawnsAndPortal_AreWhereTheyWere()
        {
            var stoveCell = new Vector2Int(6, 6);
            var bedCell = new Vector2Int(1, 5);
            var bedSideCell = new Vector2Int(1, 4);
            var fromFarmCell = new Vector2Int(4, 1);
            var portalCell = new Vector2Int(4, 0);

            Region home = InstantiateRegion(HomeId);
            try
            {
                Bed bed = home.GetComponentInChildren<Bed>(true);
                Assert.IsTrue(bed != null, "집에 침대가 없다");
                Assert.AreEqual(bedCell, home.WorldToCell(bed.transform.position), "침대의 칸");

                Assert.IsTrue(home.TryGetSpawnPosition(BedSideSpawnId, out Vector3 bedSide), "집에 스폰 지점이 없다: " + BedSideSpawnId);
                Assert.AreEqual(bedSideCell, home.WorldToCell(bedSide), BedSideSpawnId + " 의 칸");
                Assert.IsTrue(home.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 fromFarm), "집에 스폰 지점이 없다: " + FromFarmSpawnId);
                Assert.AreEqual(fromFarmCell, home.WorldToCell(fromFarm), FromFarmSpawnId + " 의 칸");
                Assert.IsTrue(home.TryGetPortalAt(portalCell, out _), "집의 포털이 제자리에 없다: " + portalCell);

                // 화덕에 닿는 칸(여덟 방향의 옆 칸)에 침대와 포털이 없다. 화덕으로 걷다가 잠 확인이 뜨거나 지역이 바뀌지 않는다.
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var neighbour = new Vector2Int(stoveCell.x + dx, stoveCell.y + dy);
                        if (neighbour == stoveCell)
                        {
                            continue;
                        }

                        Assert.AreNotEqual(bedCell, neighbour, "화덕의 옆 칸이 침대다");
                        Assert.IsFalse(home.TryGetPortalAt(neighbour, out _), "화덕의 옆 칸에 포털이 있다: " + neighbour);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Art_StoveTile_DiffersFromWallBedAndFloor()
        {
            // 화덕과, 그것이 놓이는 벽, 같은 방의 침대와 바닥, 같은 모양의 다른 대상(게시판, 좌판, 출하 상자).
            string[] otherTileNames = { "InnerWall", "Bed", "Floor", "QuestBoard", "ShopStall", "ShippingBin" };
            string stoveFile = TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + StoveTileName + PngExtension;

            foreach (string otherTileName in otherTileNames)
            {
                var files = new List<string>
                {
                    stoveFile,
                    TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + otherTileName + PngExtension,
                };

                AssertFilesDiffer(files);
            }
        }

        // 요리의 id. 이 순서가 요리 창의 줄 순서다.
        private static string[] CreateDishIds()
        {
            return new[] { FishSkewerId, SaladId, HotPotId, PuddingId, CatnipCookieId, CarrotCakeId, CheeseOmeletId, EggSaladId };
        }

        // 그 요리의 카탈로그의 자리: 앞의 여섯은 가구의 앞, 뒤의 둘은 가공품 뒤, 맨 끝의 집들이 깔개 앞이다 (S14, M10h).
        private static int DishIndex(int dish)
        {
            return dish < FirstDishCount ? FirstDishIndex + dish : ItemCount - TrailingGiftCount - DishCount + dish;
        }

        // 요리가 생기기 전부터 그 주민이 아주 좋아하던 수확물.
        private static string GetOldLovedId(string residentId)
        {
            switch (residentId)
            {
                case "Mochi":
                    return "Pumpkin";
                case "Nabi":
                    return "Catnip";
                case "Kkami":
                    return "Carrot";
                default:
                    Assert.Fail("표에 없는 주민이다: " + residentId);
                    return string.Empty;
            }
        }

        // 공방의 가공품도 축사의 산출물로 만든다.
        private static bool UsesAnimalGoods(RecipeDefinition recipe)
        {
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                string id = recipe.GetIngredient(line).Id;
                if (id == EggId || id == MilkId || id == CheeseId || id == PickledEggId)
                {
                    return true;
                }
            }

            return false;
        }

        // 재료가 나는 계절의 표 (기획의 표를 옮긴 것). 작물은 심을 수 있는 계절, 물고기와 채집물은 나는 계절이다.
        private static bool IsFoundInSeason(string itemId, Season season)
        {
            switch (itemId)
            {
                case "Catnip":
                case "Clover":
                    return season == Season.Spring || season == Season.Summer;
                case "Carrot":
                    return season == Season.Spring || season == Season.Autumn;
                case "Minnow":
                    return season != Season.Winter;
                case "Trout":
                case "Mushroom":
                    return season == Season.Autumn || season == Season.Winter;
                default:
                    Assert.Fail("계절의 표에 없는 재료다: " + itemId);
                    return false;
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

        private static RecipeDefinition RequireRecipe(CookingSettings settings, int index)
        {
            RecipeDefinition recipe = settings.GetRecipe(index);
            Assert.IsTrue(recipe != null, "레시피의 자리가 비어 있다: " + index);
            Assert.IsTrue(recipe.Result != null, "레시피에 결과가 없다: " + recipe.name);
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                Assert.IsTrue(recipe.GetIngredient(line) != null, "레시피의 재료가 비어 있다: " + recipe.name);
            }

            return recipe;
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

        private static ResidentDefinition LoadResident(string residentId)
        {
            string path = ResidentAssetPrefix + residentId + AssetExtension;
            var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsTrue(resident != null, "주민 정의가 없다: " + path);
            return resident;
        }

        private static CookingSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CookingSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }
    }
}
