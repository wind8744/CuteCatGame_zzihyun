using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 창의 타이틀로 (M10d R4): 확인 예면 저장한 뒤 Title 로 가고, 이어하기로 같은 날·시각·자리·재화에서 다시 시작한다. 아니오면 설정 창에 남는다.
    /// Title 을 지나 Game 을 다시 열어도 버스의 구독과 저장의 주인이 두 번 남지 않고, 조작 잠금이 풀려 있다 (도메인 리로드 없음).
    /// 설정 창을 연 채 쌓인 "그동안"의 날과 Title 에 머문 시간은 이어하기 뒤에 넘어가고, 떠날 때 쓰기가 실패해도 플레이한 시간을 틈으로 세지 않는다 (M10d R5).
    /// M11 부터 그 날은 앱 수명의 AwayHandoff 가 아니라 떠날 때의 저장(clock 버전 2 의 틈의 기준 시각)에 실린다. 행동은 그대로다.
    /// 새 게임에는 앞 판의 것이 넘어가지 않는다. 설정 창은 확인 키를 받지 않고(타이틀로는 버튼을 누른다) 확인 창만 엔터·Esc 를 받는다.
    /// 저장은 이 테스트의 임시 폴더다 (SceneTestBase).
    /// </summary>
    public sealed class ToTitleTests : SceneTestBase
    {
        private const string PanelName = "UI_Settings";
        private const string TitleButtonName = "TitleButton";
        private const string TitleConfirmName = "UI_TitleConfirm";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string ContinueButtonName = "ContinueButton";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string EconomySectionId = "economy";
        private const int SeededCoins = 345;
        private const int MinutesLater = 30;
        private const int PressFrames = 2;
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";
        private const string FarmRegionId = "Farm";
        private const string StartSpawnId = "Start";

        // 새 게임의 첫 날짜와 아침에 깨는 시각 (분). SO_DaySettings_Main 의 값과 같다.
        private const int FirstDay = 1;
        private const int WakeMinute = 360;

        // 앞 판을 새 판과 가르는 날짜.
        private const int LaterDay = 4;

        // 자리를 비운 하루로 세는 실제 시간 (초) 과, 하루에 못 미치는 걸음. 걸음 다섯이면 합이 하루를 넘는다.
        private const int DaySeconds = PlayModeTestHelpers.AwayDaySeconds;
        private const int SmallStepSeconds = DaySeconds / 3;
        private const int SmallStepCount = 5;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 조이스틱으로 걸었다고 보는 거리 (칸).
        private const float MinWalkedCells = 1f;

        // 같은 주인이 두 번 남으면 SaveSystem 과 EventBus 가 내는 경고.
        private static readonly string[] s_duplicateWarnings = { "DuplicateSubscribe", "ReplacedSaveable", "AlreadyRegistered" };

        private readonly Vector2Int _villageStand = new Vector2Int(7, 2);

        // 농장의 흙 아래 줄의 풀밭. 오른쪽으로 걸을 수 있다 (TwoThumbControlsTests 와 같은 칸).
        private readonly Vector2Int _farmStand = new Vector2Int(4, 9);
        private readonly List<string> _duplicateLogs = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _duplicateLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
        }

        [UnityTest]
        public IEnumerator TitleButton_Yes_SavesThenLoadsTitleAndContinueResumes()
        {
            yield return LoadSeeded();
            int expectedMinute = SeededMinute + MinutesLater;
            Cycle.SetTime(SeededDay, expectedMinute);
            string before = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            var subscriptions = new HandlerCounts(Services.Get<EventBus>());

            yield return OpenSettings();
            ModalPanel confirm = TitleConfirm();
            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            Assert.AreEqual("Save and go to the title?", confirm.BodyText);
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            // 저장 파일이 새로 쓰였고 바뀐 시각이 실렸다. 자리와 재화도 그대로 실렸다.
            Assert.AreNotEqual(before, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "타이틀로 가는데 저장 파일이 그대로다");
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(SeededDay, expectedMinute, Now), PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, _villageStand.x, _villageStand.y),
                PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));
            StringAssert.Contains("\"_coins\":" + SeededCoins, PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // Title 에는 Game 의 것이 남지 않는다: 저장의 주인이 없고, Game 의 흐름을 여는 요청을 듣는 이가 없다.
            Assert.AreEqual(0, SaveableCount(Services.Get<SaveSystem>()), "Title 에 Game 의 저장 주인이 남았다");
            Assert.AreEqual(0, HandlerCounts.Count<SettingsRequested>(Services.Get<EventBus>()), "Title 에 Game 의 구독이 남았다");

            Transform title = GameObject.Find(TitleCanvasName).transform;
            Assert.IsTrue(title.Find(ContinueButtonName).gameObject.activeSelf, "저장이 있는데 이어하기가 없다");
            PlayModeTestHelpers.Click(title, ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            AssertClock(SeededDay, expectedMinute);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_villageStand, PlayerCell);
            Assert.AreEqual(SeededCoins, Economy.Coins);

            // 다시 연 Game 은 처음 연 Game 과 같은 수만큼 구독하고, 흐름과 조작 잠금이 풀려 있다.
            subscriptions.AssertSame(Services.Get<EventBus>());
            Assert.IsFalse(Cycle.IsBusy, "다시 연 Game 이 흐름 중이다");
            Assert.IsTrue(Player.enabled, "다시 연 Game 의 플레이어가 꺼져 있다");
            Assert.IsFalse(Object.FindAnyObjectByType<FloatingStick>().IsLocked, "다시 연 Game 의 조이스틱이 잠겨 있다");
            Assert.IsFalse(Object.FindAnyObjectByType<ActionPadButton>().IsLocked, "다시 연 Game 의 동작 버튼이 잠겨 있다");
            CollectionAssert.IsEmpty(_duplicateLogs, "같은 주인이 두 번 등록됐다");
        }

        [UnityTest]
        public IEnumerator TitleButton_No_StaysInSettingsAndDoesNotSave()
        {
            yield return LoadSeeded();
            Cycle.SetTime(SeededDay, SeededMinute + MinutesLater);
            string before = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));

            yield return OpenSettings();
            ModalPanel confirm = TitleConfirm();
            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "아니오로 확인 창이 닫힘");
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.3f);

            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name, "아니오인데 씬이 바뀌었다");
            Assert.IsTrue(Panel().IsOpen, "아니오인데 설정 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "설정 창이 떠 있는데 흐름이 풀렸다");
            Assert.AreEqual(before, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "아니오인데 저장했다");

            PlayModeTestHelpers.Click(Panel(), CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 로 설정 흐름이 끝남");
            Assert.IsTrue(Player.enabled, "설정을 닫았는데 플레이어가 꺼져 있다");
            AssertClock(SeededDay, SeededMinute + MinutesLater);
        }

        [UnityTest]
        public IEnumerator Keys_SettingsIgnoresSubmit_ConfirmTakesEscAndEnter()
        {
            // M10d R5: 설정 창은 확인 키(스페이스·엔터)를 받지 않는다 (Esc → 스페이스 → 스페이스로 나가지 않는다). Esc 는 닫기다.
            // 타이틀로는 버튼을 누르고, 그 확인 창만 Esc(아니오, 설정으로 돌아옴)와 엔터(예)를 받는다.
            yield return LoadSeeded();
            ModalPanel confirm = TitleConfirm();

            yield return PressKey(Key.Escape);
            Assert.IsTrue(Panel().IsOpen, "Esc 로 설정이 열리지 않았다");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Space);
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.IsFalse(confirm.IsOpen, "설정 창의 확인 키가 타이틀로를 눌렀다");
            Assert.IsTrue(Panel().IsOpen, "설정 창의 확인 키가 창을 닫았다");

            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "Esc 로 확인 창이 닫힘");
            Assert.IsTrue(Panel().IsOpen, "확인 창의 Esc 로 설정 창까지 닫혔다");

            // 돌아온 설정 창에서도 확인 키는 아무것도 하지 않는다.
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Space);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.IsFalse(confirm.IsOpen, "돌아온 설정 창의 확인 키가 타이틀로를 눌렀다");
            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name);

            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "다시 타이틀로 확인 창이 뜸");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator TitleButton_AwayDayWaitingBehindSettings_PassesAfterContinue()
        {
            // M10d R5: 설정 창이 떠 있는 동안 지난 실제 하루는 창이 닫힐 때까지 기다린다 (QuestBoardTests.BoardOpen_AwayDays_WaitUntilClosed 와 같은 약속).
            // 창을 Close 가 아니라 타이틀로로 닫아도 그 날을 잃지 않는다: 이어하기로 돌아오면 그동안 화면과 함께 넘어간다.
            yield return LoadSeeded();
            yield return OpenSettings();

            Now += DaySeconds;
            Cycle.Advance(0f);
            Assert.AreEqual(SeededDay, Cycle.Day, "설정 창이 떠 있는데 날이 넘어갔다");
            Assert.IsFalse(SummaryPanel.IsOpen, "설정 창이 떠 있는데 정산 패널이 떴다");

            yield return LeaveToTitle();

            // 떠날 때의 저장은 날을 넘기지 않은 채다. 기다리던 날은 그 저장의 틈의 기준 시각이 든다: 마지막으로 본 시각 − 하루 (M11).
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute, Now - DaySeconds),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            Assert.AreEqual(Now - DaySeconds, SavedAwayAnchor(), "Title 로 가며 기다리던 날을 저장에 싣지 않았다");

            yield return ContinueFromTitle();
            yield return WaitForAwaySummary();

            Assert.AreEqual(SeededDay + 1, Cycle.Day, "타이틀을 다녀왔더니 기다리던 날이 넘어가지 않았다");
            Assert.AreEqual(Now, SavedAwayAnchor(), "날을 넘긴 저장에 기다리던 날이 그대로 실려 있다");
            StringAssert.Contains("\"_day\":" + (SeededDay + 1), PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId), "넘긴 날이 저장되지 않았다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Title_AppKilledThereWithAwayDayWaiting_PassesAfterRelaunchAndContinue()
        {
            // M11: 기다리던 날은 떠날 때의 저장에 실려 있다. Title 에서 앱이 꺼져도 (앱 수명의 것은 다 사라진다) 다시 켜서 이어하면 넘어간다.
            yield return LoadSeeded();
            yield return OpenSettings();
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return LeaveToTitle();

            yield return Relaunch(SceneNames.Title);
            yield return ContinueFromTitle();
            yield return WaitForAwaySummary();

            Assert.AreEqual(SeededDay + 1, Cycle.Day, "Title 에서 앱이 꺼졌더니 기다리던 날이 사라졌다");
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.IsFalse(SummaryPanel.IsOpen, "넘긴 날을 다시 셌다");
            Assert.AreEqual(SeededDay + 1, Cycle.Day, "넘긴 날을 다시 셌다");
        }

        [UnityTest]
        public IEnumerator Title_TimeSpentThere_CountsAsAwayAfterContinue()
        {
            // M10d R5 의 결정: Title 에 머문 실제 시간은 틈이다 (앱을 껐다 켠 뒤 Title 에 머문 시간과 같다). 창 뒤에서 기다리던 날과 더해진다.
            yield return LoadSeeded();
            yield return OpenSettings();
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return LeaveToTitle();

            Now += DaySeconds;
            yield return null;
            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);

            yield return ContinueFromTitle();
            yield return WaitForAwaySummary();

            Assert.AreEqual(SeededDay + 2, Cycle.Day, "창 뒤에서 기다린 하루와 Title 에 머문 하루가 함께 넘어가지 않았다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator TitleButton_SaveWriteFails_ContinueDoesNotCountPlayTimeAsAway()
        {
            // M10d R5: 떠날 때 파일을 쓰지 못하면 저장 시각이 낡은 채다. 다시 연 Game 이 그 시각부터 틈을 세면 플레이한 시간이 "그동안"의 날이 된다.
            // 떠날 때 담은 섹션은 쓰기가 실패해도 SaveSystem 의 메모리에 남고, 거기 실린 틈의 기준 시각(마지막으로 본 시각)부터 세므로 그렇게 되지 않는다 (M11).
            yield return LoadSeeded();
            for (int i = 0; i < SmallStepCount; i++)
            {
                // 하루에 못 미치는 걸음으로 하루 넘게 플레이한다. 틈이 아니다.
                Now += SmallStepSeconds;
                Cycle.Advance(0f);
            }

            Assert.AreEqual(SeededDay, Cycle.Day, "전제: 플레이한 시간은 날로 넘어가지 않는다");

            // 세이브 폴더 자리에 파일을 두어 이 뒤의 쓰기가 실패하게 한다.
            Directory.Delete(SaveDirectory, true);
            File.WriteAllText(SaveDirectory, "blocked");
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] WriteFailed:"));

            yield return OpenSettings();
            yield return LeaveToTitle();
            Assert.AreEqual(StartUnixSeconds, Services.Get<SaveSystem>().SavedAtUnix, "전제: 쓰기가 실패해 저장 시각이 처음 그대로다");

            yield return ContinueFromTitle();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertClock(SeededDay, SeededMinute);
            Assert.IsFalse(SummaryPanel.IsOpen, "플레이한 시간이 그동안의 날로 넘어갔다");
            Assert.IsFalse(Cycle.IsBusy, "다시 연 Game 이 흐름 중이다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "쓰기가 실패한 저장의 재화가 메모리에서 이어지지 않았다");
        }

        [UnityTest]
        public IEnumerator Title_NewGameAfterLeaving_StartsCleanWithoutPreviousRun()
        {
            // 도메인 리로드가 없다: Game → Title → 새 게임에서 앞 판의 날짜·자리·재화와 기다리던 "그동안"의 날이 새 판으로 넘어가지 않는다.
            yield return LoadSeeded();
            Cycle.SetTime(LaterDay, SeededMinute + MinutesLater);
            yield return OpenSettings();
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return LeaveToTitle();
            Assert.AreEqual(Now - DaySeconds, SavedAwayAnchor(), "전제: 앞 판이 기다리던 날을 저장에 실었다");

            Transform title = GameObject.Find(TitleCanvasName).transform;
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);
            PlayModeTestHelpers.Click(title, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 첫날 아침, 시작 지점, 빈 지갑이다. 그동안 화면도 뜨지 않는다.
            AssertClock(FirstDay, WakeMinute);
            Assert.IsFalse(SummaryPanel.IsOpen, "새 게임에 앞 판의 그동안 화면이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "새 게임이 흐름 중이다");
            Assert.IsTrue(Saver.SaveNow(), "새 판을 저장하지 못했다");
            Assert.AreEqual(Now, SavedAwayAnchor(), "새 게임의 저장에 앞 판이 기다리던 날이 실려 있다");
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id);
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(StartSpawnId, out Vector3 start));
            Assert.AreEqual(World.CurrentRegion.WorldToCell(start), PlayerCell, "새 게임이 앞 판의 자리에서 시작했다");
            Assert.AreNotEqual(SeededCoins, Economy.Coins, "새 게임에 앞 판의 재화가 남았다");
            Assert.IsTrue(Player.enabled, "새 게임의 플레이어가 꺼져 있다");
            CollectionAssert.IsEmpty(_duplicateLogs, "같은 주인이 두 번 등록됐다");

            // 새 판은 자기가 본 시각부터 센다: 실제 하루가 지나면 하루만 넘어간다 (앞 판이 기다리던 날과 더해지지 않는다).
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            Assert.AreEqual(FirstDay + 1, Cycle.Day, "새 판의 하루가 앞 판의 날과 더해졌다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Continue_AfterTitle_StickWalksThePlayer()
        {
            // 다시 연 Game 에서 화면 조이스틱을 실제로 밀어 걷는다 (잠금이 풀렸다는 것만이 아니라 입력이 플레이어까지 닿는다).
            yield return LoadGameWithFarm(false, FarmRegionId, _farmStand, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(_farmStand, PlayerCell, "전제: 심은 칸에서 시작한다");

            yield return OpenSettings();
            yield return LeaveToTitle();
            yield return ContinueFromTitle();
            Assert.AreEqual(_farmStand, PlayerCell, "이어하기가 떠난 자리에서 시작하지 않았다");
            float startX = Player.transform.position.x;

            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Player.transform.position.x - startX > MinWalkedCells, "다시 연 Game 에서 조이스틱으로 오른쪽으로 걸음");
            Assert.IsTrue(Object.FindAnyObjectByType<FloatingStick>().IsHeld, "다시 연 Game 의 조이스틱이 손가락을 쥐지 않았다");

            ReleaseTouchStick();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "떼면 선다");
        }

        private IEnumerator LoadSeeded()
        {
            FreezeTime();
            WriteSeededSave(PlayModeTestHelpers.VillageRegionId, _villageStand, null, null, PlayModeTestHelpers.EconomyJson(SeededCoins));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(_villageStand, PlayerCell, "전제: 심은 자리에서 시작한다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "전제: 심은 재화로 시작한다");
        }

        private IEnumerator OpenSettings()
        {
            Services.Get<EventBus>().Publish(new SettingsRequested());
            Assert.IsTrue(Panel().IsOpen, "설정 창이 열리지 않았다");
            yield return null;
        }

        // 떠 있는 설정 창에서 타이틀로를 누르고 예라고 답해 Title 이 뜰 때까지 기다린다.
        private static IEnumerator LeaveToTitle()
        {
            ModalPanel confirm = TitleConfirm();
            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);
        }

        // Title 의 이어하기를 누르고 다시 연 Game 을 잡는다.
        private IEnumerator ContinueFromTitle()
        {
            Transform title = GameObject.Find(TitleCanvasName).transform;
            Assert.IsTrue(title.Find(ContinueButtonName).gameObject.activeSelf, "저장이 있는데 이어하기가 없다");
            PlayModeTestHelpers.Click(title, ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
        }

        private static SettingsPanel Panel()
        {
            GameObject panel = GameObject.Find(HudCanvasName + "/" + PanelName);
            Assert.IsNotNull(panel, "HUD 에 설정 창이 없다");
            return panel.GetComponent<SettingsPanel>();
        }

        private static ModalPanel TitleConfirm()
        {
            return PlayModeTestHelpers.FindPanel(HudCanvasName, TitleConfirmName);
        }

        private static IEnumerator WaitForKeyGuard()
        {
            HudKeys keys = Object.FindAnyObjectByType<HudKeys>();
            Assert.IsNotNull(keys, "HUD 에 HudKeys 가 없다");

            // 막 뜬 창을 HudKeys 가 알아보는 것은 그 프레임의 LateUpdate 다. 한 프레임 넘겨 앞 창의 준비 상태를 읽지 않는다.
            yield return null;
            yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
        }

        // 가상 키보드에서 그 키를 눌렀다 뗀다.
        private IEnumerator PressKey(Key key)
        {
            HoldKeys(key);
            for (int i = 0; i < PressFrames; i++)
            {
                yield return null;
            }

            HoldKeys();
            yield return null;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            for (int i = 0; i < s_duplicateWarnings.Length; i++)
            {
                if (condition.Contains(s_duplicateWarnings[i]))
                {
                    _duplicateLogs.Add(condition);
                }
            }
        }

        // 디스크의 저장에 실린 틈의 기준 시각 (clock 버전 2). 기다리는 날이 없으면 저장할 때의 Now, p 일이 기다리면 Now − p × 하루다.
        private long SavedAwayAnchor()
        {
            string clock = PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId);
            Assert.IsNotNull(clock, "디스크에 clock 섹션이 없다");
            return JsonUtility.FromJson<ClockSaveData>(clock).AwayAnchorUnix;
        }

        // 등록된 저장 주인의 수. 공개 API 가 없어 private 필드를 읽는다 (시험 전용).
        private static int SaveableCount(SaveSystem saves)
        {
            FieldInfo field = typeof(SaveSystem).GetField("_saveables", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "SaveSystem 에 _saveables 가 없다 (시험이 낡았다)");
            return ((System.Collections.ICollection)field.GetValue(saves)).Count;
        }

        // 버스의 이벤트 종류마다 살아 있는 구독의 수. 공개 API 가 없어 private 필드를 읽는다 (시험 전용).
        private sealed class HandlerCounts
        {
            private readonly Dictionary<Type, int> _counts = new Dictionary<Type, int>();

            public HandlerCounts(EventBus bus)
            {
                foreach (KeyValuePair<Type, object> channel in Channels(bus))
                {
                    _counts[channel.Key] = Live(channel.Value);
                }
            }

            public static int Count<TEvent>(EventBus bus) where TEvent : struct
            {
                return Channels(bus).TryGetValue(typeof(TEvent), out object channel) ? Live(channel) : 0;
            }

            public void AssertSame(EventBus bus)
            {
                Dictionary<Type, object> channels = Channels(bus);
                foreach (KeyValuePair<Type, int> expected in _counts)
                {
                    int actual = channels.TryGetValue(expected.Key, out object channel) ? Live(channel) : 0;
                    Assert.AreEqual(expected.Value, actual, "다시 연 Game 의 구독 수가 다르다: " + expected.Key.Name);
                }
            }

            private static Dictionary<Type, object> Channels(EventBus bus)
            {
                FieldInfo field = typeof(EventBus).GetField("_channels", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "EventBus 에 _channels 가 없다 (시험이 낡았다)");
                return (Dictionary<Type, object>)field.GetValue(bus);
            }

            private static int Live(object channel)
            {
                FieldInfo field = channel.GetType().GetField("_handlers", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "버스의 채널에 _handlers 가 없다 (시험이 낡았다)");
                int live = 0;
                foreach (object handler in (IList)field.GetValue(channel))
                {
                    if (handler != null)
                    {
                        live++;
                    }
                }

                return live;
            }
        }
    }
}
