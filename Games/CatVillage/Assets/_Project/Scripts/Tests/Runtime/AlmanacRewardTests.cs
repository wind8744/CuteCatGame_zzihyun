using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감의 기념 가구를 Game 씬에서 확인한다: 분류의 칸을 다 채우면 Claim 으로 그 분류의 기념 가구를 하나 받는다.
    /// "받았다"는 저장하지 않는다. 가방·출하 상자·집의 어디든 갖고 있으면 Owned 이고, 다 찼는데 갖고 있지 않으면 Ready 다
    /// (0 에 팔리므로 출하한 뒤 다시 받아도 재화가 늘지 않는다). 기념 가구는 도감의 칸이 아니라서 새 항목으로 기록되지 않는다.
    /// "작물이 다 찼다"는 "almanac" 섹션에 작물 여섯을 심은 것이다. 창은 작물 탭(첫 탭)에서 시작한다.
    /// 받기는 버튼의 클릭으로 하고, 가드를 보는 요청만 버스로 직접 낸다. 놓고 줍는 하나만 [흐름] 이고 나머지는 [정지] 다.
    /// </summary>
    public sealed class AlmanacRewardTests : SceneTestBase
    {
        private const string ClaimLabel = "Claim";
        private const string ClaimedLabel = "Claimed";
        private const string HoeItemId = "Hoe";
        private const string ResidentsSectionId = "residents";
        private const string TrophyWord = "Trophy";
        private const string CatnipItemId = "Catnip";
        private const string ShippedOneText = "Shipped 1";
        private const string ShippedOneLine = "Shipped: 1";
        private const string EarnedLabel = "Earned";

        private const int CropCount = 6;
        private const int AllButOneCrop = 5;
        private const int TabCount = 8;

        // 시작 가방의 첫 빈 칸 (도구 둘과 씨앗 둘의 뒤).
        private const int FirstEmptySlot = 4;

        // 가득 찬 가방에서 비우는 칸.
        private const int FreedSlot = 0;

        // 넓힌 집의 단계.
        private const int ExpandedLevel = 1;

        // 친구의 친밀도와, 주민을 만난 날 (받은 적이 없는 날은 0).
        private const int FriendBond = 8;
        private const int NoDay = 0;
        private const int FirstDay = 1;

        // 떠 있던 안내와 기다리던 새 항목 알림을 함께 지우는 시간 (초).
        private const float ClearNoticeSeconds = 10f;

        // 고양이가 서는 칸, 그 옆의 가구를 놓는 칸, 넓힌 집에만 있는 바닥.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _placeCell = new Vector2Int(5, 3);
        private readonly Vector2Int _expandedOnlyFloor = new Vector2Int(10, 3);

        [UnityTest]
        public IEnumerator Incomplete_ClaimIsLocked()
        {
            yield return LoadWithCrops(true, AllButOneCrop, null);

            yield return OpenAlmanac();

            AssertProgress("5/6");
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.CropsTab), "전제: 작물이 다 차지 않았다");
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Complete_ClaimIsReady()
        {
            yield return LoadWithCrops(true, CropCount, null);

            yield return OpenAlmanac();

            AssertProgress("6/6");
            Assert.IsTrue(Almanac.IsComplete(PlayModeTestHelpers.CropsTab), "전제: 작물이 다 찼다");
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "누르기 전에 받았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_AddsTrophyAndShowsNotice()
        {
            yield return LoadWithCrops(true, CropCount, null);
            int coins = Economy.Coins;
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);

            yield return ClickAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "기념 가구가 가방에 하나 들지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.TrophyCropsItemId, Bag.GetItemId(FirstEmptySlot), "첫 빈 칸에 들지 않았다");
            Assert.IsTrue(Notice.IsVisible, "받았는데 안내가 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.KeepsakeNotice, Notice.Text);
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            Assert.IsTrue(Almanac.IsOwned(PlayModeTestHelpers.TrophyCropsItemId), "주인이 가진 것으로 보지 않는다");
            Assert.AreEqual(coins, Economy.Coins, "받았더니 재화가 바뀌었다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_Twice_GivesOne()
        {
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);

            // 같은 프레임에 두 손가락이 누른 것과 같다. 첫 요청이 가진 것으로 바꿔서 둘째는 아무 일도 없다.
            RequestAlmanacClaim();
            RequestAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "두 번 요청해 둘을 받았다");
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);

            // 꺼진 버튼을 눌러도, 프레임이 지난 뒤에 요청해도 그대로다.
            yield return ClickAlmanacClaim();
            RequestAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "받은 뒤에 또 받았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_LockedByCode_GivesNothing()
        {
            yield return LoadWithCrops(true, AllButOneCrop, null);
            int coins = Economy.Coins;
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);
            string[] bag = SnapshotBag();
            Notice.Advance(ClearNoticeSeconds);

            // 꺼진 버튼을 건너뛴 요청이다. 주인이 받을 수 있는가를 다시 본다.
            RequestAlmanacClaim();
            yield return null;

            AssertBagUnchanged(bag, "덜 찬 분류의 요청이 가방을 바꿨다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "덜 찼는데 받았다");
            Assert.AreEqual(coins, Economy.Coins, "재화가 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "덜 찬 분류의 요청에 안내가 떴다: " + Notice.Text);
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_WhileClosed_GivesNothing()
        {
            // 작물이 다 찼고 가방에 자리가 있다. 창만 닫혀 있다 (가드가 없으면 첫 탭의 것이 받아진다).
            yield return LoadWithCrops(true, CropCount, null);
            Assert.IsFalse(AlmanacWindow.IsOpen, "전제: 창이 닫혀 있다");
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.CropsTab), "전제: 받을 수 있다");
            string[] bag = SnapshotBag();
            Notice.Advance(ClearNoticeSeconds);

            RequestAlmanacClaim();

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "닫힌 창의 요청으로 받았다");
            AssertBagUnchanged(bag, "닫힌 창의 요청이 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "닫힌 창의 요청에 안내가 떴다: " + Notice.Text);

            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_BagFull_ShowsBagFullAndStaysReady()
        {
            yield return LoadWithCrops(true, CropCount, PlayModeTestHelpers.FullBagJson(-1));
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            string[] bag = SnapshotBag();

            yield return ClickAlmanacClaim();

            Assert.IsTrue(Notice.IsVisible, "가방이 가득한데 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            AssertBagUnchanged(bag, "넣지 못했는데 가방이 바뀌었다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "가득 찬 가방에 들어갔다");
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);

            // 한 칸을 비우고 다시 누르면 받는다 (받을 수 있는 채로 남아 있었다).
            Assert.IsTrue(Bag.TryRemoveAt(FreedSlot, 1), "전제: 한 칸을 비웠다");
            Assert.AreEqual(0, Bag.GetCount(FreedSlot), "전제: 그 칸이 비었다");
            yield return ClickAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "자리를 낸 뒤에도 받지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.TrophyCropsItemId, Bag.GetItemId(FreedSlot), "비운 칸에 들지 않았다");
            Assert.IsTrue(Notice.IsVisible, "받았는데 안내가 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.KeepsakeNotice, Notice.Text);
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_EmptySelectedSlot_IsDeselectedFirst()
        {
            yield return LoadWithCrops(true, CropCount, null);
            TapSlot(FirstEmptySlot);
            Assert.AreEqual(FirstEmptySlot, Bag.SelectedIndex, "전제: 빈 칸을 골랐다");
            Assert.AreEqual(0, Bag.GetCount(FirstEmptySlot), "전제: 고른 칸이 비어 있다");
            yield return OpenAlmanac();

            yield return ClickAlmanacClaim();

            // 고른 빈 칸에 기념 가구가 들어가 곧바로 "놓을 것을 고른" 채가 되지 않는다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "빈 칸의 선택이 풀리지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "기념 가구가 가방에 하나 들지 않았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_DoesNotRecordTrophyAsEntry()
        {
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 받았다");
            yield return CloseAlmanac();

            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.TrophyCropsItemId), "기념 가구가 도감의 항목으로 기록됐다");

            Saver.SaveNow();

            // 받았다는 것도, 기념 가구라는 항목도 도감의 저장에 없다. 심은 작물은 그대로 있다.
            string saved = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
            StringAssert.Contains(CatnipItemId, saved, "전제: 도감의 저장에 작물이 있다");
            StringAssert.DoesNotContain(TrophyWord, saved, "도감의 저장에 기념 가구가 있다");
        }

        [UnityTest]
        public IEnumerator Trophy_CanBePlacedAndPickedUp()
        {
            yield return LoadWithCrops(false, CropCount, null);
            Time.timeScale = FastTimeScale;
            yield return OpenAlmanac();
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 받았다");
            yield return CloseAlmanac();

            // 다른 가구와 같은 길로 놓인다.
            SelectItem(PlayModeTestHelpers.TrophyCropsItemId);
            Assert.IsTrue(UseCell(_placeCell), "빈 바닥의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "기념 가구가 놓임");

            AssertPiece(_placeCell, PlayModeTestHelpers.TrophyCropsItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "놓았는데 가방에 남아 있다");
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            yield return CloseAlmanac();

            // 무엇을 골랐든 놓인 가구를 탭하면 거둔다.
            SelectItem(HoeItemId);
            Assert.IsTrue(UseCell(_placeCell), "놓인 기념 가구의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 0, "기념 가구를 거둠");

            AssertNoPiece(_placeCell);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "거둔 기념 가구가 가방에 들지 않았다");
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Trophy_PlacedInExpandedRoom_StaysOwnedAfterRelaunch()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                CropsJson(CropCount),
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    ExpandedLevel,
                    PlayModeTestHelpers.PieceJson(
                        PlayModeTestHelpers.TrophyCropsItemId, _expandedOnlyFloor.x, _expandedOnlyFloor.y)));

            // 처음 집의 바닥만 훑으면 이 조각을 놓쳐서 한 번 더 받아진다.
            Assert.IsTrue(IsFloor(DecorSettings.ExpandedLevel, _expandedOnlyFloor), "전제: 넓힌 집의 바닥이다");
            Assert.IsFalse(IsFloor(DecorSettings.BaseLevel, _expandedOnlyFloor), "전제: 처음 집의 바닥이 아니다");
            AssertPiece(_expandedOnlyFloor, PlayModeTestHelpers.TrophyCropsItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 가방에는 없다");

            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            RequestAlmanacClaim();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "집에 놓여 있는데 또 받았다");
            yield return CloseAlmanac();

            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);

            AssertPiece(_expandedOnlyFloor, PlayModeTestHelpers.TrophyCropsItemId);
            Assert.AreEqual(AlmanacClaimState.Owned, Almanac.GetClaimState(PlayModeTestHelpers.CropsTab), "다시 켠 뒤 주인의 답");
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            RequestAlmanacClaim();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "다시 켠 뒤에 또 받았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Trophy_InShippingBin_IsOwned()
        {
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 받았다");
            yield return CloseAlmanac();

            SelectItem(PlayModeTestHelpers.TrophyCropsItemId);
            RequestShip();

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "출하했는데 가방에 남아 있다");
            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.TrophyCropsItemId), "출하 상자에 들지 않았다");
            Assert.IsTrue(Notice.IsVisible, "출하했는데 안내가 뜨지 않았다");
            Assert.AreEqual(ShippedOneText, Notice.Text);

            // 아직 팔리지 않았다. 상자에 있는 동안은 가진 것이다.
            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            RequestAlmanacClaim();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "출하 상자에 있는데 또 받았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Trophy_SoldForZero_BecomesReadyAgain()
        {
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacClaim();
            yield return CloseAlmanac();
            SelectItem(PlayModeTestHelpers.TrophyCropsItemId);
            RequestShip();
            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.TrophyCropsItemId), "전제: 출하 상자에 들었다");
            int coins = Economy.Coins;

            yield return SleepToSummary();

            // 정산에는 출하한 수만 적힌다. 번 것이 없어 수입의 줄은 없다.
            StringAssert.Contains(ShippedOneLine, SummaryPanel.BodyText, "정산에 출하한 수가 없다");
            StringAssert.DoesNotContain(EarnedLabel, SummaryPanel.BodyText, "0 에 팔았는데 수입의 줄이 있다");
            yield return DismissSummary();

            // 0 에 팔린다. 다시 받아도 재화가 늘지 않는다.
            Assert.AreEqual(coins, Economy.Coins, "기념 가구를 팔아 재화가 늘었다");
            Assert.AreEqual(0, Economy.ShippedCount, "하루가 지났는데 상자가 비지 않았다");
            Assert.IsFalse(Almanac.IsOwned(PlayModeTestHelpers.TrophyCropsItemId), "팔린 기념 가구를 가진 것으로 본다");

            yield return OpenAlmanac();
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            yield return ClickAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "다시 받지 못했다");
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            Assert.AreEqual(coins, Economy.Coins, "다시 받았더니 재화가 바뀌었다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_IsPerCategory()
        {
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();

            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            Assert.AreEqual(PlayModeTestHelpers.FishTab, AlmanacWindow.SelectedTab, "전제: 물고기 탭이다");
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);

            // 덜 찬 탭에서 한 요청은 다른 탭의 것을 주지 않는다.
            RequestAlmanacClaim();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "물고기 탭에서 작물의 것을 받았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyFishItemId), "덜 찬 물고기의 것을 받았다");

            yield return ClickAlmanacTab(PlayModeTestHelpers.CropsTab);
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 작물의 것을 받았다");
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);

            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyFishItemId), "작물의 것을 받았더니 물고기의 것도 생겼다");
            yield return ClickAlmanacTab(PlayModeTestHelpers.CropsTab);
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator EveryCategory_GivesItsOwnTrophy()
        {
            // 전부 채운 도감, 친구 셋, 만난 주민 셋. 가방은 비어 있어 여덟이 다 들어간다.
            yield return LoadHome(
                true,
                _homeFloor,
                PlayModeTestHelpers.InventoryJson(-1),
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.FullAlmanacJson(),
                PlayModeTestHelpers.PetsSectionId,
                PlayModeTestHelpers.PetsJson(
                    null,
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FriendBond, NoDay),
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, FriendBond, NoDay),
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, FriendBond, NoDay)),
                ResidentsSectionId,
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson("Mochi", 0, FirstDay, NoDay),
                    PlayModeTestHelpers.ResidentJson("Nabi", 0, FirstDay, NoDay),
                    PlayModeTestHelpers.ResidentJson("Kkami", 0, FirstDay, NoDay)));
            Assert.AreEqual(TabCount, Almanac.CategoryCount, "전제: 분류의 수");
            yield return OpenAlmanac();

            for (int tab = 0; tab < TabCount; tab++)
            {
                string trophyId = PlayModeTestHelpers.TrophyItemIdOf(tab);
                yield return ClickAlmanacTab(tab);
                Assert.AreEqual(tab, AlmanacWindow.SelectedTab, "탭으로 넘어가지 않았다: " + Text(tab));
                Assert.AreEqual(trophyId, AlmanacData.GetCategory(tab).Trophy.Id, "분류의 기념 가구: " + Text(tab));
                Assert.AreEqual(AlmanacClaimState.Ready, AlmanacWindow.ClaimState, "다 찬 탭의 받기: " + Text(tab));

                yield return ClickAlmanacClaim();

                Assert.AreEqual(1, Bag.CountOf(trophyId), "그 탭의 기념 가구를 받지 못했다: " + trophyId);
                Assert.AreEqual(AlmanacClaimState.Owned, AlmanacWindow.ClaimState, "받은 탭의 받기: " + Text(tab));
            }

            // 여덟 가지가 하나씩이다 (어느 탭도 다른 탭의 것을 주지 않았다).
            for (int tab = 0; tab < TabCount; tab++)
            {
                string trophyId = PlayModeTestHelpers.TrophyItemIdOf(tab);
                Assert.AreEqual(1, Bag.CountOf(trophyId), "기념 가구가 하나가 아니다: " + trophyId);
                yield return ClickAlmanacTab(tab);
                AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator TrophyIcon_IsSilhouetteUntilComplete()
        {
            yield return LoadWithCrops(true, AllButOneCrop, null);
            ItemDefinition trophy = AlmanacData.GetCategory(PlayModeTestHelpers.CropsTab).Trophy;
            Assert.IsTrue(trophy != null && trophy.Icon != null, "전제: 작물의 기념 가구와 그 아이콘이 있다");
            Assert.AreEqual(PlayModeTestHelpers.TrophyCropsItemId, trophy.Id, "전제: 작물의 기념 가구");
            yield return OpenAlmanac();

            // 덜 찼으면 같은 그림의 검은 실루엣이다 (알파 1).
            Assert.AreEqual(AlmanacClaimState.Locked, AlmanacWindow.ClaimState, "전제: 잠겨 있다");
            Assert.IsFalse(AlmanacWindow.IsTrophyKnown, "덜 찼는데 기념 가구가 드러났다");
            Assert.AreSame(trophy.Icon, AlmanacWindow.TrophySprite, "잠긴 기념 가구의 그림");
            Assert.AreEqual(new Color(0f, 0f, 0f, 1f), AlmanacWindow.TrophyColor, "잠긴 기념 가구는 검은 실루엣이어야 한다");
            Assert.AreEqual(1f, AlmanacWindow.TrophyColor.a, "실루엣은 알파가 1 이어야 한다");
            yield return CloseAlmanac();

            yield return LoadWithCrops(true, CropCount, null);
            trophy = AlmanacData.GetCategory(PlayModeTestHelpers.CropsTab).Trophy;
            yield return OpenAlmanac();

            Assert.AreEqual(AlmanacClaimState.Ready, AlmanacWindow.ClaimState, "전제: 받을 수 있다");
            Assert.IsTrue(AlmanacWindow.IsTrophyKnown, "다 찼는데 기념 가구가 드러나지 않았다");
            Assert.AreSame(trophy.Icon, AlmanacWindow.TrophySprite, "받을 수 있는 기념 가구의 그림");
            Assert.AreEqual(Color.white, AlmanacWindow.TrophyColor, "받을 수 있는 기념 가구는 제 색이어야 한다");

            yield return ClickAlmanacClaim();

            Assert.AreEqual(AlmanacClaimState.Owned, AlmanacWindow.ClaimState, "전제: 받았다");
            Assert.IsTrue(AlmanacWindow.IsTrophyKnown, "받았는데 기념 가구가 드러나지 않았다");
            Assert.AreSame(trophy.Icon, AlmanacWindow.TrophySprite, "받은 기념 가구의 그림");
            Assert.AreEqual(Color.white, AlmanacWindow.TrophyColor, "받은 기념 가구는 제 색이어야 한다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator OwnedTrophy_InIncompleteCategory_StaysOwned()
        {
            // 분류에 칸이 나중에 더해졌거나 다른 저장이 깨져서, 덜 찼는데 기념 가구를 갖고 있다.
            yield return LoadWithCrops(
                true,
                AllButOneCrop,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TrophyCropsItemId, 1)));
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.CropsTab), "전제: 작물이 다 차지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 가방에 기념 가구가 있다");

            yield return OpenAlmanac();

            // 가진 것이 잠긴 것으로 보이지 않는다.
            AssertProgress("5/6");
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);
            Assert.IsTrue(AlmanacWindow.IsTrophyKnown, "가진 기념 가구가 실루엣이다");
            Assert.AreEqual(Color.white, AlmanacWindow.TrophyColor, "가진 기념 가구는 제 색이어야 한다");

            RequestAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "가진 채로 또 받았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_ShowsKeepsakeAndNoNewEntryNotice()
        {
            yield return LoadWithCrops(true, CropCount, null);
            float noticeSeconds = PlayModeTestHelpers.FindLoadedAsset<GameSettings>().NoticeSeconds;
            yield return OpenAlmanac();
            Notice.Advance(ClearNoticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 떠 있는 안내가 없다");

            yield return ClickAlmanacClaim();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 받았다");
            Assert.IsTrue(Notice.IsVisible, "받았는데 안내가 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.KeepsakeNotice, Notice.Text);

            // 기념 가구는 도감의 칸이 아니다. 그 안내가 내려간 뒤에 새 항목의 알림이 이어지지 않는다.
            Notice.Advance(noticeSeconds);

            Assert.IsFalse(Notice.IsVisible, "기념 가구의 안내 뒤에 다른 안내가 이어졌다: " + Notice.Text);
            yield return CloseAlmanac();
        }

        // 집에서 시작한다: 작물 탭의 앞에서부터 그 수만큼을 아는 도감. 가방이 null 이면 진짜 시작 가방이다.
        private IEnumerator LoadWithCrops(bool isFrozen, int knownCrops, string inventoryJson)
        {
            yield return LoadHome(
                isFrozen, _homeFloor, inventoryJson, PlayModeTestHelpers.AlmanacSectionId, CropsJson(knownCrops));
        }

        // 작물 탭의 앞에서부터 그 수만큼을 아는 "almanac" 섹션.
        private static string CropsJson(int knownCrops)
        {
            string[] crops = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.CropsTab);
            Assert.AreEqual(CropCount, crops.Length, "전제: 작물의 칸의 수");
            var known = new string[knownCrops];
            for (int i = 0; i < knownCrops; i++)
            {
                known[i] = crops[i];
            }

            return PlayModeTestHelpers.AlmanacJson(known);
        }

        // 창과 주인이 같은 답을 내는지 함께 본다: 받기의 상태, 버튼이 켜졌는가, 버튼의 글자.
        private void AssertClaim(AlmanacClaimState expectedState, bool isEnabled, string expectedLabel)
        {
            Assert.AreEqual(expectedState, AlmanacWindow.ClaimState, "창의 받기의 상태");
            Assert.AreEqual(expectedState, Almanac.GetClaimState(AlmanacWindow.SelectedTab), "주인의 받기의 상태");
            Assert.AreEqual(isEnabled, AlmanacWindow.IsClaimEnabled, "받기 버튼이 켜졌는가");
            Assert.AreEqual(expectedLabel, AlmanacWindow.ClaimText, "받기 버튼의 글자");
        }

        // 그 단계의 집에서 그 칸이 바닥인가.
        private bool IsFloor(int level, Vector2Int cell)
        {
            int count = DecorData.GetFloorCellCount(level);
            for (int i = 0; i < count; i++)
            {
                if (DecorData.GetFloorCell(level, i) == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
