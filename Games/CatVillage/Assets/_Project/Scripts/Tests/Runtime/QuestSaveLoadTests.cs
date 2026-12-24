using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 의뢰의 진행이 저장에 실리고 되살아나는지 Game 씬에서 확인한다: 새 게임의 골든, 납품한 뒤의 진행과 가방과 재화, 완수,
    /// 섹션이 없거나 깨진 저장. 전부 [정지] 다. 재화는 한 번에 낼 수 있을 때만 나가므로 저장의 낸 재화는 0 이거나 전부다.
    /// </summary>
    public sealed class QuestSaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string QuestSectionId = "quest";
        private const string CatnipItemId = "Catnip";

        // 섹션 "quest" 버전 1 의 골든 문자열: 새 게임. 바꾸려면 섹션 버전을 올린다.
        private const string GoldenNewQuestText =
            "{\"_itemIds\":[\"Catnip\",\"Carrot\",\"Minnow\",\"Clover\"],\"_counts\":[0,0,0,0],\"_coins\":0,\"_completedDay\":0}";

        // 아이템의 목록과 수의 목록이 길이가 다른 섹션. 코덱이 던진다.
        private const string BrokenQuestText = "{\"_itemIds\":[\"Catnip\"],\"_counts\":[],\"_coins\":0,\"_completedDay\":0}";

        // 의뢰의 줄 번호와 줄 수.
        private const int CatnipEntry = 0;
        private const int EntryCount = 4;

        // 2번: 필요 수(10)보다 적은 Catnip 과, 필요한 재화(500)에 모자란 재화. 아이템은 나가고 재화는 한 푼도 나가지 않는다.
        private const int SomeCatnip = 4;
        private const int TooFewCoins = 120;

        // 3·6번: 하나만 더 내면 다 차는 진행 (Clover 가 넷).
        private const int CloverOneShort = 4;
        private const int LastClover = 1;
        private const string AllCoinsText = "500 / 500";

        private const int FirstDay = 1;
        private const int StarterToolCount = 1;

        // Village 의 게시판 앞. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _besideBoard = new Vector2Int(6, 16);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesQuestSectionGolden()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(GoldenNewQuestText, PlayModeTestHelpers.ReadSection(SaveDirectory, QuestSectionId));
            Assert.AreEqual(
                GoldenNewQuestText, PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0), "도우미가 만드는 글자가 골든과 다르다");
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterPartialDelivery_KeepsProgressBagAndCoins()
        {
            yield return LoadQuest(
                true,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, SomeCatnip)),
                TooFewCoins,
                PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0));

            Assert.IsTrue(Quests.Deliver(), "낼 아이템이 있는데 납품이 false 다");
            Assert.AreEqual(TooFewCoins, Economy.Coins, "모자란 재화가 일부라도 나갔다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            // 가방에서 빠진 것, 진행에 적힌 것, 지갑에 남은 것이 같은 저장에 실린다.
            Assert.AreEqual(SomeCatnip, Quests.GetDelivered(CatnipEntry), "껐다 켠 뒤 낸 수");
            Assert.AreEqual(0, Quests.DeliveredCoins, "모자란 재화가 일부라도 적혔다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "낸 것이 가방에 되살아났다");
            Assert.AreEqual(TooFewCoins, Economy.Coins, "껐다 켠 뒤 재화");
            Assert.AreEqual(
                PlayModeTestHelpers.QuestJson(SomeCatnip, 0, 0, 0, 0, 0),
                PlayModeTestHelpers.ReadSection(SaveDirectory, QuestSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_OldSaveWithCoinsPaidFirst_KeepsTheCoins()
        {
            // 재화를 먼저 받던 때의 저장. 형식도 버전도 같고, 다시 써도 낸 재화가 그대로다.
            string old = PlayModeTestHelpers.QuestJson(SomeCatnip, 0, 0, 0, PlayModeTestHelpers.QuestCoins, 0);
            yield return LoadQuest(true, PlayModeTestHelpers.StarterBagJson(), TooFewCoins, old);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(old, PlayModeTestHelpers.ReadSection(SaveDirectory, QuestSectionId));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(PlayModeTestHelpers.QuestCoins, Quests.DeliveredCoins);
            Assert.AreEqual(TooFewCoins, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterComplete_StaysCompleteAndBoardShowsRestored()
        {
            yield return LoadAlmostDone();
            yield return CompleteAndClose();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            Assert.IsTrue(Quests.IsComplete, "껐다 켠 뒤 완수가 사라졌다");
            Assert.AreEqual(FirstDay, Quests.CompletedDay, "껐다 켠 뒤 완수한 날");

            yield return OpenBoard();

            // 완수한 창: Deliver 는 꺼지고 같은 자리에 완수 표시가 뜬다. 줄은 전부 찬 채다.
            Assert.IsTrue(Board.IsCompletedShown, "완수한 저장인데 완수 표시가 뜨지 않았다");
            Assert.IsFalse(BoardChild(DeliverButtonName).activeSelf, "완수한 저장인데 Deliver 가 켜져 있다");
            string[] rowTexts = { "10 / 10", "10 / 10", "5 / 5", "5 / 5" };
            for (int i = 0; i < EntryCount; i++)
            {
                Assert.AreEqual(rowTexts[i], Board.GetRowText(i));
            }

            Assert.AreEqual(AllCoinsText, Board.CoinsText, "재화의 줄");

            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutQuestSection_StartsEmpty()
        {
            // 의뢰가 생기기 전의 저장: 시계와 지역만 있다. 오류 로그가 나면 테스트가 실패한다.
            yield return LoadWild(true, VillageRegionId, _besideBoard, SeededDay, SeededMinute, null);

            AssertEmptyProgress();
        }

        [UnityTest]
        public IEnumerator Load_BrokenQuestSection_LogsAndStartsEmpty()
        {
            // 의뢰의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadWild(
                true, VillageRegionId, _besideBoard, SeededDay, SeededMinute, PlayModeTestHelpers.StarterBagJson(),
                QuestSectionId, BrokenQuestText);

            // 의뢰 섹션만 처음 상태가 된다. 가방과 시계는 저장된 대로다.
            AssertEmptyProgress();
            // M11 S6: 호미의 수를 세지 않는다. 저장된 가방의 도구는 낚싯대로 본다.
            Assert.AreEqual(StarterToolCount, Bag.CountOf(PlayModeTestHelpers.RodItemId), "가방이 저장된 대로가 아니다");
            AssertClock(SeededDay, SeededMinute);
        }

        [UnityTest]
        public IEnumerator Relaunch_CompletedBeforeQuit_AppearsInThatNightsSummary()
        {
            yield return LoadAlmostDone();
            yield return CompleteAndClose();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(FirstDay, Cycle.Day, "전제: 다시 켠 날이 완수한 날이다");

            yield return SleepToSummary();

            // 완수한 날은 저장에 날짜로 남는다. 그날 밤의 정산에 줄이 나온다.
            CollectionAssert.Contains(SummaryPanel.BodyText.Split('\n'), BarnRestoredText, "정산의 본문: " + SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        // Clover 하나만 더 내면 다 차는 진행과 그 Clover 가 든 가방으로 날 1 에 시작한다.
        private IEnumerator LoadAlmostDone()
        {
            yield return LoadQuest(
                true,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, LastClover)),
                0,
                PlayModeTestHelpers.QuestJson(
                    PlayModeTestHelpers.QuestCatnip,
                    PlayModeTestHelpers.QuestCarrot,
                    PlayModeTestHelpers.QuestMinnow,
                    CloverOneShort,
                    PlayModeTestHelpers.QuestCoins,
                    0));
        }

        // 창을 열어 마지막 것을 내고 닫는다.
        private IEnumerator CompleteAndClose()
        {
            yield return OpenBoard();
            RequestDeliver();
            Assert.IsTrue(Quests.IsComplete, "전제: 마지막 것을 내 완수했다");
            yield return CloseBoard();
        }

        private void AssertEmptyProgress()
        {
            for (int i = 0; i < EntryCount; i++)
            {
                Assert.AreEqual(0, Quests.GetDelivered(i), "낸 수가 0 이 아니다");
            }

            Assert.AreEqual(0, Quests.DeliveredCoins, "낸 재화가 0 이 아니다");
            Assert.IsFalse(Quests.IsComplete, "빈 진행인데 완수돼 있다");
        }
    }
}
