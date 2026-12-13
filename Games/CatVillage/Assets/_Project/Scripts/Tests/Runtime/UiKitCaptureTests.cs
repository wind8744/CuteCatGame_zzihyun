using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// UI 키트(M10b S5)의 화면을 두 언어로 PNG 로 남긴다: HUD + 핫바, 가게(켜짐·꺼짐, 그리고 첫 Buy 를 누른 채), 대사, 설정, 잠 확인, 털 고르기.
    /// 사람이 틀과 글자의 맞음을 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class UiKitCaptureTests : SceneTestBase
    {
        private const string English = "en";
        private const string Korean = "ko";
        private const string FilePrefix = "s5-";
        private const string SettingsGearName = "Settings";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string BackButtonName = "BackButton";
        private const string HoeItemId = "Hoe";
        private const string CanItemId = "WateringCan";
        private const string CatnipSeedsId = "CatnipSeeds";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const int SeedCount = 6;
        private const int SelectedSlot = 1;

        // 봄 가게는 두 줄(10, 20)이다. 15 면 첫 줄이 켜지고 둘째 줄이 꺼진다.
        private const int ShopCoins = 15;
        private const int PressedRow = 0;
        private const int TuxedoCard = 1;

        // Village 의 아침 장면 (KoreanCaptureTests 와 같다).
        private readonly Vector2Int _morningView = new Vector2Int(33, 15);

        [UnityTest]
        public IEnumerator Capture_HudAndShop_InLanguage([Values(English, Korean)] string code)
        {
            string directory = RequireCaptureDirectory();
            string inventory = PlayModeTestHelpers.InventoryJson(
                SelectedSlot,
                PlayModeTestHelpers.SlotJson(HoeItemId, 1),
                PlayModeTestHelpers.SlotJson(CanItemId, 1),
                PlayModeTestHelpers.SlotJson(CatnipSeedsId, SeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsId, SeedCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            yield return LoadGameWithEconomy(
                true, PlayModeTestHelpers.VillageRegionId, _morningView, null, inventory,
                PlayModeTestHelpers.EconomyJson(ShopCoins));
            SelectLocale(code);
            yield return null;
            SaveShot(directory, code, "hud");

            yield return OpenShop();
            SaveShot(directory, code, "shop");

            // 첫 줄의 Buy 를 누른 채로 찍는다 (포인터를 누르기만 하고 떼지 않는다). 둘째 줄은 재화가 모자라 꺼져 있다.
            Button pressed = ShopRow(PressedRow).Find(BuyButtonName).GetComponent<Button>();
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(pressed.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return null;
            SaveShot(directory, code, "shop-pressed");
            ExecuteEvents.Execute(pressed.gameObject, pointer, ExecuteEvents.pointerUpHandler);

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Capture_Dialogue_InLanguage([Values(English, Korean)] string code)
        {
            string directory = RequireCaptureDirectory();
            yield return LoadGameFrozen();
            SelectLocale(code);
            StandAt(_morningView);
            yield return null;

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return null;
            SaveShot(directory, code, "dialogue");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Capture_Settings_InLanguage([Values(English, Korean)] string code)
        {
            string directory = RequireCaptureDirectory();
            yield return LoadGameFrozen();
            SelectLocale(code);
            yield return null;

            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsNotNull(hud, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            hud.transform.Find(SettingsGearName).GetComponent<Button>().onClick.Invoke();
            yield return null;
            SaveShot(directory, code, "settings");

            SettingsPanel panel = hud.GetComponentInChildren<SettingsPanel>(true);
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "설정 창을 닫은 뒤 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator Capture_SleepConfirm_InLanguage([Values(English, Korean)] string code)
        {
            string directory = RequireCaptureDirectory();
            yield return LoadGameFrozen();
            SelectLocale(code);
            yield return null;

            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
            yield return null;
            SaveShot(directory, code, "confirm");

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !SleepConfirm.IsOpen, "잠 확인 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator Capture_FurPicker_InLanguage([Values(English, Korean)] string code)
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(code == Korean ? SystemLanguage.Korean : SystemLanguage.English);
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return null;

            FurPickerPanel picker = PlayModeTestHelpers.FindFurPicker();
            PlayModeTestHelpers.Click(GameObject.Find(TitleCanvasName).transform, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => picker.IsOpen, "털 고르기가 뜸");

            // 기본이 아닌 카드를 골라 선택 표시가 옮겨 가는 것까지 보인다.
            picker.Select(TuxedoCard);
            yield return null;

            string path = Path.Combine(directory, FilePrefix + code + "-furpicker.png");
            PlayModeTestHelpers.CaptureTitle(path);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);

            PlayModeTestHelpers.Click(picker, BackButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !picker.IsOpen, "Back 으로 털 고르기가 닫힘");
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void SaveShot(string directory, string code, string name)
        {
            string path = Path.Combine(directory, FilePrefix + code + "-" + name + ".png");
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
