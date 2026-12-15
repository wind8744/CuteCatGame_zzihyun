using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 요리의 표와 그 검증, 임시 그림. 요리(아이템 여덟)의 표와 아이콘, 레시피의 표와 그 에셋(SO_Recipe_*),
    /// 요리의 수치(SO_CookingSettings_Main), 먹은 표시의 그림이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// </summary>
    internal static class PlaceholderCooking
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_CookingSettings_Main.asset";
        internal const string FedIconPath = PlaceholderFarming.ItemIconsFolder + "/SPR_Icon_Fed.png";

        /// <summary>요리 창의 줄 수. 레시피는 이보다 많을 수 없다.</summary>
        internal const int KitchenRowCount = 8;

        /// <summary>요리 창의 한 줄에 놓이는 재료 칸의 수. 레시피의 재료 줄은 이보다 많을 수 없다.</summary>
        internal const int KitchenIngredientSlots = 3;

        /// <summary>
        /// 카탈로그에서 축사의 산출물 바로 뒤에 놓이는 요리의 수. 표의 그 뒤의 요리 (공방의 가공품을 쓰는 둘, M11b S14) 는 카탈로그의 끝에 붙는다
        /// (가구와 가공품의 번호가 밀리지 않는다).
        /// </summary>
        internal const int FirstDishCount = 6;

        // 요리를 먹은 날의 걷기 속도 배율 (SO_CookingSettings_Main).
        private const float FedSpeedMultiplier = 1.5f;

        // 출하 값이 이 값 이상인 요리는 먹기 전에 한 번 더 묻는다 (Pudding 165, CatnipCookie 120, CarrotCake 345, CheeseOmelet 315, EggSalad 360). 그 확인이 살아 있는 실제 시간 (초).
        private const int EatConfirmSellPrice = 100;
        private const float EatConfirmSeconds = 3f;

        // 첫 누름 뒤 이 시간 안의 둘째 누름은 확인이 아니다 (동작 버튼 연타, M10d R1). 사람의 일부러 한 두 번째 누름보다 짧다.
        private const float EatConfirmMinGapSeconds = 0.4f;

        // 요리의 파는 값은 재료 값의 합의 이 범위(%) 안이다. 아래쪽이 100 보다 커서 요리는 언제나 재료보다 비싸게 팔린다.
        private const int MinPricePercent = 130;
        private const int MaxPricePercent = 160;
        private const int PercentScale = 100;

        // 요리의 묶음과 시작 수량, 사는 값 (수확물과 같다).
        private const int DishMaxStack = 99;
        private const int DishStartingCount = 0;
        private const int DishBuyPrice = 0;

        // 계절마다 축사의 산출물 없이 만들 수 있어야 하는 레시피의 수, 산출물을 쓰지 않는·쓰는 레시피의 수의 아래쪽.
        private const int MinRecipesPerSeason = 1;
        private const int MinRecipesPerGroup = 2;

        // 선물의 대사는 보통·좋아함·아주 좋아함 순서다.
        private const int LovedGiftLineIndex = 2;

        private const string FishSkewerId = "FishSkewer";
        private const string SaladId = "Salad";
        private const string HotPotId = "HotPot";
        private const string PuddingId = "Pudding";
        private const string CatnipCookieId = "CatnipCookie";
        private const string CarrotCakeId = "CarrotCake";
        private const string CheeseOmeletId = "CheeseOmelet";
        private const string EggSaladId = "EggSalad";

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string RecipeAssetPrefix = "/SO_Recipe_";
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 요리의 표: id, 출하해서 파는 값. 새 요리는 끝에만 붙인다. 카탈로그에는 앞의 FirstDishCount 개가 축사의 산출물 뒤에, 나머지가 맨 끝에 놓인다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static DishSpec[] CreateDishes()
        {
            return new[]
            {
                new DishSpec(FishSkewerId, 13),
                new DishSpec(SaladId, 65),
                new DishSpec(HotPotId, 80),
                new DishSpec(PuddingId, 165),
                new DishSpec(CatnipCookieId, 120),
                new DishSpec(CarrotCakeId, 345),
                new DishSpec(CheeseOmeletId, 315),
                new DishSpec(EggSaladId, 360),
            };
        }

        /// <summary>
        /// 레시피의 표: 결과 id, 재료 id 들, 수들. 이 순서가 요리 창의 줄 순서다.
        /// 레시피를 지우지 않고 끝에만 붙인다 (지우면 그 결과는 먹을 수 없는 수확물이 된다).
        /// </summary>
        internal static RecipeSpec[] CreateRecipes()
        {
            return new[]
            {
                new RecipeSpec(FishSkewerId, new[] { "Minnow" }, new[] { 3 }),
                new RecipeSpec(SaladId, new[] { "Catnip", "Clover" }, new[] { 1, 2 }),
                new RecipeSpec(HotPotId, new[] { "Trout", "Mushroom" }, new[] { 2, 2 }),
                new RecipeSpec(PuddingId, new[] { "Egg", "Milk" }, new[] { 1, 1 }),
                new RecipeSpec(CatnipCookieId, new[] { "Catnip", "Egg" }, new[] { 2, 1 }),
                new RecipeSpec(CarrotCakeId, new[] { "Carrot", "Egg", "Milk" }, new[] { 2, 1, 1 }),
                new RecipeSpec(CheeseOmeletId, new[] { "Cheese", "Egg" }, new[] { 1, 2 }),
                new RecipeSpec(EggSaladId, new[] { "PickledEgg", "Cabbage" }, new[] { 1, 1 }),
            };
        }

        /// <summary>그 아이템이 요리면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsDish(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            DishSpec[] dishes = CreateDishes();
            for (int i = 0; i < dishes.Length; i++)
            {
                if (dishes[i].Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 요리의 아이콘. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintIcon(string itemId)
        {
            switch (itemId)
            {
                case FishSkewerId:
                    return PaintFishSkewerIcon();
                case SaladId:
                    return PaintSaladIcon();
                case HotPotId:
                    return PaintHotPotIcon();
                case PuddingId:
                    return PaintPuddingIcon();
                case CatnipCookieId:
                    return PaintCatnipCookieIcon();
                case CarrotCakeId:
                    return PaintCarrotCakeIcon();
                case CheeseOmeletId:
                    return PaintCheeseOmeletIcon();
                case EggSaladId:
                    return PaintEggSaladIcon();
                default:
                    throw Invalid("요리가 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }
        }

        /// <summary>그 요리를 만드는 레시피의 에셋 경로.</summary>
        internal static string GetRecipeAssetPath(string resultId)
        {
            return PlaceholderWorldBuilder.DataFolder + RecipeAssetPrefix + resultId + AssetExtension;
        }

        /// <summary>요리와 레시피의 표가 아이템 표, 작물·물고기·채집물·산출물의 표, 주민의 표와 맞는지 확인한다. 어긋나면 예외로 멈춘다. 에셋을 고치지 않는다.</summary>
        internal static void Validate()
        {
            DishSpec[] dishes = CreateDishes();
            RecipeSpec[] recipes = CreateRecipes();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();

            ValidateDishes(dishes, items);
            ValidateRecipes(recipes, dishes, items);
            ValidateSeasons(recipes);
            ValidateResidents(dishes, items);
            ValidateArt(dishes);
        }

        /// <summary>요리의 그림 가운데 아이템 아이콘이 아닌 것을 만든다. 아이콘 여덟은 PlaceholderFarming.BuildArt 가 다른 아이템과 함께 만든다.</summary>
        internal static void BuildArt()
        {
            PlaceholderArt.CreateSprite(FedIconPath, PaintFedIcon());
        }

        /// <summary>레시피(SO_Recipe_*)와 요리의 수치(SO_CookingSettings_Main)의 에셋을 표의 값으로 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            RecipeSpec[] specs = CreateRecipes();
            var recipes = new List<Object>();
            for (int i = 0; i < specs.Length; i++)
            {
                RecipeSpec spec = specs[i];
                var ingredients = new List<Object>();
                for (int line = 0; line < spec.IngredientIds.Length; line++)
                {
                    ingredients.Add(LoadItem(spec.IngredientIds[line]));
                }

                var recipe = LoadOrCreateAsset<RecipeDefinition>(GetRecipeAssetPath(spec.ResultId));
                SetObject(recipe, "_result", LoadItem(spec.ResultId));
                SetObjectArray(recipe, "_ingredients", ingredients);
                SetIntArray(recipe, "_counts", spec.Counts);
                recipes.Add(recipe);
            }

            var settings = LoadOrCreateAsset<CookingSettings>(SettingsAssetPath);
            SetObjectArray(settings, "_recipes", recipes);
            SetFloat(settings, "_fedSpeedMultiplier", FedSpeedMultiplier);
            SetInt(settings, "_eatConfirmSellPrice", EatConfirmSellPrice);
            SetFloat(settings, "_eatConfirmSeconds", EatConfirmSeconds);
            SetFloat(settings, "_eatConfirmMinGapSeconds", EatConfirmMinGapSeconds);
        }

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        // ------------------------------------------------------------------ 검증

        // 요리는 아이템 표의 수확물이고, 아이콘을 그리는 갈래가 하나다: 작물의 색 표도, 물고기·채집물의 표도, 축사의 표도 아닌 여기의 그림이다.
        private static void ValidateDishes(DishSpec[] dishes, PlaceholderFarming.ItemSpec[] items)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            var ids = new HashSet<string>();
            for (int i = 0; i < dishes.Length; i++)
            {
                DishSpec dish = dishes[i];
                RequireAsciiId(dish.Id, i);
                if (!ids.Add(dish.Id))
                {
                    throw Invalid("요리의 id 가 겹친다: " + dish.Id);
                }

                if (dish.SellPrice < 1)
                {
                    throw Invalid("요리의 파는 값이 1 보다 작다: " + dish.Id + " = " + dish.SellPrice);
                }

                PlaceholderFarming.ItemSpec item = FindItem(items, dish.Id);
                if (item == null)
                {
                    throw Invalid("요리가 아이템 표에 없다: " + dish.Id);
                }

                if (item.Kind != ItemKind.Produce || item.MaxStack != DishMaxStack
                    || item.StartingCount != DishStartingCount || item.BuyPrice != DishBuyPrice
                    || item.SellPrice != dish.SellPrice)
                {
                    throw Invalid("아이템 표의 요리가 수확물, 묶음 99, 시작 수량 0, 사는 값 0, 표의 파는 값이 아니다: " + dish.Id);
                }

                if (FindCropOfProduce(crops, dish.Id) != null)
                {
                    throw Invalid("요리가 작물의 수확물이기도 하다: " + dish.Id);
                }

                if (PlaceholderWilds.IsWild(dish.Id))
                {
                    throw Invalid("요리가 물고기나 채집물이기도 하다: " + dish.Id);
                }

                if (PlaceholderRanch.IsProduct(dish.Id))
                {
                    throw Invalid("요리가 축사의 산출물이기도 하다: " + dish.Id);
                }
            }
        }

        // 레시피는 요리마다 정확히 하나고 순서가 같다. 재료는 요리가 아닌 수확물이고, 요리의 값은 재료 값의 합의 정해진 범위 안이다.
        private static void ValidateRecipes(RecipeSpec[] recipes, DishSpec[] dishes, PlaceholderFarming.ItemSpec[] items)
        {
            if (recipes.Length != dishes.Length)
            {
                throw Invalid("레시피의 수가 요리의 수와 다르다: " + recipes.Length + " != " + dishes.Length);
            }

            if (recipes.Length > KitchenRowCount)
            {
                throw Invalid("레시피가 요리 창의 줄(" + KitchenRowCount + ")보다 많다: " + recipes.Length);
            }

            int withoutAnimalGoods = 0;
            int withAnimalGoods = 0;
            for (int i = 0; i < recipes.Length; i++)
            {
                RecipeSpec recipe = recipes[i];
                if (recipe.ResultId != dishes[i].Id)
                {
                    throw Invalid(i + "번째 레시피의 결과가 " + i + "번째 요리가 아니다: " + recipe.ResultId + " != " + dishes[i].Id);
                }

                if (recipe.IngredientIds.Length != recipe.Counts.Length)
                {
                    throw Invalid("레시피의 재료와 수의 길이가 다르다: " + recipe.ResultId);
                }

                if (recipe.IngredientIds.Length < 1 || recipe.IngredientIds.Length > KitchenIngredientSlots)
                {
                    throw Invalid(
                        "레시피의 재료 줄이 1개 이상 " + KitchenIngredientSlots + "개 이하가 아니다: " + recipe.ResultId + " = "
                        + recipe.IngredientIds.Length);
                }

                var seen = new HashSet<string>();
                int ingredientValue = 0;
                for (int line = 0; line < recipe.IngredientIds.Length; line++)
                {
                    string ingredientId = recipe.IngredientIds[line];
                    PlaceholderFarming.ItemSpec ingredient = FindItem(items, ingredientId);
                    if (ingredient == null || ingredient.Kind != ItemKind.Produce)
                    {
                        throw Invalid("레시피의 재료가 아이템 표의 수확물이 아니다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    // 요리가 재료가 되면 값이 곱으로 불어나는 사슬이 생긴다.
                    if (IsDish(ingredientId))
                    {
                        throw Invalid("레시피의 재료가 요리다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    if (!seen.Add(ingredientId))
                    {
                        throw Invalid("레시피에 같은 재료가 두 줄이다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    if (recipe.Counts[line] < 1 || recipe.Counts[line] > ingredient.MaxStack)
                    {
                        throw Invalid(
                            "레시피의 재료 수가 1 이상 묶음(" + ingredient.MaxStack + ") 이하가 아니다: " + recipe.ResultId + " ← "
                            + ingredientId + " = " + recipe.Counts[line]);
                    }

                    ingredientValue += ingredient.SellPrice * recipe.Counts[line];
                }

                // 재료는 전부 수확물이라 파는 값이 1 이상이다 (아이템 표의 검증). 합이 0 일 수 없다.
                int percent = dishes[i].SellPrice * PercentScale / ingredientValue;
                if (percent < MinPricePercent || percent > MaxPricePercent)
                {
                    throw Invalid(
                        "요리의 값이 재료 값의 " + MinPricePercent + "~" + MaxPricePercent + " % 밖이다: " + recipe.ResultId + " = "
                        + dishes[i].SellPrice + " / " + ingredientValue + " (" + percent + " %)");
                }

                if (UsesAnimalGoods(recipe))
                {
                    withAnimalGoods++;
                }
                else
                {
                    withoutAnimalGoods++;
                }
            }

            if (withoutAnimalGoods < MinRecipesPerGroup)
            {
                throw Invalid("축사의 산출물을 쓰지 않는 레시피가 " + MinRecipesPerGroup + "개보다 적다: " + withoutAnimalGoods);
            }

            if (withAnimalGoods < MinRecipesPerGroup)
            {
                throw Invalid("축사의 산출물을 쓰는 레시피가 " + MinRecipesPerGroup + "개보다 적다: " + withAnimalGoods);
            }
        }

        // 계절마다, 축사를 되살리기 전에도 그 계절에 나는 것만으로 만들 수 있는 레시피가 있어야 한다.
        private static void ValidateSeasons(RecipeSpec[] recipes)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            PlaceholderWilds.WildSpec[] wilds = PlaceholderWilds.CreateSpecs();
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                int count = 0;
                for (int i = 0; i < recipes.Length; i++)
                {
                    if (UsesAnimalGoods(recipes[i]))
                    {
                        continue;
                    }

                    bool allInSeason = true;
                    for (int line = 0; line < recipes[i].IngredientIds.Length; line++)
                    {
                        if (!IsFoundInSeason(recipes[i].IngredientIds[line], season, crops, wilds))
                        {
                            allInSeason = false;
                            break;
                        }
                    }

                    if (allInSeason)
                    {
                        count++;
                    }
                }

                if (count < MinRecipesPerSeason)
                {
                    throw Invalid("축사의 산출물 없이 그 계절의 것만으로 만드는 레시피가 없다: " + (Season)season);
                }
            }
        }

        // 주민마다 아주 좋아하는 요리가 있고, 아주 좋아함의 대사는 아이템의 이름을 부르지 않는다 (수확물과 요리가 같은 대사를 듣는다).
        private static void ValidateResidents(DishSpec[] dishes, PlaceholderFarming.ItemSpec[] items)
        {
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            for (int i = 0; i < residents.Length; i++)
            {
                PlaceholderResidents.ResidentSpec resident = residents[i];
                bool lovesDish = false;
                for (int dish = 0; dish < dishes.Length; dish++)
                {
                    if (Array.IndexOf(resident.LovedGiftIds, dishes[dish].Id) >= 0)
                    {
                        lovesDish = true;
                        break;
                    }
                }

                if (!lovesDish)
                {
                    throw Invalid("주민이 아주 좋아하는 요리가 없다: " + resident.Id);
                }

                if (resident.GiftLines.Length <= LovedGiftLineIndex)
                {
                    throw Invalid("주민에게 아주 좋아함의 대사가 없다: " + resident.Id);
                }

                string lovedLine = resident.GiftLines[LovedGiftLineIndex];
                for (int item = 0; item < items.Length; item++)
                {
                    if (lovedLine.IndexOf(items[item].Id, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        throw Invalid(
                            "주민의 아주 좋아함의 대사에 아이템의 이름이 있다: " + resident.Id + " ← " + items[item].Id);
                    }
                }
            }
        }

        // 그림을 메모리에만 그려 본다. 요리의 아이콘이 서로 다른지 본다 (다른 아이템의 아이콘과 다른지는 PlaceholderFarming 이 본다).
        // 화덕은 그것이 놓이는 벽, 같은 방의 침대와 바닥, 그리고 같은 모양의 다른 대상(게시판, 좌판, 출하 상자)과 달라야 한다.
        // 먹은 표시는 요리의 아이콘 전부, 목장의 하트와 달라야 한다.
        private static void ValidateArt(DishSpec[] dishes)
        {
            Color32[] stove = PlaceholderArt.PaintStove();
            RequireStoveDiffers(stove, PlaceholderArt.PaintInnerWall(), "InnerWall");
            RequireStoveDiffers(stove, PlaceholderArt.PaintBed(), "Bed");
            RequireStoveDiffers(stove, PlaceholderArt.PaintFloor(), "Floor");
            RequireStoveDiffers(stove, PlaceholderArt.PaintQuestBoard(), "QuestBoard");
            RequireStoveDiffers(stove, PlaceholderArt.PaintShopStall(), "ShopStall");
            RequireStoveDiffers(stove, PlaceholderArt.PaintShippingBin(), "ShippingBin");

            var paintings = new List<Color32[]>();
            for (int i = 0; i < dishes.Length; i++)
            {
                paintings.Add(PaintIcon(dishes[i].Id));
            }

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("요리의 아이콘 둘이 같다: " + dishes[i].Id + ", " + dishes[other].Id);
                    }
                }
            }

            Color32[] fed = PaintFedIcon();
            for (int i = 0; i < paintings.Count; i++)
            {
                if (PlaceholderFarming.AreSamePixels(fed, paintings[i]))
                {
                    throw Invalid("먹은 표시의 그림이 요리의 아이콘과 같다: " + dishes[i].Id);
                }
            }

            if (PlaceholderFarming.AreSamePixels(fed, PlaceholderRanch.PaintHeart()))
            {
                throw Invalid("먹은 표시의 그림이 목장의 하트와 같다");
            }
        }

        private static void RequireStoveDiffers(Color32[] stove, Color32[] other, string otherName)
        {
            if (PlaceholderFarming.AreSamePixels(stove, other))
            {
                throw Invalid("화덕의 타일이 다른 타일과 같다: " + otherName);
            }
        }

        // 축사를 되살려야 만들 수 있는 요리면 true. 공방의 가공품도 축사의 산출물로 만든다.
        private static bool UsesAnimalGoods(RecipeSpec recipe)
        {
            for (int line = 0; line < recipe.IngredientIds.Length; line++)
            {
                if (PlaceholderRanch.IsProduct(recipe.IngredientIds[line]) || PlaceholderAtelier.IsGood(recipe.IngredientIds[line]))
                {
                    return true;
                }
            }

            return false;
        }

        // 작물의 수확물이면 그 작물을 심을 수 있는 계절, 물고기·채집물이면 나는 계절이다. 그 밖의 것은 어느 계절의 것도 아니다.
        internal static bool IsFoundInSeason(
            string itemId, int season, PlaceholderFarming.CropSpec[] crops, PlaceholderWilds.WildSpec[] wilds)
        {
            PlaceholderFarming.CropSpec crop = FindCropOfProduce(crops, itemId);
            if (crop != null)
            {
                return crop.GrowsInSeason[season];
            }

            for (int i = 0; i < wilds.Length; i++)
            {
                if (wilds[i].Id == itemId)
                {
                    return wilds[i].InSeason[season];
                }
            }

            return false;
        }

        private static PlaceholderFarming.CropSpec FindCropOfProduce(PlaceholderFarming.CropSpec[] crops, string produceId)
        {
            for (int i = 0; i < crops.Length; i++)
            {
                if (crops[i].ProduceId == produceId)
                {
                    return crops[i];
                }
            }

            return null;
        }

        private static PlaceholderFarming.ItemSpec FindItem(PlaceholderFarming.ItemSpec[] items, string itemId)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Id == itemId)
                {
                    return items[i];
                }
            }

            return null;
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 요리에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("요리의 id 에 영어 글자와 숫자가 아닌 것이 있다: " + id);
                }
            }
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderCooking] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        /// <summary>먹은 날에 시계 줄에 뜨는 표시: 얕은 그릇과 그 위의 번개.</summary>
        internal static Color32[] PaintFedIcon()
        {
            string[] rows =
            {
                "................",
                ".........zz.....",
                "........zz......",
                ".......zz.......",
                "......zzzzz.....",
                ".........zz.....",
                "........zz......",
                ".......zz.......",
                "......zz........",
                "................",
                "..bbbbbbbbbbbb..",
                "..bbbbbbbbbbbb..",
                "...bbbbbbbbbb...",
                "....bbbbbbbb....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_Fed", rows, "bz",
                new[]
                {
                    new Color32(245, 245, 240, 255), new Color32(250, 215, 70, 255),
                });
        }

        // 왼쪽 아래에서 오른쪽 위로 가는 꼬치와 그 위의 물고기 둘.
        private static Color32[] PaintFishSkewerIcon()
        {
            string[] rows =
            {
                "................",
                "..............s.",
                ".........fff.s..",
                "........fffef...",
                "........fffff...",
                "........fffff...",
                ".........fff....",
                "....fff.s.......",
                "...fffef........",
                "...fffff........",
                "...fffff........",
                "....fff.........",
                "...s............",
                "..s.............",
                ".s..............",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + FishSkewerId, rows, "sfe",
                new[]
                {
                    new Color32(150, 105, 60, 255), new Color32(150, 170, 190, 255), new Color32(40, 40, 50, 255),
                });
        }

        // 반원 그릇과 그 위의 잎 셋, 노란 점 둘.
        private static Color32[] PaintSaladIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                ".......lll......",
                "...lll.lldlll...",
                "...llldllllll...",
                "...lll.llllll...",
                "..rrrrrrrrrrrr..",
                "..bbbbbbbbbbbb..",
                "..bbbbbbbbbbbb..",
                "...bbbbbbbbbb...",
                "....bbbbbbbb....",
                ".....rrrrrr.....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + SaladId, rows, "brld",
                new[]
                {
                    new Color32(245, 245, 240, 255), new Color32(190, 190, 185, 255), new Color32(95, 170, 80, 255),
                    new Color32(240, 205, 70, 255),
                });
        }

        // 손잡이 둘 달린 냄비와 윗면의 국물, 위로 오르는 김 두 줄.
        private static Color32[] PaintHotPotIcon()
        {
            string[] rows =
            {
                "................",
                "......m..m......",
                ".....m....m.....",
                "......m..m......",
                ".....m....m.....",
                "......m..m......",
                "................",
                "...puuuuuuuup...",
                ".pppuuuuuuuuppp.",
                ".pppppppppppppp.",
                "...pppppppppp...",
                "...pppppppppp...",
                "...pppppppppp...",
                "...pppppppppp...",
                "....pppppppp....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + HotPotId, rows, "pum",
                new[]
                {
                    new Color32(60, 55, 60, 255), new Color32(200, 70, 55, 255), new Color32(235, 235, 235, 255),
                });
        }

        // 아래가 넓은 사다리꼴 몸통과 윗면의 갈색 두 줄.
        private static Color32[] PaintPuddingIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                ".....tttttt.....",
                ".....tttttt.....",
                "....yyyyyyyy....",
                "....yyyyyyyy....",
                "....yyyyyyyy....",
                "...yyyyyyyyyy...",
                "...yyyyyyyyyy...",
                "...yyyyyyyyyy...",
                "..yyyyyyyyyyyy..",
                "..yyyyyyyyyyyy..",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + PuddingId, rows, "yt",
                new[] { new Color32(245, 210, 110, 255), new Color32(140, 85, 45, 255) });
        }

        // 지름 12 의 동그라미와 안의 초록 점 셋.
        private static Color32[] PaintCatnipCookieIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "......rrrr......",
                "....rrkkkkrr....",
                "...rkkkkkkkkr...",
                "...rkkdkkkkkr...",
                "..rkkkkkkkkkkr..",
                "..rkkkkkkkkkkr..",
                "..rkkkkkkdkkkr..",
                "..rkkkkkkkkkkr..",
                "...rkkdkkkkkr...",
                "...rkkkkkkkkr...",
                "....rrkkkkrr....",
                "......rrrr......",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + CatnipCookieId, rows, "krd",
                new[]
                {
                    new Color32(200, 150, 90, 255), new Color32(150, 105, 60, 255), new Color32(95, 170, 80, 255),
                });
        }

        // 오른쪽으로 뾰족한 세모 조각과 가운데의 크림 한 줄, 위의 작은 당근 점.
        private static Color32[] PaintCarrotCakeIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "....o...........",
                "....oo..........",
                "..cccc..........",
                "..cccccc........",
                "..cccccccc......",
                "..cccccccccc....",
                "..wwwwwwwwwwwc..",
                "..cccccccccc....",
                "..cccccccc......",
                "..cccccc........",
                "..cccc..........",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + CarrotCakeId, rows, "cwo",
                new[]
                {
                    new Color32(230, 140, 60, 255), new Color32(250, 245, 235, 255), new Color32(240, 110, 40, 255),
                });
        }

        // 접시 위의 반달 모양 달걀말이와 아래로 흐르는 치즈, 위의 초록 점 셋.
        private static Color32[] PaintCheeseOmeletIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "......yyyy......",
                "....yyyyyyyy....",
                "...yyhhyygyyy...",
                "..yyhhyyyyyyyy..",
                ".yyyhyygyyyygyy.",
                ".yyyyyyyyyyyyyy.",
                ".oooooooooooooo.",
                "..ooo.ooooo.oo..",
                ".ppoppppoppppop.",
                "..pppppppppppp..",
                "....pppppppp....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + CheeseOmeletId, rows, "yhogp",
                new[]
                {
                    new Color32(250, 215, 95, 255), new Color32(255, 240, 175, 255), new Color32(240, 160, 50, 255),
                    new Color32(95, 170, 80, 255), new Color32(225, 230, 240, 255),
                });
        }

        // 납작한 접시와 양배추 잎, 그 위의 노른자가 보이는 반쪽 달걀 둘.
        private static Color32[] PaintEggSaladIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "...www....www...",
                "..wwwww..wwwww..",
                "..wwyyw..wyyww..",
                "..wyyyw..wyyyw..",
                ".lwwyywllwyywwl.",
                ".llwwwllllwwwll.",
                ".ldllllldlllldl.",
                ".lllldlllllldll.",
                ".pppppppppppppp.",
                "..pppppppppppp..",
                "....pppppppp....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + EggSaladId, rows, "wyldp",
                new[]
                {
                    new Color32(252, 247, 235, 255), new Color32(240, 160, 60, 255), new Color32(170, 210, 120, 255),
                    new Color32(115, 165, 80, 255), new Color32(165, 190, 215, 255),
                });
        }

        /// <summary>요리의 표의 한 줄.</summary>
        internal readonly struct DishSpec
        {
            internal DishSpec(string id, int sellPrice)
            {
                Id = id;
                SellPrice = sellPrice;
            }

            internal string Id { get; }
            internal int SellPrice { get; }
        }

        /// <summary>레시피의 표의 한 줄. 재료와 수는 같은 번호끼리 한 줄이다.</summary>
        internal readonly struct RecipeSpec
        {
            internal RecipeSpec(string resultId, string[] ingredientIds, int[] counts)
            {
                ResultId = resultId;
                IngredientIds = ingredientIds;
                Counts = counts;
            }

            internal string ResultId { get; }
            internal string[] IngredientIds { get; }
            internal int[] Counts { get; }
        }
    }
}
