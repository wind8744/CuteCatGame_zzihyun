using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    public sealed class GameFlowTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameLabelPath = "NewGameButton/Label";
        private const string NewGameConfirmName = "UI_NewGameConfirm";
        private const string StartLabel = "Start";
        private const string NewGameLabel = "New Game";
        private const string NewGameQuestion = "Start a new game?";
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string StartSpawnId = "Start";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string BackupSuffix = ".bak";
        private const string FurSectionId = "fur";
        private const string PickedCardName = "Card1";
        private const string PickerConfirmName = "ConfirmButton";
        private const string PickerBackName = "BackButton";
        private const int PickedCard = 1;
        private const string SavedFurId = "GreyTabby";
        private const string SavedFurJson = "{\"_furId\":\"GreyTabby\"}";

        // 심어 두는 세이브: 3일째 10:15, 농장의 집 문 앞.
        private const int SavedDay = 3;
        private const int SavedMinute = 615;
        private const int SavedCellX = 16;
        private const int SavedCellY = 1;

        // 새 게임의 첫 시각 (DaySettings 의 기상 시각 06:00).
        private const int FirstDay = 1;
        private const int WakeMinute = 360;

        // "씬이 넘어가지 않는다"를 볼 때 기다리는 실제 시간.
        private const float StaySeconds = 0.2f;

        [UnityTest]
        public IEnumerator Boot_WhenLoaded_MovesToTitle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);

            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Title_WhenStartButtonClicked_MovesToGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;

            // 타이틀에는 설정 톱니도 켜진 버튼이다. 아무 버튼이나 찾지 않고 시작 버튼을 이름으로 찾는다.
            Button startButton = FindTitleChild(FindTitleRoot(), NewGameButtonName).GetComponent<Button>();
            Assert.IsNotNull(startButton, "타이틀 씬에 시작 버튼이 없다");

            startButton.onClick.Invoke();
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();

            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<WorldController>(), "게임 씬에 WorldController 가 없다");
        }

        [UnityTest]
        public IEnumerator Title_WithoutSave_ShowsOnlyStart()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Transform titleRoot = FindTitleRoot();
            Assert.IsFalse(FindTitleChild(titleRoot, ContinueButtonName).gameObject.activeSelf, "저장이 없는데 Continue 가 켜져 있다");
            Assert.IsFalse(FindTitleChild(titleRoot, NewGameConfirmName).gameObject.activeSelf, "새 게임 확인 패널이 켜져 있다");
            Assert.AreEqual(StartLabel, FindNewGameLabel(titleRoot).text);
        }

        [UnityTest]
        public IEnumerator Title_WithSave_ShowsContinueAndNewGame()
        {
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Transform titleRoot = FindTitleRoot();
            Assert.IsTrue(FindTitleChild(titleRoot, ContinueButtonName).gameObject.activeSelf, "저장이 있는데 Continue 가 꺼져 있다");
            Assert.AreEqual(NewGameLabel, FindNewGameLabel(titleRoot).text);
        }

        [UnityTest]
        public IEnumerator Title_Continue_StartsFromSavedDay()
        {
            FreezeTime();
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            // Title 은 SceneManager 로 직접 불러왔으므로 ISceneFlow 가 불러오는 중이 아니다.
            PlayModeTestHelpers.Click(FindTitleRoot(), ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            AssertClock(SavedDay, SavedMinute);
        }

        [UnityTest]
        public IEnumerator Title_NewGame_AsksOnceAndStartsFromDayOne()
        {
            FreezeTime();
            SeedClockAndWorldSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform titleRoot = FindTitleRoot();
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            PlayModeTestHelpers.Click(titleRoot, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");

            // 답하기 전에는 씬을 넘기지 않는다.
            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Services.Get<ISceneFlow>().IsLoading, "확인하기 전에 씬을 불러오기 시작했다");
            Assert.AreEqual(NewGameQuestion, confirm.BodyText);

            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();

            // 다시 묻지 않고 첫날 아침, 시작 지역의 시작 지점이다.
            AssertClock(FirstDay, WakeMinute);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(StartSpawnId, out Vector3 start));
            Assert.AreEqual(World.CurrentRegion.WorldToCell(start), PlayerCell);
        }

        [UnityTest]
        public IEnumerator Title_NewGameDeclined_StaysOnTitleAndKeepsSave()
        {
            SeedClockAndWorldSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform titleRoot = FindTitleRoot();
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            PlayModeTestHelpers.Click(titleRoot, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "No 를 눌러 패널이 닫힘");

            yield return PlayModeTestHelpers.WaitForRealSeconds(StaySeconds);
            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Services.Get<ISceneFlow>().IsLoading, "거절했는데 씬을 불러오기 시작했다");
            Assert.IsTrue(Services.Get<SaveSystem>().HasSave, "거절했는데 저장이 비워졌다");

            // 거절한 뒤에도 버튼이 동작한다.
            PlayModeTestHelpers.Click(titleRoot, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 다시 뜸");

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "다시 연 패널이 닫힘");
        }

        [UnityTest]
        public IEnumerator Title_NewGameConfirmed_OldFileBecomesBackupAtFirstSave()
        {
            FreezeTime();
            SeedClockAndWorldSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(path);
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            PlayModeTestHelpers.Click(FindTitleRoot(), NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();

            // 새 게임을 고르고 Game 씬이 뜬 것만으로는 디스크의 이전 저장을 건드리지 않는다.
            Assert.AreEqual(original, File.ReadAllText(path), "첫 저장 전에 파일이 바뀌었다");

            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(autoSave, "게임 씬에 AutoSave 가 없다");
            Assert.IsTrue(autoSave.SaveNow(), "새 게임의 첫 저장이 쓰이지 않았다");

            // 첫 저장이 이전 파일을 백업으로 밀어 낸다.
            Assert.AreEqual(original, File.ReadAllText(path + BackupSuffix), "이전 저장이 백업으로 남지 않았다");
            StringAssert.Contains("\"_day\":1", PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
        }

        [UnityTest]
        public IEnumerator Title_NewGameFurPicked_StartsWithThatFurAndSavesIt()
        {
            FreezeTime();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            FurPickerPanel picker = PlayModeTestHelpers.FindFurPicker();

            // 저장이 없으면 확인 없이 바로 털 고르기가 뜬다. 처음 고른 칸은 기본 털(첫 후보)이다.
            PlayModeTestHelpers.Click(FindTitleRoot(), NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => picker.IsOpen, "털 고르기가 뜸");
            Assert.AreEqual(0, picker.SelectedIndex, "처음 고른 칸이 기본 털이 아니다");
            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name, "고르기 전에 씬이 넘어갔다");

            // 둘째 카드를 눌러 고르고 Start 를 누른다.
            PlayModeTestHelpers.Click(picker, PickedCardName);
            Assert.AreEqual(PickedCard, picker.SelectedIndex, "카드를 눌렀는데 고른 칸이 바뀌지 않았다");
            PlayModeTestHelpers.Click(picker, PickerConfirmName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            PlayerFurController fur = Object.FindAnyObjectByType<PlayerFurController>();
            Assert.IsNotNull(fur, "게임 씬에 PlayerFurController 가 없다");
            string expected = fur.Settings.GetFurId(PickedCard);
            Assert.AreEqual(expected, fur.FurId, "고른 털로 시작하지 않았다");
            Assert.IsFalse(Services.IsRegistered<NewGameChoice>(), "새 게임의 고르기가 쓰인 뒤에도 남아 있다");

            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsTrue(autoSave.SaveNow(), "첫 저장이 쓰이지 않았다");
            StringAssert.Contains(expected, PlayModeTestHelpers.ReadSection(SaveDirectory, FurSectionId), "저장에 고른 털이 없다");
        }

        [UnityTest]
        public IEnumerator Title_FurPickerBack_StaysOnTitleAndKeepsSave()
        {
            SeedClockAndWorldSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);
            FurPickerPanel picker = PlayModeTestHelpers.FindFurPicker();

            PlayModeTestHelpers.Click(FindTitleRoot(), NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => picker.IsOpen, "털 고르기가 뜸");

            // Back 은 고르기를 그만둔다: 타이틀에 남고 저장은 그대로다.
            PlayModeTestHelpers.Click(picker, PickerBackName);
            yield return PlayModeTestHelpers.WaitUntil(() => !picker.IsOpen, "Back 으로 털 고르기가 닫힘");
            yield return PlayModeTestHelpers.WaitForRealSeconds(StaySeconds);
            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Services.Get<ISceneFlow>().IsLoading, "Back 을 눌렀는데 씬을 불러오기 시작했다");
            Assert.IsTrue(Services.Get<SaveSystem>().HasSave, "Back 을 눌렀는데 저장이 비워졌다");
            Assert.IsFalse(Services.IsRegistered<NewGameChoice>(), "Back 을 눌렀는데 새 게임의 고르기가 남았다");
        }

        [UnityTest]
        public IEnumerator Title_ContinueWithSavedFur_SkipsPickerAndKeepsFur()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute),
                FurSectionId,
                SavedFurJson);
            RestartSaveSystem();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            FurPickerPanel picker = PlayModeTestHelpers.FindFurPicker();

            PlayModeTestHelpers.Click(FindTitleRoot(), ContinueButtonName);
            Assert.IsFalse(picker.IsOpen, "이어 하기인데 털 고르기가 떴다");
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            Assert.AreEqual(SavedFurId, Object.FindAnyObjectByType<PlayerFurController>().FurId, "저장된 털이 아니다");
        }

        [UnityTest]
        public IEnumerator Title_HasNoAutoSave()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.IsNull(Object.FindAnyObjectByType<AutoSave>(), "타이틀 씬에는 저장을 부르는 컴포넌트가 없어야 한다");
        }

        [UnityTest]
        public IEnumerator Game_HasSessionEntryAndAutoSave()
        {
            yield return LoadGame();

            Assert.AreEqual(1, Object.FindObjectsByType<GameSession>().Length, "GameSession 의 수");
            Assert.AreEqual(1, Object.FindObjectsByType<AutoSave>().Length, "AutoSave 의 수");
            Assert.IsTrue(Services.IsRegistered<EventBus>(), "EventBus 가 등록돼 있지 않다");
        }

        [UnityTest]
        public IEnumerator ColdStart_BootTitleContinue_RestoresSavedGame()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                "clock",
                PlayModeTestHelpers.ClockJson(4, 700),
                "world",
                PlayModeTestHelpers.WorldJson(FarmRegionId, 16, 1));

            // 빈 Services 에서 처음부터 조립한다. Boot 가 ISceneFlow 와 EventBus 를 등록하고, 세이브는 임시 폴더의 것이다.
            ResetServicesForColdStart();
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            // Boot 가 시작한 씬 로드가 끝나기 전에 Continue 를 누르면 SceneFlow 가 "이미 불러오는 중"이라며 던진다.
            ISceneFlow sceneFlow = Services.Get<ISceneFlow>();
            yield return PlayModeTestHelpers.WaitUntil(() => !sceneFlow.IsLoading, "Boot 의 씬 로드가 끝남");
            Transform titleRoot = GameObject.Find(TitleCanvasName).transform;
            Transform continueButton = titleRoot.Find(ContinueButtonName);
            Assert.IsNotNull(continueButton, "타이틀에 Continue 버튼이 없다");
            yield return PlayModeTestHelpers.WaitUntil(() => continueButton.gameObject.activeSelf, "저장이 있어 Continue 가 켜짐");

            PlayModeTestHelpers.Click(titleRoot, ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            AssertClock(4, 700);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
        }

        // 시계 섹션만 든 세이브를 심고 SaveSystem 이 그것을 읽게 한다.
        private void SeedClockSave()
        {
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, ClockSectionId, PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute));
            RestartSaveSystem();
        }

        // 시계와 위치가 든 세이브를 심고 SaveSystem 이 그것을 읽게 한다.
        private void SeedClockAndWorldSave()
        {
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(FarmRegionId, SavedCellX, SavedCellY));
            RestartSaveSystem();
        }

        private static Transform FindTitleRoot()
        {
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            return canvas.transform;
        }

        // 꺼져 있는 자식도 찾는다.
        private static Transform FindTitleChild(Transform titleRoot, string path)
        {
            Transform child = titleRoot.Find(path);
            Assert.IsNotNull(child, TitleCanvasName + " 아래에 없다: " + path);
            return child;
        }

        private static TMP_Text FindNewGameLabel(Transform titleRoot)
        {
            TMP_Text label = FindTitleChild(titleRoot, NewGameLabelPath).GetComponent<TMP_Text>();
            Assert.IsNotNull(label, NewGameLabelPath + " 에 글자가 없다");
            return label;
        }
    }
}
