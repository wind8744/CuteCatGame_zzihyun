using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방의 데이터를 에셋에서 확인한다 (M11b S10): 설비 셋의 재료·가공품·밤의 수·단계마다의 칸의 수, 가공품 셋의 아이템,
    /// 공방을 짓고 넓히는 값과 그 수가 설비의 표의 단계의 수와 같은가. 빌더의 검증이 틀린 표를 막는지도 본다.
    /// 월드의 자리 (S11): 오두막과 설비와 표지판의 칸, 단계마다의 그림, 집들이 선물의 설비, 그리고 자리의 검증이 틀린 자리를 막는가.
    /// </summary>
    public sealed class AtelierAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_AtelierSettings_Main.asset";
        private const string ExpansionAssetPath = DataFolder + "/SO_ExpansionSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string MilkId = "Milk";
        private const string EggId = "Egg";
        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";

        private const int StationCount = 3;
        private const int GoodsCount = 3;

        // 카탈로그에서 가공품 뒤에 붙는 것: 가공품을 쓰는 요리 둘 (S14).
        private const int ChainDishCount = 2;

        // 그 요리 둘의 뒤에 놓인 것: 선물로만 받는 집들이 깔개 (M10h).
        private const int TrailingGiftCount = 1;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;

        // 공방을 짓는 값과 2 단계로 넓히는 값 (설계 §2.4).
        private const int BuildPrice = 4000;
        private const int SecondLevelPrice = 12000;

        // 넓히기의 줄의 번호. 씬에 저장되므로 바꾸지 않는다.
        private const int FarmKindValue = 0;
        private const int RanchKindValue = 1;
        private const int AtelierKindValue = 2;

        private const int GoodMaxStack = 99;

        // 월드의 자리 (S11): 공방은 목장의 길 아래 풀밭이다. 설비의 줄은 y 5 이고 표지판은 그 줄의 맨 왼쪽이다.
        private const string RanchRegionId = "Ranch";
        private const int HutBlockedCellCount = 9;
        private const float StationDrop = 0.25f;
        private const float PixelsPerUnit = 100f;
        private const string SpriteFolder = "Assets/_Project/Art/Painted/Village";

        private static readonly Vector2Int s_hutCell = new Vector2Int(6, 4);
        private static readonly Vector2Int s_signCell = new Vector2Int(9, 5);
        private static readonly Vector2Int s_vatCell = new Vector2Int(12, 5);
        private static readonly Vector2Int s_jarCell = new Vector2Int(14, 5);

        // 설계 §2.4 의 표: 설비, 재료, 가공품, 밤의 수, 1 단계와 2 단계의 칸의 수, 일꾼이 넣는가.
        [TestCase(0, CheeseVatId, MilkId, CheeseId, 1, 2, 4, true)]
        [TestCase(1, PickleJarId, EggId, PickledEggId, 1, 2, 4, true)]
        [TestCase(2, AgingShelfId, CheeseId, AgedCheeseId, 2, 0, 4, false)]
        public void Settings_Station_MatchesDesignTable(
            int index, string id, string ingredientId, string productId, int nights, int firstSlots, int secondSlots, bool workerLoads)
        {
            AtelierSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(StationCount, settings.StationCount);
            StationDefinition station = settings.GetStation(index);
            Assert.IsTrue(station != null, "설비의 자리가 비어 있다: " + id);
            Assert.AreEqual(id, station.Id);
            Assert.AreEqual(nights, station.Nights, id + " 의 밤의 수");
            Assert.AreEqual(workerLoads, station.WorkerLoads, id + " 를 일꾼이 넣는가");

            // 재료와 가공품은 카탈로그의 그 에셋이다.
            Assert.IsTrue(catalog.TryGetItem(ingredientId, out ItemDefinition ingredient), "카탈로그에 없다: " + ingredientId);
            Assert.IsTrue(catalog.TryGetItem(productId, out ItemDefinition product), "카탈로그에 없다: " + productId);
            Assert.AreSame(ingredient, station.Ingredient, id + " 의 재료");
            Assert.AreSame(product, station.Product, id + " 의 가공품");

            // 가공은 손해가 아니다: 밤을 기다린 것이 재료를 바로 판 것보다 비싸다.
            Assert.Greater(product.SellPrice, ingredient.SellPrice, id + " 의 가공품이 재료보다 비싸지 않다");

            Assert.AreEqual(0, station.GetSlotCount(BaseLevel), id + ": 공방이 없는데 칸이 있다");
            Assert.AreEqual(firstSlots, station.GetSlotCount(FirstLevel), id + " 의 1 단계의 칸");
            Assert.AreEqual(secondSlots, station.GetSlotCount(SecondLevel), id + " 의 2 단계의 칸");
            Assert.AreEqual(secondSlots, station.GetSlotCount(SecondLevel + 1), id + ": 적힌 단계를 넘으면 마지막으로 적힌 수다");
        }

        [Test]
        public void Settings_GetStation_OutOfRange_Throws()
        {
            AtelierSettings settings = LoadSettings();

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetStation(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetStation(StationCount));
        }

        [Test]
        public void ExpansionSettings_AtelierPrices_MatchDesignAndStationLevels()
        {
            var expansion = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(ExpansionAssetPath);
            Assert.IsTrue(expansion != null, "에셋이 없다: " + ExpansionAssetPath);
            AtelierSettings settings = LoadSettings();

            // 값의 수가 공방의 끝 단계다. 설비마다 그만큼의 단계에 칸의 수가 적혀 있어야 값을 치른 만큼 칸이 열린다.
            Assert.AreEqual(SecondLevel, expansion.AtelierLevelCount);
            for (int i = 0; i < settings.StationCount; i++)
            {
                StationDefinition station = settings.GetStation(i);
                Assert.AreEqual(expansion.AtelierLevelCount, station.SlotLevelCount, station.Id + " 의 칸의 수가 적힌 단계의 수");
                Assert.Greater(station.GetSlotCount(expansion.AtelierLevelCount), 0, station.Id + " 는 끝 단계에도 칸이 없다");
            }

            Assert.AreEqual(BuildPrice, expansion.GetAtelierPrice(FirstLevel));
            Assert.AreEqual(SecondLevelPrice, expansion.GetAtelierPrice(SecondLevel));
            Assert.Throws<ArgumentOutOfRangeException>(() => expansion.GetAtelierPrice(BaseLevel), "없는 공방의 단계에는 값이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(() => expansion.GetAtelierPrice(SecondLevel + 1));
        }

        [Test]
        public void ExpansionKind_Values_AreStableAndAtelierIsAppended()
        {
            Assert.AreEqual(FarmKindValue, (int)ExpansionKind.Farm);
            Assert.AreEqual(RanchKindValue, (int)ExpansionKind.Ranch);
            Assert.AreEqual(AtelierKindValue, (int)ExpansionKind.Atelier);
        }

        // 가공품 셋은 카탈로그의 가구 뒤에 이 순서로 붙는다 (앞의 번호가 밀리지 않는다). 수확물과 같은 종류라 출하와 선물의 코드가 그대로다.
        [TestCase(0, CheeseId, 150)]
        [TestCase(1, PickledEggId, 70)]
        [TestCase(2, AgedCheeseId, 300)]
        public void Catalog_Goods_AreTheThreeProduceItemsBeforeChainDishes(int order, string id, int sellPrice)
        {
            ItemCatalog catalog = LoadCatalog();

            ItemDefinition item = catalog.GetItem(catalog.ItemCount - TrailingGiftCount - ChainDishCount - GoodsCount + order);
            Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + id);
            Assert.AreEqual(id, item.Id, "카탈로그의 순서");
            Assert.AreEqual(ItemKind.Produce, item.Kind, id + " 의 종류");
            Assert.AreEqual(GoodMaxStack, item.MaxStack, id + " 의 최대 묶음");
            Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");
            Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
            Assert.AreEqual(sellPrice, item.SellPrice, id + " 의 파는 값");
            Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
            Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
        }

        [Test]
        public void Settings_Layout_PutsTheAtelierOnTheRanchMeadow()
        {
            AtelierSettings settings = LoadSettings();
            var expansion = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(ExpansionAssetPath);

            Assert.AreEqual(RanchRegionId, settings.RegionId);
            Assert.AreEqual(s_signCell, expansion.AtelierSignCell, "표지판의 칸");
            Assert.AreEqual(s_vatCell, settings.GetStationCell(0), "치즈 통의 칸");
            Assert.AreEqual(s_jarCell, settings.GetStationCell(1), "절임 항아리의 칸");

            // 끝 단계에서 표지판이 물러난 자리에 숙성 선반이 선다.
            Assert.AreEqual(s_signCell, settings.GetStationCell(2), "숙성 선반의 칸");
            Assert.AreEqual(StationDrop, settings.StationDrop, 0.0001f);

            Assert.AreEqual(s_hutCell, settings.HutCell);
            Assert.AreEqual(HutBlockedCellCount, settings.HutBlockedCellCount);
            var blocked = new HashSet<Vector2Int>();
            for (int i = 0; i < settings.HutBlockedCellCount; i++)
            {
                Vector2Int cell = settings.GetHutBlockedCell(i);
                Assert.IsTrue(blocked.Add(cell), "오두막이 막는 칸이 두 번 적혔다: " + cell);
                Assert.LessOrEqual(Mathf.Abs(cell.x - s_hutCell.x), 1, "오두막이 막는 칸이 발에서 멀다: " + cell);
                Assert.That(cell.y - s_hutCell.y, Is.InRange(0, 2), "오두막이 막는 칸이 발의 줄 아래거나 너무 높다: " + cell);
            }

            Assert.IsTrue(blocked.Contains(s_hutCell), "오두막의 발의 칸이 막히지 않는다");

            // 집들이 선물은 치즈 통에서 익는다 (지은 단계에 칸이 있는 설비).
            Assert.AreEqual(0, settings.HousewarmingStation);
            Assert.Greater(settings.GetStation(settings.HousewarmingStation).GetSlotCount(FirstLevel), 0);
        }

        [Test]
        public void Settings_Pictures_AreTheAtelierSpritesAndFitTheirLot()
        {
            AtelierSettings settings = LoadSettings();

            // 오두막: 단계마다 한 장이고 없는 공방에는 그림이 없다. 넓힌 오두막이 더 넓다.
            Assert.AreEqual(SecondLevel, settings.HutLevelCount);
            Assert.IsTrue(settings.GetHutSprite(BaseLevel) == null, "없는 공방에 오두막의 그림이 있다");
            Sprite first = settings.GetHutSprite(FirstLevel);
            Sprite second = settings.GetHutSprite(SecondLevel);
            Assert.AreEqual("SPR_AtelierHut_Level1", first.name);
            Assert.AreEqual("SPR_AtelierHut_Level2", second.name);
            Assert.Greater(second.rect.width, first.rect.width);
            AssertStandsOnFeet(first);
            AssertStandsOnFeet(second);

            // 넓힌 오두막 (폭 3.2 칸) 도 치즈 통의 칸에 닿지 않는다: 발의 칸 가운데에서 오른쪽 끝까지가 치즈 통의 칸의 왼쪽 끝보다 짧다.
            float rightEdge = second.bounds.max.x;
            Assert.Less(rightEdge, s_signCell.x - s_hutCell.x - 0.5f, "넓힌 오두막의 그림이 표지판·숙성 선반의 칸을 덮는다");

            for (int i = 0; i < settings.StationCount; i++)
            {
                StationDefinition station = settings.GetStation(i);
                Assert.IsTrue(station.Sprite != null, station.Id + " 에 월드의 그림이 없다");
                Assert.AreEqual("SPR_AtelierStation_" + station.Id, station.Sprite.name);
                Assert.AreEqual(SpriteFolder + "/SPR_AtelierStation_" + station.Id + ".png", AssetDatabase.GetAssetPath(station.Sprite));
                AssertStandsOnFeet(station.Sprite);

                // 한 칸에 서는 것이라 폭이 한 칸 반을 넘지 않고, 발을 내린 만큼을 더해도 위의 길 (두 칸 위) 에 닿지 않는다.
                Assert.LessOrEqual(station.Sprite.bounds.size.x, 1.5f, station.Id + " 의 그림이 너무 넓다");
                Assert.Less(station.Sprite.bounds.max.y - settings.StationDrop, 1.5f, station.Id + " 의 그림이 위의 길을 덮는다");
            }
        }

        [Test]
        public void BuilderLayout_AsWritten_PassesAndBadLayoutsAreRejected()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderAtelier.StationSpec[] stations = PlaceholderAtelier.CreateStations();
            List<Vector2Int> hut = PlaceholderAtelier.CreateHutBlockedCells();
            Assert.DoesNotThrow(() => PlaceholderAtelier.ValidateLayout(specs));
            Assert.DoesNotThrow(
                () => PlaceholderAtelier.ValidateLayout(specs, stations, Cells(s_vatCell, s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId),
                "준비: 고치기 전의 표는 맞다");

            // 설비가 표지판 곁의 칸에 선다 (사는 고양이가 선 자리에 치즈 통이 선다).
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(10, 5), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 설비를 마주 보고 서는 칸이 표지판의 곁이다 (사이가 한 칸): 다 채운 다음의 누름이 표지판을 연다.
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(11, 5), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(10, 4), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 설비 둘이 붙어 있다.
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, new Vector2Int(13, 5), s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 설비가 오두막에 붙어 있다 / 오두막 안에 있다.
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(8, 4), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);
            AssertLayoutRejected(specs, stations, Cells(s_hutCell, s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 1 단계부터 있는 설비가 표지판의 칸에 선다 (표지판이 아직 서 있다).
            AssertLayoutRejected(specs, stations, Cells(s_signCell, s_jarCell, s_vatCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 설비가 길 위에 있다 (빈 풀이 아니다) / UI 에 가리는 줄에 있다 / 동물의 자리에 붙어 있다.
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(12, 7), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);
            AssertLayoutRejected(specs, stations, Cells(new Vector2Int(12, 2), s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, new Vector2Int(15, 5), s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 설비의 칸의 수가 설비의 수와 다르다.
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, s_jarCell), hut, s_hutCell, s_signCell, CheeseVatId);

            // 오두막의 발이 오두막이 막는 칸에 없다.
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, s_jarCell, s_signCell), hut, new Vector2Int(6, 3), s_signCell, CheeseVatId);

            // 집들이 선물의 설비가 지은 단계에 없다 (숙성 선반은 2 단계에 온다) / 표에 없다.
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, s_jarCell, s_signCell), hut, s_hutCell, s_signCell, AgingShelfId);
            AssertLayoutRejected(specs, stations, Cells(s_vatCell, s_jarCell, s_signCell), hut, s_hutCell, s_signCell, "Oven");

            // 공방이 서는 지역이 없다.
            PlaceholderRegions.RegionSpec[] withoutRanch = Array.FindAll(specs, spec => spec.Id != RanchRegionId);
            AssertLayoutRejected(withoutRanch, stations, Cells(s_vatCell, s_jarCell, s_signCell), hut, s_hutCell, s_signCell, CheeseVatId);
        }

        [Test]
        public void BuilderTables_AsWritten_PassValidation()
        {
            Assert.DoesNotThrow(() => PlaceholderAtelier.Validate());
            Assert.AreEqual(SecondLevel, PlaceholderAtelier.FindMaxLevel());
            Assert.AreEqual(PlaceholderAtelier.FindMaxLevel(), PlaceholderExpansion.CreateAtelierPrices().Length, "값의 수와 설비의 표의 단계의 수");
        }

        [Test]
        public void BuilderValidation_BadStationTables_AreRejected()
        {
            PlaceholderAtelier.GoodSpec[] goods = PlaceholderAtelier.CreateGoods();

            // 가공품 하나를 두 설비가 만든다 (그리고 숙성 치즈와 절임 달걀을 만드는 설비가 없다).
            AssertRejected(
                goods,
                Station(CheeseVatId, MilkId, CheeseId, 1, 2, 4),
                Station(PickleJarId, EggId, CheeseId, 1, 2, 4));

            // 가공품을 만드는 설비가 없다 (숙성 선반이 빠졌다).
            AssertRejected(
                goods,
                Station(CheeseVatId, MilkId, CheeseId, 1, 2, 4),
                Station(PickleJarId, EggId, PickledEggId, 1, 2, 4));

            // 재료가 아이템 표에 없다.
            AssertRejected(goods, WithFirst(Station(CheeseVatId, "Yarn", CheeseId, 1, 2, 4)));

            // 넓혔는데 칸이 준다.
            AssertRejected(goods, WithFirst(Station(CheeseVatId, MilkId, CheeseId, 1, 4, 2)));

            // 끝 단계에도 칸이 없다.
            AssertRejected(goods, WithFirst(Station(CheeseVatId, MilkId, CheeseId, 1, 0, 0)));

            // 밤의 수가 0 이다.
            AssertRejected(goods, WithFirst(Station(CheeseVatId, MilkId, CheeseId, 0, 2, 4)));

            // 가공품이 재료보다 비싸지 않다 (우유 80 을 넣어 80 짜리가 나온다).
            var cheapGoods = new[]
            {
                new PlaceholderAtelier.GoodSpec(CheeseId, 80),
                goods[1],
                goods[2],
            };
            Assert.Throws<InvalidOperationException>(
                () => PlaceholderAtelier.ValidateStations(PlaceholderAtelier.CreateStations(), cheapGoods));

            // 고치지 않은 표는 지난다 (위의 거절이 다른 까닭이 아니다).
            Assert.DoesNotThrow(() => PlaceholderAtelier.ValidateStations(PlaceholderAtelier.CreateStations(), goods));
        }

        private static void AssertRejected(PlaceholderAtelier.GoodSpec[] goods, params PlaceholderAtelier.StationSpec[] stations)
        {
            Assert.Throws<InvalidOperationException>(() => PlaceholderAtelier.ValidateStations(stations, goods));
        }

        // 첫 줄만 바꾼 표: 나머지 두 설비는 표에 적힌 그대로다.
        private static PlaceholderAtelier.StationSpec[] WithFirst(PlaceholderAtelier.StationSpec first)
        {
            PlaceholderAtelier.StationSpec[] stations = PlaceholderAtelier.CreateStations();
            stations[0] = first;
            return stations;
        }

        private static void AssertLayoutRejected(
            PlaceholderRegions.RegionSpec[] specs, PlaceholderAtelier.StationSpec[] stations, Vector2Int[] stationCells, List<Vector2Int> hutCells,
            Vector2Int hutCell, Vector2Int signCell, string housewarmingStationId)
        {
            Assert.Throws<InvalidOperationException>(
                () => PlaceholderAtelier.ValidateLayout(specs, stations, stationCells, hutCells, hutCell, signCell, housewarmingStationId));
        }

        private static Vector2Int[] Cells(params Vector2Int[] cells)
        {
            return cells;
        }

        // 서 있는 것의 그림: 피벗 (발) 이 그림의 아랫단 근처이고 가로로는 가운데다.
        private static void AssertStandsOnFeet(Sprite sprite)
        {
            Assert.AreEqual(PixelsPerUnit, sprite.pixelsPerUnit, sprite.name + " 의 px/단위");
            Assert.AreEqual(sprite.rect.width * 0.5f, sprite.pivot.x, 0.5f, sprite.name + " 의 피벗이 가로의 가운데가 아니다");
            Assert.LessOrEqual(sprite.pivot.y, 8f, sprite.name + " 의 피벗이 발이 아니다");
        }

        private static PlaceholderAtelier.StationSpec Station(
            string id, string ingredientId, string productId, int nights, int firstSlots, int secondSlots)
        {
            return new PlaceholderAtelier.StationSpec(id, ingredientId, productId, nights, new[] { firstSlots, secondSlots }, true);
        }

        private static AtelierSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AtelierSettings>(SettingsAssetPath);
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
