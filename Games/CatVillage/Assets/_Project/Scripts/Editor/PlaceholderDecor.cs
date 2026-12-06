using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 집 꾸미기의 표와 그 검증, 임시 그림. 가구(아이템 열여섯: 가구 여덟과 도감의 기념 가구 여덟)의 표와 그림, 가구의 레시피의 표와 그 에셋(SO_Recipe_*),
    /// 꾸미기의 수치(SO_DecorSettings_Main: 가구의 타일·밟는가·가게의 값, 확장의 값, 집의 두 지도의 바닥과 비워 두는 칸), 확장의 그림이다.
    /// 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// </summary>
    internal static class PlaceholderDecor
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_DecorSettings_Main.asset";
        internal const string ExpansionIconPath = PlaceholderFarming.ItemIconsFolder + "/SPR_Icon_HomeExpansion.png";

        /// <summary>가구의 타일 이름의 앞머리: TILE_Furniture&lt;Id&gt;, SPR_Tile_Furniture&lt;Id&gt;.png.</summary>
        internal const string TileNamePrefix = "Furniture";

        /// <summary>가구 창의 줄 수 (두 칸씩 세 줄). 가게의 줄(가구와 확장)과 레시피는 이보다 많을 수 없다.</summary>
        internal const int PanelRowCount = 6;

        /// <summary>가구 창의 한 줄에 놓이는 값 칸의 수. 레시피의 재료 줄은 이보다 많을 수 없다.</summary>
        internal const int PanelCostSlots = 3;

        // 가구의 묶음과 시작 수량, 아이템의 사는 값 (가게의 값은 꾸미기의 수치가 갖는다).
        private const int FurnitureMaxStack = 99;
        private const int FurnitureStartingCount = 0;
        private const int FurnitureBuyPrice = 0;

        // 집을 넓히는 값과, 그 확인의 둘째 탭을 기다리는 실제 시간 (초).
        private const int ExpansionPrice = 5000;
        private const float ExpandConfirmSeconds = 3f;

        // 창의 값 글자가 네 자리다.
        private const int MaxPrice = 9999;

        // 창의 "99/10" 이 들어가는 폭.
        private const int MaxIngredientCount = 10;

        // 파는 값 = 사는 값(가게) 또는 재료의 파는 값의 합(작업대)을 이 수로 나눈 몫.
        private const int FurnitureSellDivisor = 2;

        // 화면의 줄 수와, 4:3 화면에 통째로 보이는 가장 넓은 집의 칸 수.
        private const int ScreenRowCount = 11;
        private const int MaxExpandedMapWidth = 14;

        private const string ChairId = "Chair";
        private const string TableId = "Table";
        private const string RugId = "Rug";
        private const string PlantPotId = "PlantPot";
        private const string CatnipPillowId = "CatnipPillow";
        private const string FishTankId = "FishTank";
        private const string PumpkinLampId = "PumpkinLamp";
        private const string PineTreeId = "PineTree";

        // 도감의 분류를 다 채우면 받는 기념 가구. 사지도 만들지도 못하고 파는 값이 없다.
        private const string TrophyCropsId = "TrophyCrops";
        private const string TrophyFishId = "TrophyFish";
        private const string TrophyForageId = "TrophyForage";
        private const string TrophyRanchId = "TrophyRanch";
        private const string TrophyDishesId = "TrophyDishes";
        private const string TrophyFurnitureId = "TrophyFurniture";
        private const string TrophyPetsId = "TrophyPets";
        private const string TrophyResidentsId = "TrophyResidents";

        // 기념 가구의 값: 가게의 값도 파는 값도 없다 (출하하고 다시 받아도 재화가 늘지 않는다).
        private const int TrophyPrice = 0;
        private const int TrophySellPrice = 0;

        // 축제의 가게에서 표로만 얻는 축제 가구. 계절마다 둘이고 (봄, 여름, 가을, 겨울의 순서) 사지도 만들지도 못한다.
        private const string TulipVaseId = "TulipVase";
        private const string FlowerArchId = "FlowerArch";
        private const string ShellChimeId = "ShellChime";
        private const string FishFlagId = "FishFlag";
        private const string AcornBasketId = "AcornBasket";
        private const string LeafLampId = "LeafLamp";
        private const string IceLanternId = "IceLantern";
        private const string SnowCatId = "SnowCat";

        /// <summary>축제 가구의 가게 값: 가구 진열대에서 팔지 않는다.</summary>
        internal const int FestivalPrice = 0;

        /// <summary>축제 가구의 파는 값: 표가 재화로 새지 않는다.</summary>
        internal const int FestivalSellPrice = 0;

        // 기념 가구의 그림: 문양은 한 변이 여덟 칸이고 가운데에 놓인다. 위의 세 줄은 비고 아래 다섯 줄은 받침이다.
        private const int EmblemSize = 8;
        private const string EmblemTopRow = "................";
        private const int EmblemTopRowCount = 3;
        private const string EmblemSideMargin = "....";

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 가구의 표: id, 밟을 수 있는가, 가게의 값 (0 이면 작업대에서 만든다), 출하해서 파는 값. 이 순서가 꾸미기의 수치의 번호고 카탈로그의 끝 열여섯의 순서다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다. 지우지 않고 끝에만 붙인다 (지우면 저장의 그 조각이 버려진다).
        /// 파는 값은 가게의 가구면 산 값의 절반, 만든 가구면 재료의 파는 값의 합의 절반(내림)이다. 글자로 적어 두고 검증이 식과 견준다
        /// (아이템 표가 이 표를 읽으므로 재료의 값에서 계산해 넣으면 두 표가 서로를 부른다).
        /// 기본 가구 여덟의 뒤 여덟은 도감의 기념 가구다 (도감의 분류의 순서). 가게의 값도 레시피도 파는 값도 없고 도감에서만 받는다.
        /// 끝의 여덟은 축제 가구다 (계절의 순서로 둘씩). 가게의 값도 레시피도 파는 값도 없고 축제의 가게에서 표로만 얻는다.
        /// </summary>
        internal static FurnitureSpec[] CreateFurniture()
        {
            return new[]
            {
                new FurnitureSpec(ChairId, false, 150, 75),
                new FurnitureSpec(TableId, false, 300, 150),
                new FurnitureSpec(RugId, true, 200, 100),
                new FurnitureSpec(PlantPotId, false, 250, 125),
                new FurnitureSpec(CatnipPillowId, false, 0, 95),
                new FurnitureSpec(FishTankId, false, 0, 16),
                new FurnitureSpec(PumpkinLampId, false, 0, 148),
                new FurnitureSpec(PineTreeId, false, 0, 58),
                new FurnitureSpec(TrophyCropsId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyFishId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyForageId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyRanchId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyDishesId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyFurnitureId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyPetsId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TrophyResidentsId, false, TrophyPrice, TrophySellPrice, true),
                new FurnitureSpec(TulipVaseId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(FlowerArchId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(ShellChimeId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(FishFlagId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(AcornBasketId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(LeafLampId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(IceLanternId, false, FestivalPrice, FestivalSellPrice, false, true),
                new FurnitureSpec(SnowCatId, false, FestivalPrice, FestivalSellPrice, false, true),
            };
        }

        /// <summary>
        /// 가구의 레시피의 표: 결과 id, 재료 id 들, 수들. 이 순서가 작업대의 창의 줄 순서다.
        /// 레시피를 지우지 않고 끝에만 붙인다.
        /// </summary>
        internal static PlaceholderCooking.RecipeSpec[] CreateRecipes()
        {
            return new[]
            {
                new PlaceholderCooking.RecipeSpec(CatnipPillowId, new[] { "Catnip", "Clover" }, new[] { 6, 4 }),
                new PlaceholderCooking.RecipeSpec(FishTankId, new[] { "Minnow", "Carp" }, new[] { 6, 2 }),
                new PlaceholderCooking.RecipeSpec(PumpkinLampId, new[] { "Pumpkin", "Acorn" }, new[] { 2, 3 }),
                new PlaceholderCooking.RecipeSpec(PineTreeId, new[] { "Pinecone", "Mushroom" }, new[] { 8, 2 }),
            };
        }

        /// <summary>그 아이템이 가구면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsFurniture(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            FurnitureSpec[] furniture = CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 아이템이 도감의 기념 가구면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsTrophy(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            FurnitureSpec[] furniture = CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].Id == itemId)
                {
                    return furniture[i].IsTrophy;
                }
            }

            return false;
        }

        /// <summary>그 아이템이 축제 가구면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsFestival(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            FurnitureSpec[] furniture = CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].Id == itemId)
                {
                    return furniture[i].IsFestival;
                }
            }

            return false;
        }

        /// <summary>그 가구의 그림 (16 × 16). 아이콘과 타일이 함께 쓴다. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintPicture(string itemId)
        {
            switch (itemId)
            {
                case ChairId:
                    return PaintChair();
                case TableId:
                    return PaintTable();
                case RugId:
                    return PaintRug();
                case PlantPotId:
                    return PaintPlantPot();
                case CatnipPillowId:
                    return PaintCatnipPillow();
                case FishTankId:
                    return PaintFishTank();
                case PumpkinLampId:
                    return PaintPumpkinLamp();
                case PineTreeId:
                    return PaintPineTree();
                case TrophyCropsId:
                    return PaintTrophy(CreateLeafEmblem(), new Color32(110, 190, 120, 255));
                case TrophyFishId:
                    return PaintTrophy(CreateFishEmblem(), new Color32(150, 206, 240, 255));
                case TrophyForageId:
                    return PaintTrophy(CreateMushroomEmblem(), new Color32(226, 120, 110, 255));
                case TrophyRanchId:
                    return PaintTrophy(CreateEggEmblem(), new Color32(250, 232, 190, 255));
                case TrophyDishesId:
                    return PaintTrophy(CreateBowlEmblem(), new Color32(246, 170, 90, 255));
                case TrophyFurnitureId:
                    return PaintTrophy(CreateChairEmblem(), new Color32(226, 186, 136, 255));
                case TrophyPetsId:
                    return PaintTrophy(CreatePawEmblem(), new Color32(196, 160, 230, 255));
                case TrophyResidentsId:
                    return PaintTrophy(CreateHeartEmblem(), new Color32(255, 150, 170, 255));
                case TulipVaseId:
                    return PaintTulipVase();
                case FlowerArchId:
                    return PaintFlowerArch();
                case ShellChimeId:
                    return PaintShellChime();
                case FishFlagId:
                    return PaintFishFlag();
                case AcornBasketId:
                    return PaintAcornBasket();
                case LeafLampId:
                    return PaintLeafLamp();
                case IceLanternId:
                    return PaintIceLantern();
                case SnowCatId:
                    return PaintSnowCat();
                default:
                    throw Invalid("가구가 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }
        }

        /// <summary>
        /// 가구와 레시피의 표가 아이템 표, 다른 빌더의 표, 집의 두 지도와 맞는지 확인한다. 어긋나면 InvalidOperationException 으로 멈춘다. 에셋을 고치지 않는다.
        /// 아이템 표가 맞은 뒤에 (PlaceholderFarming.Validate 뒤에) 부른다.
        /// </summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] specs)
        {
            FurnitureSpec[] furniture = CreateFurniture();
            PlaceholderCooking.RecipeSpec[] recipes = CreateRecipes();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();

            ValidateFurniture(furniture, items);
            ValidatePrices(furniture);
            ValidateRecipes(furniture, recipes, items);
            ValidateSeasons(recipes);
            ValidateExpansion();
            ValidateMaps(specs);
            ValidateArt(furniture);
            ValidateOtherTables(furniture);
            ValidateSellPrices(furniture, recipes, items);
        }

        /// <summary>꾸미기의 그림 가운데 아이템 아이콘이 아닌 것(확장의 그림)을 만든다. 가구의 아이콘 열여섯은 PlaceholderFarming.BuildArt 가 다른 아이템과 함께 만든다.</summary>
        internal static void BuildArt()
        {
            PlaceholderArt.CreateSprite(ExpansionIconPath, PaintExpansionIcon());
        }

        /// <summary>가구의 타일 열여섯, 가구의 레시피 넷(SO_Recipe_*), 꾸미기의 수치(SO_DecorSettings_Main)를 표의 값으로 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            FurnitureSpec[] furniture = CreateFurniture();
            var furnitureItems = new List<Object>();
            var tiles = new List<Object>();
            var walkable = new bool[furniture.Length];
            var prices = new int[furniture.Length];
            for (int i = 0; i < furniture.Length; i++)
            {
                // 타일은 아이콘과 같은 그림이다.
                tiles.Add(PlaceholderArt.CreateTile(TileNamePrefix + furniture[i].Id, PaintPicture(furniture[i].Id)));
            }

            // 그림을 전부 임포트한 뒤에 아이템을 불러온다.
            for (int i = 0; i < furniture.Length; i++)
            {
                furnitureItems.Add(LoadItem(furniture[i].Id));
                walkable[i] = furniture[i].IsWalkable;
                prices[i] = furniture[i].Price;
            }

            PlaceholderCooking.RecipeSpec[] specs = CreateRecipes();
            var recipes = new List<Object>();
            for (int i = 0; i < specs.Length; i++)
            {
                PlaceholderCooking.RecipeSpec spec = specs[i];
                var ingredients = new List<Object>();
                for (int line = 0; line < spec.IngredientIds.Length; line++)
                {
                    ingredients.Add(LoadItem(spec.IngredientIds[line]));
                }

                // 요리의 레시피와 같은 타입, 같은 이름 규칙이다 (SO_Recipe_<Id>).
                var recipe = LoadOrCreateAsset<RecipeDefinition>(PlaceholderCooking.GetRecipeAssetPath(spec.ResultId));
                SetObject(recipe, "_result", LoadItem(spec.ResultId));
                SetObjectArray(recipe, "_ingredients", ingredients);
                SetIntArray(recipe, "_counts", spec.Counts);
                recipes.Add(recipe);
            }

            // 집의 두 지도는 프리팹을 만든 것과 같은 표에서 읽는다.
            PlaceholderRegions.RegionSpec home = FindHome(PlaceholderRegions.CreateSpecs());
            PlaceholderRegions.RegionSpec expandedHome = PlaceholderRegions.CreateHomeExpandedSpec();
            Vector2Int door = PlaceholderRegions.FindPortalCell(home, PlaceholderRegions.FarmId);

            var settings = LoadOrCreateAsset<DecorSettings>(SettingsAssetPath);
            SetObjectArray(settings, "_furniture", furnitureItems);
            SetObjectArray(settings, "_tiles", tiles);
            SetBoolArray(settings, "_walkable", walkable);
            SetIntArray(settings, "_prices", prices);
            SetObjectArray(settings, "_recipes", recipes);
            SetInt(settings, "_expansionPrice", ExpansionPrice);
            SetFloat(settings, "_expandConfirmSeconds", ExpandConfirmSeconds);
            SetObject(settings, "_coinIcon", LoadRequiredAsset<Sprite>(PlaceholderFarming.CoinIconPath));
            SetObject(settings, "_expansionIcon", LoadRequiredAsset<Sprite>(ExpansionIconPath));
            SetInt(settings, "_mapWidth", home.Rows[0].Length);
            SetInt(settings, "_mapHeight", home.Rows.Length);
            SetVector2IntArray(settings, "_floorCells", PlaceholderRegions.FindFloorCells(home));
            SetInt(settings, "_expandedMapWidth", expandedHome.Rows[0].Length);
            SetInt(settings, "_expandedMapHeight", expandedHome.Rows.Length);
            SetVector2IntArray(settings, "_expandedFloorCells", PlaceholderRegions.FindFloorCells(expandedHome));
            SetVector2IntArray(settings, "_keepClearCells", PlaceholderRegions.FindKeepClearCells(home));
            SetInt(settings, "_doorCellX", door.x);
            SetInt(settings, "_doorCellY", door.y);
        }

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        // ------------------------------------------------------------------ 검증

        // 규칙 1·2: 가구는 아이템 표의 가구 종류와 같은 집합이고, 다른 표의 어느 것도 아니다.
        private static void ValidateFurniture(FurnitureSpec[] furniture, PlaceholderFarming.ItemSpec[] items)
        {
            var ids = new HashSet<string>();
            for (int i = 0; i < furniture.Length; i++)
            {
                string id = furniture[i].Id;
                RequireAsciiId(id, i);
                if (!ids.Add(id))
                {
                    throw Invalid("가구의 id 가 겹친다: " + id);
                }

                PlaceholderFarming.ItemSpec item = FindItem(items, id);
                if (item == null)
                {
                    throw Invalid("가구가 아이템 표에 없다: " + id);
                }

                if (item.Kind != ItemKind.Furniture || item.MaxStack != FurnitureMaxStack
                    || item.StartingCount != FurnitureStartingCount || item.BuyPrice != FurnitureBuyPrice
                    || item.SellPrice != furniture[i].SellPrice)
                {
                    throw Invalid("아이템 표의 가구가 종류 Furniture, 묶음 99, 시작 수량 0, 사는 값 0, 표의 파는 값이 아니다: " + id);
                }

                if (IsCropProduce(id))
                {
                    throw Invalid("가구가 작물의 수확물이기도 하다: " + id);
                }

                if (PlaceholderWilds.IsWild(id))
                {
                    throw Invalid("가구가 물고기나 채집물이기도 하다: " + id);
                }

                if (PlaceholderRanch.IsProduct(id))
                {
                    throw Invalid("가구가 축사의 산출물이기도 하다: " + id);
                }

                if (PlaceholderCooking.IsDish(id))
                {
                    throw Invalid("가구가 요리이기도 하다: " + id);
                }
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Kind == ItemKind.Furniture && !ids.Contains(items[i].Id))
                {
                    throw Invalid("아이템 표의 가구가 가구의 표에 없다: " + items[i].Id);
                }
            }

            // 기념 가구는 도감에서, 축제 가구는 축제의 가게에서 받는다. 한 줄이 둘 다일 수 없다.
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].IsTrophy && furniture[i].IsFestival)
                {
                    throw Invalid("가구가 기념 가구이면서 축제 가구다: " + furniture[i].Id);
                }
            }
        }

        // 규칙 3: 가게의 값은 창의 네 자리 안이고, 값이 있는 가구는 확장의 줄 하나를 남기고 창에 들어간다. 절반이 나머지 없이 떨어진다.
        private static void ValidatePrices(FurnitureSpec[] furniture)
        {
            int pricedCount = 0;
            for (int i = 0; i < furniture.Length; i++)
            {
                int price = furniture[i].Price;
                if (price < 0 || price > MaxPrice)
                {
                    throw Invalid("가구의 값이 0 이상 " + MaxPrice + " 이하가 아니다: " + furniture[i].Id + " = " + price);
                }

                if (price == 0)
                {
                    continue;
                }

                pricedCount++;
                if (price % FurnitureSellDivisor != 0)
                {
                    throw Invalid(
                        "가구의 값이 " + FurnitureSellDivisor + " 의 배수가 아니다 (절반이 나머지 없이 떨어지지 않는다): "
                        + furniture[i].Id + " = " + price);
                }
            }

            int maxPricedCount = PanelRowCount - 1;
            if (pricedCount < 1 || pricedCount > maxPricedCount)
            {
                throw Invalid("값이 있는 가구가 1개 이상 " + maxPricedCount + "개 이하가 아니다 (확장의 줄이 하나 든다): " + pricedCount);
            }
        }

        // 규칙 4: 모든 가구는 사거나 만드는 길이 정확히 하나다. 재료는 요리가 아닌 수확물이고 가구는 재료가 아니다.
        // 기념 가구는 둘 다 없다 (가게의 값도 레시피도 없다. 도감에서만 받는다).
        private static void ValidateRecipes(
            FurnitureSpec[] furniture, PlaceholderCooking.RecipeSpec[] recipes, PlaceholderFarming.ItemSpec[] items)
        {
            if (recipes.Length > PanelRowCount)
            {
                throw Invalid("가구의 레시피가 창의 줄(" + PanelRowCount + ")보다 많다: " + recipes.Length);
            }

            for (int i = 0; i < furniture.Length; i++)
            {
                int recipeCount = 0;
                for (int recipe = 0; recipe < recipes.Length; recipe++)
                {
                    if (recipes[recipe].ResultId == furniture[i].Id)
                    {
                        recipeCount++;
                    }
                }

                if (furniture[i].IsReward)
                {
                    if (furniture[i].Price != TrophyPrice || recipeCount != 0)
                    {
                        throw Invalid(
                            "기념·축제 가구에 가게의 값이나 레시피가 있다: " + furniture[i].Id + " = 값 " + furniture[i].Price + ", 레시피 "
                            + recipeCount);
                    }

                    continue;
                }

                int expected = furniture[i].Price == 0 ? 1 : 0;
                if (recipeCount != expected)
                {
                    throw Invalid(
                        "가구의 레시피의 수가 틀렸다 (값이 없으면 하나, 있으면 없어야 한다): " + furniture[i].Id + " = " + recipeCount);
                }
            }

            for (int i = 0; i < recipes.Length; i++)
            {
                PlaceholderCooking.RecipeSpec recipe = recipes[i];
                if (!IsFurniture(recipe.ResultId))
                {
                    throw Invalid("가구의 레시피의 결과가 가구가 아니다: " + recipe.ResultId);
                }

                if (recipe.IngredientIds.Length != recipe.Counts.Length)
                {
                    throw Invalid("레시피의 재료와 수의 길이가 다르다: " + recipe.ResultId);
                }

                if (recipe.IngredientIds.Length < 1 || recipe.IngredientIds.Length > PanelCostSlots)
                {
                    throw Invalid(
                        "레시피의 재료 줄이 1개 이상 " + PanelCostSlots + "개 이하가 아니다: " + recipe.ResultId + " = "
                        + recipe.IngredientIds.Length);
                }

                var seen = new HashSet<string>();
                for (int line = 0; line < recipe.IngredientIds.Length; line++)
                {
                    string ingredientId = recipe.IngredientIds[line];
                    if (IsFurniture(ingredientId))
                    {
                        throw Invalid("레시피의 재료가 가구다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    PlaceholderFarming.ItemSpec ingredient = FindItem(items, ingredientId);
                    if (ingredient == null || ingredient.Kind != ItemKind.Produce)
                    {
                        throw Invalid("레시피의 재료가 아이템 표의 수확물이 아니다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    if (PlaceholderCooking.IsDish(ingredientId))
                    {
                        throw Invalid("레시피의 재료가 요리다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    if (!seen.Add(ingredientId))
                    {
                        throw Invalid("레시피에 같은 재료가 두 줄이다: " + recipe.ResultId + " ← " + ingredientId);
                    }

                    if (recipe.Counts[line] < 1 || recipe.Counts[line] > MaxIngredientCount)
                    {
                        throw Invalid(
                            "레시피의 재료 수가 1 이상 " + MaxIngredientCount + " 이하가 아니다: " + recipe.ResultId + " ← "
                            + ingredientId + " = " + recipe.Counts[line]);
                    }
                }
            }
        }

        // 규칙 5: 어느 계절에나 그 계절의 것만으로 만드는 레시피가 하나 이상이다.
        private static void ValidateSeasons(PlaceholderCooking.RecipeSpec[] recipes)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            PlaceholderWilds.WildSpec[] wilds = PlaceholderWilds.CreateSpecs();
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                bool hasRecipe = false;
                for (int i = 0; i < recipes.Length && !hasRecipe; i++)
                {
                    bool allInSeason = true;
                    for (int line = 0; line < recipes[i].IngredientIds.Length; line++)
                    {
                        if (!PlaceholderCooking.IsFoundInSeason(recipes[i].IngredientIds[line], season, crops, wilds))
                        {
                            allInSeason = false;
                            break;
                        }
                    }

                    hasRecipe = allInSeason;
                }

                if (!hasRecipe)
                {
                    throw Invalid("그 계절의 것만으로 만드는 가구의 레시피가 없다: " + (Season)season);
                }
            }
        }

        // 규칙 6: 확장의 값은 창의 네 자리 안이고 가질 수 있는 재화를 넘지 않는다.
        private static void ValidateExpansion()
        {
            int price = ExpansionPrice;
            int maxPrice = Mathf.Min(MaxPrice, PlaceholderFarming.MaxCoins);
            if (price < 1 || price > maxPrice)
            {
                throw Invalid("확장의 값이 1 이상 " + maxPrice + " 이하가 아니다: " + price);
            }
        }

        // 규칙 7: 집의 두 지도. 비워 두는 칸은 바닥이고, 가구가 없을 때 모든 바닥이 문에서 이어진다. 넓힌 집은 처음 집을 품고 비워 두는 칸이 같다.
        private static void ValidateMaps(PlaceholderRegions.RegionSpec[] specs)
        {
            PlaceholderRegions.RegionSpec home = FindHome(specs);
            PlaceholderRegions.RegionSpec expandedHome = PlaceholderRegions.CreateHomeExpandedSpec();
            ValidateMap(home, "처음 집");
            ValidateMap(expandedHome, "넓힌 집");

            List<Vector2Int> floor = PlaceholderRegions.FindFloorCells(home);
            List<Vector2Int> expandedFloor = PlaceholderRegions.FindFloorCells(expandedHome);
            for (int i = 0; i < floor.Count; i++)
            {
                if (!expandedFloor.Contains(floor[i]))
                {
                    throw Invalid("넓힌 집에서 바닥이 아니게 된 칸이 있다: " + CellText(floor[i]));
                }
            }

            List<Vector2Int> keepClear = PlaceholderRegions.FindKeepClearCells(home);
            List<Vector2Int> expandedKeepClear = PlaceholderRegions.FindKeepClearCells(expandedHome);
            bool isSame = keepClear.Count == expandedKeepClear.Count;
            for (int i = 0; isSame && i < keepClear.Count; i++)
            {
                isSame = keepClear[i] == expandedKeepClear[i];
            }

            if (!isSame)
            {
                throw Invalid("두 집의 비워 두는 칸이 다르다: " + keepClear.Count + ", " + expandedKeepClear.Count);
            }

            Vector2Int door = PlaceholderRegions.FindPortalCell(home, PlaceholderRegions.FarmId);
            Vector2Int expandedDoor = PlaceholderRegions.FindPortalCell(expandedHome, PlaceholderRegions.FarmId);
            if (door != expandedDoor)
            {
                throw Invalid("두 집의 문 칸이 다르다: " + CellText(door) + ", " + CellText(expandedDoor));
            }

            // 책장은 두 집의 같은 칸에 있다 (수는 PlaceholderRegions.Validate 가 본다).
            Vector2Int bookshelf = PlaceholderRegions.FindMarkerCells(home, PlaceholderRegions.MarkerKind.Bookshelf)[0];
            Vector2Int expandedBookshelf =
                PlaceholderRegions.FindMarkerCells(expandedHome, PlaceholderRegions.MarkerKind.Bookshelf)[0];
            if (bookshelf != expandedBookshelf)
            {
                throw Invalid("두 집의 책장 칸이 다르다: " + CellText(bookshelf) + ", " + CellText(expandedBookshelf));
            }

            int expandedWidth = expandedHome.Rows[0].Length;
            if (expandedWidth > MaxExpandedMapWidth)
            {
                throw Invalid("넓힌 집의 폭이 화면(" + MaxExpandedMapWidth + "칸)보다 넓다: " + expandedWidth);
            }
        }

        private static void ValidateMap(PlaceholderRegions.RegionSpec spec, string label)
        {
            int width = spec.Rows[0].Length;
            int height = spec.Rows.Length;
            if (height > ScreenRowCount)
            {
                throw Invalid(label + "의 높이가 화면의 줄 수(" + ScreenRowCount + ")보다 크다: " + height);
            }

            // 문 칸은 그 지도의 포털이다 (없으면 FindPortalCell 이 멈춘다).
            Vector2Int door = PlaceholderRegions.FindPortalCell(spec, PlaceholderRegions.FarmId);
            List<Vector2Int> floor = PlaceholderRegions.FindFloorCells(spec);
            List<Vector2Int> keepClear = PlaceholderRegions.FindKeepClearCells(spec);
            if (!keepClear.Contains(door))
            {
                throw Invalid(label + "의 문 칸이 비워 두는 칸이 아니다: " + CellText(door));
            }

            // 런타임과 같은 모델로 센다: 가구가 없을 때 문에서 닿는 칸이 바닥 전부여야 한다.
            var layout = new DecorLayout(width, height, door, GetNoPlacement);
            for (int i = 0; i < floor.Count; i++)
            {
                layout.MarkFloor(floor[i]);
            }

            for (int i = 0; i < keepClear.Count; i++)
            {
                if (!layout.IsFloor(keepClear[i]))
                {
                    throw Invalid(label + "의 비워 두는 칸이 바닥이 아니다: " + CellText(keepClear[i]));
                }

                layout.MarkKeepClear(keepClear[i]);
            }

            int reachable = layout.CountReachable();
            if (reachable != floor.Count)
            {
                throw Invalid(label + "의 바닥 가운데 문에서 닿지 않는 칸이 있다: " + reachable + " / " + floor.Count);
            }
        }

        // 지도의 검증은 가구를 놓지 않는다.
        private static int GetNoPlacement(string itemId)
        {
            return DecorLayout.UnknownItem;
        }

        // 규칙 8: 가구 열여섯(기념 가구 포함)의 그림은 서로 다르고 집의 타일과 다르다 (그림을 메모리에만 그려 본다).
        // 진열대와 작업대의 타일은 그것이 놓이는 벽, 둘레의 다른 대상과 달라야 한다.
        private static void ValidateArt(FurnitureSpec[] furniture)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < furniture.Length; i++)
            {
                names.Add(furniture[i].Id);
                paintings.Add(PaintPicture(furniture[i].Id));
            }

            int furnitureCount = paintings.Count;
            names.Add("Floor");
            paintings.Add(PlaceholderArt.PaintFloor());
            names.Add("InnerWall");
            paintings.Add(PlaceholderArt.PaintInnerWall());
            names.Add("Bed");
            paintings.Add(PlaceholderArt.PaintBed());
            names.Add("Stove");
            paintings.Add(PlaceholderArt.PaintStove());
            names.Add("WorkBoard");
            paintings.Add(PlaceholderArt.PaintWorkBoard());
            names.Add("CraftTable");
            paintings.Add(PlaceholderArt.PaintCraftTable());
            names.Add("Bookshelf");
            paintings.Add(PlaceholderArt.PaintBookshelf());

            for (int i = 0; i < furnitureCount; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("가구의 그림이 다른 그림과 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }

            Color32[] stall = PlaceholderArt.PaintFurnitureStall();
            RequireDiffers("가구 진열대", stall, PlaceholderArt.PaintWall(), "Wall");
            RequireDiffers("가구 진열대", stall, PlaceholderArt.PaintShopStall(), "ShopStall");
            RequireDiffers("가구 진열대", stall, PlaceholderArt.PaintQuestBoard(), "QuestBoard");

            Color32[] table = PlaceholderArt.PaintCraftTable();
            RequireDiffers("작업대", table, PlaceholderArt.PaintInnerWall(), "InnerWall");
            RequireDiffers("작업대", table, PlaceholderArt.PaintStove(), "Stove");
            RequireDiffers("작업대", table, PlaceholderArt.PaintWorkBoard(), "WorkBoard");
            RequireDiffers("작업대", table, PlaceholderArt.PaintBed(), "Bed");
            RequireDiffers("작업대", table, PlaceholderArt.PaintFloor(), "Floor");

            Color32[] expansion = PaintExpansionIcon();
            for (int i = 0; i < furnitureCount; i++)
            {
                RequireDiffers("확장의 그림", expansion, paintings[i], names[i]);
            }
        }

        private static void RequireDiffers(string label, Color32[] painting, Color32[] other, string otherName)
        {
            if (PlaceholderFarming.AreSamePixels(painting, other))
            {
                throw Invalid(label + "의 그림이 다른 그림과 같다: " + otherName);
            }
        }

        // 규칙 9: 가구는 선물의 취향에도 의뢰의 줄에도 없다.
        private static void ValidateOtherTables(FurnitureSpec[] furniture)
        {
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            PlaceholderRanch.QuestSpec quest = PlaceholderRanch.CreateQuest();
            for (int i = 0; i < furniture.Length; i++)
            {
                string id = furniture[i].Id;
                for (int resident = 0; resident < residents.Length; resident++)
                {
                    if (Array.IndexOf(residents[resident].LovedGiftIds, id) >= 0
                        || Array.IndexOf(residents[resident].LikedGiftIds, id) >= 0)
                    {
                        throw Invalid("주민의 선물 취향에 가구가 있다: " + residents[resident].Id + " ← " + id);
                    }
                }

                if (Array.IndexOf(quest.ItemIds, id) >= 0)
                {
                    throw Invalid("의뢰의 줄에 가구가 있다: " + quest.Id + " ← " + id);
                }
            }
        }

        // 규칙 10: 파는 값. 재화가 불어나는 고리가 없다: 가게의 가구는 산 값의 절반, 만든 가구는 재료의 파는 값의 합의 절반(내림)이다.
        // 가구가 어느 레시피의 재료도 아니라는 것은 규칙 4 와 요리의 검증(재료는 수확물)이 지킨다.
        // 기념 가구의 파는 값은 0 이다: 받았다는 것을 저장하지 않으므로, 값이 있으면 출하하고 다시 받아 재화를 불릴 수 있다.
        private static void ValidateSellPrices(
            FurnitureSpec[] furniture, PlaceholderCooking.RecipeSpec[] recipes, PlaceholderFarming.ItemSpec[] items)
        {
            for (int i = 0; i < furniture.Length; i++)
            {
                FurnitureSpec spec = furniture[i];
                if (spec.IsReward)
                {
                    if (spec.SellPrice != TrophySellPrice)
                    {
                        throw Invalid("기념·축제 가구에 파는 값이 있다: " + spec.Id + " = " + spec.SellPrice);
                    }

                    continue;
                }

                if (spec.SellPrice < 1 || spec.SellPrice > PlaceholderFarming.MaxCoins)
                {
                    throw Invalid(
                        "가구의 파는 값이 1 이상 " + PlaceholderFarming.MaxCoins + " 이하가 아니다: " + spec.Id + " = " + spec.SellPrice);
                }

                if (spec.Price > 0)
                {
                    if (spec.SellPrice * FurnitureSellDivisor != spec.Price)
                    {
                        throw Invalid(
                            "가게의 가구의 파는 값이 산 값의 절반이 아니다: " + spec.Id + " = 파는 값 " + spec.SellPrice + ", 산 값 "
                            + spec.Price + " (절반 " + (spec.Price / FurnitureSellDivisor) + ")");
                    }

                    continue;
                }

                int ingredientValue = GetIngredientValue(spec.Id, recipes, items);
                int expected = ingredientValue / FurnitureSellDivisor;
                if (expected < 1)
                {
                    throw Invalid(
                        "만든 가구의 재료가 너무 싸다 (재료 값의 합의 절반이 0 이다): " + spec.Id + " = 파는 값 " + spec.SellPrice
                        + ", 재료의 합 " + ingredientValue);
                }

                if (spec.SellPrice != expected || spec.SellPrice > ingredientValue)
                {
                    throw Invalid(
                        "만든 가구의 파는 값이 재료 값의 합의 절반이 아니다: " + spec.Id + " = 파는 값 " + spec.SellPrice
                        + ", 재료의 합 " + ingredientValue + " (절반 " + expected + ")");
                }
            }
        }

        // 그 가구의 레시피의 재료를 그대로 출하했을 때의 값. 레시피나 재료를 찾지 못하면 멈춘다.
        private static int GetIngredientValue(
            string furnitureId, PlaceholderCooking.RecipeSpec[] recipes, PlaceholderFarming.ItemSpec[] items)
        {
            for (int i = 0; i < recipes.Length; i++)
            {
                if (recipes[i].ResultId != furnitureId)
                {
                    continue;
                }

                int value = 0;
                for (int line = 0; line < recipes[i].IngredientIds.Length; line++)
                {
                    PlaceholderFarming.ItemSpec ingredient = FindItem(items, recipes[i].IngredientIds[line]);
                    if (ingredient == null)
                    {
                        throw Invalid("레시피의 재료가 아이템 표에 없다: " + furnitureId + " ← " + recipes[i].IngredientIds[line]);
                    }

                    value += ingredient.SellPrice * recipes[i].Counts[line];
                }

                return value;
            }

            throw Invalid("만든 가구의 레시피가 없다: " + furnitureId);
        }

        // 그 아이템을 수확물로 내는 작물이 있는가. 다른 빌더의 같은 도우미는 private 이라 여기에 따로 둔다.
        private static bool IsCropProduce(string itemId)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            for (int i = 0; i < crops.Length; i++)
            {
                if (crops[i].ProduceId == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        private static PlaceholderRegions.RegionSpec FindHome(PlaceholderRegions.RegionSpec[] specs)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == PlaceholderRegions.HomeId)
                {
                    return specs[i];
                }
            }

            throw Invalid("집의 지도가 없다: " + PlaceholderRegions.HomeId);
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
                throw Invalid(index + "번째 가구에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("가구의 id 에 영어 글자와 숫자가 아닌 것이 있다: " + id);
                }
            }
        }

        private static string CellText(Vector2Int cell)
        {
            return "(" + cell.x + ", " + cell.y + ")";
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderDecor] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        // 옆에서 본 의자: 왼쪽의 높은 등받이, 분홍 방석, 다리 둘.
        private static Color32[] PaintChair()
        {
            string[] rows =
            {
                "................",
                "...oooo.........",
                "...owwo.........",
                "...owwo.........",
                "...owwo.........",
                "...owwo.........",
                "...owwo.........",
                "...owwoooooooo..",
                "...owccccccco...",
                "...owwwwwwwwo...",
                "...oooooooooo...",
                "...owo....owo...",
                "...owo....owo...",
                "...owo....owo...",
                "...ooo....ooo...",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + ChairId, rows, "owc",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(226, 186, 136, 255),
                    new Color32(255, 182, 193, 255),
                });
        }

        // 앞에서 본 탁자: 넓은 판과 앞다리 둘, 그 사이로 보이는 어두운 뒷다리 둘.
        private static Color32[] PaintTable()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                ".oooooooooooooo.",
                ".owwwwwwwwwwwwo.",
                ".owwwwwwwwwwwwo.",
                ".oooooooooooooo.",
                "..owo.dd.dd.owo.",
                "..owo.dd.dd.owo.",
                "..owo.dd.dd.owo.",
                "..owo.......owo.",
                "..owo.......owo.",
                "..owo.......owo.",
                "..ooo.......ooo.",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + TableId, rows, "owd",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(236, 204, 150, 255),
                    new Color32(176, 132, 90, 255),
                });
        }

        // 위에서 본 깔개: 칸을 꽉 채운 줄무늬 사각형. 바닥이 비치지 않게 투명한 픽셀이 없다.
        private static Color32[] PaintRug()
        {
            string[] rows =
            {
                "eeeeeeeeeeeeeeee",
                "errrrrrrrrrrrrre",
                "errrrrrrrrrrrrre",
                "ecccccccccccccce",
                "ecccccccccccccce",
                "errrrrrrrrrrrrre",
                "errrrrrrrrrrrrre",
                "ecccccccccccccce",
                "ecccccccccccccce",
                "errrrrrrrrrrrrre",
                "errrrrrrrrrrrrre",
                "ecccccccccccccce",
                "ecccccccccccccce",
                "errrrrrrrrrrrrre",
                "errrrrrrrrrrrrre",
                "eeeeeeeeeeeeeeee",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + RugId, rows, "erc",
                new[]
                {
                    new Color32(214, 120, 140, 255), new Color32(246, 164, 176, 255), new Color32(255, 240, 226, 255),
                });
        }

        // 붉은 흙빛 화분과 그 위로 퍼진 잎.
        private static Color32[] PaintPlantPot()
        {
            string[] rows =
            {
                "................",
                "......ll........",
                ".....llll.ll....",
                "....lllllllll...",
                "....llllllllll..",
                ".....llllllll...",
                "......llllll....",
                ".......ss.......",
                ".......ss.......",
                "...oooooooooo...",
                "...oppppppppo...",
                "....oppppppo....",
                "....oppppppo....",
                "....oppppppo....",
                "....oooooooo....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + PlantPotId, rows, "olsp",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(110, 190, 120, 255),
                    new Color32(86, 150, 90, 255), new Color32(230, 150, 120, 255),
                });
        }

        // 네 귀가 솟은 보라색 쿠션과 가운데의 단추.
        private static Color32[] PaintCatnipPillow()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "..oo........oo..",
                ".ovvoooooooovvo.",
                ".ovvvvvvvvvvvvo.",
                "..ovvvvvvvvvvo..",
                "..ovvvvbbvvvvo..",
                "..ovvvvbbvvvvo..",
                "..ovvvvvvvvvvo..",
                ".ovvvvvvvvvvvvo.",
                ".ovvoooooooovvo.",
                "..oo........oo..",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + CatnipPillowId, rows, "ovb",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(196, 160, 230, 255),
                    new Color32(240, 226, 250, 255),
                });
        }

        // 네모난 어항: 파란 물, 주황 물고기 둘, 물풀 한 줄기, 바닥의 모래.
        private static Color32[] PaintFishTank()
        {
            string[] rows =
            {
                "................",
                "................",
                ".oooooooooooooo.",
                ".o............o.",
                ".obbbbbbbbbbbbo.",
                ".obbbbbbbffbbbo.",
                ".obbbbbbffffbbo.",
                ".obbffbbbffbbbo.",
                ".obffffbbbbgbbo.",
                ".obbffbbbbbgbbo.",
                ".obbbbbbbbbgbbo.",
                ".obbbbbbbbbgbbo.",
                ".osssssssssssso.",
                ".oooooooooooooo.",
                "..oo........oo..",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + FishTankId, rows, "obfgs",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(150, 206, 240, 255),
                    new Color32(250, 170, 90, 255), new Color32(110, 190, 120, 255), new Color32(240, 224, 180, 255),
                });
        }

        // 호박등: 주황 호박에 불빛이 새는 눈 둘과 입, 위의 초록 꼭지.
        private static Color32[] PaintPumpkinLamp()
        {
            string[] rows =
            {
                "................",
                ".......gg.......",
                ".......gg.......",
                "....oooooooo....",
                "..oouuuuuuuuoo..",
                ".ouuuuuuuuuuuuo.",
                ".ouuyyuuuuyyuuo.",
                ".ouuyyuuuuyyuuo.",
                ".ouuuuuuuuuuuuo.",
                ".ouuuuuyyuuuuuo.",
                ".ouuyuuuuuuyuuo.",
                ".ouuuyyyyyyuuuo.",
                "..oouuuuuuuuoo..",
                "....oooooooo....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + PumpkinLampId, rows, "ouyg",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(246, 170, 90, 255),
                    new Color32(255, 240, 150, 255), new Color32(96, 174, 104, 255),
                });
        }

        // 솔방울 나무: 층층이 넓어지는 초록 나무에 갈색 솔방울이 달려 있고, 줄기 아래에 작은 화분이 있다.
        private static Color32[] PaintPineTree()
        {
            string[] rows =
            {
                ".......gg.......",
                "......gggg......",
                "......gcgg......",
                ".....gggggg.....",
                ".....ggggcg.....",
                "....gggggggg....",
                "....gcgggggg....",
                "...gggggggggg...",
                "...ggggcggcgg...",
                "..gggggggggggg..",
                ".......tt.......",
                ".......tt.......",
                ".....oooooo.....",
                ".....oppppo.....",
                ".....oooooo.....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Furniture_" + PineTreeId, rows, "gctop",
                new[]
                {
                    new Color32(104, 170, 130, 255), new Color32(170, 120, 80, 255), new Color32(140, 100, 70, 255),
                    PlaceholderFarming.CreateOutlineColor(), new Color32(230, 150, 120, 255),
                });
        }

        // 기념 가구: 갈색 받침(아래 다섯 줄) 위에 분류의 문양(8 × 8)이 놓인다. 문양의 a 는 분류의 색, w 는 밝은 색, o 는 테두리다.
        // 문양의 줄 수나 길이가 틀리면 PaintRows 가 멈춘다.
        private static Color32[] PaintTrophy(string[] emblemRows, Color32 accent)
        {
            var rows = new List<string>();
            for (int i = 0; i < EmblemTopRowCount; i++)
            {
                rows.Add(EmblemTopRow);
            }

            for (int i = 0; i < emblemRows.Length; i++)
            {
                if (emblemRows[i].Length != EmblemSize)
                {
                    throw Invalid("기념 가구의 문양의 " + i + "번째 줄이 " + EmblemSize + " 칸이 아니다");
                }

                rows.Add(EmblemSideMargin + emblemRows[i] + EmblemSideMargin);
            }

            rows.Add("....oooooooo....");
            rows.Add("....oppppppo....");
            rows.Add("..oooooooooooo..");
            rows.Add("..oddddddddddo..");
            rows.Add("..oooooooooooo..");

            return PlaceholderFarming.PaintRows(
                "Furniture_Trophy", rows.ToArray(), "oawpd",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), accent, new Color32(255, 250, 240, 255),
                    new Color32(206, 164, 116, 255), new Color32(170, 120, 80, 255),
                });
        }

        // 작물: 잎맥이 있는 잎 하나.
        private static string[] CreateLeafEmblem()
        {
            return new[]
            {
                ".....aa.",
                "...aaaa.",
                "..aawaa.",
                ".aawaaa.",
                ".awaaaa.",
                ".aaaaa..",
                ".aaa....",
                "o.......",
            };
        }

        // 물고기: 왼쪽을 보는 물고기와 갈라진 꼬리.
        private static string[] CreateFishEmblem()
        {
            return new[]
            {
                "........",
                "..aaa..a",
                ".aaaaaaa",
                "awaaaaa.",
                "aaaaaaaa",
                ".aaaaa.a",
                "..aaa...",
                "........",
            };
        }

        // 채집: 점이 박힌 갓과 밝은 대의 버섯.
        private static string[] CreateMushroomEmblem()
        {
            return new[]
            {
                "..aaaa..",
                ".aawaaa.",
                "aaaaawaa",
                "aawaaaaa",
                "aaaaaaaa",
                "..wwww..",
                "..wwww..",
                "..wwww..",
            };
        }

        // 축산: 위가 좁은 달걀.
        private static string[] CreateEggEmblem()
        {
            return new[]
            {
                "...oo...",
                "..oaao..",
                ".oawaao.",
                ".oaaaao.",
                "oaaaaaao",
                "oaaaaaao",
                ".oaaaao.",
                "..oooo..",
            };
        }

        // 요리: 김이 오르는 그릇.
        private static string[] CreateBowlEmblem()
        {
            return new[]
            {
                "..w..w..",
                "...w..w.",
                "..w..w..",
                "oooooooo",
                "aaaaaaaa",
                ".aaaaaa.",
                ".aaaaaa.",
                "..aaaa..",
            };
        }

        // 가구: 옆에서 본 작은 의자.
        private static string[] CreateChairEmblem()
        {
            return new[]
            {
                ".aa.....",
                ".aa.....",
                ".aa.....",
                ".aa.....",
                ".aaaaaa.",
                ".aaaaaa.",
                ".a....a.",
                ".a....a.",
            };
        }

        // 애완동물: 발가락 넷과 발바닥의 발자국.
        private static string[] CreatePawEmblem()
        {
            return new[]
            {
                "..a..a..",
                ".aa..aa.",
                ".aa..aa.",
                "a......a",
                "a.aaaa.a",
                "..aaaa..",
                ".aaaaaa.",
                ".aaaaaa.",
            };
        }

        // 주민: 하트.
        private static string[] CreateHeartEmblem()
        {
            return new[]
            {
                ".aa..aa.",
                "aaaaaaaa",
                "awaaaaaa",
                "aaaaaaaa",
                ".aaaaaa.",
                "..aaaa..",
                "...aa...",
                "........",
            };
        }

        // 튤립 꽃병: 흰 꽃병에 분홍 튤립 두 송이가 꽂혀 있다.
        private static Color32[] PaintTulipVase()
        {
            string[] rows =
            {
                "................",
                "....oo....oo....",
                "...oaao..oaao...",
                "...oaaaooaaao...",
                "...oaaaaaaaao...",
                "....oaaooaao....",
                ".....oo..oo.....",
                "......og.go.....",
                "......ogggo.....",
                ".....oooooo.....",
                "....owwwwwwo....",
                "....owwppwwo....",
                "....owwppwwo....",
                "....owwwwwwo....",
                ".....oooooo.....",
                "................",
            };

            return PaintFestival(TulipVaseId, rows, new Color32(255, 150, 170, 255));
        }

        // 꽃 아치: 꽃이 박힌 초록 덩굴이 두 기둥 위로 둥글게 이어진다.
        private static Color32[] PaintFlowerArch()
        {
            string[] rows =
            {
                "....oooooooo....",
                "..ooaggagggaoo..",
                ".oggagggaggggao.",
                ".oagoooooooogao.",
                "ogaoo......oogao",
                "oggo........oggo",
                "oaggo......oggao",
                "oggo........oago",
                "oago........oggo",
                "oggo........oggo",
                "oaggo......ogago",
                "oggo........oggo",
                "oggo........oago",
                "oppo........oppo",
                "oddo........oddo",
                "oooo........oooo",
            };

            return PaintFestival(FlowerArchId, rows, new Color32(255, 150, 170, 255));
        }

        // 조개 풍경: 나무 막대에 조개 넷이 줄에 매달려 있다.
        private static Color32[] PaintShellChime()
        {
            string[] rows =
            {
                "....oooooooo....",
                "....oppppppo....",
                "....oooooooo....",
                ".....o..o..o....",
                ".....o..o..o....",
                "....owo.o.owo...",
                "...owawoo.oawo..",
                "...owwwooo.owo..",
                "....ooo.owo.o...",
                ".......owawo....",
                ".......owwwo....",
                "........ooo.....",
                "................",
                "................",
                "................",
                "................",
            };

            return PaintFestival(ShellChimeId, rows, new Color32(150, 206, 240, 255));
        }

        // 물고기 깃발: 장대에 물고기 모양의 깃발 둘이 위아래로 걸려 있다.
        private static Color32[] PaintFishFlag()
        {
            string[] rows =
            {
                ".oo.............",
                ".odo.ooooooo....",
                ".odooaaaaaaaoo..",
                ".odoawoaaaaaaoo.",
                ".odoaaaaawaaao..",
                ".odo.ooooooooo..",
                ".odo.ooooooo....",
                ".odoowwwwwwwoo..",
                ".odoowowwwwwwoo.",
                ".odoowwwwawwwo..",
                ".odo.ooooooooo..",
                ".odo............",
                ".odo............",
                ".odo............",
                "oodoo...........",
                "oooooo..........",
            };

            return PaintFestival(FishFlagId, rows, new Color32(150, 206, 240, 255));
        }

        // 도토리 바구니: 엮은 바구니에 도토리 둘이 담겨 있다.
        private static Color32[] PaintAcornBasket()
        {
            string[] rows =
            {
                "................",
                "................",
                ".....oo..oo.....",
                "....oddooddo....",
                "...oddddodddo...",
                "...oaaaooaaao...",
                "...oaaaaoaaao...",
                "..oooooooooooo..",
                "..oppppppppppo..",
                "..opdpdpdpdpdo..",
                "..odpdpdpdpdpo..",
                "..opdpdpdpdpdo..",
                "..odpdpdpdpdpo..",
                "...oppppppppo...",
                "....oooooooo....",
                "................",
            };

            return PaintFestival(AcornBasketId, rows, new Color32(226, 186, 136, 255));
        }

        // 단풍 등: 단풍잎 모양의 갓 아래에 가는 기둥과 받침이 있다.
        private static Color32[] PaintLeafLamp()
        {
            string[] rows =
            {
                ".......oo.......",
                "......oaao......",
                ".....oaaaao.....",
                "....oaawwaao....",
                "...oaawwwwaao...",
                "...oaawwwwaao...",
                "....oaawwaao....",
                ".....oaaaao.....",
                "......oooo......",
                ".......dd.......",
                ".......dd.......",
                ".......dd.......",
                ".......dd.......",
                ".....oddddo.....",
                "....oddddddo....",
                "....oooooooo....",
            };

            return PaintFestival(LeafLampId, rows, new Color32(246, 170, 90, 255));
        }

        // 얼음 등: 얼음 덮개 안에 불빛이 있고 아래에 얼음 받침이 있다.
        private static Color32[] PaintIceLantern()
        {
            string[] rows =
            {
                "................",
                "......oooo......",
                ".....oaaaao.....",
                "....oooooooo....",
                "....oawwwwao....",
                "....oawppwao....",
                "....oawppwao....",
                "....oawppwao....",
                "....oawwwwao....",
                "....oooooooo....",
                ".....oaaaao.....",
                "....oaaaaaao....",
                "....oooooooo....",
                "................",
                "................",
                "................",
            };

            return PaintFestival(IceLanternId, rows, new Color32(150, 206, 240, 255));
        }

        // 눈고양이: 눈으로 빚은 고양이. 귀 둘과 목도리가 있다 (로스터의 고양이가 아니라 장식이다).
        private static Color32[] PaintSnowCat()
        {
            string[] rows =
            {
                "................",
                "....oo....oo....",
                "...owwo..owwo...",
                "...owwwoowwwo...",
                "...owwwwwwwwo...",
                "...owowwwwowo...",
                "...owwwwaawwo...",
                "....owwwwwwo....",
                "...oaaaaaaaao...",
                "..owwwwwwwwwwo..",
                "..owwwwowwwwwo..",
                "..owwwwwwwwwwo..",
                "..owwwwowwwwwo..",
                "..owwwwwwwwwwo..",
                "...oooooooooo...",
                "................",
            };

            return PaintFestival(SnowCatId, rows, new Color32(226, 120, 110, 255));
        }

        // 축제 가구의 공통 색: o 테두리, w 밝은 색, p 밝은 나무, d 짙은 나무, g 잎. a 는 가구마다 다르다.
        private static Color32[] PaintFestival(string itemId, string[] rows, Color32 accent)
        {
            return PlaceholderFarming.PaintRows(
                "Furniture_" + itemId, rows, "owpdga",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(255, 250, 240, 255),
                    new Color32(206, 164, 116, 255), new Color32(170, 120, 80, 255), new Color32(110, 190, 120, 255),
                    accent,
                });
        }

        // 집 확장의 그림: 지붕이 있는 집과 오른쪽을 가리키는 화살표 (넓어진다).
        private static Color32[] PaintExpansionIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "....rr..........",
                "...rrrr.........",
                "..rrrrrr....a...",
                ".rrrrrrrr...aa..",
                "rrrrrrrrrraaaaa.",
                ".owwwwwwo.aaaaaa",
                ".owwwwwwo.aaaaa.",
                ".owwddwwo...aa..",
                ".owwddwwo...a...",
                ".owwddwwo.......",
                ".oooooooo.......",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_HomeExpansion", rows, "rowda",
                new[]
                {
                    new Color32(240, 150, 150, 255), PlaceholderFarming.CreateOutlineColor(),
                    new Color32(255, 244, 226, 255), new Color32(176, 124, 84, 255), new Color32(120, 200, 140, 255),
                });
        }

        /// <summary>가구의 표의 한 줄.</summary>
        internal readonly struct FurnitureSpec
        {
            internal FurnitureSpec(
                string id, bool isWalkable, int price, int sellPrice, bool isTrophy = false, bool isFestival = false)
            {
                Id = id;
                IsWalkable = isWalkable;
                Price = price;
                SellPrice = sellPrice;
                IsTrophy = isTrophy;
                IsFestival = isFestival;
            }

            internal string Id { get; }

            /// <summary>밟을 수 있으면 길을 막지 않는다.</summary>
            internal bool IsWalkable { get; }

            /// <summary>가구 진열대에서 사는 값. 0 이면 팔지 않고 작업대에서 만든다.</summary>
            internal int Price { get; }

            /// <summary>출하해서 파는 값 (아이템의 파는 값).</summary>
            internal int SellPrice { get; }

            /// <summary>도감의 기념 가구면 true. 가게의 값도 레시피도 파는 값도 없다.</summary>
            internal bool IsTrophy { get; }

            /// <summary>축제 가구면 true. 가게의 값도 레시피도 파는 값도 없다 (축제의 가게에서 표로만 얻는다).</summary>
            internal bool IsFestival { get; }

            /// <summary>사지도 만들지도 팔지도 못하고 받기만 하는 가구 (기념 가구나 축제 가구).</summary>
            internal bool IsReward => IsTrophy || IsFestival;
        }
    }
}
