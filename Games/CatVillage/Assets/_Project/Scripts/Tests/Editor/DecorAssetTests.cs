using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// 빌더가 만든 집 꾸미기의 에셋(가구의 아이템과 그림, 꾸미기의 수치, 가구의 레시피, 지역 프리팹의 진열대·작업대·꾸미기 층, 넓힌 집)이 설계와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다. 가구의 id 와 값은 여기에 상수로 다시 적는다.
    /// </summary>
    public sealed class DecorAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string CookingSettingsAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string QuestAssetPath = DataFolder + "/SO_Quest_Barn.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string WildAssetPrefix = DataFolder + "/SO_Wild_";
        private const string RegionAssetPrefix = DataFolder + "/SO_Region_";
        private const string AssetExtension = ".asset";
        private const string RegionPrefabPrefix = "Assets/_Project/Prefabs/Environment/P_Region_";
        private const string PrefabExtension = ".prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Gameplay/P_CatPlayer.prefab";

        // Application.dataPath 아래의 그림 파일.
        private const string AssetsPrefix = "Assets/";
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string PngExtension = ".png";
        private const string IconNamePrefix = "SPR_Icon_";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string TileNamePrefix = "TILE_";
        private const string FurnitureTilePrefix = "Furniture";
        private const string RecipeNamePrefix = "SO_Recipe_";
        private const string CoinIconName = "SPR_Icon_Coin";
        private const string ExpansionIconName = "SPR_Icon_HomeExpansion";

        private const string ObstaclesPath = "Grid/Obstacles";
        private const string FarmCropsPath = "Grid/FarmCrops";
        private const string DecorPath = "Grid/Decor";
        private const string DecorFieldName = "_decor";
        private const string LovedGiftsFieldName = "_lovedGifts";
        private const string LikedGiftsFieldName = "_likedGifts";
        private const string CraftTablePath = "Interactables/CraftTable";
        private const string FurnitureStallPath = "Interactables/FurnitureStall";
        private const string CraftTableTileName = "TILE_CraftTable";
        private const string FurnitureStallTileName = "TILE_FurnitureStall";
        private const string WallTileName = "TILE_Wall";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";
        private const string HomeLargeName = "HomeLarge";
        private const string HomeLargePrefabName = "P_Region_HomeLarge";
        private const string UnknownItemId = "Ghost";
        private const string RugId = "Rug";
        private const string WelcomeRugId = "WelcomeRug";
        private const string CatnipPillowId = "CatnipPillow";

        private const int ItemCount = 62;

        // 카탈로그의 끝 여섯은 공방의 가공품 셋, 그것을 쓰는 요리 둘 (M11b), 집들이 깔개 (M10h) 다. 다른 가구 스물넷은 그 앞에서 끝난다.
        private const int TailCount = 6;
        private const int FirstFurnitureIndex = 32;

        // 가구 스물다섯: 앞의 여덟은 사거나 만드는 기본 가구, 다음 여덟은 도감의 기념 가구, 그다음 여덟은 축제 가구, 끝은 선물로만 받는 집들이 깔개다 (M10h).
        // 뒤의 열일곱은 값도 레시피도 없다. 카탈로그에서는 앞의 스물넷이 이어서 서고, 집들이 깔개는 맨 끝에 따로 선다 (앞의 번호를 밀지 않는다).
        private const int FurnitureCount = 25;
        private const int GiftCount = 1;
        private const int BaseFurnitureCount = 8;
        private const int TrophyCount = 8;
        private const int FestivalCount = 8;
        private const int FurnitureMaxStack = 99;
        private const int ShopCount = 4;
        private const int RecipeCount = 4;
        private const int DishRecipeCount = 8;
        private const int ExpansionPrice = 5000;
        private const float ExpandConfirmSeconds = 3f;
        private const int SellDivisor = 2;
        private const int MaxIngredientLines = 3;
        private const int MaxIngredientCount = 10;
        private const int RegionCount = 4;

        private const int BaseWidth = 9;
        private const int LargeWidth = 13;
        private const int MapHeight = 7;
        private const int BaseFloorCount = 35;
        private const int LargeFloorCount = 55;
        private const int DecorSortingOrder = 4;

        // 처음 집의 동쪽 벽 가운데 넓힌 집에서 바닥이 되는 칸: x 8, y 1~5.
        private const int EastWallX = 8;
        private const int FirstFloorY = 1;
        private const int LastFloorY = 5;

        // PlayerController 와 같은 값: 막힌 칸을 탭했을 때 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        [Test]
        public void Settings_Gift_IsTheWelcomeRugOnTheFirstMorning()
        {
            DecorSettings settings = AssetDatabase.LoadAssetAtPath<DecorSettings>(SettingsAssetPath);
            Assert.AreEqual(2, settings.GiftDay, "새 게임의 첫 아침");
            Assert.AreEqual(WelcomeRugId, settings.Gift.Id);
            Assert.IsTrue(settings.IsWalkable(settings.IndexOf(settings.Gift.Id)), "방 가운데에 저절로 놓여도 길을 막지 않는 가구다");

            // 가방이 찼을 때 놓일 칸: 두 집 모두에서 실제로 놓인다. 깨는 자리의 앞 칸은 없다 (첫 누름이 그것을 다시 집는다).
            Assert.GreaterOrEqual(settings.GiftCellCount, 5);
            var keepClear = new HashSet<Vector2Int>();
            for (int i = 0; i < settings.KeepClearCellCount; i++)
            {
                keepClear.Add(settings.GetKeepClearCell(i));
            }

            for (int level = DecorSettings.BaseLevel; level <= DecorSettings.ExpandedLevel; level++)
            {
                var floor = new HashSet<Vector2Int>();
                for (int i = 0; i < settings.GetFloorCellCount(level); i++)
                {
                    floor.Add(settings.GetFloorCell(level, i));
                }

                var seen = new HashSet<Vector2Int>();
                for (int i = 0; i < settings.GiftCellCount; i++)
                {
                    Vector2Int cell = settings.GetGiftCell(i);
                    Assert.IsTrue(seen.Add(cell), "같은 칸이 두 번 있다: " + cell);
                    Assert.AreNotEqual(new Vector2Int(1, 3), cell);
                    Assert.IsTrue(floor.Contains(cell), "바닥이 아니다: " + cell);
                    Assert.IsFalse(keepClear.Contains(cell), "비워 두는 칸이다: " + cell);
                }
            }
        }

        [Test]
        public void Catalog_Furniture_KeepTheirPlacesWithKindStackAndSellPrices()
        {
            // 기본 가구 여덟, 기념 가구 여덟, 축제 가구 여덟이 이어서 서고 집들이 깔개는 맨 끝이다. 기본 가구가 아닌 것은 파는 값이 없다.
            string[] ids = CreateFurnitureIds();
            int[] sellPrices =
            {
                75, 150, 100, 125, 95, 16, 148, 58,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0,
            };

            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            Assert.AreEqual(ItemCount, FirstFurnitureIndex + FurnitureCount - GiftCount + TailCount, "전제: 이어서 선 가구 뒤에는 공방의 가공품과 그 요리와 집들이 깔개뿐이다");
            Assert.AreEqual(
                FurnitureCount, BaseFurnitureCount + TrophyCount + FestivalCount + GiftCount, "전제: 가구는 기본, 기념, 축제, 선물 가구다");
            Assert.AreEqual(FurnitureCount, ids.Length, "전제: 가구의 id 의 수");
            for (int i = 0; i < FurnitureCount; i++)
            {
                string id = ids[i];
                ItemDefinition item = RequireItem(catalog, IsGiftIndex(i) ? ItemCount - 1 : FirstFurnitureIndex + i);
                Assert.AreEqual(id, item.Id, "카탈로그의 순서나 id 가 다르다");
                Assert.AreEqual(ItemKind.Furniture, item.Kind, id + " 의 종류");
                Assert.AreEqual(FurnitureMaxStack, item.MaxStack, id + " 의 최대 묶음");
                Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");

                // 가게의 값은 아이템에 없다 (있으면 씨앗 가게 창에 뜬다). 파는 값은 아이템에 있다 (정산이 읽는다).
                Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
                Assert.AreEqual(sellPrices[i], item.SellPrice, id + " 의 파는 값");
                Assert.AreEqual(sellPrices[i], catalog.GetSellPrice(id), id + " 의 파는 값 (카탈로그)");
                for (int season = 0; season < GameCalendar.SeasonCount; season++)
                {
                    Assert.IsFalse(item.IsSoldIn((Season)season), id + " 가 씨앗 가게에서 팔린다: " + (Season)season);
                }

                Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
                Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
                Assert.AreEqual(IconNamePrefix + id, item.Icon.name);
            }

            for (int i = 0; i < FirstFurnitureIndex; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                Assert.AreNotEqual(ItemKind.Furniture, item.Kind, "가구가 아닌 자리에 가구가 있다: " + item.Id);
            }
        }

        [Test]
        public void Settings_RestDelay_OutlastsNoticesAndPrecedesLateHint()
        {
            var controls = AssetDatabase.LoadAssetAtPath<ControlSettings>(PlaceholderScenes.ControlSettingsAssetPath);
            var game = AssetDatabase.LoadAssetAtPath<GameSettings>("Assets/_Project/Data/SO_GameSettings_Main.asset");
            var guide = AssetDatabase.LoadAssetAtPath<GuideSettings>("Assets/_Project/Data/SO_GuideSettings_Main.asset");

            // 알림을 읽는 사이에는 눕지 않는다. 늦은 힌트가 올 때는 이미 쉬고 있다 (힌트에 놀라 눕는 것처럼 보이지 않는다).
            // 안내의 한 줄 (3초) 보다 길어야 한다는 단언은 뺐다 (M10h S8): 어떤 입력이든 그 프레임에 깨므로 2.5초로 일찍 눕는다.
            Assert.AreEqual(2.5f, controls.RestDelaySeconds, 0.001f, "쉬기까지의 시간");
            Assert.Greater(controls.RestDelaySeconds, game.NoticeSeconds, "알림이 떠 있는 동안 눕는다");
            Assert.Less(controls.RestDelaySeconds, guide.HintIdleSeconds, "늦은 힌트보다 늦게 눕는다");
        }

        [Test]
        public void Settings_Furniture_MatchDesignTable()
        {
            string[] ids = CreateFurnitureIds();
            bool[] walkable =
            {
                false, false, true, false, true, false, false, false,
                false, false, false, false, false, false, false, false,
                false, false, false, false, false, false, false, false,
                true,
            };
            int[] prices =
            {
                150, 300, 200, 250, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 0,
                0,
            };

            DecorSettings settings = LoadSettings();
            var controls = AssetDatabase.LoadAssetAtPath<ControlSettings>(PlaceholderScenes.ControlSettingsAssetPath);

            Assert.AreEqual(FurnitureCount, settings.FurnitureCount);
            for (int i = 0; i < FurnitureCount; i++)
            {
                string id = ids[i];
                ItemDefinition item = settings.GetFurniture(i);
                Assert.IsTrue(item != null, "가구의 자리가 비어 있다: " + id);
                Assert.AreEqual(id, item.Id, "가구의 순서나 id 가 다르다: " + Text(i));
                Assert.AreEqual(walkable[i], settings.IsWalkable(i), id + " 를 밟을 수 있는가");
                float feet = settings.GetRestFeet(i);
                Assert.AreEqual(walkable[i], feet > 0f, id + " 에 쉴 때의 발의 높이가 있는가 (밟는 가구에만 있다)");
                if (walkable[i])
                {
                    // 아래 칸이 벽이어도 몸이 걸치지 않고, 위 칸으로 넘어가지 않는다.
                    Assert.Greater(feet, controls.BodyRadius, id + " 위에서 쉬는 고양이의 몸이 아래 칸에 걸친다");
                    Assert.Less(feet, 1f - controls.BodyRadius, id + " 위에서 쉬는 고양이의 몸이 위 칸에 걸친다");
                }

                Assert.AreEqual(prices[i], settings.GetPrice(i), id + " 의 가게 값");
                TileBase tile = settings.GetTile(i);
                Assert.IsTrue(tile != null, id + " 에 타일이 없다");
                Assert.AreEqual(TileNamePrefix + FurnitureTilePrefix + id, tile.name);
                Assert.AreEqual(i, settings.IndexOf(id), id + " 의 번호");
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetFurniture(FurnitureCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetPrice(-1));
        }

        [Test]
        public void Settings_ShopRows_AreThePricedFourInOrder()
        {
            DecorSettings settings = LoadSettings();

            Assert.AreEqual(ShopCount, settings.ShopCount);
            for (int row = 0; row < ShopCount; row++)
            {
                Assert.AreEqual(row, settings.GetShopFurniture(row), "가게의 줄 " + Text(row));
            }

            Assert.AreEqual(-1, settings.GetShopFurniture(-1), "줄 -1");
            Assert.AreEqual(-1, settings.GetShopFurniture(ShopCount), "가게의 줄 밖");
        }

        [Test]
        public void Settings_Recipes_MatchDesignTable()
        {
            string[] resultIds = { "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree" };
            string[][] ingredientIds =
            {
                new[] { "Catnip", "Clover" },
                new[] { "Minnow", "Carp" },
                new[] { "Pumpkin", "Acorn" },
                new[] { "Pinecone", "Mushroom" },
            };
            int[][] counts =
            {
                new[] { 6, 4 },
                new[] { 6, 2 },
                new[] { 2, 3 },
                new[] { 8, 2 },
            };

            DecorSettings settings = LoadSettings();

            Assert.AreEqual(RecipeCount, settings.RecipeCount);
            for (int i = 0; i < RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                Assert.AreEqual(resultIds[i], recipe.Result.Id, "작업대의 줄 " + Text(i) + " 의 결과");
                Assert.AreEqual(RecipeNamePrefix + resultIds[i], recipe.name);
                Assert.AreEqual(ingredientIds[i].Length, recipe.IngredientCount, resultIds[i] + " 의 재료 줄의 수");
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    Assert.AreEqual(ingredientIds[i][line], recipe.GetIngredient(line).Id, resultIds[i] + " 의 재료 " + Text(line));
                    Assert.AreEqual(counts[i][line], recipe.GetCount(line), resultIds[i] + " 의 재료 수 " + Text(line));
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetRecipe(RecipeCount));
        }

        [Test]
        public void Settings_Recipes_UseOnlyRawProduceWithinPanelLimits()
        {
            DecorSettings settings = LoadSettings();
            CookingSettings cooking = LoadCookingSettings();

            Assert.AreEqual(RecipeCount, settings.RecipeCount, "전제: 레시피의 수");
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                Assert.GreaterOrEqual(recipe.IngredientCount, 1, recipe.name + " 의 재료 줄");
                Assert.LessOrEqual(recipe.IngredientCount, MaxIngredientLines, recipe.name + " 의 재료 줄");

                var seen = new HashSet<string>();
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    ItemDefinition ingredient = recipe.GetIngredient(line);
                    Assert.AreEqual(ItemKind.Produce, ingredient.Kind, recipe.name + " 의 재료의 종류: " + ingredient.Id);
                    Assert.IsFalse(cooking.IsDish(ingredient.Id), recipe.name + " 의 재료가 요리다: " + ingredient.Id);
                    Assert.IsTrue(seen.Add(ingredient.Id), recipe.name + " 에 같은 재료가 두 줄이다: " + ingredient.Id);
                    Assert.GreaterOrEqual(recipe.GetCount(line), 1, recipe.name + " 의 재료 수");
                    Assert.LessOrEqual(recipe.GetCount(line), MaxIngredientCount, recipe.name + " 의 재료 수");
                }
            }

            // 모든 기본 가구는 사거나 만드는 길이 정확히 하나다. 나머지는 둘 다 없다 (도감, 축제의 가게, 집들이 선물로만 받는다).
            Assert.AreEqual(FurnitureCount, settings.FurnitureCount, "전제: 가구의 수");
            for (int i = 0; i < settings.FurnitureCount; i++)
            {
                string id = settings.GetFurniture(i).Id;
                if (IsTrophyIndex(i) || IsFestivalIndex(i) || IsGiftIndex(i))
                {
                    Assert.AreEqual(0, settings.GetPrice(i), id + " 의 가게 값");
                    Assert.AreEqual(0, CountRecipesOf(settings, id), id + " 를 만드는 레시피의 수");
                    continue;
                }

                int expected = settings.GetPrice(i) == 0 ? 1 : 0;
                Assert.AreEqual(expected, CountRecipesOf(settings, id), id + " 를 만드는 레시피의 수");
            }
        }

        [Test]
        public void Settings_Recipes_EverySeasonHasOneFromThatSeasonAlone()
        {
            DecorSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                int count = 0;
                for (int i = 0; i < settings.RecipeCount; i++)
                {
                    RecipeDefinition recipe = RequireRecipe(settings, i);
                    bool allInSeason = true;
                    for (int line = 0; line < recipe.IngredientCount; line++)
                    {
                        allInSeason &= IsFoundInSeason(catalog, recipe.GetIngredient(line).Id, (Season)season);
                    }

                    if (allInSeason)
                    {
                        count++;
                    }
                }

                Assert.GreaterOrEqual(count, 1, "그 계절의 것만으로 만드는 가구가 없다: " + (Season)season);
            }
        }

        [Test]
        public void Settings_ExpansionPriceAndConfirm_MatchDecision()
        {
            DecorSettings settings = LoadSettings();

            Assert.AreEqual(ExpansionPrice, settings.ExpansionPrice);
            Assert.AreEqual(ExpandConfirmSeconds, settings.ExpandConfirmSeconds);
            Assert.IsTrue(settings.CoinIcon != null, "동전 그림이 없다");
            Assert.AreEqual(CoinIconName, settings.CoinIcon.name);
            Assert.IsTrue(settings.ExpansionIcon != null, "확장의 그림이 없다");
            Assert.AreEqual(ExpansionIconName, settings.ExpansionIcon.name);
            Assert.AreEqual(0, DecorSettings.BaseLevel);
            Assert.AreEqual(1, DecorSettings.ExpandedLevel);
        }

        [Test]
        public void Settings_GetPlacement_KnowsExactlyTheFurnitureKind()
        {
            DecorSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();

            // 가구인가는 두 곳이 같은 답을 낸다: 아이템의 종류와, 꾸미기의 수치의 목록.
            Assert.AreEqual(ItemCount, catalog.ItemCount, "전제: 카탈로그의 아이템 수");
            int furnitureCount = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = RequireItem(catalog, i);
                if (item.Kind == ItemKind.Furniture)
                {
                    furnitureCount++;
                    bool isWalkable = item.Id == RugId || item.Id == WelcomeRugId || item.Id == CatnipPillowId;
                    int expected = isWalkable ? DecorLayout.WalkableItem : DecorLayout.BlockingItem;
                    Assert.AreEqual(expected, settings.GetPlacement(item.Id), item.Id + " 의 놓임");
                    Assert.GreaterOrEqual(settings.IndexOf(item.Id), 0, item.Id + " 의 번호");
                }
                else
                {
                    Assert.AreEqual(DecorLayout.UnknownItem, settings.GetPlacement(item.Id), item.Id + " 는 가구가 아니다");
                    Assert.AreEqual(-1, settings.IndexOf(item.Id), item.Id + " 의 번호");
                }
            }

            Assert.AreEqual(FurnitureCount, furnitureCount, "종류가 가구인 아이템의 수");
            Assert.AreEqual(DecorLayout.UnknownItem, settings.GetPlacement(null), "null");
            Assert.AreEqual(DecorLayout.UnknownItem, settings.GetPlacement(string.Empty), "빈 글자");
            Assert.AreEqual(DecorLayout.UnknownItem, settings.GetPlacement(UnknownItemId), "모르는 id");
            Assert.AreEqual(-1, settings.IndexOf(null), "null");
            Assert.AreEqual(-1, settings.IndexOf(string.Empty), "빈 글자");
            Assert.AreEqual(-1, settings.IndexOf(UnknownItemId), "모르는 id");
        }

        [Test]
        public void Settings_BaseMap_MatchesHomePrefab()
        {
            DecorSettings settings = LoadSettings();

            Assert.AreEqual(BaseWidth, settings.GetMapWidth(DecorSettings.BaseLevel));
            Assert.AreEqual(MapHeight, settings.GetMapHeight(DecorSettings.BaseLevel));
            Assert.AreEqual(BaseFloorCount, settings.GetFloorCellCount(DecorSettings.BaseLevel));

            Region home = InstantiateRegionPrefab(HomeId);
            try
            {
                AssertFloorMatchesWalkGrid(settings, DecorSettings.BaseLevel, home);
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Settings_ExpandedMap_MatchesLargePrefab()
        {
            DecorSettings settings = LoadSettings();

            Assert.AreEqual(LargeWidth, settings.GetMapWidth(DecorSettings.ExpandedLevel));
            Assert.AreEqual(MapHeight, settings.GetMapHeight(DecorSettings.ExpandedLevel));
            Assert.AreEqual(LargeFloorCount, settings.GetFloorCellCount(DecorSettings.ExpandedLevel));

            Region large = InstantiateRegionPrefab(HomeLargeName);
            try
            {
                AssertFloorMatchesWalkGrid(settings, DecorSettings.ExpandedLevel, large);
            }
            finally
            {
                Object.DestroyImmediate(large.gameObject);
            }

            // 넓힌 집의 바닥은 처음 집의 바닥을 전부 품는다 (놓아 둔 가구의 칸이 그대로다).
            HashSet<Vector2Int> expandedFloor = CollectFloor(settings, DecorSettings.ExpandedLevel);
            foreach (Vector2Int cell in CollectFloor(settings, DecorSettings.BaseLevel))
            {
                Assert.IsTrue(expandedFloor.Contains(cell), "넓힌 집에서 바닥이 아니게 된 칸: " + cell);
            }
        }

        [Test]
        public void Settings_KeepClearCells_AreDoorSpawnsAndFacilityFronts()
        {
            // 문, 문 앞(FromFarm), 깨는 자리(BedSide = 침대의 아래), 작업대 앞, 일꾼 게시판 앞, 화덕 앞.
            var expected = new HashSet<Vector2Int>
            {
                new Vector2Int(4, 0), new Vector2Int(4, 1), new Vector2Int(1, 4),
                new Vector2Int(2, 5), new Vector2Int(4, 5), new Vector2Int(6, 5),
            };
            var door = new Vector2Int(4, 0);

            DecorSettings settings = LoadSettings();

            Assert.AreEqual(expected.Count, settings.KeepClearCellCount);
            var keepClear = new HashSet<Vector2Int>();
            for (int i = 0; i < settings.KeepClearCellCount; i++)
            {
                Vector2Int cell = settings.GetKeepClearCell(i);
                Assert.IsTrue(expected.Contains(cell), "설계에 없는 비워 두는 칸: " + cell);
                Assert.IsTrue(keepClear.Add(cell), "비워 두는 칸이 겹친다: " + cell);
            }

            Assert.AreEqual(door, settings.DoorCell);

            string[] prefabNames = { HomeId, HomeLargeName };
            foreach (string prefabName in prefabNames)
            {
                Region region = InstantiateRegionPrefab(prefabName);
                try
                {
                    Assert.IsTrue(region.TryGetPortalAt(settings.DoorCell, out _), prefabName + " 의 문 칸에 포털이 없다");
                    foreach (Vector2Int cell in keepClear)
                    {
                        Assert.IsTrue(region.WalkGrid.IsWalkable(cell), prefabName + " 의 비워 두는 칸을 걸을 수 없다: " + cell);
                    }

                    // 시설을 탭하면 고양이는 그 바로 아래 칸에 선다. 그 칸이 비어 있어야 탭이 언제나 통한다.
                    // 책장만은 앞 칸을 비워 두지 않는다. 대신 앞 칸의 좌우 이웃 둘이 비워 두는 칸이라 앞이 막혀도 대각에서 닿는다.
                    Interactable[] interactables = region.GetComponentsInChildren<Interactable>(true);
                    Assert.IsNotEmpty(interactables, prefabName + " 에 상호작용 대상이 없다");
                    foreach (Interactable interactable in interactables)
                    {
                        Vector2Int front = region.WorldToCell(interactable.transform.position) + Vector2Int.down;
                        if (interactable is Bookshelf)
                        {
                            Assert.IsTrue(
                                keepClear.Contains(front + Vector2Int.left) && keepClear.Contains(front + Vector2Int.right),
                                prefabName + "/" + interactable.name + " 의 앞 칸의 좌우 이웃이 비워 두는 칸이 아니다: " + front);
                            continue;
                        }

                        Assert.IsTrue(
                            keepClear.Contains(front),
                            prefabName + "/" + interactable.name + " 의 앞 칸이 비워 두는 칸이 아니다: " + front);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Home_CraftTable_IsBlockedInteractableAtDesignCell()
        {
            var tableCell = new Vector2Int(2, 6);
            var standCell = new Vector2Int(2, 5);
            var doorFrontCell = new Vector2Int(4, 1);

            Region home = InstantiateRegionPrefab(HomeId);
            try
            {
                Transform table = home.transform.Find(CraftTablePath);
                Assert.IsTrue(table != null, "오브젝트가 없다: " + CraftTablePath);
                Assert.IsTrue(table.GetComponent<CraftTable>() != null, "작업대의 컴포넌트가 없다");
                Assert.AreEqual(tableCell, home.WorldToCell(table.position), "작업대의 칸");

                // 작업대는 화덕처럼 칸 하나를 막고 서 있다. 고양이는 그 앞 칸에 서서 쓴다.
                Assert.IsFalse(home.WalkGrid.IsWalkable(tableCell), "작업대의 칸을 걸을 수 있다");
                Assert.AreEqual(CraftTableTileName, ObstacleTileNameAt(home, tableCell), "작업대의 칸의 장애물 타일");
                Assert.IsTrue(home.TryGetInteractableAt(tableCell, out Interactable found), "작업대의 칸에 상호작용 대상이 없다");
                Assert.IsInstanceOf<CraftTable>(found, "작업대의 칸에 있는 것이 작업대가 아니다");

                Assert.IsTrue(
                    GridPathfinder.TryFindNearestWalkable(home.WalkGrid, tableCell, doorFrontCell, MaxSnapRadius, out Vector2Int standing),
                    "작업대 옆에 설 수 있는 칸이 없다");
                Assert.AreEqual(standCell, standing, "작업대를 탭했을 때 서는 칸");

                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(home.WalkGrid, doorFrontCell, standCell, path), "문 앞에서 작업대 앞까지 길이 없다");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Village_FurnitureStall_IsBlockedInteractableAtDesignCell()
        {
            var stallCell = new Vector2Int(7, 17);
            var standCell = new Vector2Int(7, 16);
            var wallCell = new Vector2Int(5, 17);

            Region village = InstantiateRegionPrefab(VillageId);
            try
            {
                Transform stall = village.transform.Find(FurnitureStallPath);
                Assert.IsTrue(stall != null, "오브젝트가 없다: " + FurnitureStallPath);
                Assert.IsTrue(stall.GetComponent<FurnitureStall>() != null, "가구 진열대의 컴포넌트가 없다");
                Assert.AreEqual(stallCell, village.WorldToCell(stall.position), "가구 진열대의 칸");

                Assert.IsFalse(village.WalkGrid.IsWalkable(stallCell), "가구 진열대의 칸을 걸을 수 있다");
                Assert.AreEqual(FurnitureStallTileName, ObstacleTileNameAt(village, stallCell), "가구 진열대의 칸의 장애물 타일");
                Assert.IsTrue(village.TryGetInteractableAt(stallCell, out Interactable found), "가구 진열대의 칸에 상호작용 대상이 없다");
                Assert.IsInstanceOf<FurnitureStall>(found, "가구 진열대의 칸에 있는 것이 가구 진열대가 아니다");

                Assert.IsTrue(village.TryGetDefaultSpawnPosition(out Vector3 startPosition), "기본 스폰 지점이 없다");
                Vector2Int start = village.WorldToCell(startPosition);
                Assert.IsTrue(
                    GridPathfinder.TryFindNearestWalkable(village.WalkGrid, stallCell, start, MaxSnapRadius, out Vector2Int standing),
                    "가구 진열대 옆에 설 수 있는 칸이 없다");
                Assert.AreEqual(standCell, standing, "가구 진열대를 탭했을 때 서는 칸");

                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(village.WalkGrid, start, standCell, path), "Start 에서 가구 진열대 앞까지 길이 없다");

                // 같은 집의 다른 벽은 그대로 벽이다.
                Assert.AreEqual(WallTileName, ObstacleTileNameAt(village, wallCell), "왼쪽 집의 벽 " + wallCell);
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }
        }

        [Test]
        public void Regions_StallAndTable_ExistOnlyWhereDesigned()
        {
            string[] prefabNames = { VillageId, FarmId, HomeId, RanchId, HomeLargeName };
            int[] stallCounts = { 1, 0, 0, 0, 0 };
            int[] tableCounts = { 0, 0, 1, 0, 1 };

            for (int i = 0; i < prefabNames.Length; i++)
            {
                Region region = InstantiateRegionPrefab(prefabNames[i]);
                try
                {
                    Assert.AreEqual(
                        stallCounts[i], region.GetComponentsInChildren<FurnitureStall>(true).Length,
                        prefabNames[i] + " 의 가구 진열대 수");
                    Assert.AreEqual(
                        tableCounts[i], region.GetComponentsInChildren<CraftTable>(true).Length, prefabNames[i] + " 의 작업대 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void HomeLarge_SharedCells_MatchHomeExceptEastWall()
        {
            Region home = InstantiateRegionPrefab(HomeId);
            Region large = InstantiateRegionPrefab(HomeLargeName);
            try
            {
                Assert.AreEqual(HomeId, home.Id);
                Assert.AreEqual(HomeId, large.Id, "넓힌 집도 같은 지역이다");

                // 처음 집의 칸 가운데 동쪽 벽 다섯만 바닥으로 바뀌었다.
                int differing = 0;
                for (int y = 0; y < MapHeight; y++)
                {
                    for (int x = 0; x < BaseWidth; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        bool isEastWall = x == EastWallX && y >= FirstFloorY && y <= LastFloorY;
                        if (isEastWall)
                        {
                            Assert.IsFalse(home.WalkGrid.IsWalkable(cell), "처음 집의 동쪽 벽을 걸을 수 있다: " + cell);
                            Assert.IsTrue(large.WalkGrid.IsWalkable(cell), "넓힌 집에서 동쪽 벽이 바닥이 아니다: " + cell);
                            differing++;
                        }
                        else
                        {
                            Assert.AreEqual(
                                home.WalkGrid.IsWalkable(cell), large.WalkGrid.IsWalkable(cell), "두 집에서 다른 칸: " + cell);
                        }
                    }
                }

                Assert.AreEqual(LastFloorY - FirstFloorY + 1, differing, "달라진 칸의 수");

                // 스폰, 포털, 시설의 칸이 같다. 그래서 놓아 둔 가구의 칸과 저장된 고양이의 칸이 그대로다.
                List<string> homeSpawns = DescribeSpawns(home);
                Assert.IsNotEmpty(homeSpawns, "처음 집에 스폰이 없다");
                CollectionAssert.AreEquivalent(homeSpawns, DescribeSpawns(large), "스폰의 id 와 칸");
                List<string> homePortals = DescribePortals(home);
                Assert.IsNotEmpty(homePortals, "처음 집에 포털이 없다");
                CollectionAssert.AreEquivalent(homePortals, DescribePortals(large), "포털의 칸과 대상");
                List<string> homeInteractables = DescribeInteractables(home);
                Assert.IsNotEmpty(homeInteractables, "처음 집에 상호작용 대상이 없다");
                CollectionAssert.AreEquivalent(homeInteractables, DescribeInteractables(large), "상호작용 대상의 타입과 칸");

                Assert.IsTrue(home.TryGetDefaultSpawnPosition(out Vector3 homeDefault), "처음 집에 기본 스폰이 없다");
                Assert.IsTrue(large.TryGetDefaultSpawnPosition(out Vector3 largeDefault), "넓힌 집에 기본 스폰이 없다");
                Assert.AreEqual(home.WorldToCell(homeDefault), large.WorldToCell(largeDefault), "기본 스폰의 칸");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
                Object.DestroyImmediate(large.gameObject);
            }
        }

        [Test]
        public void HomeLarge_HasFiftyFiveWalkableCellsAllReachable()
        {
            Region large = InstantiateRegionPrefab(HomeLargeName);
            try
            {
                WalkGrid grid = large.WalkGrid;
                Assert.IsTrue(large.TryGetDefaultSpawnPosition(out Vector3 defaultPosition), "기본 스폰 지점이 없다");
                Vector2Int start = large.WorldToCell(defaultPosition);

                var pathfinder = new GridPathfinder();
                var path = new List<Vector2Int>();
                int walkable = 0;
                for (int i = 0; i < grid.CellCount; i++)
                {
                    Vector2Int cell = grid.FromIndex(i);
                    if (!grid.IsWalkable(cell))
                    {
                        continue;
                    }

                    walkable++;
                    Assert.IsTrue(pathfinder.TryFindPath(grid, start, cell, path), "기본 스폰에서 길이 없는 칸: " + cell);
                }

                Assert.AreEqual(LargeFloorCount, walkable, "넓힌 집의 걸을 수 있는 칸의 수");
                Vector3 size = large.WorldBounds.size;
                Assert.AreEqual(LargeWidth, Mathf.RoundToInt(size.x), "넓힌 집의 너비");
                Assert.AreEqual(MapHeight, Mathf.RoundToInt(size.y), "넓힌 집의 높이");
            }
            finally
            {
                Object.DestroyImmediate(large.gameObject);
            }
        }

        [Test]
        public void Regions_DecorLayer_IsEmptyAndSortedBelowStandingThings()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsTrue(player != null, "에셋이 없다: " + PlayerPrefabPath);
            SpriteRenderer cat = player.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsTrue(cat != null, "고양이의 프리팹에 스프라이트가 없다");

            string[] prefabNames = { VillageId, FarmId, HomeId, RanchId, HomeLargeName };
            foreach (string prefabName in prefabNames)
            {
                Region region = InstantiateRegionPrefab(prefabName);
                try
                {
                    Tilemap decor = RequireTilemap(region, DecorPath, prefabName);
                    Tilemap crops = RequireTilemap(region, FarmCropsPath, prefabName);
                    int decorOrder = RequireRenderer(decor, prefabName).sortingOrder;

                    // 가구와 덮개는 서 있는 것 (작물, 고양이) 아래에 그린다.
                    Assert.AreEqual(DecorSortingOrder, decorOrder, prefabName + " 의 " + DecorPath);
                    Assert.Less(decorOrder, RequireRenderer(crops, prefabName).sortingOrder, prefabName + " 의 가구가 작물 위에 그려진다");
                    Assert.Less(decorOrder, cat.sortingOrder, prefabName + " 의 가구가 고양이 위에 그려진다");

                    // 지역 프리팹은 놓인 가구를 갖지 않는다. 타일은 플레이 중에만 칠한다.
                    Assert.AreEqual(0, decor.GetUsedTilesCount(), prefabName + " 의 " + DecorPath + " 에 타일이 있다");

                    SerializedProperty field = new SerializedObject(region).FindProperty(DecorFieldName);
                    Assert.IsNotNull(field, "Region 에 직렬화 필드가 없다: " + DecorFieldName);
                    Assert.IsTrue(field.objectReferenceValue == decor, prefabName + " 의 " + DecorFieldName + " 가 그 층을 가리키지 않는다");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void RegionDefinitions_OnlyHome_HasExpandedPrefab()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            Assert.AreEqual(RegionCount, world.RegionCount, "월드의 지역은 넷 그대로다");

            RegionDefinition home = LoadRegionDefinition(HomeId);
            Assert.IsTrue(home.ExpandedPrefab != null, "집의 정의에 넓힌 프리팹이 없다");
            Assert.AreEqual(HomeLargePrefabName, home.ExpandedPrefab.name);
            Assert.IsTrue(home.ExpandedPrefab == LoadRegionPrefab(HomeLargeName), "넓힌 프리팹이 P_Region_HomeLarge 가 아니다");
            Assert.IsTrue(home.Prefab != null && home.Prefab != home.ExpandedPrefab, "처음 프리팹과 넓힌 프리팹이 같다");

            string[] otherIds = { VillageId, FarmId, RanchId };
            foreach (string regionId in otherIds)
            {
                Assert.IsTrue(LoadRegionDefinition(regionId).ExpandedPrefab == null, regionId + " 에 넓힌 프리팹이 있다");
            }
        }

        [Test]
        public void Art_FurniturePictures_DifferFromEachOtherAndHomeTiles()
        {
            string[] ids = CreateFurnitureIds();

            // 가구의 타일 스물다섯이 서로 다르고, 집의 타일과 다르다. 같으면 놓인 가구가 바닥이나 시설로 보인다.
            var tileFiles = new List<string>();
            DecorSettings settings = LoadSettings();
            foreach (string id in ids)
            {
                // 타일의 그림의 자리는 에셋이 안다: 기본 가구와 집들이 깔개는 화풍 그림이다 (M10h).
                var tile = settings.GetTile(settings.IndexOf(id)) as Tile;
                Assert.IsTrue(tile != null && tile.sprite != null, id + " 의 타일에 그림이 없다");
                tileFiles.Add(FurnitureArtAssetTests.TilePicturePath(tile.sprite).Substring(AssetsPrefix.Length));
            }

            Assert.AreEqual(FurnitureCount, tileFiles.Count);
            string[] homeTiles = { "Floor", "InnerWall", "Bed", "Stove", "WorkBoard", "CraftTable", "Bookshelf" };
            foreach (string name in homeTiles)
            {
                tileFiles.Add(TileFile(name));
            }

            AssertFilesDiffer(tileFiles);

            // 카탈로그의 모든 아이콘과 집 넓히기의 그림이 서로 다르다. 같은 그림이 둘이면 핫바와 창에서 아이템을 구분할 수 없다.
            ItemCatalog catalog = LoadCatalog();
            var iconFiles = new List<string>();
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                // 아이콘의 자리는 카탈로그가 안다: 화풍 그림만 있는 아이템은 임시 그림이 없다 (M11b S16).
                iconFiles.Add(AssetFile(RequireItem(catalog, i).Icon));
            }

            Assert.AreEqual(ItemCount, iconFiles.Count);
            iconFiles.Add(AssetFile(settings.ExpansionIcon));
            AssertFilesDiffer(iconFiles);
        }

        [Test]
        public void Art_FacilityTiles_DifferFromNeighbouringTiles()
        {
            // 가구 진열대는 그것이 놓인 벽, 같은 집의 의뢰 게시판, 그 앞의 좌판과 달라야 한다.
            AssertFilesDiffer(
                new List<string> { TileFile("FurnitureStall"), TileFile("Wall"), TileFile("ShopStall"), TileFile("QuestBoard") });

            // 작업대는 그것이 놓인 실내 벽, 같은 방의 화덕·일꾼 게시판·침대·바닥·책장과 달라야 한다.
            AssertFilesDiffer(
                new List<string>
                {
                    TileFile("CraftTable"), TileFile("InnerWall"), TileFile("Stove"), TileFile("WorkBoard"), TileFile("Bed"),
                    TileFile("Floor"), TileFile("Bookshelf"),
                });
        }

        [Test]
        public void Furniture_AreNeitherGiftsNorIngredientsNorQuestItems()
        {
            string[] furnitureIds = CreateFurnitureIds();
            string[] residentIds = { "Mochi", "Nabi", "Kkami" };

            // 주민의 취향 두 목록.
            foreach (string residentId in residentIds)
            {
                string path = ResidentAssetPrefix + residentId + AssetExtension;
                var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
                Assert.IsTrue(resident != null, "에셋이 없다: " + path);

                var serialized = new SerializedObject(resident);
                int gifts = CountItemsWithoutFurniture(serialized, LovedGiftsFieldName, residentId)
                    + CountItemsWithoutFurniture(serialized, LikedGiftsFieldName, residentId);
                Assert.Greater(gifts, 0, residentId + " 의 취향 목록이 비어 있다");
                foreach (string furnitureId in furnitureIds)
                {
                    Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste(furnitureId), residentId + " 가 가구를 좋아한다: " + furnitureId);
                }
            }

            // 요리의 레시피 여덟의 재료와 결과.
            CookingSettings cooking = LoadCookingSettings();
            Assert.AreEqual(DishRecipeCount, cooking.RecipeCount, "전제: 요리의 레시피의 수");
            for (int i = 0; i < cooking.RecipeCount; i++)
            {
                RecipeDefinition recipe = cooking.GetRecipe(i);
                Assert.IsTrue(recipe != null && recipe.Result != null, "요리의 레시피가 비어 있다: " + Text(i));
                Assert.AreNotEqual(ItemKind.Furniture, recipe.Result.Kind, "요리의 결과가 가구다: " + recipe.name);
                AssertNoFurnitureIngredient(recipe);
            }

            // 의뢰의 줄.
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestAssetPath);
            Assert.IsTrue(quest != null, "에셋이 없다: " + QuestAssetPath);
            Assert.Greater(quest.EntryCount, 0, "의뢰의 줄이 없다");
            for (int i = 0; i < quest.EntryCount; i++)
            {
                ItemDefinition item = quest.GetItem(i);
                Assert.IsTrue(item != null, "의뢰의 줄이 비어 있다: " + Text(i));
                Assert.AreNotEqual(ItemKind.Furniture, item.Kind, "의뢰가 가구를 달라고 한다: " + item.Id);
            }

            // 가구의 레시피의 재료 (가구로 가구를 만들지 않는다).
            DecorSettings settings = LoadSettings();
            Assert.AreEqual(RecipeCount, settings.RecipeCount, "전제: 가구의 레시피의 수");
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                AssertNoFurnitureIngredient(RequireRecipe(settings, i));
            }
        }

        [Test]
        public void Furniture_SellPrices_NeverBeatBuyingOrRawIngredients()
        {
            DecorSettings settings = LoadSettings();

            // 값이 바뀌어도 재화가 불어나는 고리가 없다: 가게의 가구는 산 값의 절반, 만든 가구는 재료 값의 합의 절반(내림)에 팔린다.
            // 기념 가구는 0 에 팔린다 (받았다는 것을 저장하지 않으므로, 값이 있으면 출하하고 다시 받아 재화를 불린다).
            // 축제 가구도 0 에 팔린다 (표가 재화로 새지 않는다). 선물로 받는 집들이 깔개도 0 이다.
            int shopChecked = 0;
            int craftedChecked = 0;
            int trophyChecked = 0;
            int festivalChecked = 0;
            int giftChecked = 0;
            Assert.AreEqual(FurnitureCount, settings.FurnitureCount, "전제: 가구의 수");
            for (int i = 0; i < settings.FurnitureCount; i++)
            {
                ItemDefinition item = settings.GetFurniture(i);
                Assert.IsTrue(item != null, "가구의 자리가 비어 있다: " + Text(i));
                int sellPrice = item.SellPrice;
                if (IsTrophyIndex(i) || IsFestivalIndex(i) || IsGiftIndex(i))
                {
                    Assert.AreEqual(0, sellPrice, item.Id + " 의 파는 값");
                    Assert.AreEqual(0, settings.GetPrice(i), item.Id + " 의 가게 값");
                    Assert.IsTrue(FindRecipeOf(settings, item.Id) == null, "받기만 하는 가구에 레시피가 있다: " + item.Id);
                    if (IsTrophyIndex(i))
                    {
                        trophyChecked++;
                    }
                    else if (IsFestivalIndex(i))
                    {
                        festivalChecked++;
                    }
                    else
                    {
                        giftChecked++;
                    }

                    continue;
                }

                Assert.GreaterOrEqual(sellPrice, 1, item.Id + " 의 파는 값");

                int price = settings.GetPrice(i);
                if (price > 0)
                {
                    Assert.AreEqual(price, sellPrice * SellDivisor, item.Id + " 의 파는 값이 산 값의 절반이 아니다");
                    Assert.Less(sellPrice, price, item.Id + " 를 사서 팔면 재화가 줄지 않는다");
                    shopChecked++;
                    continue;
                }

                RecipeDefinition recipe = FindRecipeOf(settings, item.Id);
                Assert.IsTrue(recipe != null, "만드는 가구에 레시피가 없다: " + item.Id);
                int ingredientValue = 0;
                for (int line = 0; line < recipe.IngredientCount; line++)
                {
                    ingredientValue += recipe.GetIngredient(line).SellPrice * recipe.GetCount(line);
                }

                Assert.AreEqual(ingredientValue / SellDivisor, sellPrice, item.Id + " 의 파는 값이 재료 값의 합의 절반이 아니다");
                Assert.LessOrEqual(sellPrice, ingredientValue, item.Id + " 를 만들어 팔면 재료를 그대로 파는 것보다 이득이다");
                craftedChecked++;
            }

            // 하나도 안 돌고 통과하지 않게 센다.
            Assert.AreEqual(ShopCount, shopChecked, "본 가게의 가구의 수");
            Assert.AreEqual(RecipeCount, craftedChecked, "본 만든 가구의 수");
            Assert.AreEqual(TrophyCount, trophyChecked, "본 기념 가구의 수");
            Assert.AreEqual(FestivalCount, festivalChecked, "본 축제 가구의 수");
            Assert.AreEqual(GiftCount, giftChecked, "본 선물 가구의 수");

            // 가구는 요리와 가구의 어느 레시피의 재료도 아니다 (가구로 값을 불리는 길이 없다).
            CookingSettings cooking = LoadCookingSettings();
            Assert.AreEqual(DishRecipeCount, cooking.RecipeCount, "전제: 요리의 레시피의 수");
            for (int i = 0; i < cooking.RecipeCount; i++)
            {
                RecipeDefinition recipe = cooking.GetRecipe(i);
                Assert.IsTrue(recipe != null, "요리의 레시피가 비어 있다: " + Text(i));
                AssertNoFurnitureIngredient(recipe);
            }

            for (int i = 0; i < settings.RecipeCount; i++)
            {
                AssertNoFurnitureIngredient(RequireRecipe(settings, i));
            }
        }

        // 6.3절의 표의 순서. 이 순서가 꾸미기의 수치의 번호다.
        // 가운데 여덟은 도감의 기념 가구 (분류의 순서), 그다음 여덟은 축제 가구 (계절의 순서로 둘씩), 끝은 집들이 깔개다.
        private static string[] CreateFurnitureIds()
        {
            return new[]
            {
                "Chair", "Table", RugId, "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree",
                "TrophyCrops", "TrophyFish", "TrophyForage", "TrophyRanch",
                "TrophyDishes", "TrophyFurniture", "TrophyPets", "TrophyResidents",
                "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
                WelcomeRugId,
            };
        }

        // 꾸미기의 수치의 그 번호가 기념 가구의 자리인가 (기본 가구 여덟의 뒤 여덟).
        private static bool IsTrophyIndex(int furnitureIndex)
        {
            return furnitureIndex >= BaseFurnitureCount && furnitureIndex < BaseFurnitureCount + TrophyCount;
        }

        // 꾸미기의 수치의 그 번호가 축제 가구의 자리인가 (기념 가구의 뒤).
        private static bool IsFestivalIndex(int furnitureIndex)
        {
            return furnitureIndex >= BaseFurnitureCount + TrophyCount
                && furnitureIndex < BaseFurnitureCount + TrophyCount + FestivalCount;
        }

        // 꾸미기의 수치의 그 번호가 선물로만 받는 가구의 자리인가 (맨 끝의 집들이 깔개).
        private static bool IsGiftIndex(int furnitureIndex)
        {
            return furnitureIndex >= BaseFurnitureCount + TrophyCount + FestivalCount;
        }

        private static void AssertNoFurnitureIngredient(RecipeDefinition recipe)
        {
            Assert.Greater(recipe.IngredientCount, 0, "레시피에 재료가 없다: " + recipe.name);
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                ItemDefinition ingredient = recipe.GetIngredient(line);
                Assert.IsTrue(ingredient != null, "레시피의 재료가 비어 있다: " + recipe.name);
                Assert.AreNotEqual(ItemKind.Furniture, ingredient.Kind, "레시피의 재료가 가구다: " + recipe.name + " ← " + ingredient.Id);
            }
        }

        // 그 목록에 가구가 없음을 단언하고 목록의 길이를 돌려준다.
        private static int CountItemsWithoutFurniture(SerializedObject serialized, string fieldName, string ownerId)
        {
            SerializedProperty list = serialized.FindProperty(fieldName);
            Assert.IsNotNull(list, "직렬화 필드가 없다: " + fieldName);
            for (int i = 0; i < list.arraySize; i++)
            {
                var item = list.GetArrayElementAtIndex(i).objectReferenceValue as ItemDefinition;
                Assert.IsTrue(item != null, ownerId + " 의 " + fieldName + " 에 빈 자리가 있다");
                Assert.AreNotEqual(ItemKind.Furniture, item.Kind, ownerId + " 의 " + fieldName + " 에 가구가 있다: " + item.Id);
            }

            return list.arraySize;
        }

        private static int CountRecipesOf(DecorSettings settings, string resultId)
        {
            int count = 0;
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                if (RequireRecipe(settings, i).Result.Id == resultId)
                {
                    count++;
                }
            }

            return count;
        }

        private static RecipeDefinition FindRecipeOf(DecorSettings settings, string resultId)
        {
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                RecipeDefinition recipe = RequireRecipe(settings, i);
                if (recipe.Result.Id == resultId)
                {
                    return recipe;
                }
            }

            return null;
        }

        // 작물의 수확물이면 그 작물을 심을 수 있는 계절, 물고기·채집물이면 나는 계절이다. 그 밖의 것은 어느 계절의 것도 아니다.
        private static bool IsFoundInSeason(ItemCatalog catalog, string itemId, Season season)
        {
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                CropDefinition crop = RequireItem(catalog, i).Crop;
                if (crop != null && crop.Produce != null && crop.Produce.Id == itemId)
                {
                    return crop.CanGrowIn(season);
                }
            }

            var wild = AssetDatabase.LoadAssetAtPath<WildItemDefinition>(WildAssetPrefix + itemId + AssetExtension);
            return wild != null && wild.IsInSeason(season);
        }

        private static HashSet<Vector2Int> CollectFloor(DecorSettings settings, int level)
        {
            var floor = new HashSet<Vector2Int>();
            for (int i = 0; i < settings.GetFloorCellCount(level); i++)
            {
                Assert.IsTrue(floor.Add(settings.GetFloorCell(level, i)), "바닥의 칸이 겹친다: " + settings.GetFloorCell(level, i));
            }

            return floor;
        }

        // 수치의 바닥이 그 프리팹의 걸을 수 있는 칸과 같은 집합인가. 어긋나면 가구가 벽 위에 그려진다.
        private static void AssertFloorMatchesWalkGrid(DecorSettings settings, int level, Region region)
        {
            HashSet<Vector2Int> floor = CollectFloor(settings, level);
            WalkGrid grid = region.WalkGrid;
            Assert.AreEqual(Vector2Int.zero, grid.Origin, "지역의 격자의 원점");
            Assert.AreEqual(settings.GetMapWidth(level), grid.Width, "지역의 격자의 너비");
            Assert.AreEqual(settings.GetMapHeight(level), grid.Height, "지역의 격자의 높이");

            int walkable = 0;
            for (int i = 0; i < grid.CellCount; i++)
            {
                Vector2Int cell = grid.FromIndex(i);
                Assert.AreEqual(grid.IsWalkable(cell), floor.Contains(cell), "수치의 바닥과 프리팹이 다른 칸: " + cell);
                if (grid.IsWalkable(cell))
                {
                    walkable++;
                }
            }

            Assert.AreEqual(floor.Count, walkable, "걸을 수 있는 칸의 수");
        }

        private static List<string> DescribeSpawns(Region region)
        {
            var described = new List<string>();
            foreach (SpawnPoint spawn in region.GetComponentsInChildren<SpawnPoint>(true))
            {
                described.Add(spawn.Id + "@" + region.WorldToCell(spawn.transform.position));
            }

            return described;
        }

        private static List<string> DescribePortals(Region region)
        {
            var described = new List<string>();
            foreach (RegionPortal portal in region.GetComponentsInChildren<RegionPortal>(true))
            {
                described.Add(
                    portal.TargetRegionId + "/" + portal.TargetSpawnId + "@" + region.WorldToCell(portal.transform.position));
            }

            return described;
        }

        private static List<string> DescribeInteractables(Region region)
        {
            var described = new List<string>();
            foreach (Interactable interactable in region.GetComponentsInChildren<Interactable>(true))
            {
                described.Add(interactable.GetType().Name + "@" + region.WorldToCell(interactable.transform.position));
            }

            return described;
        }

        private static string ObstacleTileNameAt(Region region, Vector2Int cell)
        {
            Tilemap obstacles = RequireTilemap(region, ObstaclesPath, region.name);
            TileBase tile = obstacles.GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : string.Empty;
        }

        private static Tilemap RequireTilemap(Region region, string path, string label)
        {
            Transform child = region.transform.Find(path);
            Assert.IsTrue(child != null, label + " 에 오브젝트가 없다: " + path);
            Tilemap tilemap = child.GetComponent<Tilemap>();
            Assert.IsTrue(tilemap != null, label + " 의 " + path + " 에 Tilemap 이 없다");
            return tilemap;
        }

        private static TilemapRenderer RequireRenderer(Tilemap tilemap, string label)
        {
            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            Assert.IsTrue(renderer != null, label + " 의 " + tilemap.name + " 에 TilemapRenderer 가 없다");
            return renderer;
        }

        private static string TileFile(string tileName)
        {
            return TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + tileName + PngExtension;
        }

        // 그 그림의 파일의, Assets 아래의 경로.
        private static string AssetFile(Object asset)
        {
            return AssetDatabase.GetAssetPath(asset).Substring(AssetsPrefix.Length);
        }

        // 파일의 내용이 서로 다른지 본다. 같은 픽셀과 같은 임포트 설정이면 PNG 의 바이트가 같다.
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

        private static RecipeDefinition RequireRecipe(DecorSettings settings, int index)
        {
            RecipeDefinition recipe = settings.GetRecipe(index);
            Assert.IsTrue(recipe != null, "레시피의 자리가 비어 있다: " + Text(index));
            Assert.IsTrue(recipe.Result != null, "레시피에 결과가 없다: " + recipe.name);
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                Assert.IsTrue(recipe.GetIngredient(line) != null, "레시피의 재료가 비어 있다: " + recipe.name);
            }

            return recipe;
        }

        private static ItemDefinition RequireItem(ItemCatalog catalog, int index)
        {
            ItemDefinition item = catalog.GetItem(index);
            Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + Text(index));
            return item;
        }

        // 프리팹의 이름은 P_Region_<name> 이다. 넓힌 집은 월드의 지역이 아니라서 경로로 불러온다.
        private static Region LoadRegionPrefab(string name)
        {
            string path = RegionPrefabPrefix + name + PrefabExtension;
            var prefab = AssetDatabase.LoadAssetAtPath<Region>(path);
            Assert.IsTrue(prefab != null, "에셋이 없다: " + path);
            return prefab;
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegionPrefab(string name)
        {
            return Object.Instantiate(LoadRegionPrefab(name));
        }

        private static RegionDefinition LoadRegionDefinition(string regionId)
        {
            string path = RegionAssetPrefix + regionId + AssetExtension;
            var definition = AssetDatabase.LoadAssetAtPath<RegionDefinition>(path);
            Assert.IsTrue(definition != null, "에셋이 없다: " + path);
            return definition;
        }

        private static DecorSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DecorSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static CookingSettings LoadCookingSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CookingSettings>(CookingSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + CookingSettingsAssetPath);
            return settings;
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
