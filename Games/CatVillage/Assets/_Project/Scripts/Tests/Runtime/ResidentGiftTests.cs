using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 주민에게 주는 선물을 Game 씬에서 확인한다: 말을 걸면 대화가 되고, 수확물을 들었으면 대사 창의 "주기" 를 누른 순간 하나가 줄고 취향만큼 호감도가 오른다.
    /// 주민마다 하루 한 번이다. 그날 이미 받았거나 고른 것이 수확물이 아니면 주기 버튼이 없다. 표시가 없는 테스트는 [정지] 다.
    /// 준비는 시작 물품 뒤에 Pumpkin 2, Catnip 1, Carrot 1 을 든 가방이다 (여덟 칸이 다 찬다).
    /// </summary>
    public sealed class ResidentGiftTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";

        // 가방에 든 수. 도구는 하나, 씨앗은 여섯 개다.
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int CarriedPumpkinCount = 2;
        private const int CarriedCatnipCount = 1;
        private const int CarriedCarrotCount = 1;

        // 선물 가방에서 Catnip 이 든 칸 (시작 네 칸 뒤의 둘째).
        private const int CatnipSlot = 5;

        // 대사 (SO_Resident_Mochi 의 값과 같다).
        private const string MochiLovedGiftBodyLevelZero = "My favorite! My tummy loves you!\nFriendship 0 / 5";
        private const string MochiLovedGiftBodyLevelOne = "My favorite! My tummy loves you!\nFriendship 1 / 5";
        private const string MochiLovedGiftBodyLevelFive = "My favorite! My tummy loves you!\nFriendship 5 / 5";
        private const string MochiLikedGiftBodyStart = "Yum! That hits the spot.\n";
        private const string MochiNeutralGiftBodyStart = "Oh, thanks. I'll nibble on it.\n";
        private const string MochiLevelZeroOddBody = "Mmm... is it snack time yet?\nFriendship 0 / 5";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int NeverReceivedDay = 0;

        // 일어나는 시각과 세 마리가 다 집 안인 시각.
        private const int WakeMinute = 360;
        private const int NightMinute = 1380;

        // 아주 좋아하는 선물과 그날의 첫 대화를 함께 받은 점수, 이틀 연달아 대화하고 아주 좋아하는 선물을 받은 점수,
        // 대화와 좋아하는 선물을 함께 받은 점수. M10c R1 부터 선물은 대화 창의 "주기" 로 건네므로 선물에는 언제나 그날의 첫 대화가 앞선다.
        private const int LovedGiftAndTalkPoints = PlayModeTestHelpers.LovedGiftPoints + PlayModeTestHelpers.TalkPoints;
        private const int TwoLovedGiftsAndTalksPoints = 2 * LovedGiftAndTalkPoints;
        private const int TalkAndLikedGiftPoints = PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LikedGiftPoints;

        // 12번: 선물 하나로 상한을 넘는 점수.
        private const int PointsNearCap = 480;

        // M10e S3: 단계 0 의 끝 가까이 (대화 하나로는 그대로, 아주 좋아하는 선물로 1 단계) 와 대화 하나로 1 단계가 되는 점수.
        private const int PointsBelowLevelOne = 10;
        private const int PointsOneTalkBelowLevelOne = 95;
        private const int LevelOne = 1;
        private const int MaxLevel = 5;

        // Village 의 스폰 Start.
        private readonly Vector2Int _start = new Vector2Int(7, 2);

        // Mochi 의 아침 칸과, 거기서 세 칸·네 칸 오른쪽, 길에서 처음 닿는 칸.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _threeRightOfMochi = new Vector2Int(11, 16);
        private readonly Vector2Int _fourRightOfMochi = new Vector2Int(12, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        [UnityTest]
        public IEnumerator Gift_LovedProduce_GiveTakesOneAndAddsEightyPoints()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);

            // M10c R1: 말을 걸면 대화만 한다. 선물은 대사 창의 "주기" 를 누른 순간이다 (든 것의 그림이 버튼에 있다).
            RequestTalk(MochiId);
            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "주기를 누르기 전에 가방에서 빠졌다");
            AssertFriendship(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay);
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "수확물을 들었는데 주기 버튼이 없다");
            Assert.AreSame(Bag.SelectedItem.Icon, DialoguePanel.SecondaryIcon, "주기 버튼에 든 것의 그림이 없다");

            yield return GiveInDialogue();
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "선물한 것이 하나 줄지 않았다");
            AssertFriendship(MochiId, LovedGiftAndTalkPoints, FirstDay, FirstDay);
            Assert.AreEqual(MochiLovedGiftBodyLevelZero, DialoguePanel.BodyText);
            Assert.AreEqual(MochiId, DialoguePanel.TitleText);
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "건넨 뒤에도 주기 버튼이 남았다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_CloseWithoutGiving_KeepsBagAndOnlyTalks()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "전제: 주기 버튼이 보인다");
            yield return CloseDialogue();

            // 주기를 누르지 않고 닫았다. 선물은 없고, 그날의 선물 기회도 그대로다.
            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "주지 않았는데 가방에서 빠졌다");
            AssertFriendship(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay);

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "그날 선물하지 않았으니 다시 말을 걸면 주기가 보인다");
            yield return GiveInDialogue();
            AssertFriendship(MochiId, LovedGiftAndTalkPoints, FirstDay, FirstDay);
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_LikedProduce_AddsFortyPoints()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(CarrotItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "선물한 것이 하나 줄지 않았다");
            Assert.AreEqual(TalkAndLikedGiftPoints, Residents.GetPoints(MochiId));
            StringAssert.StartsWith(MochiLikedGiftBodyStart, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_NeutralProduce_AddsTwentyPoints()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(CatnipItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "선물한 것이 하나 줄지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.NeutralGiftPoints, Residents.GetPoints(MochiId));
            StringAssert.StartsWith(MochiNeutralGiftBodyStart, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_SecondGiftSameDay_NoGiveButtonAndKeepsBag()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();
            yield return CloseDialogue();

            // 수확물을 고른 채로 다시 말을 건다. 그날 이미 받았으므로 주기 버튼이 없고 평소의 대화가 된다.
            RequestTalk(MochiId);
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "그날 이미 받았는데 주기 버튼이 보인다");
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "그날의 두 번째 선물이 가방에서 빠졌다");
            AssertFriendship(MochiId, LovedGiftAndTalkPoints, FirstDay, FirstDay);
            Assert.AreEqual(MochiLevelZeroOddBody, DialoguePanel.BodyText);
            yield return CloseDialogue();

            RequestTalk(MochiId);
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId), "그날의 세 번째 요청이 점수를 줬다");
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "그날의 세 번째 요청이 가방을 바꿨다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_NextDay_IsAcceptedAgain()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();
            yield return CloseDialogue();

            Cycle.SetTime(SecondDay, WakeMinute);
            RequestTalk(MochiId);
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(PumpkinItemId), "다음 날의 선물이 가방에서 빠지지 않았다");
            Assert.AreEqual(TwoLovedGiftsAndTalksPoints, Residents.GetPoints(MochiId));
            Assert.AreEqual(SecondDay, Residents.GetLastGiftDay(MochiId), "선물을 받은 날");
            Assert.AreEqual(MochiLovedGiftBodyLevelOne, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_SameDayToTwoResidents_EachAcceptsOnce()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId), MochiId + " 의 점수");
            yield return CloseDialogue();

            // 하루 한 번은 주민마다 따로 센다. Nabi 는 Pumpkin 을 좋아한다.
            SelectItem(PumpkinItemId);
            RequestTalk(NabiId);
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(PumpkinItemId), "두 번째 주민에게 준 선물이 가방에서 빠지지 않았다");
            Assert.AreEqual(TalkAndLikedGiftPoints, Residents.GetPoints(NabiId), NabiId + " 의 점수");
            Assert.AreEqual(FirstDay, Residents.GetLastGiftDay(MochiId), MochiId + " 가 선물을 받은 날");
            Assert.AreEqual(FirstDay, Residents.GetLastGiftDay(NabiId), NabiId + " 가 선물을 받은 날");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator GiftAndTalk_SameDayEitherOrder_BothCount()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);

            // Nabi: 대화가 먼저, 선물은 그날 다시 말을 걸어서. 두 번째 대화는 점수가 없고 선물만 는다.
            RequestTalk(NabiId);
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(NabiId), "고른 것 없이 한 대화의 점수");
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "고른 것이 없는데 주기 버튼이 보인다");
            yield return CloseDialogue();

            SelectItem(PumpkinItemId);
            RequestTalk(NabiId);
            yield return GiveInDialogue();
            AssertFriendship(NabiId, TalkAndLikedGiftPoints, FirstDay, FirstDay);
            yield return CloseDialogue();

            // Mochi: 첫 대화에서 선물까지, 그다음 대화는 점수가 없다. 남은 Pumpkin 하나를 주면 고른 칸이 비어 다음은 대화다.
            RequestTalk(MochiId);
            yield return GiveInDialogue();
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId), "대화와 선물의 점수");
            yield return CloseDialogue();

            RequestTalk(MochiId);
            AssertFriendship(MochiId, LovedGiftAndTalkPoints, FirstDay, FirstDay);
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_LastItemInSlot_EmptiesSlotAndNextTalkIsPlain()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(CatnipItemId);
            Assert.AreEqual(CatnipSlot, Bag.SelectedIndex, "전제: Catnip 은 시작 물품 뒤의 둘째 칸이다");

            // Nabi 는 Catnip 을 아주 좋아한다.
            RequestTalk(NabiId);
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "선물한 것이 하나 줄지 않았다");
            Assert.AreEqual(string.Empty, Bag.GetItemId(CatnipSlot), "하나 남은 것을 줬는데 칸이 비지 않았다");
            Assert.AreEqual(CatnipSlot, Bag.SelectedIndex, "칸이 비었다고 선택이 풀렸다");
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(NabiId));
            yield return CloseDialogue();

            // 빈 칸을 고른 채면 대화다.
            Cycle.SetTime(SecondDay, WakeMinute);
            RequestTalk(NabiId);

            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "빈 칸을 골랐는데 주기 버튼이 보인다");
            AssertFriendship(NabiId, LovedGiftAndTalkPoints + PlayModeTestHelpers.TalkPoints, SecondDay, FirstDay);
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Talk_SeedSelected_IsPlainTalk()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(CatnipSeedsItemId);

            RequestTalk(MochiId);

            // 수확물만 선물이다. 주기 버튼도 없다.
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "씨앗을 들었는데 주기 버튼이 보인다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "씨앗이 선물로 빠졌다");
            AssertFriendship(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Talk_ToolSelected_IsPlainTalk()
        {
            // M11 S6: 호미 대신 낚싯대를 든다. 줄 수 없는 도구라는 것은 같다.
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectRod();

            RequestTalk(MochiId);

            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "도구를 들었는데 주기 버튼이 보인다");
            Assert.AreEqual(StarterToolCount, Bag.CountOf(PlayModeTestHelpers.RodItemId), "도구가 선물로 빠졌다");
            AssertFriendship(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_AtMaxFriendship_StillTakesItemAndShowsReaction()
        {
            yield return LoadWithGiftBag(true, WakeMinute, MochiAt(PlayModeTestHelpers.MaxFriendshipPoints));
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();

            // 상한이어도 선물은 받는다: 하나가 줄고 점수는 그대로다.
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "상한인 주민에게 준 선물이 가방에서 빠지지 않았다");
            AssertFriendship(MochiId, PlayModeTestHelpers.MaxFriendshipPoints, FirstDay, FirstDay);
            Assert.AreEqual(MochiLovedGiftBodyLevelFive, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_NearCap_StopsAtMaxPoints()
        {
            yield return LoadWithGiftBag(true, WakeMinute, MochiAt(PointsNearCap));
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            yield return GiveInDialogue();

            Assert.AreEqual(PlayModeTestHelpers.MaxFriendshipPoints, Residents.GetPoints(MochiId), "점수가 상한에서 멈추지 않았다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator UseResident_HoldingProduce_OpensAndGivesOnPress()
        {
            yield return LoadWithGiftBag(false, WakeMinute, null);
            Time.timeScale = FastTimeScale;
            StandAt(_threeRightOfMochi);
            SelectItem(PumpkinItemId);

            Assert.IsTrue(UseCell(_mochiMorning), "주민의 칸을 동작했는데 받아들여지지 않았다");
            Assert.IsTrue(DialoguePanel.IsOpen, "탭한 프레임에 대사 창이 뜨지 않았다");

            // 탭만으로는 주지 않는다 (M10c R1). 창 뒤에서 걸어와 옆에 선 뒤 주기를 누른다.
            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "탭만으로 선물이 빠졌다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 주민 옆에 도착함");
            Assert.AreEqual(_rightOfMochi, PlayerCell);
            yield return GiveInDialogue();

            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "주기를 눌렀는데 가방에서 빠지지 않았다");
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId));

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator UseResident_SelectionChangedBefore_UsesSelectionAtPress()
        {
            yield return LoadWithGiftBag(false, WakeMinute, null);
            Time.timeScale = FastTimeScale;
            StandAt(_fourRightOfMochi);

            // 고른 것 없이 탭하고, 창 뒤에서 걸어가는 사이에 수확물을 고른다 (M10c S2: 대화는 탭한 프레임에 정해진다).
            Assert.IsTrue(UseCell(_mochiMorning), "주민의 칸을 동작했는데 받아들여지지 않았다");
            Assert.IsTrue(DialoguePanel.IsOpen, "탭한 프레임에 대사 창이 뜨지 않았다");
            SelectItem(PumpkinItemId);
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 주민 옆에 도착함");

            // 말을 건 순간의 선택(빈손)으로 정했다. 주기 버튼이 없고, 걷는 사이에 고른 것은 선물이 되지 않는다.
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "빈손으로 말을 걸었는데 주기 버튼이 보인다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "도착한 순간의 선택으로 정했다");
            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "걷는 사이에 고른 것이 선물로 빠졌다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Gift_WhileShopOpen_KeepsBagAndPoints()
        {
            yield return LoadWithGiftBag(true, WakeMinute, null);
            SelectItem(PumpkinItemId);
            yield return OpenShop();

            RequestTalk(MochiId);

            // 흐름이 시작되지 못하면 가방도 점수도 바뀌지 않는다.
            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "버려진 요청이 가방에서 뺐다");
            AssertFriendship(MochiId, 0, NeverReceivedDay, NeverReceivedDay);
            Assert.IsFalse(DialoguePanel.IsOpen, "가게 창이 떠 있는데 대사 창이 떴다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Gift_HiddenResident_KeepsBag()
        {
            yield return LoadWithGiftBag(true, NightMinute, null);
            Assert.IsFalse(IsResidentVisible(MochiId), "전제: 밤에는 주민이 집 안에 있다");
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);

            Assert.AreEqual(CarriedPumpkinCount, Bag.CountOf(PumpkinItemId), "보이지 않는 주민에게 선물이 빠졌다");
            Assert.AreEqual(0, Residents.GetPoints(MochiId), "보이지 않는 주민의 점수가 올랐다");
            Assert.IsFalse(Cycle.IsBusy, "보이지 않는 주민에게 한 요청이 흐름을 잠근 채다");
        }

        // ---- M10e S3: 선물 반응과 우정 단계 ----

        [UnityTest]
        public IEnumerator Gift_PublishesOneReactionWithTasteAndOneLevelUp()
        {
            yield return LoadWithGiftBag(true, WakeMinute, MochiAt(PointsBelowLevelOne));
            SelectItem(PumpkinItemId);
            using (var given = new EventLog<GiftGiven>())
            using (var reacted = new EventLog<GiftReacted>())
            using (var raised = new EventLog<FriendshipLevelRaised>())
            {
                // 대화의 점수 (10 → 20) 로는 단계가 그대로다.
                RequestTalk(MochiId);
                Assert.AreEqual(0, raised.Count, "단계가 오르지 않았는데 났다");
                Assert.AreEqual(0, reacted.Count, "주기 전에 반응했다");

                // 아주 좋아하는 선물 (20 → 100) 로 1 단계다.
                yield return GiveInDialogue();
                Assert.AreEqual(1, given.Count, "전제: 건넸다");
                Assert.AreEqual(1, reacted.Count, "반응의 수");
                Assert.AreEqual(MochiId, reacted.Last.ResidentId);
                Assert.AreEqual(PumpkinItemId, reacted.Last.ItemId);
                Assert.AreEqual(GiftTaste.Loved, reacted.Last.Taste);
                Assert.AreEqual(1, raised.Count, "단계가 오른 수");
                Assert.AreEqual(MochiId, raised.Last.ResidentId);
                Assert.AreEqual(LevelOne, raised.Last.Level);
                Assert.AreEqual(MaxLevel, raised.Last.MaxLevel);
                yield return CloseDialogue();

                // 같은 날 다시 말을 걸어도 점수가 없으니 나지 않는다.
                RequestTalk(MochiId);
                yield return CloseDialogue();
                Assert.AreEqual(1, reacted.Count);
                Assert.AreEqual(1, raised.Count);
            }
        }

        [UnityTest]
        public IEnumerator Talk_CrossingALevel_PublishesOneLevelUp()
        {
            yield return LoadWithGiftBag(true, WakeMinute, MochiAt(PointsOneTalkBelowLevelOne));
            using (var raised = new EventLog<FriendshipLevelRaised>())
            using (var reacted = new EventLog<GiftReacted>())
            {
                RequestTalk(MochiId);

                Assert.AreEqual(1, raised.Count, "그날의 첫 대화가 단계를 올렸다");
                Assert.AreEqual(LevelOne, raised.Last.Level);
                Assert.AreEqual(0, reacted.Count, "선물이 없는데 반응했다");
                yield return CloseDialogue();
            }
        }

        [UnityTest]
        public IEnumerator Talk_CrossingALevel_PopsHeartsAboveTheDialogue([Values(0, 1, -1)] int below)
        {
            // 곁에, 아래에, 위에 선 주민. 어디에 있어도 하트가 대사 창에 가려지지 않는다 (소리를 끈 사람에게 유일한 표시다, M10e S10b).
            yield return LoadWithGiftBag(true, WakeMinute, MochiAt(PointsOneTalkBelowLevelOne));
            StandAt(below == 0 ? _rightOfMochi : _mochiMorning + new Vector2Int(0, below));
            Camera.main.GetComponent<CameraFollow>().SnapToTarget();
            var hearts = Object.FindAnyObjectByType<HeartPops>();
            int before = hearts.PopCount;
            RequestTalk(MochiId);
            Assert.Greater(hearts.PopCount, before, "호감도가 올랐는데 하트가 없다");

            Transform mochi = Object.FindObjectsByType<Resident>().Single(resident => resident.Id == MochiId).transform;
            var corners = new Vector3[4];
            ((RectTransform)DialoguePanel.transform.Find("Window")).GetWorldCorners(corners);
            float windowTop = corners[1].y;
            int shown = 0;
            foreach (SpriteRenderer heart in hearts.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!heart.enabled)
                {
                    continue;
                }

                shown++;
                Vector3 onScreen = Camera.main.WorldToScreenPoint(heart.transform.position);
                Assert.GreaterOrEqual(onScreen.y, windowTop - 1f, "하트가 대사 창에 가려진다");
                Assert.Less(onScreen.y, Screen.height * 0.9f, "하트가 화면 위로 나간다");
                Assert.AreEqual(mochi.position.x, heart.transform.position.x, 0.5f, "하트가 그 주민의 위가 아니다");
            }

            Assert.AreEqual(hearts.PopCount - before, shown, "떠오르는 하트의 수");
            yield return CloseDialogue();

            // 같은 날의 다음 대화는 오르지 않으니 하트도 없다.
            int popped = hearts.PopCount;
            RequestTalk(MochiId);
            Assert.AreEqual(popped, hearts.PopCount, "오르지 않았는데 하트가 떴다");
            yield return CloseDialogue();
        }

        // 선물 가방을 들고 첫날의 그 분, Village 의 Start 에서 시작한다. residentsJson 이 null 이면 모두 0점이다.
        private IEnumerator LoadWithGiftBag(bool isFrozen, int minuteOfDay, string residentsJson)
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedPumpkinCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnipCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount));
            return LoadGameWithResidents(isFrozen, FirstDay, minuteOfDay, VillageRegionId, _start, bag, residentsJson);
        }

        // Mochi 의 점수만 심은 "residents" 섹션. 받은 날은 없다.
        private static string MochiAt(int points)
        {
            return PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, points, NeverReceivedDay, NeverReceivedDay));
        }

        private void AssertFriendship(string residentId, int points, int lastTalkDay, int lastGiftDay)
        {
            Assert.AreEqual(points, Residents.GetPoints(residentId), residentId + " 의 점수");
            Assert.AreEqual(lastTalkDay, Residents.GetLastTalkDay(residentId), residentId + " 가 대화 점수를 받은 날");
            Assert.AreEqual(lastGiftDay, Residents.GetLastGiftDay(residentId), residentId + " 가 선물을 받은 날");
        }
    }
}
