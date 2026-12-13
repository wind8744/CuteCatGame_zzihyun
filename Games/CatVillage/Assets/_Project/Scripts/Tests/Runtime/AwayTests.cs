using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 앱을 꺼 두거나 뒤에 둔 사이에 지난 실제 시간이 날로 넘어가는지 Game 씬에서 확인한다 ("그동안" 흐름).
    /// 실제 시각은 바탕의 Now 로만 움직인다. Now 를 민 뒤 Cycle.Advance(0f) 를 부르거나 프레임을 넘겨 틈을 보게 한다.
    /// 표시가 없는 테스트는 [정지] 다. 그동안 화면의 글자는 언제나 WaitForAwaySummary 를 거친 뒤에 읽는다.
    /// </summary>
    public sealed class AwayTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromFarmSpawnId = "FromFarm";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string EconomySectionId = "economy";

        private const string CatnipItemId = "Catnip";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";

        // 타이틀 씬의 이름들. GameFlowTests 가 쓰는 것과 같다.
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";

        // M2 가 쓴 세이브 파일의 글자 그대로다 (SaveLoadTests 의 GoldenV1Text 를 복사했다). 고치지 않는다.
        // 저장 시각은 1795535276 이고 테스트의 Now 는 1800000000 에서 시작하므로, 그대로 읽으면 상한보다 훨씬 오래 자리를 비운 것이 된다.
        private const string GoldenV1Text = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // 그 파일에 적힌 날짜.
        private const int GoldenDay = 3;

        // 자리를 비운 하루로 세는 실제 시간 (초). 명세의 D.
        private const int DaySeconds = PlayModeTestHelpers.AwayDaySeconds;

        // 자리를 비운 사이에 넘어가는 날 수의 상한.
        private const int MaxAwayDays = PlayModeTestHelpers.MaxAwayDays;

        // 테스트가 만드는 실제 시각의 틈 (초).
        private const long TwoDaysAway = 2L * DaySeconds;
        private const long ThreeDaysAway = 3L * DaySeconds;
        private const long FiveDaysAway = 5L * DaySeconds;
        private const long TenDaysAndABitAway = 10L * DaySeconds + 7L;
        private const long JustUnderOneDayAway = DaySeconds - 1L;
        private const long ClockMovedBackSeconds = 100000L;

        // 하루에 못 미치는 틈. 다섯 번이면 합이 하루를 넘는다 (3000초).
        private const int SmallStepSeconds = 600;
        private const int SmallStepCount = 5;

        // 새 게임의 첫 날짜와, 아침에 깨는 시각·하루의 끝 (분). SO_DaySettings_Main 의 값과 같다.
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int BedtimeMinute = 1440;

        // 게임 1분의 실제 길이 (초). SO_DaySettings_Main 의 값과 같다.
        private const float GameMinuteSeconds = 0.5f;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 걷기 시작했다고 보는, 출발 지점에서 벗어난 거리 (유닛).
        private const float WalkedAwayDistance = 2f;

        // "밭과 상자"의 저장: 재화 5, 상자에 Catnip 2 (하나에 25). 팔리면 55 가 된다.
        private const int SeededCoins = 5;
        private const int SeededBinCatnip = 2;
        private const int CoinsAfterSale = 55;

        // "밭과 상자"의 밭: S 는 심은 날의 물 준 Catnip, S2 는 하루 자란 물 안 준 Carrot.
        private const int NotGrown = 0;
        private const int GrownOnce = 1;
        private const int Dry = 0;
        private const int Watered = 1;

        // 자리를 비우기 전에 오늘 수확해 둔 수. 그동안 화면에는 실리지 않는다.
        private const int HarvestedBeforeLeaving = 2;

        // 화면의 글자.
        private const string DayOneTitle = "Spring 1, Year 1";
        private const string NextMorningHudText = "Spring 2  06:00";
        private const string OneDayFieldAndBinBody = "1 day passed.\nCrops grew: 1\nShipped: 2\nEarned: 50";
        private const string ThreeDaysFieldAndBinBody = "3 days passed.\nCrops grew: 1\nShipped: 2\nEarned: 50";
        private const string OneDayGrewBody = "1 day passed.\nCrops grew: 1";
        private const string TwoDaysBody = "2 days passed.";
        private const string ThreeDaysBody = "3 days passed.";
        private const string BusyText = "Busy";

        // 정산의 줄. 라벨과 값.
        private const string GrewLabel = "Crops grew";
        private const string ShippedLabel = "Shipped";
        private const string EarnedLabel = "Earned";
        private const string GrewValue = "1";
        private const string ShippedValue = "2";
        private const string EarnedValue = "50";
        private const int FieldAndBinLineCount = 3;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // N: Farm 의 풀밭. S: Farm 의 흙. S2: 그 오른쪽의 흙.
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);

        // Village 의 Start 스폰.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        // Home 의 침대 옆 (스폰 BedSide). 날을 넘기면 여기서 깬다.
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        // Home 의 문 앞 (스폰 FromFarm). 침대 옆이 아닌 집 안의 칸이다.
        private readonly Vector2Int _homeDoorway = new Vector2Int(4, 1);

        // 버스로 받은 DayEnded 의 정산을 받은 순서대로 모은다.
        private readonly List<DaySummary> _dayEndedSummaries = new List<DaySummary>();

        // Away_SummaryPanelThrows 가 열어 둔 패널의 취소 토큰. 정리 단계에서도 닿게 필드로 둔다.
        private CancellationTokenSource _pendingShow;

        [TearDown]
        public void TearDown()
        {
            // 중첩 기다림(WaitUntil 등) 안에서 실패하면 본문의 finally 가 돌지 않는다. 여기서 한 번 더 해제한다.
            if (Services.TryGet(out EventBus bus))
            {
                bus.Unsubscribe<DayEnded>(OnDayEnded);
            }

            _dayEndedSummaries.Clear();
            ReleasePendingShow();
        }

        [UnityTest]
        public IEnumerator Relaunch_OneDayAway_GrowsSellsAndWakesAtHomeNextMorning()
        {
            yield return SeedFieldAndBinAway(DaySeconds);

            yield return WaitForAwaySummary();

            Assert.AreEqual(OneDayFieldAndBinBody, SummaryPanel.BodyText);
            AssertClock(SeededDay + 1, WakeMinute);

            // 날을 넘긴 동기 구간이 ClockChanged 를 냈어야 HUD 가 새 날짜다.
            Assert.AreEqual(NextMorningHudText, FindClockHud().Text, "날을 넘긴 뒤에 시계 표시가 옛 날짜 그대로다");
            AssertAtBedSide();

            // S 는 물을 줬으므로 하루 자라고 마른다. S2 는 물을 안 줬으므로 그대로다.
            FarmPlot soil = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(GrownOnce, soil.GrowthDays, "물 준 작물이 하루 자라지 않았다");
            Assert.IsFalse(soil.IsWatered, "하루가 지났는데 물 표시가 남아 있다");
            Assert.AreEqual(GrownOnce, PlotAt(FarmRegionId, _secondSoil).GrowthDays, "물을 안 준 작물의 성장일이 바뀌었다");

            Assert.AreEqual(CoinsAfterSale, Economy.Coins, "상자의 것이 팔려 재화에 더해지지 않았다");
            Assert.AreEqual(0, Economy.ShippedCount, "팔린 뒤에도 상자가 비지 않았다");

            // 그동안 화면이 떠 있는 동안은 검은 바탕이고 입력이 잠겨 있다.
            Assert.IsTrue(Cycle.IsBusy);
            Assert.IsFalse(Player.enabled);
            Assert.AreEqual(1f, FaderAlpha, "그동안 화면의 바탕이 다 가려지지 않았다");

            yield return DismissSummary();

            Assert.IsTrue(Player.enabled, "그동안 화면을 닫았는데 입력이 잠긴 채다");
            Assert.AreEqual(0f, FaderAlpha, "그동안 화면을 닫았는데 화면이 다 밝아지지 않았다");
        }

        [UnityTest]
        public IEnumerator Relaunch_ThreeDaysAway_GrowsOnlyOnceAndAdvancesThreeDays()
        {
            yield return SeedFieldAndBinAway(ThreeDaysAway);

            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 3, WakeMinute);

            // 물은 첫날에 마른다. 날마다 자라는 구현은 Catnip 이 둘째 날에 다 자란다.
            FarmPlot soil = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(GrownOnce, soil.GrowthDays, "물 준 날 수보다 많이 자랐다");
            Assert.IsFalse(Farm.IsMature(soil), "사흘을 비웠다고 물 한 번 준 작물이 다 자랐다");
            Assert.AreEqual(ThreeDaysFieldAndBinBody, SummaryPanel.BodyText);
            Assert.AreEqual(CoinsAfterSale, Economy.Coins, "상자는 첫날에 한 번만 팔린다");

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_TenDaysAway_StopsAtMaxAwayDays()
        {
            yield return SeedFieldAndBinAway(TenDaysAndABitAway);

            yield return WaitForAwaySummary();

            AssertClock(SeededDay + MaxAwayDays, WakeMinute);
            StringAssert.StartsWith(ThreeDaysBody, SummaryPanel.BodyText);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_JustUnderOneDayAway_ChangesNothing()
        {
            FreezeTime();
            WriteFieldAndBinSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string seeded = File.ReadAllText(path);
            Now += JustUnderOneDayAway;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertFieldAndBinUntouched();
            Assert.AreEqual(seeded, File.ReadAllText(path), "넘긴 날이 없는데 세이브 파일을 다시 썼다");
        }

        [UnityTest]
        public IEnumerator Relaunch_ClockMovedBackwards_ChangesNothing()
        {
            FreezeTime();
            WriteFieldAndBinSave();
            Now -= ClockMovedBackSeconds;
            Assert.Less(Now, StartUnixSeconds, "전제: 지금이 저장 시각보다 앞이다");

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertFieldAndBinUntouched();
        }

        [UnityTest]
        public IEnumerator Relaunch_AwayWithNothingToReport_ShowsOnlyDaysLine()
        {
            yield return SeedAway(
                TwoDaysAway, VillageRegionId, _villageStart, PlayModeTestHelpers.FarmJson(0), null, null);

            yield return WaitForAwaySummary();

            Assert.AreEqual(TwoDaysBody, SummaryPanel.BodyText);
            AssertClock(SeededDay + 2, WakeMinute);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_WhileAwaySummaryOpen_DoesNotCountSameTimeAgain()
        {
            yield return SeedFieldAndBinAway(DaySeconds);
            yield return WaitForAwaySummary();

            // 화면보다 저장이 먼저다. 그동안 화면이 떠 있는 지금 디스크에는 넘긴 뒤의 상태가 있다.
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(SeededDay + 1, WakeMinute), ReadSection(ClockSectionId));
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(HomeRegionId, _bedSide.x, _bedSide.y), ReadSection(WorldSectionId));
            Assert.AreEqual(PlayModeTestHelpers.EconomyJson(CoinsAfterSale), ReadSection(EconomySectionId));

            // 닫지 않고 앱을 껐다 켠다. Now 는 그대로다: 넘긴 직후의 저장 시각부터 다시 세면 틈이 없다.
            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(SummaryPanel.IsOpen, "이미 넘긴 틈을 다시 세어 그동안 화면이 또 떴다");
            Assert.IsFalse(Cycle.IsBusy, "이미 넘긴 틈을 다시 세어 흐름이 또 시작됐다");
            AssertClock(SeededDay + 1, WakeMinute);
            Assert.AreEqual(CoinsAfterSale, Economy.Coins);
            AssertAtBedSide();
        }

        [UnityTest]
        public IEnumerator Relaunch_HarvestedBeforeLeaving_IsNotListedInAwaySummary()
        {
            yield return SeedAway(
                DaySeconds,
                VillageRegionId,
                _villageStart,
                PlayModeTestHelpers.FarmJson(
                    HarvestedBeforeLeaving,
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, NotGrown, Watered)),
                null,
                null);

            yield return WaitForAwaySummary();

            // 자리를 비우기 전의 수확은 그동안 일어난 일이 아니다. Harvested 줄이 없다.
            Assert.AreEqual(OneDayGrewBody, SummaryPanel.BodyText);
            Assert.AreEqual(0, Farm.HarvestedToday, "날이 넘어갔는데 오늘의 수확 수가 남아 있다");

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_OldSaveWithoutEconomy_AdvancesDaysWithEmptyBin()
        {
            FreezeTime();

            // 저장 시각은 파일의 것 그대로 둔다 (Now 를 맞추지 않는다). 상한보다 훨씬 오래 자리를 비운 것이 된다.
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV1Text);

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            AssertClock(GoldenDay + MaxAwayDays, WakeMinute);
            AssertAtBedSide();
            Assert.AreEqual(0, Economy.Coins, "경제 섹션이 없는 저장인데 재화가 생겼다");
            Assert.AreEqual(ThreeDaysBody, SummaryPanel.BodyText);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Title_ContinueAfterTwoDaysAway_ShowsAwaySummary()
        {
            FreezeTime();
            WriteFieldAndBinSave();
            Now += TwoDaysAway;
            RestartSaveSystem();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            // Title 은 SceneManager 로 직접 불러왔으므로 ISceneFlow 가 불러오는 중이 아니다.
            PlayModeTestHelpers.Click(FindTitleRoot(), ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Title_NewGameOverOldSave_DoesNotApplyAway()
        {
            FreezeTime();
            WriteFieldAndBinSave();
            Now += FiveDaysAway;
            RestartSaveSystem();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            // 저장이 있으므로 한 번 묻는다. Yes 를 누르면 메모리의 저장이 비워지고 저장 시각도 "본 적 없음"이 된다.
            PlayModeTestHelpers.Click(FindTitleRoot(), NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(SummaryPanel.IsOpen, "새 게임인데 옛 저장의 저장 시각부터 세어 그동안 화면이 떴다");
            AssertClock(FirstDay, WakeMinute);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(StartSpawnId, out Vector3 start));
            Assert.AreEqual(World.CurrentRegion.WorldToCell(start), PlayerCell);
        }

        [UnityTest]
        public IEnumerator LoadGame_NoSave_DoesNotApplyAway()
        {
            yield return LoadGameFrozen();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 저장 시각 0 은 "본 적 없음"이다. 1970년으로 읽는 구현은 상한만큼 날을 넘긴다.
            Assert.IsFalse(SummaryPanel.IsOpen, "저장이 없는데 그동안 화면이 떴다");
            Assert.IsFalse(Cycle.IsBusy);
            AssertClock(FirstDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Update_WallClockJumpsTwoDays_AppliesAwayWithoutExplicitCall()
        {
            yield return LoadFieldAndBin();

            // Advance 를 부르지 않는다. [정지] 에서도 Update 가 실제 시각을 봐야 한다.
            Now += TwoDaysAway;
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 2, WakeMinute);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(CoinsAfterSale, Economy.Coins);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_WallClockJumpInNewGameSession_SkipsDayAndSavesInSameCall()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(
                File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "전제: 새 게임의 세션이라 세이브 파일이 없다");
            RememberNow();

            Now += DaySeconds;
            Cycle.Advance(0f);

            // 그 호출 안에서 날이 넘어가고 저장까지 끝난다. 기다리지 않고 단언한다.
            AssertClock(FirstDay + 1, WakeMinute);
            AssertAtBedSide();
            Assert.IsTrue(Cycle.IsBusy);
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(FirstDay + 1, WakeMinute), ReadSection(ClockSectionId));

            yield return WaitForAwaySummary();
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_SmallWallClockSteps_NeverAddUpToADay()
        {
            Assert.Less(SmallStepSeconds, DaySeconds, "전제: 한 번의 틈은 하루에 못 미친다");
            Assert.GreaterOrEqual(SmallStepCount * SmallStepSeconds, DaySeconds, "전제: 틈의 합은 하루를 넘는다");
            yield return LoadGameFrozen();
            RememberNow();

            for (int i = 0; i < SmallStepCount; i++)
            {
                Now += SmallStepSeconds;
                Cycle.Advance(0f);
            }

            // 하루에 못 미친 틈은 그때그때 버려진다. 쌓이지 않는다.
            Assert.IsFalse(SummaryPanel.IsOpen);
            Assert.IsFalse(Cycle.IsBusy, "하루에 못 미치는 틈들이 쌓여 날이 넘어갔다");
            AssertClock(FirstDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Advance_AwayWhileSleepConfirmOpen_WaitsUntilPanelCloses()
        {
            yield return LoadGameWithEconomy(
                true, HomeRegionId, _bedSide, PlayModeTestHelpers.FarmJson(0), null, null);
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            Now += DaySeconds;
            Cycle.Advance(0f);

            // 확인 패널이 떠 있는 동안에는 넘기지 않고 대기한다.
            AssertClock(SeededDay, SeededMinute);
            Assert.IsTrue(SleepConfirm.IsOpen, "넘길 날이 생겼다고 확인 패널이 닫혔다");
            Assert.IsFalse(SummaryPanel.IsOpen);

            // No 는 버튼만 누른다. 닫히면 대기하던 날이 바로 넘어가 흐름이 다시 잠긴다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return WaitForAwaySummary();

            AssertClock(SeededDay + 1, WakeMinute);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_AwayWhileDaySummaryOpen_ShowsAwaySummaryAfterwards()
        {
            yield return LoadGameFrozen();
            RememberNow();
            yield return SleepToSummary();
            Assert.AreEqual(DayOneTitle, SummaryPanel.TitleText);

            Now += TwoDaysAway;
            Cycle.Advance(0f);

            // 하루 정산이 떠 있는 동안에는 넘기지 않는다. 잠으로 넘어간 하루뿐이다.
            AssertClock(FirstDay + 1, WakeMinute);
            Assert.IsTrue(SummaryPanel.IsOpen);
            Assert.AreEqual(DayOneTitle, SummaryPanel.TitleText, "하루 정산이 떠 있는데 그동안 화면으로 바뀌었다");

            // 정산은 버튼만 누른다. 밝아진 뒤에 대기하던 날이 넘어가고 그동안 화면이 뜬다.
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return WaitForAwaySummary();

            AssertClock(FirstDay + 3, WakeMinute);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_AwayWhileShopOpen_WaitsUntilShopCloses()
        {
            yield return LoadGameFrozen();
            RememberNow();
            yield return OpenShop();

            Now += DaySeconds;
            Cycle.Advance(0f);

            // 가게 창을 대신 닫지 않는다. 떠 있는 동안에는 대기한다.
            Assert.IsTrue(Shop.IsOpen, "넘길 날이 생겼다고 가게 창이 닫혔다");
            AssertClock(FirstDay, WakeMinute);
            Assert.IsFalse(SummaryPanel.IsOpen);

            // Close 는 버튼만 누른다. 닫히면 대기하던 날이 바로 넘어가 흐름이 다시 잠긴다.
            PlayModeTestHelpers.Click(Shop, CloseButtonName);
            yield return WaitForAwaySummary();

            Assert.IsFalse(Shop.IsOpen);
            AssertClock(FirstDay + 1, WakeMinute);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_AwayDuringRegionTransition_AppliesAfterTransition()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RememberNow();
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            Assert.IsTrue(Player.RequestMoveTo(portal.transform.position), "포털까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => World.IsTransitioning, "지역 전환 시작");

            // 전환 중임을 확인한 그 프레임에 틈을 만든다.
            Assert.IsTrue(World.IsTransitioning, "전제: 아직 지역 전환 중이다");
            Now += DaySeconds;
            Cycle.Advance(0f);

            // 전환 중에는 넘기지 않는다. 넘기면 집으로 옮기려다 오류 로그가 난다.
            Assert.AreEqual(FirstDay, Cycle.Day, "지역 전환 중에 날이 넘어갔다");

            yield return WaitForAwaySummary();

            Assert.AreEqual(FirstDay + 1, Cycle.Day);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Advance_AwayWhileWalking_StopsCatAndMovesHome()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RememberNow();
            Vector3 origin = Player.transform.position;
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 farTarget));
            Assert.IsTrue(Player.RequestMoveTo(farTarget), "먼 칸까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector3.Distance(Player.transform.position, origin) > WalkedAwayDistance, "출발 지점에서 벗어남");
            Assert.IsTrue(Mover.IsMoving, "전제: 아직 걷는 중이다");

            Now += DaySeconds;
            Cycle.Advance(0f);

            // 같은 호출 안에서 고양이가 멈추고 입력이 잠기고 집의 침대 옆으로 옮겨진다.
            Assert.IsFalse(Mover.IsMoving, "날이 넘어갔는데 계속 걷는다");
            Assert.IsFalse(Player.enabled);
            AssertAtBedSide();

            yield return WaitForAwaySummary();
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 걷던 길이 남아 있었다면 입력이 풀린 뒤 8배속의 0.3초 동안 침대 옆을 떠난다.
            Assert.AreEqual(_bedSide, PlayerCell, "걷던 길이 남아 있어 입력이 풀리자 다시 걸었다");
        }

        [UnityTest]
        public IEnumerator Advance_TwoAbsencesWhileBusy_AreAppliedTogetherUpToCap()
        {
            yield return LoadGameFrozen();
            RememberNow();
            yield return OpenShop();

            // 1일, 2일, 2일. 대기에 더해지되 상한(3일)에서 멈춘다.
            Now += DaySeconds;
            Cycle.Advance(0f);
            Now += TwoDaysAway;
            Cycle.Advance(0f);
            Now += TwoDaysAway;
            Cycle.Advance(0f);
            Assert.IsTrue(Shop.IsOpen, "전제: 가게 창이 떠 있는 동안 틈이 생겼다");
            AssertClock(FirstDay, WakeMinute);

            // Close 는 버튼만 누른다.
            PlayModeTestHelpers.Click(Shop, CloseButtonName);
            yield return WaitForAwaySummary();

            AssertClock(FirstDay + MaxAwayDays, WakeMinute);
            Assert.AreEqual(ThreeDaysBody, SummaryPanel.BodyText);

            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 대기는 한 번에 비워진다. 남은 날이 또 넘어가지 않는다.
            Assert.IsFalse(SummaryPanel.IsOpen, "대기하던 날을 넘긴 뒤에 그동안 화면이 또 떴다");
            AssertClock(FirstDay + MaxAwayDays, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Away_SummaryOpen_ClockAndInputAreStopped()
        {
            yield return LoadGameFrozen();
            RememberNow();
            Now += DaySeconds;
            yield return WaitForAwaySummary();
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 walkTarget));
            Assert.AreNotEqual(World.CurrentRegion.WorldToCell(walkTarget), PlayerCell, "전제: 걸어갈 칸은 지금 선 칸이 아니다");

            // 그동안 화면이 떠 있는 동안 시계가 멈춰 있다. 흐른다면 게임 2시간이다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay + 1, WakeMinute);

            // 입력과 다른 흐름의 요청은 버려진다.
            Assert.IsFalse(Player.RequestMoveTo(walkTarget), "입력이 잠겨 있는데 이동 요청이 받아들여졌다");
            RequestShop();
            Assert.IsFalse(Shop.IsOpen, "그동안 화면이 떠 있는데 가게 창이 열렸다");
            RequestSleep(false);
            Assert.IsFalse(SleepConfirm.IsOpen, "그동안 화면이 떠 있는데 잠자기 확인 패널이 열렸다");

            yield return DismissSummary();

            // 닫으면 시계가 다시 흐른다.
            Cycle.Advance(GameMinuteSeconds);
            AssertClock(FirstDay + 1, WakeMinute + 1);
        }

        [UnityTest]
        public IEnumerator Away_InsideHome_DoesNotRebuildRegion()
        {
            yield return LoadGameWithEconomy(
                true, HomeRegionId, _homeDoorway, PlayModeTestHelpers.FarmJson(0), null, null);
            Region home = World.CurrentRegion;
            Assert.AreEqual(HomeRegionId, home.Id, "전제: 집 안에서 시작한다");
            Assert.AreEqual(_homeDoorway, PlayerCell, "전제: 침대 옆이 아닌 칸에 서 있다");

            Now += DaySeconds;
            Cycle.Advance(0f);

            // 이미 집이면 지역을 다시 만들지 않고 자리만 옮긴다.
            Assert.AreSame(home, World.CurrentRegion, "이미 집인데 지역을 다시 만들었다");
            Assert.AreEqual(_bedSide, PlayerCell);

            yield return WaitForAwaySummary();
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_SavedAtBedtime_SkipsDaysWithoutForcedSleep()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, BedtimeMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(VillageRegionId, _villageStart.x, _villageStart.y));
            Now += DaySeconds;

            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");

            // 틈을 먼저 본다. 강제 취침이 먼저 일어나는 구현은 제목이 하루 정산이고 날짜가 하나 더 넘어간다.
            Assert.AreEqual(AwayTitle, SummaryPanel.TitleText);
            AssertClock(SeededDay + 1, WakeMinute);

            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 강제 취침이 뒤따라 시작되지도 않는다. 시작됐다면 잠긴 채 어두워지는 중이다 (패널은 페이드 뒤에야 열린다).
            Assert.IsFalse(SummaryPanel.IsOpen);
            Assert.IsFalse(Cycle.IsBusy, "그동안 화면을 닫은 뒤에 강제 취침이 따로 시작됐다");
            Assert.AreEqual(0f, FaderAlpha, "그동안 화면을 닫은 뒤에 화면이 다시 어두워지고 있다");
            AssertClock(SeededDay + 1, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Away_SummaryPanelThrows_KeepsSkippedDaysAndUnlocks()
        {
            yield return LoadGameFrozen();
            RememberNow();
            _pendingShow = new CancellationTokenSource();
            try
            {
                // 정산 패널을 테스트가 먼저 열어 둔다 (결과는 기다리지 않는다).
                // 흐름이 같은 패널을 띄우려는 순간, 곧 날이 이미 넘어가고 저장된 뒤에 InvalidOperationException 이 난다.
                SummaryPanel.ShowAsync(BusyText, BusyText, _pendingShow.Token);
                Assert.IsTrue(SummaryPanel.IsOpen, "전제: 테스트가 정산 패널을 먼저 열어 두었다");
                LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));

                Now += DaySeconds;
                Cycle.Advance(0f);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "예외 뒤에 흐름이 잠금을 풂");

                // 화면이 실패해도 넘긴 날은 저장돼 있고 잠금이 풀린다.
                AssertClock(FirstDay + 1, WakeMinute);
                Assert.AreEqual(PlayModeTestHelpers.ClockJson(FirstDay + 1, WakeMinute), ReadSection(ClockSectionId));
                Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
                Assert.AreEqual(0f, FaderAlpha, "검은 화면에 갇혔다");

                // 테스트가 연 패널을 버튼으로 닫는다.
                PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !SummaryPanel.IsOpen, "테스트가 연 패널이 닫힘");
            }
            finally
            {
                // 단언이 실패해 패널이 열린 채 끝나도 기다림이 남지 않게 한다.
                ReleasePendingShow();
            }
        }

        [UnityTest]
        public IEnumerator Advance_SmallWallClockStepsWhileShopOpen_NeverAddUpToADay()
        {
            Assert.Less(SmallStepSeconds, DaySeconds, "전제: 한 번의 틈은 하루에 못 미친다");
            Assert.GreaterOrEqual(SmallStepCount * SmallStepSeconds, DaySeconds, "전제: 틈의 합은 하루를 넘는다");
            yield return LoadGameFrozen();
            RememberNow();
            yield return OpenShop();

            // 잠겨 있어도 호출마다 틈을 본다. 잠금 확인 뒤에 보는 구현은 닫은 뒤에 1000초를 한 번에 보아 하루를 넘긴다.
            for (int i = 0; i < SmallStepCount; i++)
            {
                Now += SmallStepSeconds;
                Cycle.Advance(0f);
            }

            yield return CloseShop();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(SummaryPanel.IsOpen, "가게 창이 떠 있던 시간이 지난 시간으로 세어졌다");
            Assert.IsFalse(Cycle.IsBusy);
            Assert.AreEqual(0f, FaderAlpha);
            AssertClock(FirstDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Advance_ThreeDaysAway_PublishesDayEndedPerDayWithOneSummary()
        {
            yield return LoadFieldAndBin();

            // 씬을 불러온 뒤에 구독한다. 그 전에는 버스가 없을 수 있다.
            EventBus bus = Services.Get<EventBus>();
            _dayEndedSummaries.Clear();
            bus.Subscribe<DayEnded>(OnDayEnded);
            try
            {
                Now += ThreeDaysAway;
                Cycle.Advance(0f);

                // 그 호출 안에서 날마다 한 번씩 낸다. 한 번만 내고 날짜만 세 번 넘기는 구현은 1번이다.
                Assert.AreEqual(MaxAwayDays, _dayEndedSummaries.Count, "DayEnded 는 넘긴 날마다 한 번씩 나와야 한다");
                DaySummary summary = _dayEndedSummaries[0];
                Assert.IsNotNull(summary);
                Assert.AreSame(summary, _dayEndedSummaries[1], "넘긴 날들은 같은 정산에 모인다");
                Assert.AreSame(summary, _dayEndedSummaries[2], "넘긴 날들은 같은 정산에 모인다");
                Assert.IsTrue(summary.IsAway);
                Assert.AreEqual(MaxAwayDays, summary.AwayDays);
                Assert.AreEqual(SeededDay, summary.EndedDay);
                Assert.AreEqual(SeededMinute, summary.SleptAtMinute);
                Assert.AreEqual(FieldAndBinLineCount, summary.Lines.Count, "정산 줄은 성장, 출하, 수입 셋이어야 한다");
                AssertLine(summary, 0, GrewLabel, GrewValue);
                AssertLine(summary, 1, ShippedLabel, ShippedValue);
                AssertLine(summary, 2, EarnedLabel, EarnedValue);
                AssertClock(SeededDay + MaxAwayDays, WakeMinute);
            }
            finally
            {
                bus.Unsubscribe<DayEnded>(OnDayEnded);
            }

            yield return WaitForAwaySummary();
            yield return DismissSummary();
        }

        private static ClockHud FindClockHud()
        {
            ClockHud hud = Object.FindAnyObjectByType<ClockHud>();
            Assert.IsNotNull(hud, "게임 씬에 ClockHud 가 없다");
            return hud;
        }

        private static Transform FindTitleRoot()
        {
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            return canvas.transform;
        }

        private static void AssertLine(DaySummary summary, int index, string label, string value)
        {
            Assert.AreEqual(label, summary.Lines[index].Label, "정산 줄의 라벨");
            Assert.AreEqual(value, summary.Lines[index].Value, "정산 줄의 값");
        }

        // "밭과 상자"의 farm 섹션: S 에 심은 날의 물 준 Catnip, S2 에 하루 자란 물 안 준 Carrot.
        private string FieldJson()
        {
            return PlayModeTestHelpers.FarmJson(
                0,
                PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, NotGrown, Watered),
                PlayModeTestHelpers.PlotJson(FarmRegionId, _secondSoil.x, _secondSoil.y, CarrotCropId, GrownOnce, Dry));
        }

        // "밭과 상자"의 economy 섹션: 재화 5, 상자에 Catnip 2.
        private static string BinJson()
        {
            return PlayModeTestHelpers.EconomyJson(
                SeededCoins, PlayModeTestHelpers.SlotJson(CatnipItemId, SeededBinCatnip));
        }

        // "밭과 상자"를 심는다 (씬은 불러오지 않는다): Farm 의 N, 위의 밭, 시작 물품, 위의 상자.
        private void WriteFieldAndBinSave()
        {
            WriteSeededSave(FarmRegionId, _besideSoil, FieldJson(), null, BinJson());
        }

        // [정지] 로 "밭과 상자"를 불러온다. 자리를 비운 틈은 없다.
        private IEnumerator LoadFieldAndBin()
        {
            yield return LoadGameWithEconomy(true, FarmRegionId, _besideSoil, FieldJson(), null, BinJson());
        }

        // [정지] 로 저장을 심고, 그 뒤로 awaySeconds 만큼 자리를 비웠다가 앱을 켠다.
        private IEnumerator SeedAway(
            long awaySeconds, string regionId, Vector2Int catCell, string farmJson, string inventoryJson, string economyJson)
        {
            FreezeTime();
            WriteSeededSave(regionId, catCell, farmJson, inventoryJson, economyJson);
            Now += awaySeconds;
            yield return Relaunch(SceneNames.Game);
        }

        // "밭과 상자"를 심고 awaySeconds 만큼 자리를 비웠다가 앱을 켠다.
        private IEnumerator SeedFieldAndBinAway(long awaySeconds)
        {
            yield return SeedAway(awaySeconds, FarmRegionId, _besideSoil, FieldJson(), null, BinJson());
        }

        // 저장 없이 시작한 씬의 시계는 "본 적 없음"이다. 지금을 한 번 보게 해 그 뒤의 틈부터 세게 한다.
        // 프레임이 한 번 돌았는지에 기대지 않는다.
        private void RememberNow()
        {
            Cycle.Advance(0f);
        }

        // 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private void AssertAtBedSide()
        {
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "날을 넘기면 집에서 깬다");
            Assert.AreEqual(_bedSide, PlayerCell, "날을 넘기면 침대 옆에서 깬다");
        }

        // 넘긴 날이 없으면 "밭과 상자"가 심은 그대로다: 흐름도 없고, 분도 물 표시도 상자도 고양이의 자리도 그대로다.
        private void AssertFieldAndBinUntouched()
        {
            Assert.IsFalse(SummaryPanel.IsOpen, "넘긴 날이 없는데 그동안 화면이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "넘긴 날이 없는데 흐름이 시작됐다");
            AssertClock(SeededDay, SeededMinute);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_besideSoil, PlayerCell);
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "넘긴 날이 없는데 물 표시가 사라졌다");
            Assert.AreEqual(SeededCoins, Economy.Coins);
            Assert.AreEqual(SeededBinCatnip, Economy.ShippedCount, "넘긴 날이 없는데 상자가 비었다");
        }

        private void OnDayEnded(DayEnded message)
        {
            _dayEndedSummaries.Add(message.Summary);
        }

        private void ReleasePendingShow()
        {
            if (_pendingShow == null)
            {
                return;
            }

            _pendingShow.Cancel();
            _pendingShow.Dispose();
            _pendingShow = null;
        }
    }
}
