using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 공방의 표와 그 검증, 임시 그림 (M11b). 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 가공품(치즈, 절임 달걀, 숙성 치즈)의 표와 아이콘 셋, 설비(치즈 통, 절임 항아리, 숙성 선반)의 표와
    /// 그 에셋(SO_Station_*, SO_AtelierSettings_Main)이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// 공방을 짓고 넓히는 값은 PlaceholderExpansion 에, 설비가 놓이는 칸은 월드에 놓는 단계에 있다.
    /// </summary>
    internal static class PlaceholderAtelier
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_AtelierSettings_Main.asset";

        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";

        // 가공품을 출하해서 파는 값 (설계 §2.4). 재료 값(우유 80, 달걀 30, 치즈 150)의 두 배쯤이다. 수치 단계에서 다시 맞춘다.
        private const int CheeseSellPrice = 150;
        private const int PickledEggSellPrice = 70;
        private const int AgedCheeseSellPrice = 300;

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string MilkId = "Milk";
        private const string EggId = "Egg";

        // 걸리는 밤의 수 (설계 §2.4).
        private const int CheeseVatNights = 1;
        private const int PickleJarNights = 1;
        private const int AgingShelfNights = 2;

        // 공방의 1 단계와 2 단계의 칸의 수 (설계 §2.4). 숙성 선반은 2 단계에 온다.
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;
        private const int NotThereYet = 0;

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string StationAssetPrefix = "/SO_Station_";
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 가공품의 표: id, 출하해서 파는 값. 이 순서로 카탈로그의 끝 (가구의 뒤) 에 붙는다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static GoodSpec[] CreateGoods()
        {
            return new[]
            {
                new GoodSpec(CheeseId, CheeseSellPrice),
                new GoodSpec(PickledEggId, PickledEggSellPrice),
                new GoodSpec(AgedCheeseId, AgedCheeseSellPrice),
            };
        }

        /// <summary>
        /// 설비의 표: id, 넣는 재료, 나오는 가공품, 밤의 수, 공방의 단계마다의 칸의 수, 일꾼이 넣어 주는가. 줄의 순서가 설비의 번호다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다. 숙성 선반은 손으로만 넣는다 (치즈를 바로 팔지 묵힐지는 플레이어가 고른다).
        /// </summary>
        internal static StationSpec[] CreateStations()
        {
            return new[]
            {
                new StationSpec(CheeseVatId, MilkId, CheeseId, CheeseVatNights, new[] { FirstLevelSlots, SecondLevelSlots }, true),
                new StationSpec(PickleJarId, EggId, PickledEggId, PickleJarNights, new[] { FirstLevelSlots, SecondLevelSlots }, true),
                new StationSpec(AgingShelfId, CheeseId, AgedCheeseId, AgingShelfNights, new[] { NotThereYet, SecondLevelSlots }, false),
            };
        }

        /// <summary>설비의 표의 단계의 수 (칸의 수가 적힌 가장 긴 줄). 공방을 짓고 넓히는 값의 수와 같아야 한다.</summary>
        internal static int FindMaxLevel()
        {
            StationSpec[] stations = CreateStations();
            int max = 0;
            for (int i = 0; i < stations.Length; i++)
            {
                max = Mathf.Max(max, stations[i].SlotCounts.Length);
            }

            return max;
        }

        /// <summary>그 아이템이 공방의 가공품이면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsGood(string itemId)
        {
            return FindGood(CreateGoods(), itemId) != null;
        }

        /// <summary>그 가공품의 아이콘. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintIcon(string itemId)
        {
            switch (itemId)
            {
                case CheeseId:
                    return PaintCheeseIcon();
                case PickledEggId:
                    return PaintPickledEggIcon();
                case AgedCheeseId:
                    return PaintAgedCheeseIcon();
                default:
                    throw Invalid("공방의 가공품이 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }
        }

        /// <summary>그 설비의 에셋 경로.</summary>
        internal static string GetStationAssetPath(string stationId)
        {
            return PlaceholderWorldBuilder.DataFolder + StationAssetPrefix + stationId + AssetExtension;
        }

        /// <summary>표가 서로, 그리고 농사·낚시·축사·요리의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate()
        {
            GoodSpec[] goods = CreateGoods();
            ValidateGoods(goods);
            ValidateStations(CreateStations(), goods);
            ValidateArt(goods);
        }

        /// <summary>
        /// 설비(SO_Station_*)와 공방의 표(SO_AtelierSettings_Main)의 에셋을 표의 값으로 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.
        /// </summary>
        internal static void BuildDataAssets()
        {
            StationSpec[] stations = CreateStations();
            var definitions = new List<Object>();
            for (int i = 0; i < stations.Length; i++)
            {
                StationSpec spec = stations[i];
                var station = LoadOrCreateAsset<StationDefinition>(GetStationAssetPath(spec.Id));
                SetString(station, "_id", spec.Id);
                SetObject(station, "_ingredient", LoadItem(spec.IngredientId));
                SetObject(station, "_product", LoadItem(spec.ProductId));
                SetInt(station, "_nights", spec.Nights);
                SetIntArray(station, "_slotCounts", spec.SlotCounts);
                SetBool(station, "_workerLoads", spec.WorkerLoads);
                definitions.Add(station);
            }

            var settings = LoadOrCreateAsset<AtelierSettings>(SettingsAssetPath);
            SetObjectArray(settings, "_stations", definitions);
        }

        // ------------------------------------------------------------------ 검증

        private static void ValidateGoods(GoodSpec[] goods)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            var ids = new HashSet<string>();
            for (int i = 0; i < goods.Length; i++)
            {
                GoodSpec good = goods[i];
                RequireAsciiId(good.Id, i);
                if (!ids.Add(good.Id))
                {
                    throw Invalid("가공품 id 가 겹친다: " + good.Id);
                }

                if (good.SellPrice < 1)
                {
                    throw Invalid("가공품의 파는 값이 1 보다 작다: " + good.Id + " = " + good.SellPrice);
                }

                // 아이콘을 그리는 갈래가 하나여야 한다: 작물의 색 표도, 물고기·채집물, 축사, 요리의 표도 아닌 여기의 그림이다.
                for (int cropIndex = 0; cropIndex < crops.Length; cropIndex++)
                {
                    if (crops[cropIndex].ProduceId == good.Id)
                    {
                        throw Invalid("가공품이 작물의 수확물이기도 하다: " + good.Id + " ← " + crops[cropIndex].Id);
                    }
                }

                if (PlaceholderWilds.IsWild(good.Id) || PlaceholderRanch.IsProduct(good.Id) || PlaceholderCooking.IsDish(good.Id))
                {
                    throw Invalid("가공품이 다른 표의 아이템이기도 하다: " + good.Id);
                }
            }
        }

        /// <summary>설비의 표가 가공품의 표와 아이템 표에 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다 (테스트가 틀린 표로도 부른다).</summary>
        internal static void ValidateStations(StationSpec[] stations, GoodSpec[] goods)
        {
            if (stations.Length == 0)
            {
                throw Invalid("설비의 표가 비어 있다");
            }

            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            int levels = FindMaxLevel();
            var ids = new HashSet<string>();
            var products = new HashSet<string>();
            for (int i = 0; i < stations.Length; i++)
            {
                StationSpec station = stations[i];
                RequireAsciiId(station.Id, i);
                if (!ids.Add(station.Id))
                {
                    throw Invalid("설비 id 가 겹친다: " + station.Id);
                }

                // 재료는 얻을 수 있는 수확물 종류의 아이템이어야 한다. 가구나 씨앗을 넣는 설비는 없다.
                PlaceholderFarming.ItemSpec ingredient = FindItem(items, station.IngredientId);
                if (ingredient == null || ingredient.Kind != ItemKind.Produce)
                {
                    throw Invalid("설비의 재료가 아이템 표의 수확물이 아니다: " + station.Id + " ← " + station.IngredientId);
                }

                GoodSpec product = FindGood(goods, station.ProductId);
                if (product == null)
                {
                    throw Invalid("설비가 만드는 것이 가공품의 표에 없다: " + station.Id + " → " + station.ProductId);
                }

                // 가공품 하나를 두 설비가 만들면 저장된 칸의 아이템으로 설비를 가릴 수 없고, 도감의 얻는 길도 둘이 된다.
                if (!products.Add(station.ProductId))
                {
                    throw Invalid("가공품 하나를 두 설비가 만든다: " + station.ProductId);
                }

                if (station.IngredientId == station.ProductId)
                {
                    throw Invalid("설비의 재료와 결과가 같다: " + station.Id);
                }

                // 가공은 손해가 아니어야 한다: 밤을 기다린 것이 재료를 바로 판 것보다 싸면 넣을 까닭이 없다.
                if (product.SellPrice <= ingredient.SellPrice)
                {
                    throw Invalid(
                        "가공품이 재료보다 비싸지 않다: " + station.ProductId + " " + product.SellPrice + " <= "
                        + station.IngredientId + " " + ingredient.SellPrice);
                }

                if (station.Nights < 1)
                {
                    throw Invalid("설비의 밤의 수가 1 보다 작다: " + station.Id + " = " + station.Nights);
                }

                ValidateSlotCounts(station, levels);
            }

            // 가공품마다 만드는 설비가 있어야 한다 (얻을 길이 없는 아이템은 도감의 칸을 채울 수 없다).
            for (int i = 0; i < goods.Length; i++)
            {
                if (!products.Contains(goods[i].Id))
                {
                    throw Invalid("가공품을 만드는 설비가 없다: " + goods[i].Id);
                }
            }
        }

        // 칸의 수는 단계마다 적고, 넓혀서 줄지 않고, 끝 단계에는 칸이 있다.
        private static void ValidateSlotCounts(StationSpec station, int levels)
        {
            if (station.SlotCounts.Length != levels)
            {
                throw Invalid("설비의 칸의 수가 모든 단계에 적혀 있지 않다: " + station.Id + " = " + station.SlotCounts.Length + " != " + levels);
            }

            for (int level = 0; level < levels; level++)
            {
                if (station.SlotCounts[level] < 0)
                {
                    throw Invalid("설비의 칸의 수가 음수다: " + station.Id);
                }

                if (level > 0 && station.SlotCounts[level] < station.SlotCounts[level - 1])
                {
                    throw Invalid("공방을 넓혔는데 설비의 칸이 준다: " + station.Id);
                }
            }

            if (station.SlotCounts[levels - 1] < 1)
            {
                throw Invalid("끝 단계에도 칸이 없는 설비다: " + station.Id);
            }
        }

        // 가공품의 아이콘 셋이 서로, 그리고 재료인 축사의 산출물의 아이콘과 달라야 한다.
        private static void ValidateArt(GoodSpec[] goods)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < goods.Length; i++)
            {
                names.Add("Icon_" + goods[i].Id);
                paintings.Add(PaintIcon(goods[i].Id));
            }

            PlaceholderRanch.ProductSpec[] products = PlaceholderRanch.CreateProducts();
            for (int i = 0; i < products.Length; i++)
            {
                names.Add("Icon_" + products[i].Id);
                paintings.Add(PlaceholderRanch.PaintIcon(products[i].Id));
            }

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("임시 그림 둘이 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 줄에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("id 에 영어 글자와 숫자가 아닌 글자가 있다: " + id);
                }
            }
        }

        private static GoodSpec FindGood(GoodSpec[] goods, string itemId)
        {
            for (int i = 0; i < goods.Length; i++)
            {
                if (goods[i].Id == itemId)
                {
                    return goods[i];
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

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderAtelier] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        // 노란 치즈 조각. 구멍 둘.
        private static Color32[] PaintCheeseIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "..........ooo...",
                "........ooyyo...",
                "......ooyyyyo...",
                "....ooyyyyyyo...",
                "..ooyyyyyyyyo...",
                "..oooooooooooo..",
                "..oyyyyyyyhhyo..",
                "..oyhhyyyyhhyo..",
                "..oyhhyyyyyyyo..",
                "..oyyyyyyyyyyo..",
                "..oooooooooooo..",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + CheeseId, rows, "oyh",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(250, 208, 96, 255),
                    new Color32(226, 168, 60, 255),
                });
        }

        // 유리병 속의 달걀 둘과 연두색 절임 물, 갈색 뚜껑.
        private static Color32[] PaintPickledEggIcon()
        {
            string[] rows =
            {
                "................",
                ".....oooooo.....",
                ".....occcco.....",
                ".....oooooo.....",
                "....ojjjjjjo....",
                "...ojjjjjjjjo...",
                "...ojjeejjjjo...",
                "...ojeeeejjjo...",
                "...ojeeeejjjo...",
                "...ojjeejeejo...",
                "...ojjjjeeeeo...",
                "...ojjjjeeeeo...",
                "...ojjjjjeejo...",
                "....ojjjjjjo....",
                ".....oooooo.....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + PickledEggId, rows, "ocje",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(170, 120, 80, 255),
                    new Color32(196, 226, 170, 255), new Color32(252, 244, 222, 255),
                });
        }

        // 둥근 숙성 치즈 한 덩이. 주황 껍질과 잘라 낸 조각의 노란 속.
        private static Color32[] PaintAgedCheeseIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "....oooooooo....",
                "..oorrrrrrrroo..",
                ".orrrrrrrrrrrro.",
                ".orrrrrrrrrrrro.",
                ".oorrrrrrrrrroo.",
                ".orooooooooyyyo.",
                ".orrrrrrrroyyyo.",
                ".orrrrrrrroyyyo.",
                ".orrrrrrrroyyyo.",
                "..oorrrrrroyoo..",
                "....oooooooo....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + AgedCheeseId, rows, "ory",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(222, 140, 64, 255),
                    new Color32(252, 224, 130, 255),
                });
        }

        /// <summary>가공품의 표의 한 줄.</summary>
        internal sealed class GoodSpec
        {
            public GoodSpec(string id, int sellPrice)
            {
                Id = id;
                SellPrice = sellPrice;
            }

            public string Id { get; }
            public int SellPrice { get; }
        }

        /// <summary>설비의 표의 한 줄. SlotCounts 의 i 번째가 공방의 i + 1 단계의 칸의 수다.</summary>
        internal sealed class StationSpec
        {
            public StationSpec(string id, string ingredientId, string productId, int nights, int[] slotCounts, bool workerLoads)
            {
                Id = id;
                IngredientId = ingredientId;
                ProductId = productId;
                Nights = nights;
                SlotCounts = slotCounts;
                WorkerLoads = workerLoads;
            }

            public string Id { get; }
            public string IngredientId { get; }
            public string ProductId { get; }
            public int Nights { get; }
            public int[] SlotCounts { get; }
            public bool WorkerLoads { get; }
        }
    }
}
