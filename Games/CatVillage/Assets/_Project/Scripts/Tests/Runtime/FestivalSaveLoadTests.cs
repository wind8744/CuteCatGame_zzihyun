using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제의 저장과 복원을 Game 씬에서 확인한다: "festival" 섹션에 표와 마지막 출품의 날·점수가 적히고, 같은 날 다시 켜면 결과가 그대로이며 다시 출품할 수 없다.
    /// 섹션이 없는 옛 저장은 빈 장부로 시작한다. 상한을 넘는 표는 잘라 넣고 경고를 남긴다. 읽다가 던지는 섹션과 더 새 버전의 섹션은 버리고 빈 장부에서 시작한다.
    /// 저장은 디스크의 글자와 다시 켠 뒤의 상태로 본다 (SaveNow 의 반환값은 보지 않는다. 내용이 같으면 false 다). 전부 [정지] 이고 부스 앞이다.
    /// </summary>
    public sealed class FestivalSaveLoadTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const string TulipVaseItemId = "TulipVase";
        private const string InventorySectionId = "inventory";
        private const int NoSelectedIndex = -1;

        // 4절의 골든 둘: 새 게임, 그리고 표 17장으로 봄 축제에서 당근을 내 1등(+12)을 하고 꽃병을 샀다(-8).
        private const string EmptyGoldenJson = "{\"_tickets\":0,\"_entryDay\":0,\"_entryScore\":0}";
        private const string GoldenJson = "{\"_tickets\":21,\"_entryDay\":20,\"_entryScore\":60}";
        private const string BrokenJson = "{\"_tickets\":";
        private const string FestivalVersionOneText = "\"_id\":\"festival\",\"_version\":1";

        private const string RestoreAdjustedPattern = "\\[Festival\\] RestoreAdjusted";
        private const string NewerSectionPattern = "\\[SaveSystem\\] NewerSection";

        // 저장에 적히는 섹션의 수와, 섹션의 id 가 적히는 모양.
        private const int SectionCount = 18;
        private const string SectionIdPrefix = "\"_id\":\"";

        // 지금의 버전(1)보다 새 버전.
        private const int NewerVersion = 2;
        private const int FirstVersion = 1;

        // 표와 점수.
        private const int GoldenStartTickets = 17;
        private const int GoldenTickets = 21;
        private const int FirstTickets = 12;
        private const int FourthTickets = 5;
        private const int CheapCost = 8;
        private const int MaxTickets = 99;
        private const int OverMaxTickets = 150;
        private const int CarrotScore = 60;
        private const int RadishScore = 35;
        private const int CatnipScore = 25;
        private const int CatfishScore = 9;
        private const int CarrotCount = 3;
        private const int CheapRow = 0;
        private const int RadishResultRow = 2;

        [UnityTest]
        public IEnumerator Save_NewGame_WritesFirstGolden()
        {
            yield return LoadGameFrozen();

            Saver.SaveNow();

            Assert.AreEqual(EmptyGoldenJson, ReadFestival(), "새 게임의 축제의 저장");
            StringAssert.Contains(FestivalVersionOneText, ReadSaveText(), "축제의 섹션의 버전");
        }

        [UnityTest]
        public IEnumerator Save_AfterEnterAndBuy_WritesSecondGolden()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), Tickets(GoldenStartTickets));
            yield return OpenFestival();
            Enter(Season.Spring, CarrotItemId);
            ClickPrize(CheapRow);
            Assert.AreEqual(GoldenTickets, Festival.Tickets, "전제: 17 + 12 - 8");
            yield return CloseFestival();

            Saver.SaveNow();

            Assert.AreEqual(GoldenJson, ReadFestival(), "출품하고 산 뒤의 축제의 저장");

            // 출품물과 가구는 같은 파일의 가방에 같이 적힌다.
            string inventory = PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId);
            Assert.IsNotNull(inventory, "같은 저장에 가방의 섹션이 없다");
            StringAssert.Contains(PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount - 1), inventory, "저장된 가방의 Carrot");
            StringAssert.Contains(PlayModeTestHelpers.SlotJson(TulipVaseItemId, 1), inventory, "저장된 가방의 가구");
        }

        [UnityTest]
        public IEnumerator Load_Golden_RestoresTicketsAndResults()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), GoldenJson);

            Assert.AreEqual(GoldenTickets, Festival.Tickets, "골든의 표");
            Assert.IsTrue(Festival.HasEnteredToday, "골든의 출품이 오늘의 것으로 읽히지 않았다");
            yield return OpenFestival();

            // 점수는 저장에서, 경쟁자는 날짜에서 다시 낸다.
            Assert.IsTrue(FestivalWindow.IsShowingResults, "골든을 읽었는데 결과가 뜨지 않았다");
            Assert.AreEqual("You 60", ResultLine(0), "골든의 결과의 첫 줄");
            Assert.AreEqual("+12", ResultReward(0), "골든의 결과의 보상");
            Assert.AreEqual(GoldenTickets.ToString(CultureInfo.InvariantCulture), FestivalWindow.TicketsText, "창의 표");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Load_EnteredToday_ShowsResultsAndBlocksEnter()
        {
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay,
                SpringBag(),
                PlayModeTestHelpers.FestivalJson(FirstTickets, PlayModeTestHelpers.SpringFairDay, RadishScore));
            yield return OpenFestival();

            Assert.IsTrue(FestivalWindow.IsShowingResults, "오늘 출품한 저장인데 결과가 뜨지 않았다");
            Assert.AreEqual("You 35", ResultLine(RadishResultRow), "저장된 점수의 줄");
            string[] snapshot = SnapshotBag();

            // 다시 켠 뒤에도 하루에 한 번이다.
            RequestPick(EntryOf(Season.Spring, CarrotItemId));
            RequestEnter();

            Assert.AreEqual(CarrotCount, Bag.CountOf(CarrotItemId), "다시 켠 뒤에 또 출품됐다");
            AssertBagUnchanged(snapshot, "다시 켠 뒤의 요청이 가방을 바꿨다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "다시 켠 뒤에 표를 또 받았다");
            Assert.AreEqual("You 35", ResultLine(RadishResultRow), "다시 켠 뒤의 요청이 결과를 바꿨다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Load_EnteredOnEarlierDay_ShowsEntries()
        {
            // 지난 봄 축제의 출품.
            yield return LoadOpenFair(
                PlayModeTestHelpers.SummerFairDay,
                ToolBag(),
                PlayModeTestHelpers.FestivalJson(FirstTickets, PlayModeTestHelpers.SpringFairDay, CarrotScore));
            Assert.IsFalse(Festival.HasEnteredToday, "지난 축제의 출품이 오늘의 것으로 읽혔다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "지난 축제의 표");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "지난 축제의 결과가 떴다");
            yield return CloseFestival();

            // 미래의 날이 적힌 저장. 그날이 오기 전에는 뜻이 없다.
            yield return LoadOpenFair(
                PlayModeTestHelpers.SummerFairDay,
                ToolBag(),
                PlayModeTestHelpers.FestivalJson(FourthTickets, PlayModeTestHelpers.AutumnFairDay, CatfishScore));
            Assert.IsFalse(Festival.HasEnteredToday, "미래의 날의 출품이 오늘의 것으로 읽혔다");
            Assert.AreEqual(FourthTickets, Festival.Tickets, "미래의 날이 적힌 저장의 표");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "미래의 날의 결과가 떴다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Load_WithoutSection_StartsEmptyAndSavesSeventeenSections()
        {
            // 축제가 생기기 전의 저장: "festival" 섹션이 없다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            LogAssert.NoUnexpectedReceived();

            Assert.AreEqual(0, Festival.Tickets, "섹션이 없는 저장의 표");
            Assert.IsFalse(Festival.HasEnteredToday, "섹션이 없는 저장에 출품이 있다");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "섹션이 없는 저장에 결과가 떴다");

            Enter(Season.Spring, CatnipItemId);
            yield return CloseFestival();
            Saver.SaveNow();

            string text = ReadSaveText();
            Assert.AreEqual(SectionCount, CountOf(text, SectionIdPrefix), "저장에 든 섹션의 수: " + text);
            Assert.AreEqual(
                PlayModeTestHelpers.FestivalJson(FourthTickets, PlayModeTestHelpers.SpringFairDay, CatnipScore),
                ReadFestival(),
                "옛 저장에서 출품한 뒤의 축제의 저장");
        }

        [UnityTest]
        public IEnumerator Load_TicketsOverMax_ClampsAndWarns()
        {
            // 잘라 넣고 알린다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(OverMaxTickets));

            Assert.AreEqual(MaxTickets, Festival.Tickets, "상한을 넘는 표");
            Assert.IsFalse(Festival.HasEnteredToday, "출품한 적 없는 저장에 출품이 있다");
        }

        [UnityTest]
        public IEnumerator Load_NegativeTickets_LogsAndStartsEmpty()
        {
            // 코덱이 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay,
                ToolBag(),
                PlayModeTestHelpers.FestivalJson(-1, PlayModeTestHelpers.SpringFairDay, CarrotScore));

            // 던진 섹션은 통째로 버린다. 게임은 뜬다.
            AssertStartedEmpty("읽을 수 없는 값의 섹션");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "버린 섹션의 결과가 떴다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Load_BrokenJson_LogsAndStartsEmpty()
        {
            // 내용이 JSON 이 아니면 코덱에 닿기 전에 JsonUtility 가 던진다.
            LogAssert.Expect(LogType.Exception, new Regex("ArgumentException: JSON parse error"));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), BrokenJson);

            AssertStartedEmpty("깨진 섹션");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "깨진 섹션의 결과가 떴다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Load_NewerVersion_IsNotRead()
        {
            // 더 새 버전이 쓴 섹션을 심는다. PlayModeTestHelpers.WriteSave 와 같은 길이고 축제의 섹션만 버전이 다르다.
            FreezeTime();
            var saves = new SaveSystem(SaveDirectory, () => Now);
            saves.Register(
                new TestSaveable(
                    "clock",
                    FirstVersion,
                    PlayModeTestHelpers.ClockJson(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute)));
            saves.Register(
                new TestSaveable(
                    "world",
                    FirstVersion,
                    PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, BoothFrontCell.x, BoothFrontCell.y)));
            saves.Register(new TestSaveable(PlayModeTestHelpers.FestivalSectionId, NewerVersion, GoldenJson));
            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");

            // SaveSystem 이 복원을 부르지 않는다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Error, new Regex(NewerSectionPattern));
            yield return Relaunch(SceneNames.Game);

            // 다른 섹션은 그대로 읽혔다 (날과 지역).
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "다른 섹션이 함께 버려졌다");
            Assert.AreEqual(PlayModeTestHelpers.SpringFairDay, Cycle.Day, "시계의 섹션이 함께 버려졌다");
            Assert.AreEqual(0, Festival.Tickets, "더 새 버전의 섹션을 읽었다");
            Assert.IsFalse(Festival.HasEnteredToday, "더 새 버전의 섹션에서 출품이 들어왔다");
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterEntering_KeepsItemGoneAndTickets()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            Enter(Season.Spring, CarrotItemId);
            yield return CloseFestival();
            Saver.SaveNow();

            yield return Relaunch(SceneNames.Game);

            // 출품물과 표는 한 파일에 같이 저장된다.
            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "다시 켜자 출품물이 돌아왔다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "다시 켠 뒤의 표");
            Assert.IsTrue(Festival.HasEnteredToday, "다시 켜자 출품한 기록이 사라졌다");
            yield return OpenFestival();
            Assert.IsTrue(FestivalWindow.IsShowingResults, "다시 켠 뒤 결과가 뜨지 않았다");
            Assert.AreEqual("You 60", ResultLine(0), "다시 켠 뒤의 결과의 첫 줄");

            RequestPick(EntryOf(Season.Spring, CarrotItemId));
            RequestEnter();

            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "다시 켠 뒤에 또 출품됐다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "다시 켠 뒤에 표를 또 받았다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator SaveNow_AfterEnterAndBuy_WritesChangedLedger()
        {
            // 반환값은 단언하지 않는다 (같은 내용이 이미 저장돼 있으면 false 다). 디스크의 글자가 바뀌었는지, 그대로인지로 본다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            Saver.SaveNow();
            Assert.AreEqual(EmptyGoldenJson, ReadFestival(), "출품하기 전의 축제의 저장");

            yield return OpenFestival();
            Enter(Season.Spring, CarrotItemId);
            Saver.SaveNow();

            // 출품이 저장할 것을 만들었다.
            string entered = PlayModeTestHelpers.FestivalJson(FirstTickets, PlayModeTestHelpers.SpringFairDay, CarrotScore);
            Assert.AreEqual(entered, ReadFestival(), "출품한 뒤의 축제의 저장");
            string afterEnter = ReadSaveText();

            // 바뀐 것이 없으면 파일도 그대로다.
            Saver.SaveNow();
            Assert.AreEqual(afterEnter, ReadSaveText(), "바뀐 것이 없는데 저장의 글자가 달라졌다");

            // 구매도 저장할 것을 만든다.
            ClickPrize(CheapRow);
            Saver.SaveNow();

            Assert.AreEqual(
                PlayModeTestHelpers.FestivalJson(FirstTickets - CheapCost, PlayModeTestHelpers.SpringFairDay, CarrotScore),
                ReadFestival(),
                "산 뒤의 축제의 저장");
            Assert.AreNotEqual(afterEnter, ReadSaveText(), "샀는데 저장의 글자가 그대로다");
            yield return CloseFestival();
        }

        // 표만 든 "festival" 섹션 (출품한 적 없음).
        private static string Tickets(int tickets)
        {
            return PlayModeTestHelpers.FestivalJson(tickets, 0, 0);
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, FishingRod 1 (M11 S6: 출품할 수 없는 도구 칸. 호미 대신 낚싯대). 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 2),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        private static int CountOf(string text, string word)
        {
            int count = 0;
            int index = text.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }

        // [정지] 로 그 축제 날의 여는 분에 부스 앞에서 띄운다.
        private IEnumerator LoadOpenFair(int day, string inventoryJson, string festivalJson)
        {
            yield return LoadFestivalAtBooth(true, day, PlayModeTestHelpers.FairOpenMinute, inventoryJson, festivalJson);
        }

        private string ReadFestival()
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.FestivalSectionId);
        }

        private string ReadSaveText()
        {
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Assert.IsTrue(File.Exists(path), "저장 파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        // 버린 섹션 뒤: 빈 장부이고 게임은 떠 있다.
        private void AssertStartedEmpty(string what)
        {
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, what + ": 다른 섹션이 함께 버려졌다");
            Assert.AreEqual(0, Festival.Tickets, what + ": 표가 들어왔다");
            Assert.IsFalse(Festival.HasEnteredToday, what + ": 출품이 들어왔다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, what + ": 축제가 열려 있지 않다");
        }

        // 설정에서 그 계절의 축제의 출품 목록 가운데 그 물건의 칸. 없으면 실패한다.
        private int EntryOf(Season season, string itemId)
        {
            FestivalDefinition festival = FestivalData.GetFestival(season);
            Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + season);
            for (int i = 0; i < festival.EntryCount; i++)
            {
                if (festival.GetEntry(i).Id == itemId)
                {
                    return i;
                }
            }

            Assert.Fail("그 축제의 출품 목록에 없다: " + season + " " + itemId);
            return FestivalPanel.NoSelection;
        }

        // 창의 버튼으로 그 물건의 칸을 고르고 Enter 를 누른다. 고른 것과 결과가 뜬 것을 단언한다.
        private void Enter(Season season, string itemId)
        {
            int entry = EntryOf(season, itemId);
            ClickEntry(entry);
            Assert.AreEqual(entry, FestivalWindow.SelectedEntry, "칸이 골라지지 않았다: " + itemId);
            ClickEnter();
            Assert.IsTrue(FestivalWindow.IsShowingResults, "출품했는데 결과가 뜨지 않았다: " + itemId);
        }
    }
}
