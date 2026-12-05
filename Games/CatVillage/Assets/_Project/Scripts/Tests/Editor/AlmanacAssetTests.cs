using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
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

        // 책장: 집의 두 프리팹의 같은 칸에 하나씩 있다. 앞 칸은 가구를 놓을 수 있는 칸이다.
        private const string DecorSettingsAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string EnvironmentPrefabFolder = "Assets/_Project/Prefabs/Environment";
        private const string RegionPrefabPrefix = EnvironmentPrefabFolder + "/P_Region_";
        private const string RegionPrefabFilter = "P_Region_ t:Prefab";
        private const string PrefabExtension = ".prefab";
        private const string HomeName = "Home";
        private const string HomeLargeName = "HomeLarge";
        private const string InteractablesName = "Interactables";
        private const int BookshelfCellX = 3;
        private const int BookshelfCellY = 6;
        private const int MinOtherRegions = 3;

        // 책장을 놓아도 그대로인 수: 비워 두는 칸, 처음 집과 넓힌 집의 바닥.
        private const int KeepClearCount = 6;
        private const int BaseFloorCount = 35;
        private const int LargeFloorCount = 55;

        // Application.dataPath 아래의 타일 그림.
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string FurnitureTilePrefix = "Furniture";
        private const string BookshelfTileName = "Bookshelf";
        private const string PngExtension = ".png";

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

        [Test]
        public void Home_Bookshelf_IsAtSameCellInBothHomes()
        {
            var expected = new Vector2Int(BookshelfCellX, BookshelfCellY);
            string[] prefabNames = { HomeName, HomeLargeName };

            foreach (string prefabName in prefabNames)
            {
                Region region = InstantiateRegionPrefab(prefabName);
                try
                {
                    Transform interactables = region.transform.Find(InteractablesName);
                    Assert.IsTrue(interactables != null, prefabName + " 에 오브젝트가 없다: " + InteractablesName);

                    Bookshelf[] bookshelves = interactables.GetComponentsInChildren<Bookshelf>(true);
                    Assert.AreEqual(1, bookshelves.Length, prefabName + " 의 " + InteractablesName + " 아래 책장의 수");
                    Assert.AreEqual(1, region.GetComponentsInChildren<Bookshelf>(true).Length, prefabName + " 의 책장의 수");
                    Assert.AreEqual(
                        expected, region.WorldToCell(bookshelves[0].transform.position), prefabName + " 의 책장의 칸");
                    Assert.IsFalse(region.WalkGrid.IsWalkable(expected), prefabName + " 의 책장 칸을 걸을 수 있다");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Home_Bookshelf_HasKeepClearNeighbor()
        {
            var bookshelf = new Vector2Int(BookshelfCellX, BookshelfCellY);
            Vector2Int front = bookshelf + Vector2Int.down;
            HashSet<Vector2Int> keepClear = CollectKeepClear(LoadDecorSettings());

            // 앞 칸은 가구를 놓을 수 있다. 그 칸이 막혀도 닿도록 여덟 이웃 가운데 비워 두는 칸이 있어야 한다.
            int neighbors = 0;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = new Vector2Int(bookshelf.x + dx, bookshelf.y + dy);
                    if (cell != bookshelf && keepClear.Contains(cell))
                    {
                        neighbors++;
                    }
                }
            }

            Assert.GreaterOrEqual(neighbors, 1, "책장의 이웃에 비워 두는 칸이 없다");
            Assert.IsTrue(keepClear.Contains(front + Vector2Int.left), "책장의 왼쪽 아래 칸이 비워 두는 칸이 아니다");
            Assert.IsTrue(keepClear.Contains(front + Vector2Int.right), "책장의 오른쪽 아래 칸이 비워 두는 칸이 아니다");
            Assert.IsFalse(keepClear.Contains(front), "책장의 앞 칸이 비워 두는 칸이다 (가구를 놓을 수 있어야 한다)");
        }

        [Test]
        public void OtherRegions_HaveNoBookshelf()
        {
            string[] guids = AssetDatabase.FindAssets(RegionPrefabFilter, new[] { EnvironmentPrefabFolder });
            int checkedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path == RegionPrefabPrefix + HomeName + PrefabExtension
                    || path == RegionPrefabPrefix + HomeLargeName + PrefabExtension)
                {
                    continue;
                }

                var prefab = AssetDatabase.LoadAssetAtPath<Region>(path);
                Assert.IsTrue(prefab != null, "지역 프리팹이 아니다: " + path);
                Assert.IsEmpty(prefab.GetComponentsInChildren<Bookshelf>(true), "집이 아닌 지역에 책장이 있다: " + path);
                checkedCount++;
            }

            Assert.GreaterOrEqual(checkedCount, MinOtherRegions, "집이 아닌 지역 프리팹을 찾지 못했다");
        }

        [Test]
        public void Home_KeepClearAndFloorCounts_AreUnchanged()
        {
            DecorSettings settings = LoadDecorSettings();

            // 책장은 벽 칸에 놓였다. 비워 두는 칸도, 가구를 놓는 바닥도 늘거나 줄지 않는다.
            Assert.AreEqual(KeepClearCount, settings.KeepClearCellCount, "비워 두는 칸의 수");
            Assert.AreEqual(KeepClearCount, CollectKeepClear(settings).Count, "비워 두는 칸이 겹친다");
            Assert.AreEqual(BaseFloorCount, settings.GetFloorCellCount(DecorSettings.BaseLevel), "처음 집의 바닥");
            Assert.AreEqual(LargeFloorCount, settings.GetFloorCellCount(DecorSettings.ExpandedLevel), "넓힌 집의 바닥");
        }

        [Test]
        public void Art_BookshelfTile_DiffersFromHomeTiles()
        {
            // 책장이 집의 다른 타일이나 놓인 가구로 보이지 않는다. 같은 픽셀과 같은 임포트 설정이면 PNG 의 바이트가 같다.
            string[] homeTiles = { "Floor", "InnerWall", "Bed", "Stove", "WorkBoard", "CraftTable" };
            var others = new List<string>(homeTiles);
            foreach (string id in BaseFurnitureIds())
            {
                others.Add(FurnitureTilePrefix + id);
            }

            string bookshelf = Convert.ToBase64String(ReadTileFile(BookshelfTileName));
            foreach (string name in others)
            {
                Assert.AreNotEqual(
                    bookshelf, Convert.ToBase64String(ReadTileFile(name)), "책장의 그림이 다른 타일과 같다: " + name);
            }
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

        private static HashSet<Vector2Int> CollectKeepClear(DecorSettings settings)
        {
            var cells = new HashSet<Vector2Int>();
            for (int i = 0; i < settings.KeepClearCellCount; i++)
            {
                cells.Add(settings.GetKeepClearCell(i));
            }

            return cells;
        }

        private static byte[] ReadTileFile(string tileName)
        {
            string path = Path.Combine(
                Application.dataPath, TileSpriteFilesFolder, TileSpriteNamePrefix + tileName + PngExtension);
            Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);
            return File.ReadAllBytes(path);
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegionPrefab(string name)
        {
            string path = RegionPrefabPrefix + name + PrefabExtension;
            var prefab = AssetDatabase.LoadAssetAtPath<Region>(path);
            Assert.IsTrue(prefab != null, "에셋이 없다: " + path);
            return Object.Instantiate(prefab);
        }

        private static DecorSettings LoadDecorSettings()
        {
            return LoadAsset<DecorSettings>(DecorSettingsAssetPath);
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
