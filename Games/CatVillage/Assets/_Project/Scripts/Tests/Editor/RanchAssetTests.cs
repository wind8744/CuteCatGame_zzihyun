using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 의뢰와 목장의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class RanchAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string IconNamePrefix = "SPR_Icon_";

        private const string EggId = "Egg";
        private const string MilkId = "Milk";

        // 카탈로그의 아이템 수와 축사의 산출물이 놓인 자리 (끝의 둘).
        private const int ItemCount = 28;
        private const int EggIndex = 26;
        private const int MilkIndex = 27;

        private const int EggSellPrice = 30;
        private const int MilkSellPrice = 80;
        private const int ProductMaxStack = 99;

        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string QuestAssetPath = DataFolder + "/SO_Quest_Barn.asset";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";

        // 의뢰 묶음 하나: 줄마다 아이템과 수, 그리고 재화. 게시판 창의 줄은 넷이다.
        private const string QuestId = "Barn";
        private const int QuestCoins = 500;
        private const int QuestRowCount = 4;

        // 게시판은 Village 의 왼쪽 집 벽 (4, 10) 에 있고 고양이는 그 아래 (4, 9) 에 선다.
        private const int BoardCellX = 4;
        private const int BoardCellY = 10;
        private const int BesideBoardCellY = 9;
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string QuestBoardTileName = "TILE_QuestBoard";

        // 게시판이 벽의 자리에 놓여 Village 의 걸을 수 있는 칸은 게시판이 생기기 전과 같다.
        private const int VillageWalkableCellCount = 227;

        [Test]
        public void Catalog_EggAndMilk_AreLastTwoProduceWithPrices()
        {
            ItemCatalog catalog = LoadCatalog();

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            AssertProduct(catalog, EggIndex, EggId, EggSellPrice);
            AssertProduct(catalog, MilkIndex, MilkId, MilkSellPrice);
        }

        [TestCase("Mochi", GiftTaste.Liked, GiftTaste.Liked)]
        [TestCase("Nabi", GiftTaste.Liked, GiftTaste.Neutral)]
        [TestCase("Kkami", GiftTaste.Neutral, GiftTaste.Liked)]
        public void Residents_Tastes_IncludeAnimalGoods(string residentId, GiftTaste eggTaste, GiftTaste milkTaste)
        {
            string path = ResidentAssetPrefix + residentId + AssetExtension;
            ResidentDefinition resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsTrue(resident != null, "주민 정의가 없다: " + path);

            Assert.AreEqual(eggTaste, resident.GetTaste(EggId), residentId + " 에게 " + EggId);
            Assert.AreEqual(milkTaste, resident.GetTaste(MilkId), residentId + " 에게 " + MilkId);
        }

        [Test]
        public void Quest_Barn_MatchesDesignTable()
        {
            QuestDefinition quest = LoadQuest();
            string[] itemIds = { "Catnip", "Carrot", "Minnow", "Clover" };
            int[] counts = { 10, 10, 5, 5 };

            Assert.AreEqual(QuestId, quest.Id);
            Assert.AreEqual(itemIds.Length, quest.EntryCount, "의뢰의 줄 수");
            for (int i = 0; i < itemIds.Length; i++)
            {
                ItemDefinition item = quest.GetItem(i);
                Assert.IsTrue(item != null, "의뢰의 줄에 아이템이 없다: " + itemIds[i]);
                Assert.AreEqual(itemIds[i], item.Id, "의뢰의 줄 순서나 아이템이 다르다");
                Assert.AreEqual(counts[i], quest.GetCount(i), itemIds[i] + " 의 필요 수");
            }

            Assert.AreEqual(QuestCoins, quest.Coins, "의뢰의 재화");
        }

        [Test]
        public void Quest_Items_AreCatalogProduceAndNotAnimalGoods()
        {
            QuestDefinition quest = LoadQuest();
            ItemCatalog catalog = LoadCatalog();

            Assert.LessOrEqual(quest.EntryCount, QuestRowCount, "의뢰의 줄이 게시판 창의 줄보다 많다");
            for (int i = 0; i < quest.EntryCount; i++)
            {
                ItemDefinition item = quest.GetItem(i);
                Assert.IsTrue(item != null, "의뢰의 줄에 아이템이 없다");
                Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없는 아이템이다: " + item.Id);
                Assert.AreSame(found, item, item.Id + " 가 카탈로그의 것과 다른 에셋이다");
                Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");

                // 축사의 산출물은 의뢰를 완수해야 얻는다. 의뢰가 그것을 달라고 하면 끝낼 수 없다.
                Assert.AreNotEqual(EggId, item.Id);
                Assert.AreNotEqual(MilkId, item.Id);
            }
        }

        [Test]
        public void Village_QuestBoard_IsBlockedInteractableAtDesignCell()
        {
            var boardCell = new Vector2Int(BoardCellX, BoardCellY);
            var standingCell = new Vector2Int(BoardCellX, BesideBoardCellY);
            Region region = InstantiateRegion(VillageId);
            try
            {
                QuestBoard[] boards = region.GetComponentsInChildren<QuestBoard>(true);
                Assert.AreEqual(1, boards.Length, "Village 의 게시판 수");
                Assert.AreEqual(boardCell, region.WorldToCell(boards[0].transform.position), "게시판의 칸");

                // 막힌 칸의 대상이다. 고양이는 옆 칸에 서서 쓴다.
                Assert.IsFalse(region.WalkGrid.IsWalkable(boardCell), "게시판의 칸은 걸을 수 없어야 한다");
                Assert.IsTrue(region.TryGetInteractableAt(boardCell, out Interactable found), "게시판의 칸에 상호작용 대상이 없다");
                Assert.AreSame(boards[0], found);

                Transform obstacles = region.transform.Find(ObstaclesPath);
                Assert.IsTrue(obstacles != null, "Village 의 프리팹에 오브젝트가 없다: " + ObstaclesPath);
                TileBase tile = obstacles.GetComponent<Tilemap>().GetTile(new Vector3Int(BoardCellX, BoardCellY, 0));
                Assert.IsTrue(tile != null, "게시판의 칸에 장애물 타일이 없다");
                Assert.AreEqual(QuestBoardTileName, tile.name);

                Assert.IsTrue(region.TryGetDefaultSpawnPosition(out Vector3 spawn), "Village 에 기본 스폰 지점이 없다");
                var path = new List<Vector2Int>();
                Assert.IsTrue(
                    new GridPathfinder().TryFindPath(region.WalkGrid, region.WorldToCell(spawn), standingCell, path),
                    "기본 스폰에서 게시판 아래 칸까지 길이 없다");

                // 옆 칸이 포털이면 다가가다 지역이 바뀐다.
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var neighbour = new Vector2Int(boardCell.x + dx, boardCell.y + dy);
                        Assert.IsFalse(region.TryGetPortalAt(neighbour, out _), "게시판의 옆 칸에 포털이 있다: " + neighbour);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Regions_QuestBoard_ExistsOnlyInVillage()
        {
            string[] regionIds = { VillageId, FarmId, HomeId };
            int[] boardCounts = { 1, 0, 0 };
            for (int i = 0; i < regionIds.Length; i++)
            {
                Region region = InstantiateRegion(regionIds[i]);
                try
                {
                    Assert.AreEqual(
                        boardCounts[i], region.GetComponentsInChildren<QuestBoard>(true).Length, regionIds[i] + " 의 게시판 수");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Village_WalkableCellCount_IsUnchanged()
        {
            Region region = InstantiateRegion(VillageId);
            try
            {
                Assert.AreEqual(VillageWalkableCellCount, CountWalkableCells(region.WalkGrid), "Village 의 걸을 수 있는 칸");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        // 축사의 산출물은 수확물과 같은 종류다: 출하하고 선물한다. 사지 못하고, 가방에 없이 시작하고, 작물을 가리키지 않는다.
        private static void AssertProduct(ItemCatalog catalog, int index, string id, int sellPrice)
        {
            ItemDefinition item = catalog.GetItem(index);
            Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + id);
            Assert.AreEqual(id, item.Id, "카탈로그의 순서나 id 가 다르다");
            Assert.AreEqual(ItemKind.Produce, item.Kind, id + " 의 종류");
            Assert.AreEqual(ProductMaxStack, item.MaxStack, id + " 의 최대 묶음");
            Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");
            Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
            Assert.AreEqual(sellPrice, item.SellPrice, id + " 의 파는 값");
            Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
            Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
            Assert.AreEqual(IconNamePrefix + id, item.Icon.name);

            Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition found), "아이템을 찾지 못했다: " + id);
            Assert.AreSame(item, found, id);
        }

        private static int CountWalkableCells(WalkGrid grid)
        {
            int count = 0;
            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid.IsWalkable(grid.FromIndex(i)))
                {
                    count++;
                }
            }

            return count;
        }

        // 지역 프리팹을 띄운다. 부른 쪽이 finally 에서 DestroyImmediate 한다.
        private static Region InstantiateRegion(string regionId)
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "지역이 없다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, regionId + " 에 프리팹이 없다");
            return Object.Instantiate(definition.Prefab);
        }

        private static QuestDefinition LoadQuest()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestAssetPath);
            Assert.IsTrue(quest != null, "에셋이 없다: " + QuestAssetPath);
            return quest;
        }

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }
    }
}
