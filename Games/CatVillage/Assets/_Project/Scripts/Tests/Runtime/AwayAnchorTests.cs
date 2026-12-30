using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 틈의 기준 시각 (M11, 세이브 섹션 "clock" 버전 2): 창이 떠 있어 넘기지 못한 "그동안"의 날이 저장에 실려, 그 뒤에 앱이 꺼져도 사라지지 않는다.
    /// 강제 종료의 시점마다 본다: 날이 기다리는 중, 날을 넘긴 직후, 요약 창이 뜬 채. 기다리던 날은 정확히 그 수만큼 한 번만 넘어간다.
    /// 버전 1 의 저장은 M10d 와 같은 결과다 (파일의 저장 시각이 기준). 이상한 기준 시각은 날짜를 버리지 않는다.
    /// 앱을 끄는 것은 Relaunch 다 (씬을 저장 없이 파괴하고 같은 폴더를 다시 읽는다). 전부 [정지] 다.
    /// </summary>
    public sealed class AwayAnchorTests : SceneTestBase
    {
        private const string ClockSectionId = "clock";
        private const string ClockVersionTwoText = "\"_id\":\"clock\",\"_version\":2";
        private const string HomeRegionId = "Home";
        private const string FarmRegionId = "Farm";

        // M2 가 쓴 세이브 파일의 글자 그대로다 (SaveLoadTests 의 GoldenV1Text 를 복사했다). 고치지 않는다. clock 은 버전 1 이라 기준 시각이 없다.
        private const string GoldenV1Text = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // M11 이 쓰는 모양의 파일: clock 이 버전 2 고 틈의 기준 시각이 저장 시각보다 하루(1800초) 앞이다 = 하루가 창 뒤에서 기다리던 채 저장됐다. 고치지 않는다.
        private const string GoldenV2DayWaitingText = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":2,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615,\\\"_awayAnchorUnix\\\":1795533476}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // 같은 파일인데 기다리던 날이 없다: 기준 시각이 저장 시각과 같다. 고치지 않는다.
        private const string GoldenV2NothingWaitingText = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":2,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615,\\\"_awayAnchorUnix\\\":1795535276}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // 골든 파일에 적힌 저장 시각, 날짜, 분, 자리.
        private const long GoldenSavedAtUnix = 1795535276L;
        private const int GoldenDay = 3;
        private const int GoldenMinute = 615;

        // 골든 파일의 기준 시각 자리에 다른 글자를 끼울 때 바꾸는 토막.
        private const string GoldenAnchorText = "\\\"_awayAnchorUnix\\\":1795535276";
        private const string AnchorKeyText = "\\\"_awayAnchorUnix\\\":";

        // 자리를 비운 하루로 세는 실제 시간 (초) 과 한 번에 넘어가는 날 수의 상한.
        private const int DaySeconds = PlayModeTestHelpers.AwayDaySeconds;
        private const int MaxAwayDays = PlayModeTestHelpers.MaxAwayDays;
        private const long ClockMovedBackSeconds = 100000L;

        // 하루에 못 미치는 걸음. 다섯 번이면 합이 하루를 넘는다.
        private const int SmallStepSeconds = DaySeconds / 3;
        private const int SmallStepCount = 5;

        // 아침에 깨는 시각 (분). SO_DaySettings_Main 의 값과 같다.
        private const int WakeMinute = 360;

        // 주기 저장의 간격을 한 번에 채우는 실제 시간 (초). GameSettings.AutoSaveSeconds 보다 훨씬 길다.
        private const float PastAutoSaveSeconds = 100000f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        private const string OneDayBody = "1 day passed.";
        private const string TwoDaysBody = "2 days passed.";
        private const string ThreeDaysBody = "3 days passed.";

        // Village 의 Start 스폰과 골든 파일의 자리.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _goldenCell = new Vector2Int(16, 1);

        [UnityTest]
        public IEnumerator Relaunch_OneDayWaitingBehindShopSavedOnPause_PassesExactlyOneDay()
        {
            yield return LoadSeeded();
            yield return WaitBehindShop(1);

            // 앱이 뒤로 가며 저장한다. 날은 넘기지 못한 채고, 기다리던 하루는 기준 시각에 실린다.
            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay, SeededMinute, Now - DaySeconds);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 1, WakeMinute);
            Assert.AreEqual(OneDayBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            AssertSavedClock(SeededDay + 1, WakeMinute, Now);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + 1);
        }

        [UnityTest]
        public IEnumerator Relaunch_ThreeDaysWaitingBehindShopSavedOnPause_PassesExactlyThreeDays()
        {
            yield return LoadSeeded();
            yield return WaitBehindShop(MaxAwayDays);

            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay, SeededMinute, Now - ((long)MaxAwayDays * DaySeconds));

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + MaxAwayDays, WakeMinute);
            Assert.AreEqual(ThreeDaysBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            AssertSavedClock(SeededDay + MaxAwayDays, WakeMinute, Now);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + MaxAwayDays);
        }

        [UnityTest]
        public IEnumerator Relaunch_TwoDaysWaitingSavedByPeriodicSave_PassesExactlyTwoDays()
        {
            // 창을 연 채 자리를 비우면 그 사이의 저장은 주기 저장이다. M10d 까지는 이 저장이 저장 시각을 지금으로 밀어 기다리던 날이 사라졌다.
            yield return LoadSeeded();
            yield return WaitBehindShop(2);

            Assert.IsTrue(Saver.Advance(PastAutoSaveSeconds), "주기 저장이 파일을 쓰지 않았다");
            AssertSavedClock(SeededDay, SeededMinute, Now - (2L * DaySeconds));

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(TwoDaysBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + 2);
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedTwiceWhileDayWaits_StillPassesOneDay()
        {
            // 기다리는 채로 저장이 되풀이돼도 날이 늘지 않는다. 그 사이의 하루에 못 미친 틈은 틈이 아니다 (창을 보고 있었다).
            yield return LoadSeeded();
            yield return WaitBehindShop(1);
            Saver.NotifyPause(true);

            Now += DaySeconds - 1;
            Cycle.Advance(0f);
            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay, SeededMinute, Now - DaySeconds);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 1, WakeMinute);
            Assert.AreEqual(OneDayBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_DayWaitingThenAwayAfterKill_AddsOnlyWholeDaysOfTheGap()
        {
            // 기다리던 하루 + 꺼 둔 (이틀 − 1초) = 하루 + 하루. 하루에 못 미친 나머지는 버린다.
            yield return LoadSeeded();
            yield return WaitBehindShop(1);
            Saver.NotifyPause(true);
            Now += (2L * DaySeconds) - 1L;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(TwoDaysBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + 2);
        }

        [UnityTest]
        public IEnumerator Relaunch_ThreeDaysWaitingThenLongAway_StopsAtMaxAwayDays()
        {
            yield return LoadSeeded();
            yield return WaitBehindShop(MaxAwayDays);
            Saver.NotifyPause(true);
            Now += 2L * DaySeconds;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + MaxAwayDays, WakeMinute);
            Assert.AreEqual(ThreeDaysBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + MaxAwayDays);
        }

        [UnityTest]
        public IEnumerator Relaunch_DayWaitingThenClockMovedBack_PassesNothingAndCountsOnFromNow()
        {
            yield return LoadSeeded();
            yield return WaitBehindShop(1);
            Saver.NotifyPause(true);
            Now -= ClockMovedBackSeconds;
            Assert.Less(Now, StartUnixSeconds, "전제: 지금이 저장된 기준 시각보다 앞이다");

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 시계를 되돌리면 0 일이다. 날짜와 분은 저장된 그대로다.
            Assert.IsFalse(SummaryPanel.IsOpen, "시계를 되돌렸는데 그동안 화면이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "시계를 되돌렸는데 흐름이 시작됐다");
            AssertClock(SeededDay, SeededMinute);

            // 그 뒤로는 되돌린 지금부터 센다: 실제 하루가 지나면 하루만 넘어간다.
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            AssertClock(SeededDay + 1, WakeMinute);
            Assert.AreEqual(OneDayBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_AwaySummaryOpenWithMoreDaysWaiting_PassesOnlyTheNewDays()
        {
            // 요약 창이 뜬 채: 하루를 비웠다 켜서 그동안 화면이 떠 있고 (그 하루는 이미 넘어가 저장됐다), 닫지 않은 채 이틀이 더 지나고 앱이 꺼진다.
            FreezeTime();
            WriteSeededSave(PlayModeTestHelpers.VillageRegionId, _villageStart, null, null, null);
            Now += DaySeconds;
            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();
            AssertClock(SeededDay + 1, WakeMinute);

            Now += 2L * DaySeconds;
            Cycle.Advance(0f);
            Assert.IsTrue(SummaryPanel.IsOpen, "전제: 그동안 화면이 떠 있는 동안 틈이 생겼다");
            Assert.AreEqual(SeededDay + 1, Cycle.Day, "그동안 화면이 떠 있는데 날이 더 넘어갔다");
            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay + 1, WakeMinute, Now - (2L * DaySeconds));

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            // 먼저 넘긴 하루를 다시 세지 않는다. 새로 기다리던 이틀만 넘어간다.
            AssertClock(SeededDay + 3, WakeMinute);
            Assert.AreEqual(TwoDaysBody, SummaryText);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + 3);
        }

        [UnityTest]
        public IEnumerator Relaunch_SleepSummaryOpenWithDayWaiting_PassesThatDayAfterTheNight()
        {
            // 요약 창이 뜬 채: 잠의 정산이 떠 있는 동안 (새 날은 이미 저장됐다) 실제 하루가 지나고 앱이 꺼진다.
            yield return LoadSeeded();
            yield return SleepToSummary();
            Assert.AreEqual(SeededDay + 1, Cycle.Day, "전제: 잠으로 하루가 넘어갔다");
            AssertSavedClock(SeededDay + 1, WakeMinute, Now);

            Now += DaySeconds;
            Cycle.Advance(0f);
            Assert.AreEqual(SeededDay + 1, Cycle.Day, "정산이 떠 있는데 날이 더 넘어갔다");
            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay + 1, WakeMinute, Now - DaySeconds);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(OneDayBody, SummaryText);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(SeededDay + 2);
        }

        [UnityTest]
        public IEnumerator Relaunch_KilledWithoutSavingWhileDaysWait_CountsFromLastSavedAnchor()
        {
            // 기다리는 동안 한 번도 저장하지 못하고 꺼졌다. 마지막 저장(버전 2, 기다리는 날 없음)의 기준에서 그 틈을 그대로 센다.
            yield return LoadSeeded();
            Assert.IsTrue(Saver.SaveNow(), "전제: 창을 열기 전에 저장했다");
            AssertSavedClock(SeededDay, SeededMinute, Now);
            yield return WaitBehindShop(2);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(TwoDaysBody + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_PausedWhilePlayingNothingWaiting_PassesNothing()
        {
            // 하루에 못 미치는 걸음으로 하루 넘게 플레이하고 저장한 뒤 곧바로 껐다 켠다. 플레이한 시간은 틈이 아니다.
            yield return LoadSeeded();
            for (int i = 0; i < SmallStepCount; i++)
            {
                Now += SmallStepSeconds;
                Cycle.Advance(0f);
            }

            Saver.NotifyPause(true);
            AssertSavedClock(SeededDay, SeededMinute, Now);
            Now += DaySeconds - 1;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(SummaryPanel.IsOpen, "하루에 못 미친 틈에 그동안 화면이 떴다");
            AssertClock(SeededDay, SeededMinute);
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV1FileOneDayLater_PassesOneDayAndSavesVersionTwo()
        {
            // 버전 1 에는 기준 시각이 없다. M10d 와 같이 파일의 저장 시각부터 센다.
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV1Text);
            Now = GoldenSavedAtUnix + DaySeconds;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + 1, WakeMinute);
            Assert.AreEqual(OneDayBody, SummaryText);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "날을 넘기면 집에서 깬다");

            // 넘긴 저장은 버전 2 고 기준 시각은 지금이다.
            StringAssert.Contains(ClockVersionTwoText, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)));
            AssertSavedClock(GoldenDay + 1, WakeMinute, Now);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(GoldenDay + 1);
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV1FileJustUnderOneDayLater_ChangesNothing()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV1Text);
            Now = GoldenSavedAtUnix + DaySeconds - 1;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertGoldenUntouched();
            Assert.AreEqual(
                GoldenV1Text,
                File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)),
                "넘긴 날이 없는데 버전 1 의 파일을 다시 썼다");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV1FileLongAfter_StopsAtMaxAwayDays()
        {
            // 테스트의 시계는 골든 파일의 저장 시각보다 훨씬 뒤에서 시작한다. 상한까지만 넘어간다 (M10d 와 같다).
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV1Text);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + MaxAwayDays, WakeMinute);
            Assert.AreEqual(ThreeDaysBody, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV2FileWithDayWaiting_PassesThatDayWithoutAnyGap()
        {
            // 저장한 순간에 켠다 (틈이 0 초). 기준 시각이 하루 앞이라 기다리던 하루가 넘어간다. 저장 시각에서 세면 0 일이다.
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV2DayWaitingText);
            Now = GoldenSavedAtUnix;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + 1, WakeMinute);
            Assert.AreEqual(OneDayBody, SummaryText);
            AssertSavedClock(GoldenDay + 1, WakeMinute, Now);
            yield return AssertRelaunchWithSummaryOpenPassesNothing(GoldenDay + 1);
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV2FileNothingWaitingJustUnderOneDayLater_ChangesNothing()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV2NothingWaitingText);
            Now = GoldenSavedAtUnix + DaySeconds - 1;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertGoldenUntouched();
            Assert.AreEqual(
                GoldenV2NothingWaitingText,
                File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)),
                "넘긴 날이 없는데 파일을 다시 썼다");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV2FileNothingWaitingTwoDaysLater_PassesTwoDays()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV2NothingWaitingText);
            Now = GoldenSavedAtUnix + (2L * DaySeconds);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + 2, WakeMinute);
            Assert.AreEqual(TwoDaysBody, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_NegativeAnchor_WarnsKeepsDayAndCountsFromSavedTime()
        {
            // 주인이 쓰지 않는 값이다. 던지지 않고 (던지면 날짜가 1 일로 돌아간다) 경고한 뒤 파일의 저장 시각에서 센다.
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenWithAnchor("-5"));
            Now = GoldenSavedAtUnix + (2L * DaySeconds);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[DayCycle\] AwayAnchorIgnored:"));

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + 2, WakeMinute);
            Assert.AreEqual(TwoDaysBody, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_MostNegativeAnchor_KeepsDayAndDoesNotOverflow()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenWithAnchor("-9223372036854775808"));
            Now = GoldenSavedAtUnix + DaySeconds - 1;
            LogAssert.Expect(LogType.Warning, new Regex(@"\[DayCycle\] AwayAnchorIgnored:"));

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertGoldenUntouched();
        }

        [UnityTest]
        public IEnumerator Relaunch_FutureAnchor_KeepsDayAndPassesNothing()
        {
            // 기준이 지금보다 뒤다 (시계를 되돌린 것과 같다). 저장 시각에서는 이틀이 지났지만 기준이 먼저라 0 일이다.
            FreezeTime();
            long now = GoldenSavedAtUnix + (2L * DaySeconds);
            PlayModeTestHelpers.WriteRawSave(
                SaveDirectory, GoldenWithAnchor((now + (10L * DaySeconds)).ToString(CultureInfo.InvariantCulture)));
            Now = now;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertGoldenUntouched();

            // 그 뒤로는 지금부터 센다.
            Now += DaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            AssertClock(GoldenDay + 1, WakeMinute);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_LargestAnchor_KeepsDayAndPassesNothing()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenWithAnchor("9223372036854775807"));
            Now = GoldenSavedAtUnix + (2L * DaySeconds);

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertGoldenUntouched();
        }

        [UnityTest]
        public IEnumerator Relaunch_AncientAnchor_KeepsDayAndStopsAtMaxAwayDays()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenWithAnchor("1"));
            Now = GoldenSavedAtUnix;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + MaxAwayDays, WakeMinute);
            Assert.AreEqual(ThreeDaysBody, SummaryText);
            yield return DismissSummary();
        }

        // [정지] 로 Village 의 시작 자리에 선 저장(버전 1, 지금 저장됨)을 심고 켠다. 틈이 없다.
        private IEnumerator LoadSeeded()
        {
            FreezeTime();
            WriteSeededSave(PlayModeTestHelpers.VillageRegionId, _villageStart, null, null, null);
            yield return Relaunch(SceneNames.Game);
            Assert.IsFalse(Cycle.IsBusy, "전제: 틈 없이 켰다");
        }

        // 가게 창을 연 채 실제로 days 일이 지나게 한다. 창이 떠 있어 날은 넘어가지 못하고 기다린다.
        private IEnumerator WaitBehindShop(int days)
        {
            yield return OpenShop();
            int day = Cycle.Day;
            Now += (long)days * DaySeconds;
            Cycle.Advance(0f);
            Assert.IsTrue(Shop.IsOpen, "전제: 가게 창이 떠 있다");
            Assert.AreEqual(day, Cycle.Day, "가게 창이 떠 있는데 날이 넘어갔다");
            Assert.IsFalse(SummaryPanel.IsOpen, "가게 창이 떠 있는데 그동안 화면이 떴다");
        }

        // 날을 넘긴 직후: 그동안 화면을 닫지 않고 앱을 껐다 켠다. 이미 넘긴 날을 다시 세지 않는다. 끝나면 흐름이 없다.
        private IEnumerator AssertRelaunchWithSummaryOpenPassesNothing(int day)
        {
            Assert.IsTrue(SummaryPanel.IsOpen, "전제: 그동안 화면이 떠 있다");

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(SummaryPanel.IsOpen, "이미 넘긴 날을 다시 세어 그동안 화면이 또 떴다");
            Assert.IsFalse(Cycle.IsBusy, "이미 넘긴 날을 다시 세어 흐름이 또 시작됐다");
            AssertClock(day, WakeMinute);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "날을 넘긴 뒤의 자리가 저장되지 않았다");
        }

        // 디스크의 clock 섹션이 그 날짜와 분, 그 틈의 기준 시각이다 (버전 2 의 글자 그대로).
        private void AssertSavedClock(int day, int minuteOfDay, long awayAnchorUnix)
        {
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(day, minuteOfDay, awayAnchorUnix),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId),
                "디스크의 clock 섹션");
        }

        // 넘긴 날이 없으면 골든 파일의 날짜, 분, 자리 그대로고 흐름이 없다.
        private void AssertGoldenUntouched()
        {
            Assert.IsFalse(SummaryPanel.IsOpen, "넘긴 날이 없는데 그동안 화면이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "넘긴 날이 없는데 흐름이 시작됐다");
            AssertClock(GoldenDay, GoldenMinute);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_goldenCell, PlayerCell);
        }

        // 기다리는 날이 없는 버전 2 의 골든 파일에서 기준 시각의 값만 바꾼 글자.
        private static string GoldenWithAnchor(string anchorText)
        {
            StringAssert.Contains(GoldenAnchorText, GoldenV2NothingWaitingText, "골든 파일에 기준 시각의 토막이 없다 (시험이 낡았다)");
            return GoldenV2NothingWaitingText.Replace(GoldenAnchorText, AnchorKeyText + anchorText);
        }
    }
}
