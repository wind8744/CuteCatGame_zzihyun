using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 의뢰 게시판을 Game 씬에서 확인한다: 창이 뜨고 닫히는 흐름(시계와 입력의 잠금), 줄의 글자, 납품이 가방과 재화에서 가져가는 것, 완수와 정산 줄.
    /// 아이템은 가방에 있는 만큼 나가고, 재화는 아이템이 다 찬 뒤 (결정 202) 남은 필요 재화를 한 번에 낼 수 있을 때만 그 전부가 나간다.
    /// 가방과 재화와 진행의 처음 상태는 저장을 심어 만든다. 게시판까지 걸어가는 테스트 하나만 [8배속] 이고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 게시판에 도착하지 못하므로 창을 버스의 요청으로 연다.
    /// </summary>
    public sealed class QuestBoardTests : SceneTestBase
    {
        private const string CoinsRowPath = "Content/Window/Coins";
        private const string VillageRegionId = "Village";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";

        // 의뢰의 줄 번호. 게시판 창의 줄 순서와 같다.
        private const int CatnipEntry = 0;
        private const int CarrotEntry = 1;
        private const int MinnowEntry = 2;
        private const int CloverEntry = 3;
        private const int EntryCount = 4;

        // UI_QuestBoard/Content/Window 아래의 이름. 줄마다 Icon 과 Count 가 있다.
        private const string RowNamePrefix = "Row";
        private const string IconName = "Icon";
        private const string StatusName = "Status";
        private const string IconNamePrefix = "SPR_Icon_";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~3 씨앗, 4 부터 받은 칸, 끝 칸에 낚싯대.
        private const int FirstExtraSlot = 4;
        private const int SecondExtraSlot = 5;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;

        // 새 게임의 시각과 그 2분 뒤. 게임 1분은 실제 0.5초다 (SO_DaySettings_Main).
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int WakeMinute = 360;
        private const int TwoMinutesAfterWake = 362;
        private const float TwoGameMinutesSeconds = 1f;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // 5번: 필요 수(10)보다 적은 Catnip.
        private const int SomeCatnip = 4;
        private const string SomeCatnipRowText = "4 / 10";

        // 6번: 필요 수(10)보다 많은 Catnip 과, 내고 남는 수.
        private const int PlentyOfCatnip = 15;
        private const int CatnipLeftOver = 5;

        // 7번: 두 칸에 나뉜 Carrot. 앞 칸이 먼저 비고 뒤 칸에 셋이 남는다.
        private const int CarrotInFirstSlot = 6;
        private const int CarrotInSecondSlot = 7;
        private const int CarrotLeftInSecondSlot = 3;

        // 8번: 필요한 재화(500)보다 많은 재화와, 내고 남는 재화. 남는 재화로도 필요한 재화를 한 번 더 낼 수 있다.
        private const int PlentyOfCoins = 1200;
        private const int CoinsLeftOver = 700;
        private const string CoinsLeftOverText = "700";
        private const string AllCoinsText = "500 / 500";

        // 9번: 필요한 재화에 하나 모자란 재화. 한 번에 낼 수 없으므로 한 푼도 나가지 않는다.
        private const int CoinsOneShort = 499;
        private const string NoCoinsText = "0 / 500";

        // 10번: 의뢰가 받는 것(Catnip)과 받지 않는 것(Pumpkin, Carp).
        private const int FewCatnip = 2;
        private const int PumpkinCount = 3;
        private const int CarpCount = 4;

        // 11·14·17번: 하나만 더 내면 다 차는 진행 (Clover 가 넷).
        private const int CloverOneShort = 4;
        private const int LastClover = 1;
        private const string CloverDoneRowText = "5 / 5";

        // 12번: 완수한 뒤에도 가방과 재화에 남아 있는 것.
        private const int CatnipAfterComplete = 3;
        private const int CoinsAfterComplete = 50;

        // 17번: 자리를 비운 날 수.
        private const int AwayDays = 2;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Village 의 스폰 Start 와 거기서 걸어갈 수 있는 풀밭.
        private readonly Vector2Int _start = new Vector2Int(7, 12);
        private readonly Vector2Int _walkableGrass = new Vector2Int(7, 5);

        // BOARD: Village 의 게시판. 막힌 칸이다. BB: 그 아래의 풀. 게시판을 보고 쓰는 칸이다.
        private readonly Vector2Int _board = new Vector2Int(6, 17);
        private readonly Vector2Int _besideBoard = new Vector2Int(6, 16);

        [UnityTest]
        public IEnumerator BoardRequested_OpensBoard_StopsClockAndLocksInput()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(Board.IsOpen, "전제: 게시판 창이 닫혀 있다");

            RequestBoard();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(Board.IsOpen, "요청했는데 게시판 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "게시판 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "게시판 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, WakeMinute);

            Assert.IsFalse(UseCell(_walkableGrass), "입력이 잠겨 있는데 동작이 받아들여졌다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator CloseButton_ClosesBoard_ResumesClockAndInput()
        {
            yield return LoadGameFrozen();
            yield return OpenBoard();
            Assert.IsTrue(Cycle.IsBusy, "전제: 게시판 창이 떠 있는 동안 잠겨 있다");

            yield return CloseBoard();

            Assert.IsFalse(Board.IsOpen, "Close 를 눌렀는데 게시판 창이 열려 있다");
            Assert.IsFalse(Cycle.IsBusy, "창이 닫혔는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");

            // 시계가 다시 흐른다. 게임 2분의 실제 시간을 흘리면 정확히 2분이 넘어간다.
            Cycle.Advance(TwoGameMinutesSeconds);
            AssertClock(FirstDay, TwoMinutesAfterWake);

            // 같은 씬에서 다시 열 수 있다. 앞번의 Close 가 남아 있으면 열자마자 닫힌다.
            yield return OpenBoard();
            yield return null;
            Assert.IsTrue(Board.IsOpen, "닫은 뒤에 다시 연 게시판 창이 떠 있지 않다");
            Assert.IsTrue(Cycle.IsBusy, "다시 연 게시판 창이 떠 있는데 흐름이 잠기지 않았다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator UseBoard_FromBeside_Opens()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 새 게임은 Village 에서 시작한다");
            Assert.AreEqual(_start, PlayerCell, "전제: 고양이가 Start 에 있다");

            Assert.IsTrue(UseCell(_board), "게시판 옆까지 가는 길을 찾지 못했다");
            Assert.IsTrue(Board.IsOpen, "탭한 프레임에 창이 뜨지 않았다 (M10c S2)");

            // 걷기의 시작이나 끝이 아니라 결과(창이 뜸)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => Board.IsOpen, "게시판 옆까지 걸어가 게시판 창이 뜸");

            // 막힌 칸의 대상은 그 칸에서 가장 가까운 걸을 수 있는 칸(BB)에서 실행된다.
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_besideBoard, PlayerCell, "게시판 바로 아래의 칸(BB)에 서야 한다");
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "게시판으로 걷다가 지역이 바뀌었다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Board_NewGame_ShowsFourRowsAtZero()
        {
            yield return LoadGameFrozen();

            yield return OpenBoard();

            Assert.AreEqual(EntryCount, Board.RowCount, "게시판 창의 줄 수");
            string[] rowTexts = { "0 / 10", "0 / 10", "0 / 5", "0 / 5" };
            string[] itemIds =
            {
                CatnipItemId, CarrotItemId, PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.CloverItemId,
            };
            for (int i = 0; i < EntryCount; i++)
            {
                Assert.AreEqual(rowTexts[i], Board.GetRowText(i), RowName(i) + " 의 글자");
                Assert.IsTrue(BoardChild(RowName(i)).activeSelf, RowName(i) + " 가 꺼져 있다");

                Transform icon = BoardChild(RowName(i)).transform.Find(IconName);
                Assert.IsNotNull(icon, RowName(i) + " 아래에 없다: " + IconName);
                Sprite sprite = icon.GetComponent<Image>().sprite;
                Assert.IsNotNull(sprite, RowName(i) + " 의 아이콘이 비어 있다");
                Assert.AreEqual(IconNamePrefix + itemIds[i], sprite.name, RowName(i) + " 의 아이콘");
            }

            Assert.AreEqual(NoCoinsText, Board.CoinsText, "재화의 줄");
            Assert.IsTrue(Board.IsCoinsWaiting, "재료가 하나도 안 찼는데 재화 줄이 또렷하다");
            for (int i = 0; i < EntryCount; i++)
            {
                Assert.Less(BoardChild("Coins").GetComponent<RectTransform>().anchoredPosition.y - 1f, BoardChild(RowName(i)).GetComponent<RectTransform>().anchoredPosition.y, "재화가 재료보다 위에 있다");
            }

            // 아직 완수 전이다: Deliver 가 켜져 있고 같은 자리의 완수 표시는 꺼져 있다.
            Assert.IsFalse(Board.IsCompletedShown, "새 게임인데 완수 표시가 떠 있다");
            Assert.IsTrue(BoardChild(DeliverButtonName).activeSelf, "새 게임인데 Deliver 가 꺼져 있다");
            Assert.IsFalse(BoardChild(StatusName).activeSelf, "새 게임인데 " + StatusName + " 가 켜져 있다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Deliver_WithSomeItems_MovesWhatTheBagHas()
        {
            yield return LoadQuest(true, BagWith(CatnipItemId, SomeCatnip), 0, EmptyQuestJson());
            yield return OpenBoard();

            RequestDeliver();

            Assert.AreEqual(SomeCatnip, Quests.GetDelivered(CatnipEntry), "가방에 있던 만큼 내야 한다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "낸 것이 가방에 남아 있다");
            Assert.AreEqual(SomeCatnipRowText, Board.GetRowText(CatnipEntry), "떠 있는 창의 첫 줄이 바뀌지 않았다");
            Assert.AreEqual(0, Quests.GetDelivered(CarrotEntry));
            Assert.AreEqual(0, Quests.GetDelivered(MinnowEntry));
            Assert.AreEqual(0, Quests.GetDelivered(CloverEntry));
            Assert.AreEqual(0, Quests.DeliveredCoins);
            AssertNotice(DeliveredText);
            Assert.IsFalse(Quests.IsComplete, "다 채우지 않았는데 완수됐다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Deliver_WithMoreThanRequired_TakesOnlyRequired()
        {
            yield return LoadQuest(true, BagWith(CatnipItemId, PlentyOfCatnip), 0, EmptyQuestJson());

            Assert.IsTrue(Quests.Deliver(), "낼 것이 있는데 납품이 false 다");

            Assert.AreEqual(PlayModeTestHelpers.QuestCatnip, Quests.GetDelivered(CatnipEntry), "필요 수까지만 받아야 한다");
            AssertSlot(FirstExtraSlot, CatnipItemId, CatnipLeftOver);

            // 그 줄은 다 찼다. 남은 Catnip 은 더 나가지 않는다.
            Assert.IsFalse(Quests.Deliver(), "더 낼 것이 없는데 납품이 true 다");
            AssertSlot(FirstExtraSlot, CatnipItemId, CatnipLeftOver);
            Assert.AreEqual(PlayModeTestHelpers.QuestCatnip, Quests.GetDelivered(CatnipEntry));
            AssertNotice(NothingToDeliverText);
        }

        [UnityTest]
        public IEnumerator Deliver_SameItemInTwoSlots_TakesFromBoth()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotInFirstSlot),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotInSecondSlot));
            yield return LoadQuest(true, bag, 0, EmptyQuestJson());

            Assert.IsTrue(Quests.Deliver(), "낼 것이 있는데 납품이 false 다");

            // 칸 번호 순서로 가져간다: 앞 칸이 비고 뒤 칸에서 모자란 만큼만 빠진다.
            Assert.AreEqual(PlayModeTestHelpers.QuestCarrot, Quests.GetDelivered(CarrotEntry));
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "앞 칸이 비지 않았다");
            AssertSlot(SecondExtraSlot, CarrotItemId, CarrotLeftInSecondSlot);
        }

        [UnityTest]
        public IEnumerator Deliver_CoinsBeforeTheItems_AreNotTaken()
        {
            // 재화만으로도, 재료를 내면서도 가져가지 않는다. 줄이 흐려 "나중에" 라고 말한다.
            yield return LoadQuest(true, BagWith(CatnipItemId, SomeCatnip), PlentyOfCoins, EmptyQuestJson());
            yield return OpenBoard();
            Assert.IsTrue(Board.IsCoinsWaiting, "재료가 덜 찼는데 재화 줄이 또렷하다");
            RequestDeliver();
            Assert.AreEqual(SomeCatnip, Quests.GetDelivered(CatnipEntry), "전제: 재료는 냈다");
            Assert.IsFalse(Quests.Deliver(), "재화만 남았는데 받았다");
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "재료가 덜 찼는데 재화가 나갔다");
            Assert.AreEqual(0, Quests.DeliveredCoins);
            Assert.IsTrue(Board.IsCoinsWaiting);
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Deliver_LastItemWithTheCoins_PaysInTheSamePress()
        {
            yield return LoadQuest(true, BagWith(PlayModeTestHelpers.CloverItemId, LastClover), PlentyOfCoins, AlmostDoneQuestJson(0));
            RequestDeliver();
            Assert.IsTrue(Quests.IsComplete, "마지막 재료와 함께 재화를 받지 않았다");
            Assert.AreEqual(CoinsLeftOver, Economy.Coins);
            AssertNotice(BarnRestoredText);
        }

        [UnityTest]
        public IEnumerator Deliver_ItemsDoneCoinsShort_ShowsTheCoinsRowAndWaits()
        {
            yield return LoadQuest(true, BagWith(PlayModeTestHelpers.CloverItemId, LastClover), CoinsOneShort, AlmostDoneQuestJson(0));
            yield return OpenBoard();
            Assert.IsTrue(Board.IsCoinsWaiting, "전제: 클로버 하나가 남았다");
            RequestDeliver();
            Assert.IsFalse(Board.IsCoinsWaiting, "재료가 다 찼는데 재화 줄이 아직 흐리다");
            Assert.AreEqual(NoCoinsText, Board.CoinsText);
            Assert.AreEqual(CoinsOneShort, Economy.Coins, "모자란 재화가 일부라도 나갔다");
            Assert.IsFalse(Quests.IsComplete);
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Rows_Waiting_FadeOnlyThePlate_AndFullRowsAreStamped()
        {
            yield return LoadQuest(true, BagWith(PlayModeTestHelpers.CloverItemId, LastClover), PlentyOfCoins, AlmostDoneQuestJson(0));
            yield return OpenBoard();
            Transform coins = Board.transform.Find(CoinsRowPath);
            Assert.Less(coins.GetComponent<Image>().color.a, 1f, "기다리는 재화 줄의 판이 흐리지 않다");
            Assert.IsNull(coins.GetComponent<CanvasGroup>(), "줄 전체가 흐려진다");
            Assert.AreEqual(1f, coins.Find("Count").GetComponent<TMP_Text>().color.a, "수가 흐리다");
            Assert.AreEqual(1f, coins.Find("Icon").GetComponent<Image>().color.a, "동전이 흐리다");
            Assert.IsTrue(coins.Find("Tag").gameObject.activeSelf, "마지막에 받는다는 표가 없다");
            Assert.IsTrue(Board.IsRowStamped(CatnipEntry), "다 낸 줄에 도장이 없다");
            Assert.IsFalse(Board.IsCoinsStamped);

            RequestDeliver();
            Assert.AreEqual(1f, coins.GetComponent<Image>().color.a, "차례가 왔는데 판이 흐리다");
            Assert.IsFalse(coins.Find("Tag").gameObject.activeSelf);
            Assert.IsTrue(Board.IsCoinsStamped, "다 낸 재화에 도장이 없다");
            yield return CloseBoard();

            yield return LoadQuest(true, null, 0, PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0));
            yield return OpenBoard();
            for (int i = 0; i < Board.RowCount; i++)
            {
                Assert.IsFalse(Board.IsRowStamped(i), "아무것도 안 냈는데 도장이 있다: " + i);
            }

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator OldSave_CoinsPaidFirst_KeepsThemAndTheRowIsClear()
        {
            yield return LoadQuest(true, BagWith(CatnipItemId, SomeCatnip), PlentyOfCoins, PlayModeTestHelpers.QuestJson(0, 0, 0, 0, PlayModeTestHelpers.QuestCoins, 0));
            yield return OpenBoard();
            Assert.AreEqual(AllCoinsText, Board.CoinsText);
            Assert.IsFalse(Board.IsCoinsWaiting, "이미 낸 재화의 줄이 흐리다");
            RequestDeliver();
            Assert.AreEqual(SomeCatnip, Quests.GetDelivered(CatnipEntry));
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "이미 낸 재화를 또 받았다");
            Assert.AreEqual(PlayModeTestHelpers.QuestCoins, Quests.DeliveredCoins);
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Deliver_Coins_PaysOnlyTheRemainingCoins()
        {
            // 재료는 다 냈고 재화만 남은 저장. 완수까지 이 한 번이다.
            yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins, ItemsDoneQuestJson());
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "전제: 심은 재화");

            Assert.IsTrue(Quests.Deliver(), "재화를 낼 수 있는데 납품이 false 다");

            // 넘치게 가졌어도 필요한 만큼만 한 번에 나간다.
            Assert.AreEqual(PlayModeTestHelpers.QuestCoins, Quests.DeliveredCoins, "필요한 재화 전부를 내야 한다");
            Assert.AreEqual(CoinsLeftOver, Economy.Coins, "필요한 재화보다 많이 나갔거나 적게 나갔다");
            Assert.AreEqual(AllCoinsText, Board.CoinsText, "재화의 줄");
            Assert.AreEqual(CoinsLeftOverText, CoinsDisplay.Text, "시계 옆의 재화 글자가 바뀌지 않았다");
            Assert.IsTrue(Quests.IsComplete, "다 냈는데 완수되지 않았다");
            AssertNotice(BarnRestoredText);

            // 재화는 이미 다 냈다. 남은 재화가 필요한 재화보다 많아도 더 나가지 않는다.
            Assert.IsFalse(Quests.Deliver(), "더 낼 것이 없는데 납품이 true 다");
            Assert.AreEqual(CoinsLeftOver, Economy.Coins, "재화를 다 낸 뒤의 납품이 지갑을 건드렸다");
            Assert.AreEqual(PlayModeTestHelpers.QuestCoins, Quests.DeliveredCoins, "재화를 다 낸 뒤의 납품이 낸 재화를 바꿨다");
        }

        [UnityTest]
        public IEnumerator Deliver_WithNothing_ShowsNothingToDeliver()
        {
            // 재료는 다 냈고, 재화는 필요한 것에 하나 모자란다. 재화는 나눠 내지 못하므로 낼 것이 없다.
            yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), CoinsOneShort, ItemsDoneQuestJson());
            var itemIds = new string[Bag.SlotCount];
            var counts = new int[Bag.SlotCount];
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                itemIds[i] = Bag.GetItemId(i);
                counts[i] = Bag.GetCount(i);
            }

            Assert.IsFalse(Quests.Deliver(), "낼 것이 없는데 납품이 true 다");

            for (int i = 0; i < Bag.SlotCount; i++)
            {
                string slot = "칸 " + i.ToString(CultureInfo.InvariantCulture);
                Assert.AreEqual(itemIds[i], Bag.GetItemId(i), slot + " 의 아이템이 바뀌었다");
                Assert.AreEqual(counts[i], Bag.GetCount(i), slot + " 의 수가 바뀌었다");
            }

            int[] required =
            {
                PlayModeTestHelpers.QuestCatnip, PlayModeTestHelpers.QuestCarrot, PlayModeTestHelpers.QuestMinnow, PlayModeTestHelpers.QuestClover,
            };
            Assert.AreEqual(CoinsOneShort, Economy.Coins, "모자란 재화가 일부라도 나갔다");
            Assert.AreEqual(0, Quests.DeliveredCoins, "모자란 재화가 일부라도 적혔다");
            Assert.AreEqual(NoCoinsText, Board.CoinsText, "재화의 줄");
            for (int i = 0; i < EntryCount; i++)
            {
                Assert.AreEqual(required[i], Quests.GetDelivered(i), RowName(i) + " 의 낸 수");
            }

            AssertNotice(NothingToDeliverText);
        }

        [UnityTest]
        public IEnumerator Deliver_WithCoinsOnly_SaysItemsComeFirst()
        {
            // 재화는 넉넉한데 낼 재료가 없다. 재화를 받지 않은 까닭을 말한다 (결정 202).
            yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins, EmptyQuestJson());
            Assert.IsFalse(Quests.Deliver(), "낼 것이 없는데 납품이 true 다");
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "재료보다 재화를 먼저 받았다");
            AssertNotice(CoinsLastText);

            // 재화도 모자라면 그 까닭이 아니다.
            yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), CoinsOneShort, EmptyQuestJson());
            Assert.IsFalse(Quests.Deliver());
            AssertNotice(NothingToDeliverText);
        }

        [UnityTest]
        public IEnumerator Capture_CoinsOnly_InBothPhonesAndLocales([Values(false, true)] bool isWide)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            foreach (string code in new[] { "ko", "en" })
            {
                yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins, EmptyQuestJson());
                SelectLocale(code);
                yield return null;
                yield return OpenBoard();
                PlayModeTestHelpers.Click(Board, DeliverButtonName);
                PhoneView view = isWide
                    ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                    : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
                try
                {
                    yield return view.Settle(isWide);
                    view.Save(Path.Combine(directory, "m10f-fix5-coins-" + (isWide ? "wide-" : "small-") + code + ".png"));
                }
                finally
                {
                    view.End();
                    SelectLocale("en");
                }
            }
        }

        [UnityTest]
        public IEnumerator Deliver_LeavesToolsSeedsAndOtherProduce()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CatnipItemId, FewCatnip),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, PumpkinCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, CarpCount));
            yield return LoadQuest(true, bag, 0, EmptyQuestJson());

            Assert.IsTrue(Quests.Deliver(), "낼 것이 있는데 납품이 false 다");

            // 의뢰의 아이템만 나간다.
            Assert.AreEqual(FewCatnip, Quests.GetDelivered(CatnipEntry));
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "낸 것이 가방에 남아 있다");

            // 도구, 씨앗, 의뢰에 없는 수확물과 물고기는 그대로다. 도구는 낚싯대로 본다 (M11 S6: 호미·물뿌리개의 수를 세지 않는다).
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId));
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId));
            Assert.AreEqual(PumpkinCount, Bag.CountOf(PumpkinItemId));
            Assert.AreEqual(CarpCount, Bag.CountOf(PlayModeTestHelpers.CarpItemId));
            Assert.AreEqual(StarterToolCount, Bag.CountOf(PlayModeTestHelpers.RodItemId));
        }

        [UnityTest]
        public IEnumerator Deliver_LastPieces_CompletesAndShowsRestored()
        {
            yield return LoadQuest(true, BagWith(PlayModeTestHelpers.CloverItemId, LastClover), 0, AlmostDoneQuestJson());
            yield return OpenBoard();
            Assert.IsFalse(Quests.IsComplete, "전제: 아직 완수 전이다");

            RequestDeliver();

            Assert.IsTrue(Quests.IsComplete, "다 찼는데 완수되지 않았다");
            Assert.AreEqual(FirstDay, Quests.CompletedDay, "완수한 날은 그날의 날짜다");
            AssertNotice(BarnRestoredText);

            // 같은 자리의 Deliver 와 Restored! 가 겹쳐 보이지 않는다.
            Assert.IsTrue(Board.IsCompletedShown, "완수했는데 완수 표시가 뜨지 않았다");
            Assert.IsFalse(BoardChild(DeliverButtonName).activeSelf, "완수했는데 Deliver 가 켜져 있다");
            Assert.AreEqual(CloverDoneRowText, Board.GetRowText(CloverEntry), "떠 있는 창의 넷째 줄이 바뀌지 않았다");
            Assert.IsTrue(Board.IsOpen, "완수했다고 창이 닫히지 않는다");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Deliver_AfterComplete_ChangesNothing()
        {
            yield return LoadQuest(
                true,
                BagWith(CatnipItemId, CatnipAfterComplete),
                CoinsAfterComplete,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay));
            Assert.IsTrue(Quests.IsComplete, "전제: 완수한 저장이다");

            Assert.IsFalse(Quests.Deliver(), "완수한 뒤의 납품이 true 다");

            AssertSlot(FirstExtraSlot, CatnipItemId, CatnipAfterComplete);
            Assert.AreEqual(CoinsAfterComplete, Economy.Coins, "완수한 뒤에 재화가 나갔다");
            Assert.AreEqual(FirstDay, Quests.CompletedDay, "완수한 날이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "완수한 뒤의 납품에 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Deliver_KeepsTheSelectedSlot()
        {
            yield return LoadQuest(true, BagWith(CatnipItemId, SomeCatnip), 0, EmptyQuestJson());
            SelectItem(CatnipItemId);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: Catnip 의 칸을 골랐다");

            Assert.IsTrue(Quests.Deliver(), "낼 것이 있는데 납품이 false 다");

            // 고른 칸의 것이 나가 칸이 비어도 선택은 그대로다.
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "낸 칸이 비지 않았다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "납품이 고른 칸을 바꿨다");
        }

        [UnityTest]
        public IEnumerator Sleep_OnTheCompletedDay_SummaryHasBarnRestoredOnce()
        {
            // 날 3 의 저장이다. 완수한 날이 1 로 적히면 주인이 ClockChanged 를 듣지 않는 것이다.
            yield return LoadWild(
                true,
                VillageRegionId,
                _besideBoard,
                ThirdDay,
                SeededMinute,
                BagWith(PlayModeTestHelpers.CloverItemId, LastClover),
                "economy",
                PlayModeTestHelpers.EconomyJson(0),
                "quest",
                AlmostDoneQuestJson());
            yield return OpenBoard();
            RequestDeliver();
            Assert.AreEqual(ThirdDay, Quests.CompletedDay, "완수한 날은 그날의 날짜다");
            yield return CloseBoard();

            yield return SleepToSummary();

            Assert.AreEqual(1, CountBarnRestoredLines(), "완수한 날의 정산에 줄이 정확히 하나여야 한다: " + SummaryPanel.BodyText);
            yield return DismissSummary();

            // 다음 날의 정산에는 없다.
            yield return SleepToSummary();

            Assert.AreEqual(0, CountBarnRestoredLines(), "완수한 다음 날의 정산에 줄이 또 나왔다: " + SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator BoardOpen_AwayDays_WaitUntilClosed()
        {
            yield return LoadGameFrozen();

            // 저장 없이 시작한 씬이다. 본 적 없는 시계는 처음 볼 때 지금을 기억만 하므로, 틈을 만들기 전에 한 번 보게 한다.
            Cycle.Advance(0f);
            yield return OpenBoard();

            // 창이 떠 있는 동안 실제 시각이 하루만큼 건너뛴다. 넘길 날은 창이 닫힐 때까지 기다린다.
            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);

            Assert.AreEqual(FirstDay, Cycle.Day, "게시판 창이 떠 있는데 날이 넘어갔다");
            Assert.IsFalse(SummaryPanel.IsOpen, "게시판 창이 떠 있는데 정산 패널이 떴다");
            Assert.IsTrue(Board.IsOpen, "게시판 창이 닫혔다");

            PlayModeTestHelpers.Click(Board, CloseButtonName);
            yield return WaitForAwaySummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "창을 닫았는데 기다리던 날이 넘어가지 않았다");
            Assert.IsFalse(Board.IsOpen, "그동안 화면이 떴는데 게시판 창이 열려 있다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator BoardRequested_WhileShopOpen_IsIgnored()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            RequestBoard();
            yield return null;

            Assert.IsFalse(Board.IsOpen, "가게 창이 떠 있는데 게시판 창이 떴다");
            Assert.IsTrue(Shop.IsOpen, "게시판 요청이 가게 창을 닫았다");
            yield return CloseShop();

            // 반대도 같다.
            yield return OpenBoard();

            RequestShop();
            yield return null;

            Assert.IsFalse(Shop.IsOpen, "게시판 창이 떠 있는데 가게 창이 떴다");
            Assert.IsTrue(Board.IsOpen, "가게 요청이 게시판 창을 닫았다");
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Away_AfterCompleting_SummaryHasNoBarnRestoredLine()
        {
            yield return LoadQuest(true, BagWith(PlayModeTestHelpers.CloverItemId, LastClover), 0, AlmostDoneQuestJson());
            yield return OpenBoard();
            RequestDeliver();
            Assert.IsTrue(Quests.IsComplete, "전제: 날 1 에 완수했다");
            yield return CloseBoard();

            Assert.IsTrue(Cycle.SkipAhead(AwayDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();

            // 그동안 정산은 같은 정산으로 날 수만큼 하루의 끝을 낸다. 줄을 넣으면 날 수만큼 겹친다.
            Assert.AreEqual(0, CountBarnRestoredLines(), "그동안 정산에 완수의 줄이 들어갔다: " + SummaryPanel.BodyText);
            yield return DismissSummary();

            Assert.AreEqual(FirstDay + AwayDays, Cycle.Day, "자리를 비운 날이 넘어가지 않았다");
            Assert.IsTrue(Quests.IsComplete, "자리를 비운 사이에 완수가 사라졌다");
        }

        private static string RowName(int row)
        {
            return RowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
        }

        // 시작 물품 뒤의 첫 칸(칸 4)에 그 아이템을 둔 가방.
        private static string BagWith(string itemId, int count)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, count));
        }

        // 아무것도 내지 않은 진행.
        private static string EmptyQuestJson()
        {
            return PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0);
        }

        // 재료는 다 냈고 재화만 남은 진행.
        private static string ItemsDoneQuestJson()
        {
            return PlayModeTestHelpers.QuestJson(
                PlayModeTestHelpers.QuestCatnip, PlayModeTestHelpers.QuestCarrot, PlayModeTestHelpers.QuestMinnow, PlayModeTestHelpers.QuestClover, 0, 0);
        }

        // Clover 하나만 더 내면 재료가 다 차는 진행. coins 를 주지 않으면 재화를 먼저 받던 때의 저장이다.
        private static string AlmostDoneQuestJson(int coins = PlayModeTestHelpers.QuestCoins)
        {
            return PlayModeTestHelpers.QuestJson(
                PlayModeTestHelpers.QuestCatnip,
                PlayModeTestHelpers.QuestCarrot,
                PlayModeTestHelpers.QuestMinnow,
                CloverOneShort,
                coins,
                0);
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            string slot = "칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, Bag.GetItemId(index), slot + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), slot + " 의 수");
        }

        private void AssertNotice(string text)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 뜨지 않았다: " + text);
            Assert.AreEqual(text, Notice.Text);
        }

        // 정산 본문의 줄 가운데 완수의 줄과 글자가 같은 것의 수.
        private int CountBarnRestoredLines()
        {
            int count = 0;
            foreach (string line in SummaryPanel.BodyText.Split('\n'))
            {
                if (line == BarnRestoredText)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
