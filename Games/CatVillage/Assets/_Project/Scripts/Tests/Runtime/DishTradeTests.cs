using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 요리가 수확물처럼 팔리고 선물되는지를 Game 씬에서 확인한다: 출하 상자에 들어가고, 하루 끝에 제값에 팔리고,
    /// 주민이 취향대로 받고, 핫바에 아이콘과 수가 보이고, 의뢰의 납품은 요리를 가져가지 않는다.
    /// 요리는 저장으로 심는다. 전부 [정지] 다: 출하·대화·납품을 버스의 요청이나 주인의 메서드로 낸다.
    /// </summary>
    public sealed class DishTradeTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string CarrotItemId = "Carrot";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~3 씨앗 여섯 개씩. 심은 것은 칸 4 부터 놓인다.
        private const int HoeSlot = 0;
        private const int WateringCanSlot = 1;
        private const int CatnipSeedsSlot = 2;
        private const int CarrotSeedsSlot = 3;
        private const int FirstExtraSlot = 4;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;

        // 출하하는 가방: Pudding 둘과 FishSkewer 셋.
        private const int BagPuddingCount = 2;
        private const int BagFishSkewerCount = 3;
        private const int BagDishTotal = BagPuddingCount + BagFishSkewerCount;
        private const int DishEarnedCoins =
            PlayModeTestHelpers.PuddingSellPrice * BagPuddingCount
            + PlayModeTestHelpers.FishSkewerSellPrice * BagFishSkewerCount;

        // 안내와 정산의 글자.
        private const string ShippedFiveText = "Shipped 5";
        private const string ShippedFiveLine = "Shipped: 5";
        private const string EarnedDishesLine = "Earned: 369";

        // 대사 (SO_Resident_Mochi 의 값과 같다). 아주 좋아함의 대사는 아이템의 이름을 부르지 않는다.
        private const string MochiLovedGiftBodyLevelZero = "My favorite! My tummy loves you!\nFriendship 0 / 5";

        private const int CarriedCarrotCakeCount = 2;
        private const string CarriedCarrotCakeText = "2";

        // 의뢰 묶음의 Carrot 줄 (Catnip, Carrot, Minnow, Clover 순서의 둘째).
        private const int QuestCarrotEntry = 1;
        private const int CarriedCarrotCount = 2;

        // Farm 의 출하 상자 아래 칸과 Village 의 스폰 Start.
        private readonly Vector2Int _besideBin = new Vector2Int(24, 3);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Ship_BagWithDishes_MovesThemAndKeepsToolsAndSeeds()
        {
            yield return LoadBesideBinWithDishes();
            Assert.AreEqual(0, Economy.ShippedCount, "전제: 상자가 비어 있다");

            RequestShip();

            // 그 호출 안에서 끝난다. 요리는 수확물과 같은 종류라 전부 상자로 간다.
            Assert.AreEqual(BagPuddingCount, Economy.CountShipped(PlayModeTestHelpers.PuddingItemId), "상자의 Pudding");
            Assert.AreEqual(
                BagFishSkewerCount, Economy.CountShipped(PlayModeTestHelpers.FishSkewerItemId), "상자의 FishSkewer");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "출하했는데 Pudding 이 가방에 남았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "출하했는데 FishSkewer 가 가방에 남았다");

            // 도구와 고르지 않은 씨앗은 옮기지 않는다.
            AssertStarterSlots();
            Assert.IsTrue(Notice.IsVisible, "출하했는데 안내가 뜨지 않았다");
            Assert.AreEqual(ShippedFiveText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Sleep_AfterShippingDishes_EarnsDishPrices()
        {
            yield return LoadBesideBinWithDishes();
            RequestShip();
            Assert.AreEqual(BagDishTotal, Economy.ShippedCount, "전제: 요리 다섯이 상자에 들었다");
            Assert.AreEqual(0, Economy.Coins, "전제: 출하만 해서는 재화가 늘지 않는다");

            yield return SleepToSummary();

            string body = SummaryPanel.BodyText;
            int shippedAt = body.IndexOf(ShippedFiveLine, StringComparison.Ordinal);
            int earnedAt = body.IndexOf(EarnedDishesLine, StringComparison.Ordinal);
            Assert.GreaterOrEqual(shippedAt, 0, "정산 본문에 출하 줄이 없다: " + body);
            Assert.Greater(earnedAt, shippedAt, "정산 본문에 수입 줄이 없거나 출하 줄보다 앞에 있다: " + body);
            Assert.AreEqual(DishEarnedCoins, Economy.Coins, "요리가 제값에 팔리지 않았다");

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Gift_LovedDish_GivesLovedPointsAndUnnamedLine()
        {
            yield return LoadInVillage(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, BagPuddingCount)));
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: 10:00 의 Mochi 는 마을에 나와 있다");
            SelectItem(PlayModeTestHelpers.PuddingItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();

            // 요리도 수확물처럼 주기를 누르면 고른 칸에서 하나가 줄고 취향만큼 오른다 (대화의 점수가 앞선다, M10c R1).
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LovedGiftPoints, Residents.GetPoints(MochiId), "Mochi 의 점수");
            Assert.AreEqual(BagPuddingCount - 1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "선물한 것이 하나 줄지 않았다");
            Assert.AreEqual(MochiLovedGiftBodyLevelZero, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_OtherDishes_GiveLikedAndNeutralPoints()
        {
            yield return LoadInVillage(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.HotPotItemId, 1)));
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: 10:00 의 Mochi 는 마을에 나와 있다");
            Assert.IsTrue(IsResidentVisible(NabiId), "전제: 10:00 의 Nabi 는 마을에 나와 있다");

            // Mochi 는 FishSkewer 를 좋아한다.
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            RequestTalk(MochiId);
            yield return GiveInDialogue();

            Assert.AreEqual(PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LikedGiftPoints, Residents.GetPoints(MochiId), "Mochi 의 점수");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "선물한 것이 하나 줄지 않았다");
            yield return CloseDialogue();

            // 주민마다 하루 한 번이라 둘째 요리는 다른 주민에게 준다. Nabi 에게 HotPot 은 보통이다.
            SelectItem(PlayModeTestHelpers.HotPotItemId);
            RequestTalk(NabiId);
            yield return GiveInDialogue();

            Assert.AreEqual(PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.NeutralGiftPoints, Residents.GetPoints(NabiId), "Nabi 의 점수");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.HotPotItemId), "선물한 것이 하나 줄지 않았다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Hotbar_DishStack_ShowsIconAndCount()
        {
            yield return LoadInVillage(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarrotCakeItemId, CarriedCarrotCakeCount)));

            Assert.AreEqual(PlayModeTestHelpers.CarrotCakeItemId, Hotbar.GetItemId(FirstExtraSlot));
            Assert.IsTrue(Hotbar.HasIcon(FirstExtraSlot), "요리의 아이콘이 핫바에 보이지 않는다");
            Assert.AreEqual(CarriedCarrotCakeText, Hotbar.GetCountText(FirstExtraSlot));
        }

        [UnityTest]
        public IEnumerator Deliver_LeavesDishes()
        {
            yield return LoadQuest(
                true,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarrotCakeItemId, 1)),
                0,
                PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0));

            Assert.IsTrue(Quests.Deliver(), "낼 Carrot 이 있는데 납품이 되지 않았다");

            // 납품은 줄의 아이템만 가져간다. 그 아이템으로 만든 요리는 다른 아이템이다.
            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "Carrot 이 가방에 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarrotCakeItemId), "납품이 요리를 가져갔다");
            Assert.AreEqual(CarriedCarrotCount, Quests.GetDelivered(QuestCarrotEntry), "납품한 Carrot 의 수");
        }

        // [정지] 로 Farm 의 상자 아래 칸에서 시작한다: 날 1 10:00, 시작 물품 뒤에 Pudding 둘과 FishSkewer 셋.
        private IEnumerator LoadBesideBinWithDishes()
        {
            return LoadWild(
                true,
                FarmRegionId,
                _besideBin,
                SeededDay,
                SeededMinute,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, BagPuddingCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, BagFishSkewerCount)));
        }

        // [정지] 로 Village 의 Start 에서 시작한다: 날 1 10:00. 대화의 요청은 거리를 보지 않는다.
        private IEnumerator LoadInVillage(string inventoryJson)
        {
            return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, inventoryJson);
        }

        // 시작 물품 네 칸과 끝 칸의 낚싯대가 그대로다.
        private void AssertStarterSlots()
        {
            AssertSlot(HoeSlot, HoeItemId, StarterToolCount);
            AssertSlot(WateringCanSlot, WateringCanItemId, StarterToolCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, StarterToolCount);
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, Bag.GetItemId(index), "칸의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), "칸의 수량");
        }
    }
}
