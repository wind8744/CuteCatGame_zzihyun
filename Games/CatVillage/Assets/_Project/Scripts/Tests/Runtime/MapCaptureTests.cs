using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 지도(M10c S6)를 영어·한국어로 PNG 로 남긴다: HUD 의 지도 버튼, 마을에서 연 지도(목장은 잠김), 목장이 열린 뒤 농장에서 연 지도.
    /// 사람이 눈으로 볼 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class MapCaptureTests : SceneTestBase
    {
        private const string EnglishPrefix = "m10c-en-";
        private const string KoreanPrefix = "m10c-ko-";
        private const string HudFileName = "map-button.png";
        private const string VillageFileName = "map-village-locked.png";
        private const string FarmFileName = "map-farm-open.png";
        private const string WideVillageFileName = "map-village-locked-wide.png";

        // 19.5:9 폰 (가장 낮은 캔버스): 지도 창이 안내와 시계 사이에 드는지 본다.
        private const int WideCaptureWidth = 1624;
        private const int WideCaptureHeight = 750;
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string FarmId = "Farm";
        private const string FarmEntrance = "FromVillage";

        [UnityTest]
        public IEnumerator Capture_Map_InEnglish()
        {
            string directory = RequireDirectory();
            yield return CaptureAll(directory, EnglishPrefix);
        }

        [UnityTest]
        public IEnumerator Capture_Map_InKorean()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return CaptureAll(directory, KoreanPrefix);
        }

        private IEnumerator CaptureAll(string directory, string prefix)
        {
            // 새 게임의 마을: HUD 와 지도 (목장은 잠김).
            yield return LoadGameFrozen();
            yield return null;
            SaveShot(directory, prefix + HudFileName);
            yield return ShotMap(directory, prefix + VillageFileName);
            yield return ShotMap(directory, prefix + WideVillageFileName, WideCaptureWidth, WideCaptureHeight);

            // 목장을 연 저장의 농장: 잠김이 풀린 지도.
            yield return LoadQuest(true, null, 0, PlayModeTestHelpers.CompletedQuestJson(SeededDay));
            Assert.IsTrue(World.WarpTo(FarmId, FarmEntrance), "농장으로 옮겨 서지 못했다");
            yield return null;
            yield return ShotMap(directory, prefix + FarmFileName);
        }

        private IEnumerator ShotMap(
            string directory, string fileName,
            int width = PlayModeTestHelpers.CaptureWidth, int height = PlayModeTestHelpers.CaptureHeight)
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            MapPanel panel = hud.Find(MapPanelName).GetComponent<MapPanel>();
            hud.Find(MapButtonName).GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(panel.IsOpen, "지도가 뜨지 않았다");
            yield return null;
            SaveShot(directory, fileName, width, height);
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "지도를 닫음");
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void SaveShot(
            string directory, string fileName,
            int width = PlayModeTestHelpers.CaptureWidth, int height = PlayModeTestHelpers.CaptureHeight)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true, width, height);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
