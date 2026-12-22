using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 창을 네 화면비로 PNG 에 남긴다 (M10e S4: 음량 줄이 든 넓은 창, S8: 진동 줄). 게임과 타이틀, 두 언어, 진동을 내는 기기와 못 내는 기기다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class SettingsCaptureTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string GearName = "Settings";
        private const string PanelName = "UI_Settings";
        private const string MusicRow = "Content/Window/MusicVolume";
        private const string VibrationRow = "Content/Window/Vibration";
        private const string SfxRow = "Content/Window/SfxVolume";

        // 아이폰 SE (16:9), 가장 길쭉한 아이폰 (19.5:9), 11 인치 아이패드 (약 10:7), 아이패드 (4:3)
        private static readonly Vector2Int[] s_screens =
        {
            new Vector2Int(1334, 750), new Vector2Int(2532, 1170), new Vector2Int(2388, 1668), new Vector2Int(2048, 1536),
        };

        [UnityTest]
        public IEnumerator Capture_SettingsWindow_OnFourScreens([Values("en", "ko")] string code, [Values(true, false)] bool canVibrate)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            UseDeviceLanguage(code == "ko" ? SystemLanguage.Korean : SystemLanguage.English);
            UseHaptics(new RecordingHaptics(canVibrate));
            string game = canVibrate ? "game" : "game-novib";
            string title = canVibrate ? "title" : "title-novib";
            yield return LoadGameFrozen();
            Transform panel = OpenSettings(HudCanvasName);
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            foreach (Vector2Int screen in s_screens)
            {
                PlayModeTestHelpers.Capture(PathOf(directory, game, code, screen), true, screen.x, screen.y);
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform titlePanel = OpenSettings(TitleCanvasName);

            // 타이틀에서는 진동을 끈 모습을 남긴다 (게임의 것은 켜져 있다)
            titlePanel.Find(VibrationRow).GetComponent<SettingToggle>().Show(false);
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            foreach (Vector2Int screen in s_screens)
            {
                PlayModeTestHelpers.CaptureTitle(PathOf(directory, title, code, screen), screen.x, screen.y);
            }
        }

        // 켠 칸과 끈 칸이 함께 보이게 음량을 조금 줄여 보인다 (저장하지 않는다)
        private static Transform OpenSettings(string canvasName)
        {
            Transform canvas = GameObject.Find(canvasName).transform;
            PlayModeTestHelpers.Click(canvas, GearName);
            Transform panel = canvas.Find(PanelName);
            panel.Find(MusicRow).GetComponent<SettingVolume>().Show(0.6f);
            panel.Find(SfxRow).GetComponent<SettingVolume>().Show(0.8f);
            return panel;
        }

        private static string PathOf(string directory, string scene, string code, Vector2Int screen)
        {
            return Path.Combine(directory, "m10e-s8-settings-" + scene + "-" + code + "-" + screen.x + "x" + screen.y + ".png");
        }
    }
}
