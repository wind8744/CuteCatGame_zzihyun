using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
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
        private const int CategoryCount = 8;
        private const int ItemCategoryCount = 6;
        private const string FurnitureTitle = "Furniture";

        // 애완동물과 주민의 칸은 그 표의 순서다. 주민의 표시는 좋아하는 선물 전부다 (10 + 8 + 8).
        private const string PetSettingsAssetPath = DataFolder + "/SO_PetSettings_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string ResidentSpritePrefix = "Assets/_Project/Art/Sprites/Cats/SPR_";
        private const string ResidentSpriteSuffix = "_Idle.png";
        private const int PetCellCount = 3;
        private const int FavoriteGiftTotal = 26;
        private const int MaxMarks = 10;

        // 창의 탭과 칸의 수.
        private const int MaxCategories = 8;
        private const int MinCells = 1;
        private const int MaxCells = 10;

        // 물건의 칸: 6 + 5 + 6 + 5 + 8 + 8.
        private const int ItemCellTotal = 38;

        // 카탈로그의 수확물(작물 6, 물고기 5, 채집물 6, 축사의 산출물 2, 가공품 3, 요리 8), 도구, 씨앗의 수.
        private const int ProduceCount = 30;
        private const int ToolCount = 1;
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

        // 기념 가구 (S4). 카탈로그와 가구의 표에서 끝의 축제 가구 여덟(M9d)의 바로 앞 여덟이다. 값도 레시피도 없다.
        private const string CookingSettingsAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string IconSpriteNamePrefix = "SPR_Icon_";
        private const string TileNamePrefix = "TILE_";
        private const int ItemCount = 62;

        // 카탈로그의 끝 여섯은 공방의 가공품 셋, 그것을 쓰는 요리 둘 (M11b), 집들이 깔개 (M10h) 다. 다른 가구 스물넷은 그 앞에서 끝난다.
        private const int TailCount = 6;
        private const int TrophyCount = 8;
        private const int FestivalCount = 8;
        private const int FurnitureCount = 25;

        // 선물로만 받는 가구: 집들이 깔개 하나. 가구의 번호로도 카탈로그의 자리로도 맨 끝이다 (M10h).
        private const int GiftCount = 1;
        private const int FurnitureMaxStack = 99;
        private const int ShopRowCount = 4;
        private const int CraftRecipeCount = 4;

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
                bool isTool = item.Kind == ItemKind.FishingRod;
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
        public void Settings_ItemCellTotal_MatchesCategories()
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
        public void Settings_FirstVersionCells_AreTheM11aCellsOfEachItemCategory()
        {
            // 버전 1 의 도감 (M11a) 의 칸은 6 + 5 + 6 + 2 + 6 + 8 이었다. 코덱의 포함 목록 (AlmanacSaveCodec.IsFirstVersionCell) 이
            // 지금의 표에서 분류마다 꼭 그만큼을 가리켜야, 버전 1 의 저장에서 "그때 다 찼던 분류"가 그때와 같게 판정된다.
            // 칸을 더하는 것은 이 시험에 걸리지 않는다 (새 칸은 목록에 없어 저절로 빠진다). 걸리는 것은 그때의 칸을 분류에서 빼거나
            // 옮기거나 id 를 바꾼 때, 그리고 코덱의 목록을 고친 때다: 버전 1 의 저장의 이주 (AlmanacController) 를 함께 다시 본다.
            AlmanacSettings settings = LoadSettings();
            int[] firstVersionCells = { 6, 5, 6, 2, 6, 8 };
            Assert.AreEqual(ItemCategoryCount, firstVersionCells.Length, "준비: 물건의 분류의 수");

            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                Assert.IsTrue(category.Trophy != null, category.Title + " 에 기념 가구가 없다");
                if (category.Kind != AlmanacCategoryKind.Items)
                {
                    continue;
                }

                int count = 0;
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    string id = category.GetItem(cell).Id;
                    count += AlmanacSaveCodec.IsFirstVersionCell(category.Trophy.Id, id) ? 1 : 0;

                    // 한 칸은 제 분류에서만 그때의 칸이다.
                    for (int other = 0; other < settings.CategoryCount; other++)
                    {
                        if (other != i)
                        {
                            Assert.IsFalse(
                                AlmanacSaveCodec.IsFirstVersionCell(settings.GetCategory(other).Trophy.Id, id),
                                id + " 를 다른 분류 (" + settings.GetCategory(other).Title + ") 의 그때의 칸으로 봤다");
                        }
                    }
                }

                Assert.AreEqual(firstVersionCells[i], count, category.Title + " 의 버전 1 의 칸의 수");
            }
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
            string bookshelf = Convert.ToBase64String(ReadTileFile(BookshelfTileName));
            foreach (string name in homeTiles)
            {
                Assert.AreNotEqual(
                    bookshelf, Convert.ToBase64String(ReadTileFile(name)), "책장의 그림이 다른 타일과 같다: " + name);
            }

            foreach (string id in BaseFurnitureIds())
            {
                Assert.AreNotEqual(
                    bookshelf, Convert.ToBase64String(ReadFurnitureTileFile(id)), "책장의 그림이 가구와 같다: " + id);
            }
        }

        [Test]
        public void Settings_PetCells_MatchPetSettings()
        {
            AlmanacSettings settings = LoadSettings();
            PetSettings pets = LoadAsset<PetSettings>(PetSettingsAssetPath);

            Assert.AreEqual(PetCellCount, settings.PetCount, "애완동물의 칸의 수");
            Assert.AreEqual(pets.PetCount, settings.PetCount, "애완동물의 칸의 수가 종의 수와 다르다");
            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.IsTrue(pet != null, "애완동물의 칸이 비어 있다: " + Text(i));
                Assert.AreSame(pets.GetPet(i), pet, "애완동물의 칸의 순서가 종의 순서와 다르다: " + Text(i));
                Assert.IsTrue(pet.Portrait != null, "칸의 애완동물에 UI 그림이 없다: " + pet.Id);
            }

            // 분류의 칸의 수도 같은 곳에서 온다.
            Assert.AreEqual(PetCellCount, settings.GetCellCount(IndexOfKind(settings, AlmanacCategoryKind.Pets)));
        }

        [Test]
        public void Settings_Residents_MatchResidentAssets()
        {
            AlmanacSettings settings = LoadSettings();
            string[] residentIds = ResidentIds();

            Assert.AreEqual(residentIds.Length, settings.ResidentCount, "주민의 칸의 수");
            for (int i = 0; i < residentIds.Length; i++)
            {
                string id = residentIds[i];
                AlmanacResident resident = settings.GetResident(i);
                Assert.AreEqual(id, resident.Id, "주민의 칸의 순서나 id 가 다르다: " + Text(i));
                Assert.AreEqual(id, LoadResident(id).Id, "주민의 정의의 id");
                Assert.AreSame(
                    LoadAsset<Sprite>(ResidentSpritePrefix + id + ResidentSpriteSuffix), resident.Sprite, id + " 의 칸의 그림");
            }

            Assert.AreEqual(residentIds.Length, settings.GetCellCount(IndexOfKind(settings, AlmanacCategoryKind.Residents)));
        }

        [Test]
        public void Settings_ResidentGifts_AreAllLovedThenLiked()
        {
            AlmanacSettings settings = LoadSettings();

            int checkedGifts = 0;
            for (int i = 0; i < settings.ResidentCount; i++)
            {
                AlmanacResident resident = settings.GetResident(i);
                ResidentDefinition definition = LoadResident(resident.Id);
                bool sawLiked = false;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int g = 0; g < resident.GiftCount; g++)
                {
                    ItemDefinition gift = resident.GetGift(g);
                    Assert.IsTrue(gift != null, resident.Id + " 의 표시가 비어 있다: " + Text(g));
                    Assert.IsTrue(seen.Add(gift.Id), resident.Id + " 의 표시가 겹친다: " + gift.Id);

                    GiftTaste taste = definition.GetTaste(gift.Id);
                    Assert.AreNotEqual(GiftTaste.Neutral, taste, resident.Id + " 의 표시에 평범한 선물이 있다: " + gift.Id);
                    if (taste == GiftTaste.Liked)
                    {
                        sawLiked = true;
                    }
                    else
                    {
                        Assert.IsFalse(sawLiked, resident.Id + " 의 아주 좋아하는 선물이 좋아하는 선물의 뒤에 있다: " + gift.Id);
                    }

                    checkedGifts++;
                }

                // 범위 밖은 던진다.
                Assert.Throws<ArgumentOutOfRangeException>(() => resident.GetGift(-1));
                Assert.Throws<ArgumentOutOfRangeException>(() => resident.GetGift(resident.GiftCount));
            }

            Assert.Greater(checkedGifts, 0, "준비: 본 표시가 하나도 없다");
        }

        [Test]
        public void Settings_ResidentGifts_CoverEveryFavorite()
        {
            AlmanacSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            int[] giftCounts = ResidentGiftCounts();

            Assert.AreEqual(giftCounts.Length, settings.ResidentCount, "주민의 칸의 수");
            int total = 0;
            for (int i = 0; i < settings.ResidentCount; i++)
            {
                AlmanacResident resident = settings.GetResident(i);
                ResidentDefinition definition = LoadResident(resident.Id);
                var gifts = new HashSet<string>(StringComparer.Ordinal);
                for (int g = 0; g < resident.GiftCount; g++)
                {
                    gifts.Add(resident.GetGift(g).Id);
                }

                // 카탈로그에서 그 주민이 좋아하는 것은 하나도 빠지지 않는다.
                int favorites = 0;
                for (int k = 0; k < catalog.ItemCount; k++)
                {
                    string itemId = catalog.GetItem(k).Id;
                    if (definition.GetTaste(itemId) == GiftTaste.Neutral)
                    {
                        continue;
                    }

                    favorites++;
                    Assert.IsTrue(gifts.Contains(itemId), resident.Id + " 가 좋아하는 선물이 표시에 없다: " + itemId);
                }

                Assert.AreEqual(giftCounts[i], resident.GiftCount, resident.Id + " 의 표시의 수");
                Assert.AreEqual(giftCounts[i], favorites, resident.Id + " 가 좋아하는 아이템의 수");
                total += resident.GiftCount;
            }

            Assert.AreEqual(FavoriteGiftTotal, total, "좋아하는 선물의 쌍의 합");
        }

        [Test]
        public void Settings_ResidentGifts_FitMarks()
        {
            AlmanacSettings settings = LoadSettings();

            Assert.Greater(settings.ResidentCount, 0, "준비: 주민의 칸이 없다");
            for (int i = 0; i < settings.ResidentCount; i++)
            {
                AlmanacResident resident = settings.GetResident(i);
                Assert.GreaterOrEqual(resident.GiftCount, 1, resident.Id + " 의 표시가 없다");
                Assert.LessOrEqual(resident.GiftCount, MaxMarks, resident.Id + " 의 표시가 칸의 표시보다 많다");
            }
        }

        [Test]
        public void Settings_GiftItems_AreAlmanacItems()
        {
            AlmanacSettings settings = LoadSettings();
            Dictionary<string, int> cellCounts = CountItemCells(settings);

            int checkedGifts = 0;
            for (int i = 0; i < settings.ResidentCount; i++)
            {
                AlmanacResident resident = settings.GetResident(i);
                for (int g = 0; g < resident.GiftCount; g++)
                {
                    ItemDefinition gift = resident.GetGift(g);

                    // 선물이 되는 것은 수확물뿐이다. 얻을 수 있는 것이어야 표시를 채울 수 있다.
                    Assert.AreEqual(ItemKind.Produce, gift.Kind, resident.Id + " 의 표시가 수확물이 아니다: " + gift.Id);
                    Assert.IsTrue(cellCounts.ContainsKey(gift.Id), resident.Id + " 의 표시가 도감의 물건의 칸에 없다: " + gift.Id);
                    Assert.IsTrue(gift.Icon != null, "표시의 아이템에 그림이 없다: " + gift.Id);
                    checkedGifts++;
                }
            }

            Assert.AreEqual(FavoriteGiftTotal, checkedGifts, "본 표시의 수");
        }

        [Test]
        public void Trophies_AreEightFurnitureItems()
        {
            ItemCatalog catalog = LoadCatalog();
            string[] trophyIds = TrophyIds();

            Assert.AreEqual(TrophyCount, trophyIds.Length, "전제: 기념 가구의 수");
            Assert.AreEqual(TrophyCount, new HashSet<string>(trophyIds).Count, "기념 가구의 id 가 겹친다");
            foreach (string id in trophyIds)
            {
                Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition item), "카탈로그에 없다: " + id);
                Assert.AreEqual(ItemKind.Furniture, item.Kind, id + " 의 종류");
                Assert.AreEqual(FurnitureMaxStack, item.MaxStack, id + " 의 최대 묶음");
                Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");
                Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
                Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
                Assert.AreEqual(IconSpriteNamePrefix + id, item.Icon.name, id + " 의 아이콘의 이름");
            }
        }

        [Test]
        public void Trophies_HaveNoPriceRecipeOrSellValue()
        {
            ItemCatalog catalog = LoadCatalog();
            DecorSettings decor = LoadDecorSettings();
            CookingSettings cooking = LoadAsset<CookingSettings>(CookingSettingsAssetPath);

            // 받았다는 것을 저장하지 않는다. 값이 있거나 다른 길로 얻을 수 있으면 출하하고 다시 받아 재화를 불린다.
            foreach (string id in TrophyIds())
            {
                Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition item), "카탈로그에 없다: " + id);
                Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
                Assert.AreEqual(0, item.SellPrice, id + " 의 파는 값");
                Assert.AreEqual(0, catalog.GetSellPrice(id), id + " 의 파는 값 (카탈로그)");

                int index = decor.IndexOf(id);
                Assert.GreaterOrEqual(index, 0, "전제: 꾸미기의 수치에 있다: " + id);
                Assert.AreEqual(0, decor.GetPrice(index), id + " 의 가게 값");

                for (int i = 0; i < decor.RecipeCount; i++)
                {
                    AssertRecipeDoesNotUse(decor.GetRecipe(i), item);
                }

                for (int i = 0; i < cooking.RecipeCount; i++)
                {
                    AssertRecipeDoesNotUse(cooking.GetRecipe(i), item);
                }
            }

            Assert.Greater(decor.RecipeCount + cooking.RecipeCount, 0, "본 레시피가 없다");
        }

        [Test]
        public void Trophies_ArePlaceableAndBlocking()
        {
            DecorSettings decor = LoadDecorSettings();

            foreach (string id in TrophyIds())
            {
                int index = decor.IndexOf(id);
                Assert.GreaterOrEqual(index, 0, "꾸미기의 수치에 없다 (놓을 수 없다): " + id);
                Assert.AreEqual(id, decor.GetFurniture(index).Id, id + " 의 번호");
                Assert.IsTrue(decor.GetTile(index) != null, id + " 에 타일이 없다");
                Assert.AreEqual(TileNamePrefix + FurnitureTilePrefix + id, decor.GetTile(index).name, id + " 의 타일의 이름");
                Assert.IsFalse(decor.IsWalkable(index), id + " 를 밟을 수 있다");
                Assert.AreEqual(DecorLayout.BlockingItem, decor.GetPlacement(id), id + " 의 놓임");
            }
        }

        [Test]
        public void Settings_EveryCategory_HasDistinctTrophy()
        {
            AlmanacSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            string[] trophyIds = TrophyIds();
            string[] titles = CategoryTitles();

            Assert.AreEqual(CategoryCount, settings.CategoryCount);
            Assert.AreEqual(CategoryCount, trophyIds.Length, "전제: 분류마다 기념 가구가 하나다");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                Assert.IsTrue(category.Trophy != null, "분류에 기념 가구가 없다: " + titles[i]);
                Assert.AreEqual(trophyIds[i], category.Trophy.Id, titles[i] + " 의 기념 가구");
                Assert.IsTrue(catalog.TryGetItem(trophyIds[i], out ItemDefinition item), "카탈로그에 없다: " + trophyIds[i]);
                Assert.AreSame(item, category.Trophy, titles[i] + " 의 기념 가구가 카탈로그의 에셋이 아니다");
                Assert.IsTrue(seen.Add(category.Trophy.Id), "기념 가구가 두 분류에 있다: " + category.Trophy.Id);
            }
        }

        [Test]
        public void Settings_Trophies_AreInNoCategory()
        {
            AlmanacSettings settings = LoadSettings();
            Dictionary<string, int> cellCounts = CountItemCells(settings);

            // 기념 가구는 받는 것이지 모으는 것이 아니다. 칸이 있으면 받는 순간에 새 항목으로 기록된다.
            Assert.Greater(cellCounts.Count, 0, "전제: 도감에 칸이 있다");
            foreach (string id in TrophyIds())
            {
                Assert.IsFalse(cellCounts.ContainsKey(id), "기념 가구가 도감의 칸에 있다: " + id);
            }
        }

        [Test]
        public void Art_TrophyPictures_DifferFromEachOtherAndFurniture()
        {
            var furnitureIds = new List<string>(BaseFurnitureIds());
            furnitureIds.AddRange(TrophyIds());
            Assert.AreEqual(FurnitureCount - FestivalCount - GiftCount, furnitureIds.Count, "전제: 기본 가구와 기념 가구의 수");

            // 같은 픽셀과 같은 임포트 설정이면 PNG 의 바이트가 같다. 같은 그림이 둘이면 가방과 집에서 구분할 수 없다.
            var icons = new Dictionary<string, string>(StringComparer.Ordinal);
            var tiles = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in furnitureIds)
            {
                string icon = Convert.ToBase64String(ReadFurnitureIconFile(id));
                Assert.IsFalse(icons.TryGetValue(icon, out string sameIcon), "아이콘 둘이 같다: " + sameIcon + ", " + id);
                icons.Add(icon, id);

                string tile = Convert.ToBase64String(ReadFurnitureTileFile(id));
                Assert.IsFalse(tiles.TryGetValue(tile, out string sameTile), "타일 둘이 같다: " + sameTile + ", " + id);
                tiles.Add(tile, id);
            }

            Assert.AreEqual(FurnitureCount - FestivalCount - GiftCount, icons.Count, "서로 다른 아이콘의 수");
            Assert.AreEqual(FurnitureCount - FestivalCount - GiftCount, tiles.Count, "서로 다른 타일의 수");

            // 놓인 기념 가구가 책장으로 보이지 않는다.
            string bookshelf = Convert.ToBase64String(ReadTileFile(BookshelfTileName));
            Assert.IsFalse(tiles.ContainsKey(bookshelf), "가구의 타일이 책장과 같다");
        }

        [Test]
        public void Shop_RowCount_IsStillFour()
        {
            DecorSettings decor = LoadDecorSettings();

            // 가구가 스물다섯이 돼도 가게의 줄(값이 있는 것)과 작업대의 줄(레시피)은 그대로다. 기념 가구는 어느 줄에도 없다.
            Assert.AreEqual(FurnitureCount, decor.FurnitureCount, "가구의 수");
            Assert.AreEqual(ShopRowCount, decor.ShopCount, "가게의 줄");
            Assert.AreEqual(CraftRecipeCount, decor.RecipeCount, "작업대의 줄");
            var trophyIds = new HashSet<string>(TrophyIds(), StringComparer.Ordinal);
            for (int row = 0; row < decor.ShopCount; row++)
            {
                string id = decor.GetFurniture(decor.GetShopFurniture(row)).Id;
                Assert.IsFalse(trophyIds.Contains(id), "가게의 줄에 기념 가구가 있다: " + id);
            }

            for (int i = 0; i < decor.RecipeCount; i++)
            {
                string id = decor.GetRecipe(i).Result.Id;
                Assert.IsFalse(trophyIds.Contains(id), "작업대의 줄에 기념 가구가 있다: " + id);
            }
        }

        [Test]
        public void Catalog_Trophies_SitBeforeFestivalFurniture()
        {
            ItemCatalog catalog = LoadCatalog();
            string[] trophyIds = TrophyIds();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            int firstTrophy = ItemCount - TailCount - FestivalCount - TrophyCount;
            for (int i = 0; i < TrophyCount; i++)
            {
                Assert.AreEqual(trophyIds[i], catalog.GetItem(firstTrophy + i).Id, "카탈로그의 끝의 순서: " + Text(i));
            }

            // 그 앞에는 기념 가구가 없다.
            var trophies = new HashSet<string>(trophyIds, StringComparer.Ordinal);
            for (int i = 0; i < firstTrophy; i++)
            {
                Assert.IsFalse(trophies.Contains(catalog.GetItem(i).Id), "기념 가구가 끝 여덟의 앞에 있다: " + catalog.GetItem(i).Id);
            }

            // 그 뒤의 여덟(축제 가구)과 끝의 여섯(가공품, 요리, 집들이 깔개)에도 기념 가구가 없다.
            for (int i = firstTrophy + TrophyCount; i < ItemCount; i++)
            {
                Assert.IsFalse(trophies.Contains(catalog.GetItem(i).Id), "기념 가구가 축제 가구의 자리에 있다: " + catalog.GetItem(i).Id);
            }
        }

        // 기념 가구 여덟 (명세 5.1절). 분류의 순서다.
        private static string[] TrophyIds()
        {
            return new[]
            {
                "TrophyCrops", "TrophyFish", "TrophyForage", "TrophyRanch",
                "TrophyDishes", "TrophyFurniture", "TrophyPets", "TrophyResidents",
            };
        }

        // 그 레시피의 결과도 재료도 그 아이템이 아니다.
        private static void AssertRecipeDoesNotUse(RecipeDefinition recipe, ItemDefinition item)
        {
            Assert.IsTrue(recipe != null && recipe.Result != null, "레시피가 비어 있다");
            Assert.AreNotSame(item, recipe.Result, "기념 가구가 레시피의 결과다: " + recipe.name);
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                Assert.AreNotSame(item, recipe.GetIngredient(line), "기념 가구가 레시피의 재료다: " + recipe.name);
            }
        }

        // 가구의 그림의 자리는 에셋이 안다: 기본 가구는 화풍 그림, 기념 가구와 축제 가구는 임시 그림이다 (M10h).
        private static byte[] ReadFurnitureIconFile(string itemId)
        {
            Assert.IsTrue(LoadCatalog().TryGetItem(itemId, out ItemDefinition item), "카탈로그에 없다: " + itemId);
            return ReadSpriteFile(item.Icon, itemId + " 의 아이콘");
        }

        private static byte[] ReadFurnitureTileFile(string itemId)
        {
            DecorSettings decor = LoadDecorSettings();
            var tile = decor.GetTile(decor.IndexOf(itemId)) as Tile;
            Assert.IsTrue(tile != null, itemId + " 에 타일이 없다");
            return File.ReadAllBytes(FurnitureArtAssetTests.TilePicturePath(tile.sprite));
        }

        private static byte[] ReadSpriteFile(Sprite sprite, string label)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            Assert.IsTrue(File.Exists(path), label + " 의 그림 파일이 없다: " + path);
            return File.ReadAllBytes(path);
        }

        // 분류의 표 (명세 5.1절). 제목의 순서가 탭의 순서다.
        private static string[] CategoryTitles()
        {
            return new[] { "Crops", "Fish", "Forage", "Ranch", "Dishes", FurnitureTitle, "Pets", "Neighbors" };
        }

        // 주민의 칸의 순서와, 주민마다 좋아하는 선물의 수.
        private static string[] ResidentIds()
        {
            return new[] { "Mochi", "Nabi", "Kkami" };
        }

        private static int[] ResidentGiftCounts()
        {
            return new[] { 10, 8, 8 };
        }

        // 그 종류의 분류의 번호. 정확히 하나여야 한다.
        private static int IndexOfKind(AlmanacSettings settings, AlmanacCategoryKind kind)
        {
            int found = -1;
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                if (settings.GetCategory(i).Kind != kind)
                {
                    continue;
                }

                Assert.AreEqual(-1, found, "같은 종류의 분류가 둘이다: " + kind);
                found = i;
            }

            Assert.GreaterOrEqual(found, 0, "그 종류의 분류가 없다: " + kind);
            return found;
        }

        private static ResidentDefinition LoadResident(string id)
        {
            return LoadAsset<ResidentDefinition>(ResidentAssetPrefix + id + AssetExtension);
        }

        private static AlmanacCategoryKind[] CategoryKinds()
        {
            return new[]
            {
                AlmanacCategoryKind.Items, AlmanacCategoryKind.Items, AlmanacCategoryKind.Items,
                AlmanacCategoryKind.Items, AlmanacCategoryKind.Items, AlmanacCategoryKind.Items,
                AlmanacCategoryKind.Pets, AlmanacCategoryKind.Residents,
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
                new[] { "Egg", "Milk", "Cheese", "PickledEgg", "AgedCheese" },
                new[]
                {
                    "FishSkewer", "Salad", "HotPot", "Pudding", "CatnipCookie", "CarrotCake", "CheeseOmelet", "EggSalad",
                },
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
