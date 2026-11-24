using System;
using System.Collections;
using System.IO;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 하루의 여러 시각과 지역, 잠자기 화면을 PNG 로 남긴다. 사람이 색과 배치를 눈으로 확인할 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class CaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";
        private const string BedSideSpawnId = "BedSide";

        private const int CaptureDay = 1;
        private const int NoonMinute = 720;
        private const int EveningMinute = 1110;
        private const int NightMinute = 1380;

        // 19.5:9 화면. 농장 양옆의 배경색이 타일과 같은 밝기로 어두워졌는지 본다.
        private const int WideCaptureWidth = 1624;
        private const int WideCaptureHeight = 750;

        private const string DayFileName = "m2_1_day.png";
        private const string DayHudFileName = "m2_2_day_hud.png";
        private const string EveningFileName = "m2_3_evening.png";
        private const string NightFileName = "m2_4_night.png";
        private const string FarmNightWideFileName = "m2_5_farm_night_wide.png";
        private const string HomeFileName = "m2_6_home.png";
        private const string SleepConfirmFileName = "m2_7_sleep_confirm.png";
        private const string SummaryFileName = "m2_8_summary.png";

        [UnityTest]
        public IEnumerator Capture_SavesDayScreenshotsWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 시각을 직접 정해 찍으므로 시계가 스스로 흐르지 않게 얼린다. 페이드와 패널은 실제 시간으로 돈다.
            yield return LoadGameFrozen();

            Cycle.SetTime(CaptureDay, NoonMinute);
            yield return null;
            SaveShot(directory, DayFileName, false);
            SaveShot(directory, DayHudFileName, true);

            Cycle.SetTime(CaptureDay, EveningMinute);
            yield return null;
            SaveShot(directory, EveningFileName, false);

            Cycle.SetTime(CaptureDay, NightMinute);
            yield return null;
            SaveShot(directory, NightFileName, false);

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            string widePath = Path.Combine(directory, FarmNightWideFileName);
            PlayModeTestHelpers.Capture(widePath, false, WideCaptureWidth, WideCaptureHeight);
            Assert.IsTrue(File.Exists(widePath), "캡처 파일이 없다: " + widePath);

            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            yield return null;
            SaveShot(directory, HomeFileName, false);

            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return null;
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            yield return null;
            SaveShot(directory, SleepConfirmFileName, true);

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "화면이 어두워진 뒤 정산 패널이 뜸");
            yield return null;
            SaveShot(directory, SummaryFileName, true);

            // 테스트가 연 패널은 버튼으로 닫고, 아침에 화면이 다 밝아질 때까지 기다린 뒤 끝낸다.
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 닫아 잠자기 흐름이 끝남");
        }

        private static void SaveShot(string directory, string fileName, bool includeUi)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, includeUi);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
