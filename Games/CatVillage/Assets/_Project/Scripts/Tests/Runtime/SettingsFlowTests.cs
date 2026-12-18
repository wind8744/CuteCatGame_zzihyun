using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 창의 흐름을 본다: HUD 와 타이틀의 톱니로 열고, 언어 버튼으로 그 자리에서 언어를 바꾸고, 기기 설정 파일에 남고, 닫으면 풀린다.
    /// 한국어 글자는 literal 로, 영어는 표의 영어 그대로 단언한다. 기기 설정은 이 테스트의 임시 폴더 안의 파일이다.
    /// </summary>
    public sealed class SettingsFlowTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string GearName = "Settings";
        private const string PanelName = "UI_Settings";
        private const string ContentName = "Content";
        private const string BlockerName = "Blocker";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";
        private const string TitleLabelPath = "Title";
        private const string ContinueLabelPath = "ContinueButton/Label";
        private const string NewGameLabelPath = "NewGameButton/Label";

        // 창 안의 글자의 자리 (UI_Settings 아래).
        private const string WindowTitlePath = "Content/Window/Title";
        private const string LanguageLabelPath = "Content/Window/LanguageLabel";
        private const string CloseLabelPath = "Content/Window/CloseButton/Label";
        private const string LanguageButtonPathPrefix = "Content/Window/LanguageButton";
        private const string ButtonLabelSuffix = "/Label";

        private const string EnglishCode = "en";
        private const string KoreanCode = "ko";
        private const int EnglishIndex = 0;
        private const int KoreanIndex = 1;

        // 영어는 표의 영어 그대로, 한국어는 ko.tsv 의 값 그대로다.
        private const string EnglishSettings = "Settings";
        private const string EnglishLanguage = "Language";
        private const string EnglishClose = "Close";
        private const string EnglishName = "English";
        private const string EnglishClock = "Spring 1  06:00";
        private const string EnglishContinue = "Continue";
        private const string EnglishNewGame = "New Game";
        private const string EnglishGameTitle = "Cat Village";
        private const string KoreanSettings = "설정";
        private const string KoreanLanguage = "언어";
        private const string KoreanClose = "닫기";
        private const string KoreanName = "한국어";
        private const string KoreanClock = "봄 1일  06:00";
        private const string KoreanContinue = "이어하기";
        private const string KoreanNewGame = "새 게임";
        private const string KoreanStart = "시작";
        private const string KoreanGameTitle = "고양이 마을";
        private const string KoreanConfirmNew = "새 게임을 시작할까요?";
        private const string JuaFontName = "FNT_Jua_SDF";

        // 저장된 설정 섹션과 게임 저장의 모양.
        private const string KoreanSettingsJson = "{\"_language\":\"ko\",\"_leftHanded\":false,\"_musicVolume\":1.0,\"_sfxVolume\":1.0,\"_vibration\":true,\"_reduceShake\":false,\"_aimAssist\":true}";
        private const string EnglishSettingsJson = "{\"_language\":\"en\",\"_leftHanded\":false,\"_musicVolume\":1.0,\"_sfxVolume\":1.0,\"_vibration\":true,\"_reduceShake\":false,\"_aimAssist\":true}";
        private const string SectionIdPrefix = "\"_id\":\"";
        private const string SettingsSectionIdText = "\"_id\":\"settings\"";
        private const int GameSectionCount = 18;

        // 고른 칸에 곱하는 색 (UI 키트, M10b S5): 보조 버튼의 바탕(255, 252, 244)이 강조색(150, 214, 186)이 되는 비율 (UiStyle.SelectedTint).
        private const float PickedRed = 150f / 255f;
        private const float PickedGreen = 214f / 252f;
        private const float PickedBlue = 186f / 244f;
        private const float PickedTolerance = 0.01f;

        // 새 게임의 첫 시각과 심어 두는 저장 (3일째 10:15).
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int SavedDay = 3;
        private const int SavedMinute = 615;
        private const float LongAdvanceSeconds = 60f;
        private const float NothingHappensSeconds = 0.3f;
        private const float StillTolerance = 0.0001f;

        // Runtime 전체의 async void: 설정 창은 하나도 더하지 않는다.
        private const string AsyncVoidWord = "async void";
        private const int AsyncVoidCount = 5;
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";

        private readonly Vector2Int _walkableGrass = new Vector2Int(7, 5);

        [UnityTest]
        public IEnumerator Gear_OnTap_OpensSettingsAndStopsClock()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            Assert.IsFalse(panel.IsOpen, "전제: 설정 창이 닫혀 있다");
            Assert.IsFalse(ContentOf(panel).activeSelf, "닫혀 있는데 내용이 켜져 있다");

            TapGear(hud);

            // 그 호출 안에서 창이 뜨고 시계가 잠긴다.
            Assert.IsTrue(panel.IsOpen, "톱니를 눌렀는데 설정 창이 뜨지 않았다");
            Assert.IsTrue(ContentOf(panel).activeSelf, "창이 떴는데 내용이 꺼져 있다");
            Assert.IsTrue(Cycle.IsBusy, "설정 창이 떴는데 흐름이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, WakeMinute);

            yield return CloseSettings(panel);

            // 닫은 뒤에는 같은 걸음이 시계를 민다. 위의 단언이 "원래 흐르지 않아서"가 아님을 본다.
            Cycle.Advance(LongAdvanceSeconds);
            Assert.Greater(Cycle.MinuteOfDay, WakeMinute, "창이 닫혔는데 시계가 흐르지 않는다");
        }

        [UnityTest]
        public IEnumerator Gear_OnTap_LocksPlayerInput()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            Assert.IsTrue(Player.enabled, "전제: 입력이 풀려 있다");

            TapGear(hud);

            Assert.IsFalse(Player.enabled, "설정 창이 떴는데 입력이 잠기지 않았다");
            AssertInputLocked("설정 창이 떴는데 입력이 잠기지 않았다");

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator Close_OnTap_ResumesClockAndInput()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            Assert.IsTrue(panel.IsOpen, "전제: 설정 창이 떠 있다");

            yield return CloseSettings(panel);

            Assert.IsFalse(ContentOf(panel).activeSelf, "닫았는데 내용이 켜져 있다");
            Assert.IsFalse(Cycle.IsBusy, "닫았는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "닫았는데 입력이 풀리지 않았다");

            // M10d S4b (L): 잠금이 풀렸으면 스틱으로 걷는다 ([정지] 를 풀고 실제로 걷는다).
            Time.timeScale = 1f;
            yield return WalkToCell(_walkableGrass);
            Assert.AreEqual(_walkableGrass, PlayerCell, "닫았는데 스틱으로 걷지 못했다");
        }

        [UnityTest]
        public IEnumerator Gear_DuringOtherFlow_DoesNotOpen()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            yield return OpenShop();

            TapGear(hud);

            Assert.IsFalse(panel.IsOpen, "다른 창이 떠 있는데 설정 창이 떴다");
            Assert.IsTrue(Shop.IsOpen, "설정 요청이 가게 창을 닫았다");

            yield return CloseShop();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 버려진 요청이 줄 서 있다가 창을 닫은 뒤에 시작되지 않는다.
            Assert.IsFalse(panel.IsOpen, "버려진 요청이 가게를 닫은 뒤에 설정 창을 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "가게를 닫은 뒤에 다른 흐름이 시작됐다");
        }

        [UnityTest]
        public IEnumerator Gear_DuringRegionTransition_DoesNotOpen()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position), false);
            Assert.IsTrue(World.IsTransitioning, "전제: 아직 지역 전환 중이다");

            TapGear(hud);

            Assert.IsFalse(panel.IsOpen, "지역 전환 중인데 설정 창이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "지역 전환 중인데 설정 요청이 흐름을 잠갔다");
            Assert.IsTrue(Player.enabled, "지역 전환 중인데 설정 요청이 입력을 잠갔다");

            yield return PlayModeTestHelpers.WaitUntil(() => !World.IsTransitioning, "지역 전환이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(panel.IsOpen, "버려진 요청이 전환이 끝난 뒤에 설정 창을 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "전환이 끝난 뒤에 흐름이 시작됐다");
        }

        [UnityTest]
        public IEnumerator Gear_WhileWindowOpen_IsBlocked()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            yield return null;
            Canvas.ForceUpdateCanvases();

            // 창이 떠 있는 동안 톱니가 있는 자리를 가리는 것은 창의 Blocker 다 (손가락은 톱니에 닿지 않는다).
            GameObject top = TopHit(CenterOnScreen((RectTransform)hud.Find(GearName)));
            Assert.IsNotNull(top, "톱니 자리에 아무것도 맞지 않는다");
            Assert.AreEqual(BlockerName, top.name, "톱니 자리를 가린 것");

            // 그래도 요청이 들어오면 두 번째 창을 띄우지 않고 무시한다 (예상 밖의 오류 로그가 나지 않는다).
            TapGear(hud);
            yield return null;
            Assert.IsTrue(panel.IsOpen, "두 번째 요청이 창을 닫았다");
            Assert.IsTrue(Cycle.IsBusy, "두 번째 요청이 흐름을 풀었다");

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator LanguageButton_OnTap_ChangesLanguageInPlace()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            Assert.AreEqual(EnglishCode, CurrentCode(), "전제: 영어로 시작한다");
            Assert.AreEqual(EnglishClock, ClockDisplay.Text, "전제: 영어 시계");

            TapLanguage(panel, KoreanIndex);

            // 프레임을 넘기지 않고 곧바로 바뀌어 있다. 창은 열린 채다.
            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
            Assert.IsTrue(panel.IsOpen, "언어를 골랐는데 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "언어를 골랐는데 흐름이 풀렸다");

            yield return null;
            Assert.AreEqual(KoreanSettings, LabelOf(panel, WindowTitlePath).text);
            Assert.AreEqual(KoreanLanguage, LabelOf(panel, LanguageLabelPath).text);
            Assert.AreEqual(KoreanClose, LabelOf(panel, CloseLabelPath).text);
            Assert.AreEqual(JuaFontName, LabelOf(panel, WindowTitlePath).font.name);

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator LanguageButton_OnTap_WritesSettingsFile()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            string settingsFile = Path.Combine(SettingsDirectory(), SaveSystem.FileName);
            Assert.IsFalse(File.Exists(settingsFile), "전제: 고르기 전에는 설정 파일이 없다");
            TapGear(hud);

            TapLanguage(panel, KoreanIndex);

            Assert.IsTrue(File.Exists(settingsFile), "언어를 골랐는데 설정 파일이 없다: " + settingsFile);
            Assert.AreEqual(KoreanCode, Services.Get<DeviceSettings>().LanguageCode);
            Assert.AreEqual(KoreanSettingsJson, PlayModeTestHelpers.ReadSection(SettingsDirectory(), DeviceSettings.SectionId));

            TapLanguage(panel, EnglishIndex);

            Assert.AreEqual(EnglishSettingsJson, PlayModeTestHelpers.ReadSection(SettingsDirectory(), DeviceSettings.SectionId));
            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator LanguageButton_OnTap_KeepsWindowOpenAndMovesMark()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);

            TapGear(hud);
            Assert.IsTrue(IsPicked(panel, EnglishIndex), "영어로 시작했는데 영어 칸이 고른 색이 아니다");
            Assert.IsFalse(IsPicked(panel, KoreanIndex), "영어로 시작했는데 한국어 칸이 고른 색이다");

            TapLanguage(panel, KoreanIndex);
            Assert.IsTrue(panel.IsOpen, "한국어를 골랐는데 창이 닫혔다");
            Assert.IsTrue(IsPicked(panel, KoreanIndex), "한국어를 골랐는데 한국어 칸이 고른 색이 아니다");
            Assert.IsFalse(IsPicked(panel, EnglishIndex), "한국어를 골랐는데 영어 칸이 고른 색이다");

            TapLanguage(panel, EnglishIndex);
            Assert.IsTrue(panel.IsOpen, "영어를 골랐는데 창이 닫혔다");
            Assert.IsTrue(IsPicked(panel, EnglishIndex), "영어를 골랐는데 영어 칸이 고른 색이 아니다");
            Assert.IsFalse(IsPicked(panel, KoreanIndex), "영어를 골랐는데 한국어 칸이 고른 색이다");

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator LanguageButton_SameLanguage_SavesButKeepsScreen()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            Assert.IsNull(Services.Get<DeviceSettings>().LanguageCode, "전제: 고른 적이 없다");

            // 지금 언어를 다시 누른다: 화면은 그대로이고, 이 언어로 고정한다는 뜻으로 저장은 한다.
            TapLanguage(panel, EnglishIndex);
            yield return null;

            Assert.AreEqual(EnglishCode, CurrentCode());
            Assert.AreEqual(EnglishClock, ClockDisplay.Text);
            Assert.AreEqual(EnglishSettings, LabelOf(panel, WindowTitlePath).text);
            Assert.IsTrue(IsPicked(panel, EnglishIndex), "같은 언어를 눌렀는데 고른 칸이 바뀌었다");
            Assert.IsTrue(panel.IsOpen, "같은 언어를 눌렀는데 창이 닫혔다");
            Assert.AreEqual(EnglishCode, Services.Get<DeviceSettings>().LanguageCode);
            Assert.AreEqual(EnglishSettingsJson, PlayModeTestHelpers.ReadSection(SettingsDirectory(), DeviceSettings.SectionId));

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator LanguageButtons_InEitherLanguage_ShowNativeNamesInOwnFonts()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);

            AssertNativeNames(panel);

            TapLanguage(panel, KoreanIndex);
            yield return null;
            AssertNativeNames(panel);

            TapLanguage(panel, EnglishIndex);
            yield return null;
            AssertNativeNames(panel);

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator Settings_OpenedInKorean_HasNoLatinLetters()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);

            TapGear(hud);
            yield return null;

            Assert.AreEqual(KoreanSettings, LabelOf(panel, WindowTitlePath).text);
            Assert.AreEqual(KoreanLanguage, LabelOf(panel, LanguageLabelPath).text);
            Assert.AreEqual(KoreanClose, LabelOf(panel, CloseLabelPath).text);
            PlayModeTestHelpers.AssertNoLatinLetters("Settings");

            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterChoosingKorean_StaysKorean()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            TapLanguage(panel, KoreanIndex);
            yield return CloseSettings(panel);

            // 앱을 껐다 켠다: 같은 폴더의 설정 파일을 다시 읽고 시작 언어를 다시 고른다. 기기 언어는 영어다.
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
            PlayModeTestHelpers.AssertNoLatinLetters("Game");
        }

        [UnityTest]
        public IEnumerator NewGame_AfterChoosingKorean_StaysKorean()
        {
            FreezeTime();
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);
            TapGear(title);
            TapLanguage(panel, KoreanIndex);
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            Assert.IsFalse(panel.IsOpen, "전제: 설정 창을 닫았다");
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            PlayModeTestHelpers.Click(title, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            Assert.AreEqual(KoreanConfirmNew, confirm.BodyText);
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();

            // 새 게임은 게임 저장만 비운다. 고른 언어는 다른 파일이라 그대로다.
            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
            Assert.AreEqual(KoreanSettingsJson, PlayModeTestHelpers.ReadSection(SettingsDirectory(), DeviceSettings.SectionId));
        }

        [UnityTest]
        public IEnumerator Title_WithSettingsFileOnly_HasNoContinue()
        {
            // 언어만 고른 기기: 설정 파일은 있고 게임 저장은 없다.
            Services.Get<DeviceSettings>().SetLanguageCode(KoreanCode);
            Assert.IsTrue(File.Exists(Path.Combine(SettingsDirectory(), SaveSystem.FileName)), "전제: 설정 파일이 있다");
            UseDeviceLanguage(SystemLanguage.English);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Transform title = FindCanvas(TitleCanvasName);
            Assert.IsFalse(Services.Get<SaveSystem>().HasSave, "설정 파일이 게임 저장으로 읽혔다");
            Assert.IsFalse(title.Find(ContinueButtonName).gameObject.activeSelf, "설정 파일만 있는데 Continue 가 켜져 있다");
            Assert.AreEqual(KoreanStart, title.Find(NewGameLabelPath).GetComponent<TMP_Text>().text);
        }

        [UnityTest]
        public IEnumerator GameSave_AfterChoosingLanguage_HasSeventeenSectionsAndNoSettings()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);
            TapGear(hud);
            TapLanguage(panel, KoreanIndex);
            yield return CloseSettings(panel);

            Saver.SaveNow();

            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Assert.IsTrue(File.Exists(path), "게임 저장 파일이 없다: " + path);
            string text = File.ReadAllText(path);
            Assert.AreEqual(GameSectionCount, CountOf(text, SectionIdPrefix), "저장에 든 섹션의 수: " + text);
            Assert.AreEqual(0, CountOf(text, SettingsSectionIdText), "게임 저장에 설정 섹션이 섞였다: " + text);
        }

        [UnityTest]
        public IEnumerator Title_GearOnTap_OpensSettings()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);
            Assert.IsFalse(panel.IsOpen, "전제: 설정 창이 닫혀 있다");

            TapGear(title);

            Assert.IsTrue(panel.IsOpen, "톱니를 눌렀는데 설정 창이 뜨지 않았다");
            Assert.IsTrue(ContentOf(panel).activeSelf, "창이 떴는데 내용이 꺼져 있다");
            Assert.AreEqual(EnglishSettings, LabelOf(panel, WindowTitlePath).text);
            Assert.AreEqual(EnglishLanguage, LabelOf(panel, LanguageLabelPath).text);
            Assert.AreEqual(EnglishClose, LabelOf(panel, CloseLabelPath).text);
            Assert.IsFalse(Services.Get<ISceneFlow>().IsLoading, "톱니를 눌렀는데 씬을 불러오기 시작했다");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
        }

        [UnityTest]
        public IEnumerator Title_SettingsOpen_BlocksStartButtons()
        {
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);
            Assert.IsTrue(title.Find(ContinueButtonName).gameObject.activeSelf, "전제: 저장이 있어 Continue 가 켜져 있다");

            TapGear(title);
            yield return null;
            Canvas.ForceUpdateCanvases();

            // 창이 떠 있는 동안 Continue, 새 게임, 톱니의 자리를 가리는 것은 창의 Blocker 다.
            string[] covered = { ContinueButtonName, NewGameButtonName, GearName };
            for (int i = 0; i < covered.Length; i++)
            {
                GameObject top = TopHit(CenterOnScreen((RectTransform)title.Find(covered[i])));
                Assert.IsNotNull(top, covered[i] + " 자리에 아무것도 맞지 않는다");
                Assert.AreEqual(BlockerName, top.name, covered[i] + " 자리를 가린 것");
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
        }

        [UnityTest]
        public IEnumerator Title_LanguageButtonWithSave_UpdatesAllLabels()
        {
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);
            Assert.AreEqual(EnglishGameTitle, TextOf(title, TitleLabelPath), "전제: 영어 제목");
            Assert.AreEqual(EnglishContinue, TextOf(title, ContinueLabelPath), "전제: 영어 Continue");
            Assert.AreEqual(EnglishNewGame, TextOf(title, NewGameLabelPath), "전제: 영어 새 게임");
            TapGear(title);

            TapLanguage(panel, KoreanIndex);
            yield return null;

            // 창 뒤의 글자도 한꺼번에 바뀐다. 창은 열린 채다.
            Assert.IsTrue(panel.IsOpen, "언어를 골랐는데 창이 닫혔다");
            Assert.AreEqual(KoreanGameTitle, TextOf(title, TitleLabelPath));
            Assert.AreEqual(KoreanContinue, TextOf(title, ContinueLabelPath));
            Assert.AreEqual(KoreanNewGame, TextOf(title, NewGameLabelPath));
            Assert.AreEqual(KoreanSettings, LabelOf(panel, WindowTitlePath).text);

            TapLanguage(panel, EnglishIndex);
            yield return null;

            Assert.AreEqual(EnglishGameTitle, TextOf(title, TitleLabelPath));
            Assert.AreEqual(EnglishContinue, TextOf(title, ContinueLabelPath));
            Assert.AreEqual(EnglishNewGame, TextOf(title, NewGameLabelPath));
            PlayModeTestHelpers.Click(panel, CloseButtonName);
        }

        [UnityTest]
        public IEnumerator Title_GearWhileStarting_DoesNotOpen()
        {
            FreezeTime();
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);

            // 게임으로 넘어가는 중이다. 이때의 톱니는 창을 띄우지 않는다.
            PlayModeTestHelpers.Click(title, ContinueButtonName);
            TapGear(title);

            Assert.IsFalse(panel.IsOpen, "게임으로 넘어가는 중에 설정 창이 떴다");
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
        }

        [UnityTest]
        public IEnumerator Title_Close_ReturnsToButtons()
        {
            SeedClockSave();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform title = FindCanvas(TitleCanvasName);
            SettingsPanel panel = PanelOf(title);
            TapGear(title);
            Assert.IsTrue(panel.IsOpen, "전제: 설정 창이 떠 있다");

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.IsFalse(panel.IsOpen, "닫았는데 창이 열려 있다");
            Assert.IsFalse(ContentOf(panel).activeSelf, "닫았는데 내용이 켜져 있다");
            string[] reachable = { ContinueButtonName, NewGameButtonName, GearName };
            for (int i = 0; i < reachable.Length; i++)
            {
                Transform target = title.Find(reachable[i]);
                GameObject top = TopHit(CenterOnScreen((RectTransform)target));
                Assert.IsNotNull(top, reachable[i] + " 자리에 아무것도 맞지 않는다");
                Assert.IsTrue(top.transform.IsChildOf(target), reachable[i] + " 자리를 다른 것이 가린다: " + top.name);
            }
        }

        [UnityTest]
        public IEnumerator Settings_AfterClose_CanOpenAgain()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = PanelOf(hud);

            TapGear(hud);
            TapLanguage(panel, KoreanIndex);
            yield return CloseSettings(panel);

            // 다시 열면 지금 언어의 칸이 칠해져 있다.
            TapGear(hud);
            Assert.IsTrue(panel.IsOpen, "닫은 뒤에 다시 열리지 않았다");
            Assert.IsTrue(IsPicked(panel, KoreanIndex), "다시 열었는데 한국어 칸이 고른 색이 아니다");
            Assert.IsFalse(IsPicked(panel, EnglishIndex), "다시 열었는데 영어 칸이 고른 색이다");
            yield return CloseSettings(panel);

            TapGear(hud);
            Assert.IsTrue(panel.IsOpen, "두 번 닫은 뒤에 다시 열리지 않았다");
            yield return CloseSettings(panel);
        }

        [UnityTest]
        public IEnumerator Runtime_InSource_HasFiveAsyncVoid()
        {
            int count = 0;
            var found = new List<string>();
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            foreach (string path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                int inFile = CountOf(File.ReadAllText(path), AsyncVoidWord);
                if (inFile > 0)
                {
                    count += inFile;
                    found.Add(Path.GetFileName(path));
                }
            }

            Assert.AreEqual(AsyncVoidCount, count, "Runtime 의 " + AsyncVoidWord + " (주석 포함): " + string.Join(", ", found));
            yield break;
        }

        private string SettingsDirectory()
        {
            return Path.Combine(SaveDirectory, GameServices.SettingsFolderName);
        }

        // 3일째 10:15 의 게임 저장을 심고 SaveSystem 이 그것을 읽게 한다. 기기 설정은 비어 있다.
        private void SeedClockSave()
        {
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute));
            RestartSaveSystem();
        }

        private static string CurrentCode()
        {
            return LocalizationSettings.SelectedLocale.Identifier.Code;
        }

        private static Transform FindCanvas(string canvasName)
        {
            GameObject canvas = GameObject.Find(canvasName);
            Assert.IsNotNull(canvas, "캔버스가 없다: " + canvasName);
            return canvas.transform;
        }

        private static SettingsPanel PanelOf(Transform canvas)
        {
            Transform panel = canvas.Find(PanelName);
            Assert.IsNotNull(panel, canvas.name + " 아래에 설정 창이 없다: " + PanelName);
            Assert.IsTrue(panel.TryGetComponent(out SettingsPanel settings), PanelName + " 에 SettingsPanel 이 없다");
            return settings;
        }

        private static void TapGear(Transform canvas)
        {
            Transform gear = canvas.Find(GearName);
            Assert.IsNotNull(gear, canvas.name + " 아래에 톱니가 없다: " + GearName);
            Assert.IsTrue(gear.TryGetComponent(out Button button), GearName + " 에 Button 이 없다");
            button.onClick.Invoke();
        }

        private static GameObject ContentOf(SettingsPanel panel)
        {
            Transform content = panel.transform.Find(ContentName);
            Assert.IsNotNull(content, PanelName + " 아래에 없다: " + ContentName);
            return content.gameObject;
        }

        private static TMP_Text LabelOf(SettingsPanel panel, string path)
        {
            Transform label = panel.transform.Find(path);
            Assert.IsNotNull(label, PanelName + " 아래에 없다: " + path);
            Assert.IsTrue(label.TryGetComponent(out TMP_Text text), path + " 에 글자가 없다");
            return text;
        }

        private static string TextOf(Transform canvas, string path)
        {
            Transform label = canvas.Find(path);
            Assert.IsNotNull(label, canvas.name + " 아래에 없다: " + path);
            return label.GetComponent<TMP_Text>().text;
        }

        private static Button LanguageButtonOf(SettingsPanel panel, int index)
        {
            string path = LanguageButtonPathPrefix + index;
            Transform button = panel.transform.Find(path);
            Assert.IsNotNull(button, PanelName + " 아래에 없다: " + path);
            return button.GetComponent<Button>();
        }

        private static void TapLanguage(SettingsPanel panel, int index)
        {
            LanguageButtonOf(panel, index).onClick.Invoke();
        }

        // 그 칸이 고른 색이다.
        private static bool IsPicked(SettingsPanel panel, int index)
        {
            Color color = LanguageButtonOf(panel, index).targetGraphic.color;
            return Mathf.Abs(color.r - PickedRed) < PickedTolerance && Mathf.Abs(color.g - PickedGreen) < PickedTolerance
                && Mathf.Abs(color.b - PickedBlue) < PickedTolerance;
        }

        // 두 언어 버튼은 어느 언어에서도 자기 언어의 이름과 자기 언어의 글꼴이다.
        private static void AssertNativeNames(SettingsPanel panel)
        {
            TMP_Text english = LabelOf(panel, LanguageButtonPathPrefix + EnglishIndex + ButtonLabelSuffix);
            TMP_Text korean = LabelOf(panel, LanguageButtonPathPrefix + KoreanIndex + ButtonLabelSuffix);
            Assert.AreEqual(EnglishName, english.text, "영어 버튼의 글자 (현재 언어 " + CurrentCode() + ")");
            Assert.AreEqual(PlayModeTestHelpers.EnglishFontName, english.font.name, "영어 버튼의 글꼴 (현재 언어 " + CurrentCode() + ")");
            Assert.AreEqual(KoreanName, korean.text, "한국어 버튼의 글자 (현재 언어 " + CurrentCode() + ")");
            Assert.AreEqual(JuaFontName, korean.font.name, "한국어 버튼의 글꼴 (현재 언어 " + CurrentCode() + ")");
        }

        // Close 를 눌러 닫고 흐름이 끝날 때까지 기다린 뒤 닫혔는지 단언한다.
        private IEnumerator CloseSettings(SettingsPanel panel)
        {
            Assert.IsTrue(panel.IsOpen, "닫을 설정 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
            Assert.IsFalse(panel.IsOpen, "Close 를 누르고 흐름이 끝났는데 설정 창이 열려 있다");
        }

        // 그 사각형의 한가운데의 화면 좌표 (피벗이 아니다).
        private static Vector2 CenterOnScreen(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        // 그 화면 좌표에서 탭을 받는 맨 위의 UI. 없으면 null.
        private static GameObject TopHit(Vector2 screenPoint)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = screenPoint };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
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
    }
}
