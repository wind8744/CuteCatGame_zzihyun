using UnityEditor;
using CatGames.CatVillage.Data;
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

        private static ItemCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            return catalog;
        }
    }
}
