using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 출하 상자가 씨앗을 받는 규칙을 Game 씬에서 확인한다 (결정 195): 수확물이 있으면 수확물만 가고, 없으면 한 번 더 물은 뒤 지금 고른 칸의 씨앗 묶음만 상자로 가고
    /// (고르지 않은 씨앗과 도구는 남는다), 하루가 끝나면 사는 값의 절반에 팔리고, 상자의 씨앗이 저장에 실린다.
    /// 씨앗으로 가득 찬 가방에서 한 묶음을 출하하면 칸이 비어 수확할 수 있다. 전부 [정지] 다:
    /// [정지] 에서는 고양이가 상자에 도착하지 못하므로 출하를 버스의 요청으로 낸다.
    /// </summary>
    public sealed class SeedShippingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string EconomySectionId = "economy";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string NoItemId = "";

        private const string CatnipCropId = "Catnip";

        // 안내의 글자.
        private const string NothingToShipText = "Nothing to ship";
        private const string BagFullText = "Bag is full";
        private const string ShippedSixText = "Shipped 6";
        private const string ShippedThreeText = "Shipped 3";

        // 정산 본문에 찍히는 줄: 당근 씨앗 여섯이 파는 값 10 (사는 값 20 의 절반)에 팔린다.
        private const string ShippedSixLine = "Shipped: 6";
        private const string EarnedSixtyLine = "Earned: 60";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2 Catnip 씨앗, 3 Carrot 씨앗, 4~10 빈 칸, 11 낚싯대. 도구는 하나씩, 씨앗은 여섯 개씩이다.
        private const int CarrotSeedsSlot = 3;
        private const int ToolCount = 1;
        private const int SeedCount = 6;
        private const int EmptyCount = 0;

        // 여섯 씨앗 가방(PlayModeTestHelpers.AllSeedsBagJson)에서 호박 씨앗이 든 칸.
        private const int PumpkinSeedsSlot = 4;

        // 가방에 심어 두는 수확물의 수.
        private const int BagCatnipCount = 3;

        // 씨앗의 파는 값 (사는 값 20 의 절반)과, 당근 씨앗 여섯을 판 재화.
        private const int CarrotSeedsSellPrice = 10;
        private const int SixCarrotSeedsCoins = 60;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;

        // BH: Farm 의 출하 상자 바로 아래의 풀밭.
        private readonly Vector2Int _besideBin = new Vector2Int(24, 3);

        // S: Farm 의 흙. N: S 에 닿는 풀밭.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        [UnityTest]
        public IEnumerator ShipRequested_SeedSelectedWithProduce_MovesOnlyProduceThenAsks()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, BagCatnipCount)));
            SelectItem(CarrotSeedsItemId);
            Assert.AreEqual(CarrotSeedsSlot, Bag.SelectedIndex, "전제: 당근 씨앗은 칸 3 에 있다");

            RequestShip();

            // 그 호출 안에서 끝난다. 씨앗을 들고 있어도 수확물만 간다 (결정 195).
            Assert.AreEqual(BagCatnipCount, Economy.CountShipped(CatnipItemId), "수확물이 상자에 들지 않았다");
            Assert.AreEqual(BagCatnipCount, Economy.ShippedCount, "수확물이 아닌 것이 함께 상자에 들었다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "출하한 수확물이 가방에 남았다");
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, SeedCount);
            Assert.AreEqual(CarrotSeedsSlot, Bag.SelectedIndex, "출하했더니 선택이 바뀌었다");
            Assert.AreEqual(ShippedThreeText, Notice.Text);

            // 이어진 누름은 묻기만 하고, 한 번 더 누르면 고른 칸의 묶음만 간다.
            yield return ShipSelected();
            Assert.AreEqual(SeedCount, Economy.CountShipped(CarrotSeedsItemId), "고른 씨앗의 묶음이 상자에 들지 않았다");
            AssertSlot(CarrotSeedsSlot, NoItemId, EmptyCount);
            Assert.AreEqual(CarrotSeedsSlot, Bag.SelectedIndex, "출하했더니 선택이 바뀌었다");
            Assert.IsFalse(Hotbar.HasIcon(CarrotSeedsSlot), "비워진 칸에 아이콘이 남았다");

            // 고르지 않은 씨앗과 도구는 가방에 남는다. M11 S6: 도구는 호미·물뿌리개 대신 끝 칸의 낚싯대로 본다.
            Assert.AreEqual(SeedCount, Bag.CountOf(CatnipSeedsItemId), "고르지 않은 씨앗이 함께 출하됐다");
            Assert.AreEqual(0, Economy.CountShipped(CatnipSeedsItemId), "고르지 않은 씨앗이 상자에 들었다");
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);

            // 상자에 넣었을 뿐 아직 팔리지 않았다.
            Assert.AreEqual(0, Economy.Coins, "출하만 했는데 재화가 늘었다");
            Assert.AreEqual(ShippedSixText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Sleep_SeedsInBin_SellsAtHalfBuyPrice()
        {
            yield return LoadBesideBin(null);
            SelectItem(CarrotSeedsItemId);
            yield return ShipSelected();
            Assert.AreEqual(SeedCount, Economy.ShippedCount, "전제: 씨앗 여섯이 상자에 들었다");

            yield return SleepToSummary();

            // 정산의 출하와 수입은 씨앗을 포함해 센다. 씨앗 하나는 사는 값의 절반이다.
            StringAssert.Contains(ShippedSixLine, SummaryPanel.BodyText);
            StringAssert.Contains(EarnedSixtyLine, SummaryPanel.BodyText);
            yield return DismissSummary();

            Assert.AreEqual(SeedCount * CarrotSeedsSellPrice, Economy.Coins, "씨앗이 반값 x 수에 팔리지 않았다");
            Assert.AreEqual(0, Economy.ShippedCount, "팔았는데 상자가 비지 않았다");
            Assert.AreEqual(
                SixCarrotSeedsCoins.ToString(CultureInfo.InvariantCulture), CoinsDisplay.Text, "번 재화가 HUD 에 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator ShipRequested_ToolSelected_MovesOnlyProduce()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, BagCatnipCount)));
            // M11 S6: 호미 대신 낚싯대를 고른다. 출하하지 않는 도구라는 것은 같다.
            SelectRod();

            RequestShip();

            // 도구를 골랐으면 수확물만 간다. 도구도 씨앗도 가방에 남는다.
            Assert.AreEqual(BagCatnipCount, Economy.ShippedCount, "수확물만 상자에 들어야 한다");
            Assert.AreEqual(BagCatnipCount, Economy.CountShipped(CatnipItemId), "상자의 수확물");
            Assert.AreEqual(0, Economy.CountShipped(PlayModeTestHelpers.RodItemId), "도구가 상자에 들었다");
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(SeedCount, Bag.CountOf(CatnipSeedsItemId), "고르지 않은 씨앗이 함께 출하됐다");
            Assert.AreEqual(SeedCount, Bag.CountOf(CarrotSeedsItemId), "고르지 않은 씨앗이 함께 출하됐다");
            Assert.AreEqual(ShippedThreeText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator ShipRequested_ToolSelectedWithoutProduce_ShowsNothingToShip()
        {
            // M11 S6: 물뿌리개 대신 낚싯대를 고른다. 출하하지 않는 도구라는 것은 같다.
            yield return LoadBesideBin(null);
            SelectRod();
            string bagBefore = Bag.CaptureState();

            RequestShip();

            // 도구는 고른 칸이어도 가지 않는다. 옮긴 것이 하나도 없다.
            Assert.AreEqual(0, Economy.ShippedCount, "옮길 것이 없는데 상자에 무언가 들었다");
            Assert.AreEqual(bagBefore, Bag.CaptureState(), "옮길 것이 없는데 가방이 바뀌었다");
            Assert.IsTrue(Notice.IsVisible, "옮길 것이 없다는 안내가 뜨지 않았다");
            Assert.AreEqual(NothingToShipText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator ShipRequested_SeedSelectedInSeedOnlyBag_AsksThenShowsShippedCount()
        {
            yield return LoadBesideBin(null);
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "전제: 가방에 수확물이 없다");
            SelectItem(CatnipSeedsItemId);

            yield return ShipSelected();

            // 수확물이 없어도 고른 씨앗이 갔으므로 옮긴 수를 알린다.
            Assert.AreEqual(SeedCount, Economy.CountShipped(CatnipSeedsItemId), "고른 씨앗의 묶음이 상자에 들지 않았다");
            Assert.AreEqual(SeedCount, Economy.ShippedCount, "상자에 든 수의 합");
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "출하한 씨앗이 가방에 남았다");
            Assert.AreEqual(SeedCount, Bag.CountOf(CarrotSeedsItemId), "고르지 않은 씨앗이 함께 출하됐다");
            Assert.IsTrue(Notice.IsVisible, "출하했는데 안내가 뜨지 않았다");
            Assert.AreEqual(ShippedSixText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Relaunch_SeedsInBin_KeepsBinAndSellsThatNight()
        {
            yield return LoadBesideBin(null);
            SelectItem(CarrotSeedsItemId);
            yield return ShipSelected();
            Assert.IsTrue(Saver.SaveNow(), "세이브 파일을 쓰지 못했다");

            // 디스크의 섹션에 씨앗의 항목이 수확물과 같은 모양으로 적힌다.
            Assert.AreEqual(
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, SeedCount)),
                PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(SeedCount, Economy.CountShipped(CarrotSeedsItemId), "껐다 켠 뒤 상자의 씨앗이 사라졌다");
            Assert.AreEqual(SeedCount, Economy.ShippedCount, "껐다 켠 뒤 상자에 든 수의 합");
            Assert.AreEqual(0, Bag.CountOf(CarrotSeedsItemId), "껐다 켠 뒤 출하한 씨앗이 가방에 돌아왔다");

            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.AreEqual(SixCarrotSeedsCoins, Economy.Coins, "이어 한 뒤의 밤에 상자의 씨앗이 팔리지 않았다");
        }

        [UnityTest]
        public IEnumerator ShipRequested_SeedFromBagFullOfSeeds_FreesSlotForHarvest()
        {
            // 열두 칸이 도구 둘, 씨앗 여섯 가지, 낚싯대 넷으로 찬 가방과, 다 자란 Catnip 하나.
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(
                    0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, CatnipDays, Dry)),
                PlayModeTestHelpers.AllSeedsBagJson(),
                null);
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                Assert.Greater(Bag.GetCount(i), 0, "전제: 가방에 빈 칸이 없다");
            }

            // 수확물이 들어갈 칸이 없다. 탭은 받아들여지지만 밭도 가방도 그대로다.
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(BagFullText, Notice.Text);
            Assert.AreEqual(CatnipCropId, PlotAt(FarmRegionId, _soil).CropId, "가방이 가득 찼는데 작물이 사라졌다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "가방이 가득 찼는데 수확물이 들어왔다");

            // 씨앗 한 묶음을 골라 출하하면 그 칸이 빈다.
            SelectItem(PumpkinSeedsItemId);
            Assert.AreEqual(PumpkinSeedsSlot, Bag.SelectedIndex, "전제: 호박 씨앗은 칸 4 에 있다");
            yield return ShipSelected();
            Assert.AreEqual(ShippedSixText, Notice.Text);
            AssertSlot(PumpkinSeedsSlot, NoItemId, EmptyCount);
            Assert.AreEqual(SeedCount, Economy.CountShipped(PumpkinSeedsItemId), "고른 씨앗의 묶음이 상자에 들지 않았다");

            // 이제 수확된다. 수확물은 비워진 칸에 놓인다.
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).HasCrop, "칸이 비었는데 수확되지 않았다");
            AssertSlot(PumpkinSeedsSlot, CatnipItemId, 1);
        }

        // [정지] 로 Farm 을 불러온다: 고양이는 상자 아래 칸(BH), 밭은 비어 있고 재화는 0, 상자는 비어 있다.
        // inventoryJson 이 null 이면 시작 물품이다.
        private IEnumerator LoadBesideBin(string inventoryJson)
        {
            return LoadGameWithEconomy(
                true, FarmRegionId, _besideBin, PlayModeTestHelpers.FarmJson(0), inventoryJson, null);
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            string slot = "가방의 칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, Bag.GetItemId(index), slot + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), slot + " 의 수량");
        }
    }
}
