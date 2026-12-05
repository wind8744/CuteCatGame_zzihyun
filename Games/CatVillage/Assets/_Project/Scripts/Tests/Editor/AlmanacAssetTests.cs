using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 도감의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class AlmanacAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_AlmanacSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";

        // 분류의 수와 물건의 분류의 수. 이 순서가 탭의 순서다.
        private const int CategoryCount = 6;
        private const int ItemCategoryCount = 6;
        private const string FurnitureTitle = "Furniture";

        // 창의 탭과 칸의 수.
        private const int MaxCategories = 8;
        private const int MinCells = 1;
        private const int MaxCells = 10;

        // 물건의 칸: 6 + 5 + 6 + 2 + 6 + 8.
        private const int ItemCellTotal = 33;

        // 카탈로그의 수확물(작물 6, 물고기 5, 채집물 6, 축사의 산출물 2, 요리 6), 도구, 씨앗의 수.
        private const int ProduceCount = 25;
        private const int ToolCount = 3;
        private const int SeedCount = 6;

        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        [Test]
        public void Settings_Categories_MatchDesignTable()
        {
            AlmanacSettings settings = LoadSettings();
            string[] titles = CategoryTitles();
            AlmanacCategoryKind[] kinds = CategoryKinds();

            Assert.AreEqual(CategoryCount, settings.CategoryCount);
            for (int i = 0; i < titles.Length; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                Assert.AreEqual(titles[i], category.Title, "분류의 순서나 제목이 다르다: " + Text(i));
                Assert.AreEqual(kinds[i], category.Kind, titles[i]);
            }
        }

        [Test]
        public void Settings_ItemCategories_ListItemsInTableOrder()
        {
            AlmanacSettings settings = LoadSettings();
            string[][] table = ItemCategoryIds();

            for (int i = 0; i < table.Length; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                Assert.AreEqual(AlmanacCategoryKind.Items, category.Kind, category.Title);
                Assert.AreEqual(table[i].Length, category.ItemCount, category.Title + " 의 칸의 수");
                Assert.AreEqual(table[i].Length, settings.GetCellCount(i), category.Title + " 의 칸의 수");
                for (int cell = 0; cell < table[i].Length; cell++)
                {
                    ItemDefinition item = category.GetItem(cell);
                    Assert.IsTrue(item != null, category.Title + " 의 칸이 비어 있다: " + Text(cell));
                    Assert.AreEqual(table[i][cell], item.Id, category.Title + " 의 칸의 순서나 id 가 다르다: " + Text(cell));
                }
            }
        }

        [Test]
        public void Settings_EveryProduce_IsInExactlyOneCategory()
        {
            AlmanacSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            Dictionary<string, int> cellCounts = CountItemCells(settings);

            int produce = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = catalog.GetItem(i);
                if (item.Kind != ItemKind.Produce)
                {
                    continue;
                }

                produce++;
                Assert.IsTrue(cellCounts.TryGetValue(item.Id, out int count), "수확물이 어느 분류에도 없다: " + item.Id);
                Assert.AreEqual(1, count, "수확물이 한 번이 아니다: " + item.Id);
            }

            Assert.AreEqual(ProduceCount, produce, "카탈로그의 수확물의 수");
        }

        [Test]
        public void Settings_EveryBaseFurniture_IsInFurnitureCategory()
        {
            AlmanacSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            string[] furnitureIds = BaseFurnitureIds();
            AlmanacCategory furniture = FindCategory(settings, FurnitureTitle);

            foreach (string id in furnitureIds)
            {
                Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition item), "카탈로그에 없다: " + id);
                Assert.AreEqual(ItemKind.Furniture, item.Kind, id);

                int count = 0;
                for (int cell = 0; cell < furniture.ItemCount; cell++)
                {
                    if (furniture.GetItem(cell) == item)
                    {
                        count++;
                    }
                }

                Assert.AreEqual(1, count, "가구가 " + FurnitureTitle + " 분류에 한 번이 아니다: " + id);
            }

            // 다른 분류에는 없다 (전체에서도 한 번이다).
            Dictionary<string, int> cellCounts = CountItemCells(settings);
            foreach (string id in furnitureIds)
            {
                Assert.AreEqual(1, cellCounts[id], "가구가 다른 분류에도 있다: " + id);
            }
        }

        [Test]
        public void Settings_ToolsAndSeeds_AreInNoCategory()
        {
            AlmanacSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            Dictionary<string, int> cellCounts = CountItemCells(settings);

            int tools = 0;
            int seeds = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = catalog.GetItem(i);
                bool isTool = item.Kind == ItemKind.Hoe || item.Kind == ItemKind.WateringCan
                    || item.Kind == ItemKind.FishingRod;
                bool isSeed = item.Kind == ItemKind.Seed;
                if (!isTool && !isSeed)
                {
                    continue;
                }

                tools += isTool ? 1 : 0;
                seeds += isSeed ? 1 : 0;
                Assert.IsFalse(cellCounts.ContainsKey(item.Id), "도구나 씨앗이 도감의 칸에 있다: " + item.Id);
            }

            Assert.AreEqual(ToolCount, tools, "카탈로그의 도구의 수");
            Assert.AreEqual(SeedCount, seeds, "카탈로그의 씨앗의 수");
        }

        [Test]
        public void Settings_Categories_FitThePanel()
        {
            AlmanacSettings settings = LoadSettings();

            Assert.GreaterOrEqual(settings.CategoryCount, 1);
            Assert.LessOrEqual(settings.CategoryCount, MaxCategories, "분류가 창의 탭보다 많다");
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                string title = settings.GetCategory(i).Title;
                int cells = settings.GetCellCount(i);
                Assert.GreaterOrEqual(cells, MinCells, title + " 의 칸이 없다");
                Assert.LessOrEqual(cells, MaxCells, title + " 의 칸이 창의 칸보다 많다");
            }
        }

        [Test]
        public void Settings_Titles_AreAsciiAndDistinct()
        {
            AlmanacSettings settings = LoadSettings();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < settings.CategoryCount; i++)
            {
                string title = settings.GetCategory(i).Title;
                Assert.IsFalse(string.IsNullOrEmpty(title), "제목이 비어 있다: " + Text(i));
                foreach (char c in title)
                {
                    // 폰트에 한글이 없다. 화면 글자는 영어와 숫자만이다.
                    Assert.IsTrue(c >= FirstPrintableAscii && c <= LastPrintableAscii, "제목에 영어 글자가 아닌 글자가 있다: " + title);
                }

                Assert.IsTrue(seen.Add(title), "제목이 겹친다: " + title);
            }
        }

        [Test]
        public void Settings_ItemCells_HaveIcons()
        {
            AlmanacSettings settings = LoadSettings();

            int checkedCells = 0;
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    ItemDefinition item = category.GetItem(cell);
                    Assert.IsTrue(item != null, category.Title + " 의 칸이 비어 있다: " + Text(cell));
                    Assert.IsTrue(item.Icon != null, "칸의 아이템에 그림이 없다: " + item.Id);
                    checkedCells++;
                }
            }

            Assert.Greater(checkedCells, 0, "준비: 본 칸이 하나도 없다");
        }

        [Test]
        public void Settings_ItemCellTotal_IsThirtyThree()
        {
            AlmanacSettings settings = LoadSettings();

            int itemCategories = 0;
            int total = 0;
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                if (category.Kind != AlmanacCategoryKind.Items)
                {
                    continue;
                }

                itemCategories++;
                total += category.ItemCount;
            }

            Assert.AreEqual(ItemCategoryCount, itemCategories, "물건의 분류의 수");
            Assert.AreEqual(ItemCellTotal, total, "물건의 칸의 합");
        }

        [Test]
        public void Settings_OutOfRange_Throws()
        {
            AlmanacSettings settings = LoadSettings();
            AlmanacCategory first = settings.GetCategory(0);

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetCategory(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetCategory(settings.CategoryCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => first.GetItem(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => first.GetItem(first.ItemCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetCellCount(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetCellCount(settings.CategoryCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetResident(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetResident(settings.ResidentCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetPet(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetPet(settings.PetCount));
        }

        // 분류의 표 (명세 5.1절). 제목의 순서가 탭의 순서다.
        private static string[] CategoryTitles()
        {
            return new[] { "Crops", "Fish", "Forage", "Ranch", "Dishes", FurnitureTitle };
        }

        private static AlmanacCategoryKind[] CategoryKinds()
        {
            return new[]
            {
                AlmanacCategoryKind.Items, AlmanacCategoryKind.Items, AlmanacCategoryKind.Items,
                AlmanacCategoryKind.Items, AlmanacCategoryKind.Items, AlmanacCategoryKind.Items,
            };
        }

        // 물건의 분류 여섯의 칸. 분류의 순서로, 칸은 카탈로그의 순서다.
        private static string[][] ItemCategoryIds()
        {
            return new[]
            {
                new[] { "Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage" },
                new[] { "Minnow", "Carp", "Catfish", "Trout", "Smelt" },
                new[] { "Dandelion", "Clover", "Berry", "Acorn", "Mushroom", "Pinecone" },
                new[] { "Egg", "Milk" },
                new[] { "FishSkewer", "Salad", "HotPot", "Pudding", "CatnipCookie", "CarrotCake" },
                BaseFurnitureIds(),
            };
        }

        // 사거나 만드는 가구 여덟.
        private static string[] BaseFurnitureIds()
        {
            return new[]
            {
                "Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree",
            };
        }

        // 아이템의 id 마다 도감의 칸에 나온 횟수 (모든 분류에 걸쳐 센다).
        private static Dictionary<string, int> CountItemCells(AlmanacSettings settings)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    ItemDefinition item = category.GetItem(cell);
                    Assert.IsTrue(item != null, category.Title + " 의 칸이 비어 있다: " + Text(cell));
                    counts.TryGetValue(item.Id, out int count);
                    counts[item.Id] = count + 1;
                }
            }

            return counts;
        }

        private static AlmanacCategory FindCategory(AlmanacSettings settings, string title)
        {
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                if (settings.GetCategory(i).Title == title)
                {
                    return settings.GetCategory(i);
                }
            }

            Assert.Fail("분류가 없다: " + title);
            return null;
        }

        private static T LoadAsset<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, "에셋이 없다: " + path);
            return asset;
        }

        private static AlmanacSettings LoadSettings()
        {
            return LoadAsset<AlmanacSettings>(SettingsAssetPath);
        }

        private static ItemCatalog LoadCatalog()
        {
            return LoadAsset<ItemCatalog>(CatalogAssetPath);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
