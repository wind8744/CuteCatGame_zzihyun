using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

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
        private const string ResidentsSectionId = "residents";
        private const string TrophyWord = "Trophy";
        private const string CatnipItemId = "Catnip";
        private const string ShippedOneLine = "Shipped: 1";

        // 저장의 글자에서 받을 자격의 목록 (S18).
        private const string NoEarnedText = "\"_earned\":[]";
        private const string CropsEarnedText = "\"_earned\":[\"TrophyCrops\"]";

        // 지금의 도감의 버전 (2) 보다 새 버전과, 자격의 목록이 없던 버전.
        private const int NewerAlmanacVersion = 3;
        private const int LegacyAlmanacVersion = 1;
        private const int FirstSectionVersion = 1;
        private const string NewerSectionPattern = "\\[SaveSystem\\] NewerSection";

        private const int CropCount = 6;
        private const int AllButOneCrop = 5;
        private const int TabCount = 8;

        // 시작 가방의 첫 빈 칸 (씨앗 둘의 뒤. M11 S7: 괭이와 물뿌리개가 없다).
        private const int FirstEmptySlot = 2;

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

        // 씬이 뜬 직후 (Start 앞) 의 훅이 남기는 것.
        private bool _hookRan;
        private string _capturedBeforeStart;
        private bool _savedBeforeStart;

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
            // 기념 가구의 이름은 자격의 줄에만 있다 (다 채웠다는 것이고, 받았는가는 가방과 집이 안다. S18).
            string saved = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
            StringAssert.Contains(CatnipItemId, saved, "전제: 도감의 저장에 작물이 있다");
            StringAssert.EndsWith(CropsEarnedText + "}", saved, "자격의 줄이 저장의 끝에 있지 않다");
            StringAssert.DoesNotContain(
                TrophyWord, saved.Substring(0, saved.Length - CropsEarnedText.Length), "도감의 항목이나 선물에 기념 가구가 있다");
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

            // 무엇을 골랐든 놓인 가구를 탭하면 거둔다. M11 S6: 호미 대신 낚싯대를 고른다 (가구가 아닌 도구).
            SelectRod();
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
        public IEnumerator Trophy_SelectedAtTheBox_IsNotShipped()
        {
            // M10h S8: 팔아서 0 인 것은 상자가 받지 않는다. 그 전에는 한 번 물은 뒤 값 없이 가져갔다.
            yield return LoadWithCrops(true, CropCount, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 받았다");
            yield return CloseAlmanac();

            SelectItem(PlayModeTestHelpers.TrophyCropsItemId);
            using (var asked = new EventLog<ShipConfirmChanged>())
            {
                yield return WaitForShipConfirmGap();
                RequestShip();
                yield return WaitForShipConfirmGap();
                RequestShip();
                Assert.AreEqual(0, asked.Count, "기념 가구를 팔지 물었다");
            }

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "기념 가구가 가방에서 빠졌다");
            Assert.AreEqual(0, Economy.ShippedCount, "기념 가구가 상자에 들었다");
            Assert.AreEqual(AlmanacClaimState.Owned, Almanac.GetClaimState(PlayModeTestHelpers.CropsTab));
        }

        [UnityTest]
        public IEnumerator Trophy_InShippingBin_IsOwned()
        {
            // 이제 상자가 받지 않으므로 (M10h S8) 예전 빌드에서 넣어 둔 저장으로 세운다.
            yield return LoadWithTrophyInBin();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyCropsItemId), "전제: 가방에는 없다");
            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.TrophyCropsItemId), "전제: 출하 상자에 들어 있다");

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
            // 이제 상자가 받지 않으므로 (M10h S8) 예전 빌드에서 넣어 둔 저장으로 세운다: 그 상자는 전처럼 0 에 팔린다.
            yield return LoadWithTrophyInBin();
            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.TrophyCropsItemId), "전제: 출하 상자에 들었다");
            int coins = Economy.Coins;

            yield return SleepToSummary();

            // 정산에는 출하한 수만 적힌다. 번 것이 없어 재화의 자리는 없다.
            StringAssert.Contains(ShippedOneLine, SummaryText, "정산에 출하한 수가 없다");
            Assert.AreEqual(string.Empty, SummaryCoins, "0 에 팔았는데 번 재화가 있다");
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

        [UnityTest]
        public IEnumerator LegacySave_TabsCompleteByOldCells_UnclaimedTrophiesStayClaimable()
        {
            // S18 (code2): M11a 의 저장에서 목장 (달걀, 우유) 과 요리 (여섯) 를 다 채우고 받지 않은 기념 가구.
            // M11b 가 그 분류에 칸을 더해도 (목장 2 → 5, 요리 6 → 8) 이미 받을 수 있던 것은 잠기지 않는다.
            yield return LoadHomeWithLegacyAlmanac(_homeFloor, null, OldRanchAndDishesJson());
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.RanchTab), "전제: 지금의 칸으로는 목장이 덜 찼다");
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.DishesTab), "전제: 지금의 칸으로는 요리가 덜 찼다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.RanchTab);
            AssertProgress("2/5");
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyRanchItemId), "그때 다 채운 목장의 기념 가구를 받지 못했다");
            AssertClaim(AlmanacClaimState.Owned, false, ClaimedLabel);

            yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);
            AssertProgress("6/8");
            AssertClaim(AlmanacClaimState.Ready, true, ClaimLabel);
            yield return ClickAlmanacClaim();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TrophyDishesItemId), "그때 다 채운 요리의 기념 가구를 받지 못했다");

            // 그때에도 덜 찼던 분류는 그대로 잠겨 있다.
            yield return ClickAlmanacTab(PlayModeTestHelpers.CropsTab);
            AssertClaim(AlmanacClaimState.Locked, false, ClaimLabel);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator LegacySave_Entitlement_IsSavedAndSurvivesRelaunch()
        {
            // 받지 않은 채로 저장하고 다시 켠다: 다시 쓴 파일은 버전 2 라 "그때의 칸"으로 다시 보지 않는다. 자격이 파일에 적혀 있어야 남는다.
            string oldJson = OldRanchAndDishesJson();
            yield return LoadHomeWithLegacyAlmanac(_homeFloor, null, oldJson);
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "전제: 읽은 직후의 목장");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacJsonWithEarned(
                    oldJson, PlayModeTestHelpers.TrophyRanchItemId, PlayModeTestHelpers.TrophyDishesItemId),
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "기록은 그대로고 자격 둘이 분류의 순서로 붙어야 한다");
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacSectionVersion,
                PlayModeTestHelpers.ReadSectionVersion(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "다시 쓴 도감의 버전");

            yield return Relaunch(SceneNames.Game);

            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "다시 켜니 목장의 자격이 사라졌다");
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "다시 켜니 요리의 자격이 사라졌다");
            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.CropsTab), "덜 찬 작물의 자격이 생겼다");
        }

        [UnityTest]
        public IEnumerator LegacySave_OldCellsNotAllFilled_StaysLocked()
        {
            // 그때의 칸으로도 덜 찼던 분류 (달걀만, 요리 다섯) 는 자격이 생기지 않는다.
            string[] dishes = OldDishIds();
            var known = new List<string> { PlayModeTestHelpers.EggItemId };
            for (int i = 0; i < dishes.Length - 1; i++)
            {
                known.Add(dishes[i]);
            }

            yield return LoadHomeWithLegacyAlmanac(_homeFloor, null, PlayModeTestHelpers.AlmanacJson(known.ToArray()));

            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "달걀만 아는 목장");
            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "다섯만 아는 요리");
        }

        [UnityTest]
        public IEnumerator LegacySave_SavedBeforeTheEntitlementIsFilled_KeepsTheOldSectionOnDisk()
        {
            // S18 재리뷰: 버전 1 의 도감을 읽은 뒤 Start 가 그때의 자격을 채우기 전에 저장이 돌면 (씬이 뜬 직후: Awake 와 OnEnable 은 끝났고
            // Start 는 아직이다) 도감은 섹션을 쓰지 않는다. 파일에는 버전 1 의 글자가 그대로 남는다.
            // 자격이 빈 버전 2 로 굳으면, 그대로 꺼졌다 켜졌을 때 "그때의 칸"으로 다시 보지 않아 받을 수 있던 기념 가구가 잠긴다.
            string oldJson = OldRanchAndDishesJson();
            _hookRan = false;
            _capturedBeforeStart = null;
            _savedBeforeStart = false;
            SceneManager.sceneLoaded += OnSceneLoadedSaveBeforeStart;
            try
            {
                yield return LoadHomeWithLegacyAlmanac(_homeFloor, null, oldJson);
            }
            finally
            {
                SceneManager.sceneLoaded -= OnSceneLoadedSaveBeforeStart;
            }

            Assert.IsTrue(_hookRan, "Game 씬이 뜰 때 훅이 불리지 않았다");
            Assert.AreEqual(string.Empty, _capturedBeforeStart, "자격을 채우기 전의 캡처가 섹션을 썼다");
            Assert.IsTrue(_savedBeforeStart, "전제: 그때의 저장이 파일을 썼다 (다른 섹션은 적힌다)");
            Assert.AreEqual(
                oldJson, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId), "파일의 도감이 바뀌었다");
            Assert.AreEqual(
                LegacyAlmanacVersion,
                PlayModeTestHelpers.ReadSectionVersion(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "파일의 도감의 버전이 올랐다");

            // 그 파일인 채로 꺼졌다 켜진다 (채운 뒤의 저장이 없었다): 자격이 그대로 생긴다.
            yield return Relaunch(SceneNames.Game);
            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "다시 켜니 목장의 자격이 사라졌다");
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "다시 켜니 요리의 자격이 사라졌다");

            // 채운 뒤의 저장은 버전 2 고 자격 둘이 붙는다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacJsonWithEarned(
                    oldJson, PlayModeTestHelpers.TrophyRanchItemId, PlayModeTestHelpers.TrophyDishesItemId),
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId));
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacSectionVersion,
                PlayModeTestHelpers.ReadSectionVersion(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId));
        }

        [UnityTest]
        public IEnumerator CurrentSectionThatThrows_OldCellsOwned_IsNotJudgedByOldCells()
        {
            // S18 재리뷰: 버전 2 의 섹션이 읽다가 던지면 (겹친 줄) 빈 장부에서 시작하고 켤 때의 훑기가 가방의 달걀과 우유를 기록한다.
            // 그때의 칸 (달걀, 우유) 으로는 목장이 다 찼지만, 버전 2 의 저장은 지금의 칸으로만 본다: 자격이 생기지 않는다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadHome(
                true, _homeFloor, EggAndMilkBagJson(), PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    new[] { PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.MilkItemId, PlayModeTestHelpers.EggItemId }));

            AssertOldRanchCellsKnownButLocked("던진 버전 2 의 섹션");
        }

        [UnityTest]
        public IEnumerator LegacySectionThatThrows_OldCellsOwned_IsStillJudgedByOldCells()
        {
            // 버전은 읽기 전에 정해진다: 버전 1 의 섹션은 읽다가 던져도 버전 1 의 저장이다. 빈 장부에서 시작해 훑기가 채운 것 (가방의 달걀과 우유) 을
            // 그때의 칸으로 본다. M11a 의 빌드도 같은 파일에서 같은 훑기로 목장이 다 찼다고 보였다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadHomeWithLegacyAlmanac(
                _homeFloor, EggAndMilkBagJson(),
                PlayModeTestHelpers.AlmanacJson(
                    new[] { PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.MilkItemId, PlayModeTestHelpers.EggItemId }));

            Assert.AreEqual(2, Almanac.GetProgress(PlayModeTestHelpers.RanchTab), "전제: 훑기가 달걀과 우유를 기록했다");
            Assert.AreEqual(AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "던진 버전 1 의 섹션의 목장");
            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "덜 찬 요리의 자격이 생겼다");
        }

        [UnityTest]
        public IEnumerator NewerSection_OldCellsOwned_IsNotJudgedByOldCells()
        {
            // 더 새 버전이 쓴 섹션은 SaveSystem 이 복원을 부르지 않는다. 버전을 모르는 채로 그때의 칸의 규칙을 쓰지 않는다.
            FreezeTime();
            var saves = new SaveSystem(SaveDirectory, () => Now);
            saves.Register(new TestSaveable("clock", FirstSectionVersion, PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute)));
            saves.Register(
                new TestSaveable(
                    "world", FirstSectionVersion, PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.HomeRegionId, _homeFloor.x, _homeFloor.y)));
            saves.Register(new TestSaveable("inventory", PlayModeTestHelpers.InventorySectionVersion, EggAndMilkBagJson()));
            saves.Register(new TestSaveable(PlayModeTestHelpers.AlmanacSectionId, NewerAlmanacVersion, OldRanchAndDishesJson()));
            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");

            LogAssert.Expect(LogType.Error, new Regex(NewerSectionPattern));
            yield return Relaunch(SceneNames.Game);

            AssertOldRanchCellsKnownButLocked("더 새 버전의 섹션");
        }

        [UnityTest]
        public IEnumerator NoSection_OldCellsOwned_IsNotJudgedByOldCells()
        {
            // 도감의 섹션이 없는 저장 (도감이 생기기 전의 빌드) 은 그때의 칸으로 "다 찼다"를 보인 적이 없다. 지금의 칸으로 본다.
            yield return LoadHome(true, _homeFloor, EggAndMilkBagJson());

            AssertOldRanchCellsKnownButLocked("도감의 섹션이 없는 저장");
        }

        [UnityTest]
        public IEnumerator CurrentSave_OnlyOldCellsFilled_IsLocked()
        {
            // 버전 2 의 저장 (M11b 에서 시작한 진행) 은 지금의 칸으로 본다: 달걀과 우유만으로는 목장의 기념 가구를 받지 못한다.
            yield return LoadHome(true, _homeFloor, null, PlayModeTestHelpers.AlmanacSectionId, OldRanchAndDishesJson());

            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "지금의 저장의 덜 찬 목장");
            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "지금의 저장의 덜 찬 요리");
        }

        [UnityTest]
        public IEnumerator Complete_DuringPlay_WritesTheEntitlement()
        {
            // 다 채운 순간의 자격도 적힌다 (뒤의 마일스톤이 칸을 더해도 남게).
            yield return LoadWithCrops(true, AllButOneCrop, null);
            string[] crops = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.CropsTab);
            Saver.SaveNow();
            StringAssert.Contains(
                NoEarnedText, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId), "전제: 아직 자격이 없다");

            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(crops[CropCount - 1], out ItemDefinition last), "카탈로그에 마지막 작물이 없다");
            Assert.IsTrue(Bag.TryAdd(last, 1), "마지막 작물이 가방에 들지 않았다");
            Saver.SaveNow();

            StringAssert.Contains(
                CropsEarnedText, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId), "다 채운 작물의 자격이 적히지 않았다");
        }

        // 씬이 뜬 직후 (모든 Awake 와 OnEnable 의 뒤, 어느 Start 보다 앞) 에 도감의 캡처를 받아 두고 저장을 한 번 돌린다.
        private void OnSceneLoadedSaveBeforeStart(Scene scene, LoadSceneMode mode)
        {
            if (_hookRan || scene.name != SceneNames.Game)
            {
                return;
            }

            _hookRan = true;
            AlmanacController almanac = Object.FindAnyObjectByType<AlmanacController>();
            _capturedBeforeStart = almanac != null ? almanac.CaptureState() : null;
            _savedBeforeStart = Services.Get<SaveSystem>().Save();
        }

        // 시작 가방에 달걀과 우유 (M11a 의 목장의 두 칸) 를 더한 가방.
        private static string EggAndMilkBagJson()
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1));
        }

        // 가방의 달걀과 우유가 훑기로 기록됐지만 (그때의 칸으로는 목장이 다 찼다) 목장의 자격은 없고, 저장에도 적히지 않는다.
        private void AssertOldRanchCellsKnownButLocked(string when)
        {
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.EggItemId), "전제: 훑기가 달걀을 기록했다 (" + when + ")");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MilkItemId), "전제: 훑기가 우유를 기록했다 (" + when + ")");
            Assert.AreEqual(2, Almanac.GetProgress(PlayModeTestHelpers.RanchTab), "전제: 목장의 진행 (" + when + ")");
            Assert.AreEqual(
                AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), when + " 에 그때의 칸으로 자격을 줬다");

            Saver.SaveNow();
            StringAssert.Contains(
                NoEarnedText, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId), when + " 의 자격이 저장에 적혔다");
        }

        // M11a 의 목장의 두 칸과 요리의 여섯 칸을 다 아는 버전 1 모양의 "almanac" JSON.
        private static string OldRanchAndDishesJson()
        {
            var known = new List<string> { PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.MilkItemId };
            known.AddRange(OldDishIds());
            return PlayModeTestHelpers.AlmanacJson(known.ToArray());
        }

        // M11a 의 요리의 여섯 칸.
        private static string[] OldDishIds()
        {
            return new[]
            {
                PlayModeTestHelpers.FishSkewerItemId, PlayModeTestHelpers.SaladItemId, PlayModeTestHelpers.HotPotItemId,
                PlayModeTestHelpers.PuddingItemId, PlayModeTestHelpers.CatnipCookieItemId, PlayModeTestHelpers.CarrotCakeItemId,
            };
        }

        // 집에서 시작한다: 작물 탭의 앞에서부터 그 수만큼을 아는 도감. 가방이 null 이면 진짜 시작 가방이다.
        // 작물의 탭을 다 채웠고, 받은 기념 가구가 출하 상자에 들어 있는 저장 (상자가 값이 없는 것도 받던 빌드의 것).
        private IEnumerator LoadWithTrophyInBin()
        {
            yield return LoadHome(
                true, _homeFloor, null, PlayModeTestHelpers.AlmanacSectionId, CropsJson(CropCount),
                "economy", PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TrophyCropsItemId, 1)));
        }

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
