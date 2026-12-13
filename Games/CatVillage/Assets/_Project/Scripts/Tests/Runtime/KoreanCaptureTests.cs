using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 한국어 화면 여섯 장을 PNG 로 남긴다: 타이틀, 밭 + HUD + 안내, 설정 창, 정산, 대사, 도감.
    /// 기기 언어를 한국어로 두고 씬을 열므로 첫 화면부터 한국어(Jua)다. 사람이 글꼴과 배치를 눈으로 확인할 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class KoreanCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string SettingsGearName = "Settings";
        private const string SettingsPanelName = "UI_Settings";
        private const string ResidentsSectionId = "residents";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string TomatoItemId = "Tomato";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string PumpkinCropId = "Pumpkin";

        private const int NoonMinute = 720;
        private const int FirstDay = 1;
        private const int NoDay = 0;
        private const int LevelTwoPoints = 250;
        private const int Dry = 0;
        private const int Watered = 1;

        // Farm 의 흙은 x 5..10, y 10..12 다. 세 칸을 심고 그 왼쪽 풀밭에 선다.
        private const int SoilLeftX = 5;
        private const int SoilY = 11;

        // 타이틀 씬에는 CameraFollow 가 없어 PlayModeTestHelpers.Capture 를 쓸 수 없다. 같은 방식으로 직접 찍는다.
        private const float CaptureCanvasDistance = 1f;

        private const string TitleFileName = "m10a-ko-title.png";
        private const string FarmFileName = "m10a-ko-farm-hud-notice.png";
        private const string SettingsFileName = "m10a-ko-settings.png";
        private const string SummaryFileName = "m10a-ko-summary.png";
        private const string DialogueFileName = "m10a-ko-dialogue.png";
        private const string AlmanacItemsFileName = "m10a-ko-almanac-items.png";
        private const string AlmanacNeighborsFileName = "m10a-ko-almanac-neighbors.png";

        // Village 의 아침 장면: 세 마리가 한 화면에 드는 칸 (ResidentCaptureTests 와 같다).
        private readonly Vector2Int _morningView = new Vector2Int(33, 15);

        // Farm 에서 심은 흙의 왼쪽 풀밭.
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // 집의 바닥 (AlmanacCaptureTests 와 같다).
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator Capture_Title_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return null;

            SaveTitleShot(directory, TitleFileName);
        }

        [UnityTest]
        public IEnumerator Capture_FarmHudAndNotice_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            var plots = new List<string>
            {
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilLeftX, SoilY, CatnipCropId, 1, Dry),
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilLeftX + 1, SoilY, CarrotCropId, 2, Watered),
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilLeftX + 2, SoilY, PumpkinCropId, 1, Dry),
            };
            yield return LoadGameWithFarm(
                true, FarmRegionId, _besideSoil, PlayModeTestHelpers.FarmJson(0, plots.ToArray()), null);

            Cycle.SetTime(SeededDay, NoonMinute);
            yield return null;

            // 안내는 실제 시간으로 사라지므로 뜬 직후에 찍는다. 앞 프레임이 안내의 남은 시간을 한 번에 깎지 않게 한 프레임 흘린 뒤에 낸다.
            Services.Get<EventBus>().Publish(new InventoryFull());
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "안내를 찍기 전에 사라졌다");
            SaveShot(directory, FarmFileName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "안내가 사라짐");
        }

        [UnityTest]
        public IEnumerator Capture_SettingsWindow_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();
            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsNotNull(hud, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            Transform gear = hud.transform.Find(SettingsGearName);
            Assert.IsNotNull(gear, HudCanvasName + " 아래에 톱니가 없다");
            gear.GetComponent<Button>().onClick.Invoke();
            Transform panel = hud.transform.Find(SettingsPanelName);
            Assert.IsNotNull(panel, HudCanvasName + " 아래에 설정 창이 없다");
            Assert.IsTrue(Cycle.IsBusy, "설정 창이 떴는데 흐름이 잠기지 않았다");
            yield return null;

            SaveShot(directory, SettingsFileName);

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator Capture_Summary_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();
            yield return SleepToSummary();
            yield return null;

            SaveShot(directory, SummaryFileName);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Capture_Dialogue_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();
            StandAt(_morningView);
            yield return null;

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return null;

            SaveShot(directory, DialogueFileName);
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Capture_Almanac_InKorean()
        {
            string directory = RequireCaptureDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            // 작물 셋을 알고, Mochi 는 250 점, Nabi 는 만나기만 했다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { CatnipItemId, CarrotItemId, TomatoItemId }),
                ResidentsSectionId,
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, LevelTwoPoints, FirstDay, FirstDay),
                    PlayModeTestHelpers.ResidentJson(NabiId, 0, FirstDay, NoDay)));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");

            yield return OpenAlmanac();
            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "찍을 탭이 작물 탭이 아니다");
            SaveShot(directory, AlmanacItemsFileName);

            yield return ClickAlmanacTab(PlayModeTestHelpers.NeighborsTab);
            Assert.AreEqual(PlayModeTestHelpers.NeighborsTab, AlmanacWindow.SelectedTab, "찍을 탭이 주민 탭이 아니다");
            SaveShot(directory, AlmanacNeighborsFileName);

            yield return CloseAlmanac();
        }

        // 캡처 폴더. 환경 변수가 없으면 이 테스트를 건너뛴다.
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

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        // 타이틀은 카메라 추적이 없다. PlayModeTestHelpers.Capture 와 같게 루트 캔버스를 카메라 공간으로 바꿔 한 번 그린다.
        private static void SaveTitleShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "타이틀에 메인 카메라가 없다");

            int width = PlayModeTestHelpers.CaptureWidth;
            int height = PlayModeTestHelpers.CaptureHeight;
            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousActive = RenderTexture.active;
            var changed = new List<Canvas>();
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = CaptureCanvasDistance;
                    changed.Add(canvas);
                }
            }

            camera.targetTexture = renderTexture;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            for (int i = 0; i < changed.Count; i++)
            {
                changed[i].renderMode = RenderMode.ScreenSpaceOverlay;
                changed[i].worldCamera = null;
            }

            UnityEngine.Object.Destroy(texture);
            renderTexture.Release();
            UnityEngine.Object.Destroy(renderTexture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
