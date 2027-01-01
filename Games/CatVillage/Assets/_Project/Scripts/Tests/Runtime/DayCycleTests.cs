using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    public sealed class DayCycleTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string FromFarmSpawnId = "FromFarm";
        private const string BedSideSpawnId = "BedSide";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string SleepQuestion = "Sleep until morning?";
        private const string ForcedSleepWord = "neighbor";
        private const string TestLineLabel = "Test line";
        private const string TestLineValue = "42";
        private const string TestLineText = "Test line: 42";

        // 게임 1분의 실제 길이 (초). SO_DaySettings_Main 의 값과 같다.
        private const float GameMinuteSeconds = 0.5f;

        // 하루의 끝(1440)보다 1분 앞.
        private const int LastMinuteOfDay = 1439;
        private const int BedtimeMinute = 1440;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.2f;

        // 걷기 시작했다고 보는, 출발 지점에서 벗어난 거리 (유닛).
        private const float WalkedAwayDistance = 2f;

        // Home 안에서 침대와 떨어져 있는 걸을 수 있는 칸. 침대는 BedSide 가 아닌 침대 오른쪽 칸 (2, 5) 에서도 쓸 수 있다.
        private const int ElsewhereCellX = 6;
        private const int ElsewhereCellY = 3;

        // Home 안에서 침대에 닿는(대각선 포함 1칸) 걸을 수 있는 칸. FromFarm 에서 침대를 탭했을 때 서는 칸 (1, 4) 와는 다르다.
        private const int BesideBedCellX = 2;
        private const int BesideBedCellY = 5;

        // Home 의 격자(9 x 7) 밖으로 멀리 떨어진 칸. 걸을 수 있는 칸이 4칸 안에 없어 이동 요청이 거절된다.
        private const int FarOutsideCellX = 20;
        private const int FarOutsideCellY = 3;

        // M10e S3: 새 게임의 첫날과 일어나는 시각, 그동안으로 넘기는 날 수와 돌아온 날.
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int WakeMinute = 360;
        private const int ThreeAwayDays = 3;
        private const int DayAfterThreeAway = 4;

        // Sleep_FlowThrows 가 열어 둔 패널의 취소 토큰. 정리 단계에서도 닿게 필드로 둔다.
        private CancellationTokenSource _pendingShow;

        // DayShown 이 난 순간에 흐름이 잠겨 있었는가 (입력이 풀린 뒤에 나야 한다). 받기 전에는 null.
        private bool? _wasBusyAtDayShown;

        [TearDown]
        public void TearDown()
        {
            // 중첩 기다림(WaitUntil 등) 안에서 실패하면 본문의 finally 가 돌지 않는다. 여기서 한 번 더 해제한다.
            if (Services.TryGet(out EventBus bus))
            {
                bus.Unsubscribe<DayEnded>(OnDayEnded);
                bus.Unsubscribe<DayShown>(OnDayShownRecordBusy);
            }

            ReleasePendingShow();
        }

        [UnityTest]
        public IEnumerator Start_NewGame_HudShowsDayOneSixOClock()
        {
            yield return LoadGameFrozen();

            AssertClock(1, 360);
            Assert.AreEqual("Spring 1  06:00", FindHud().Text);
            Assert.IsFalse(Cycle.IsBusy);
        }

        [UnityTest]
        public IEnumerator Clock_WhileIdle_AdvancesAndHudStepsByTenMinutes()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            ClockHud hud = FindHud();

            // 아무것도 부르지 않는다. Update 가 시계를 돌려야 한다.
            // 배속 8 에서 한 프레임은 게임 6분을 넘지 않으므로, 372 를 처음 넘긴 프레임의 분은 380 보다 작다.
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.MinuteOfDay >= 372, "시계가 스스로 06:12 를 넘김");

            Assert.AreEqual("Spring 1  06:10", hud.Text);
        }

        [UnityTest]
        public IEnumerator Clock_InsideHome_KeepsRunning()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            int enteredAt = Cycle.MinuteOfDay;

            yield return PlayModeTestHelpers.WaitUntil(
                () => Cycle.MinuteOfDay >= enteredAt + 2, "실내에서도 시계가 2분 이상 흐름");

            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
        }

        [UnityTest]
        public IEnumerator Clock_DuringRegionTransition_DoesNotRun()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position), false);

            yield return PlayModeTestHelpers.WaitUntil(() => World.IsTransitioning, "지역 전환 시작");
            int minute = Cycle.MinuteOfDay;
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;

            // 전환 중임을 같은 걸음에서 확인한 프레임에만 분을 단언한다.
            // 전환이 끝난 프레임에는 시계가 다시 흘러 분이 넘어갈 수 있다 (배속 8 에서 프레임마다 게임 0.27분).
            while (World.IsTransitioning)
            {
                Assert.AreEqual(minute, Cycle.MinuteOfDay, "전환 중에는 시계가 멈춘다");
                Assert.Less(Time.realtimeSinceStartup, deadline, "전환이 끝나지 않는다");
                yield return null;
            }

            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
        }

        [UnityTest]
        public IEnumerator Clock_MaximumDeltaTime_IsShorterThanOneGameMinute()
        {
            yield return LoadGame();
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();

            // 복귀 직후의 긴 프레임 하나가 게임 1분을 넘기지 못한다는 전제.
            Assert.Less(
                Time.maximumDeltaTime, settings.SecondsPerGameMinute,
                "한 프레임의 deltaTime 상한이 게임 1분보다 짧아야 한다");
        }

        [UnityTest]
        public IEnumerator Advance_NineThenOneMinute_HudChangesOnTenMinuteStep()
        {
            yield return LoadGameFrozen();
            ClockHud hud = FindHud();

            Cycle.Advance(9f * GameMinuteSeconds);

            AssertClock(1, 369);
            Assert.AreEqual("Spring 1  06:00", hud.Text, "표시 단위(10분)가 바뀌기 전에는 글자가 그대로다");

            Cycle.Advance(GameMinuteSeconds);

            AssertClock(1, 370);
            Assert.AreEqual("Spring 1  06:10", hud.Text);
        }

        [UnityTest]
        public IEnumerator Sleep_WhileConfirmOpen_ClockAndInputAreStopped()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));

            yield return OpenSleepConfirm();

            Assert.IsTrue(Cycle.IsBusy);
            Assert.IsFalse(Player.enabled);
            AssertInputLocked("잠자기 확인이 떠 있는데 입력이 잠기지 않았다");
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(1, 360);

            // 열린 패널을 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator Sleep_Declined_KeepsDayAndUnlocksInput()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return OpenSleepConfirm();

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");

            AssertClock(1, 360);
            Assert.IsTrue(Player.enabled);
            Assert.IsFalse(SleepConfirm.IsOpen);
            Assert.IsFalse(SummaryPanel.IsOpen);
            Assert.IsFalse(
                File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "자지 않았는데 세이브 파일이 생겼다");
        }

        [UnityTest]
        public IEnumerator Sleep_Accepted_StartsNextMorningSavesAndShowsSummary()
        {
            yield return LoadGameFrozen();
            ClockHud hud = FindHud();
            CanvasGroup fader = FindFader();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            Cycle.SetTime(1, 1360);
            yield return OpenSleepConfirm();

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            AssertClock(2, 360);
            Assert.AreEqual("Spring 1, Year 1", SummaryPanel.TitleText);
            Assert.AreEqual("Fell asleep at 22:40." + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            string clock = PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId);
            StringAssert.Contains("\"_day\":2", clock);
            StringAssert.Contains("\"_minuteOfDay\":360", clock);
            StringAssert.Contains(
                "\"_regionId\":\"Home\"", PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));

            // 하루 정산 화면 동안에도 시계가 멈춰 있다.
            Assert.IsTrue(Cycle.IsBusy);
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(2, 360);

            yield return CloseSummary();

            Assert.AreEqual("Spring 2  06:00", hud.Text);
            Assert.AreEqual(0f, fader.alpha, "아침인데 화면이 다 밝아지지 않았다");
            Assert.IsTrue(Player.enabled);
        }

        [UnityTest]
        public IEnumerator Sleep_Accepted_IsOnDiskBeforeSummaryIsShown()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return OpenSleepConfirm();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;

            // 밤이 덮이는 것과 날 넘기기와 저장은 한 동기 구간이다: 밤이 없는 프레임에는 파일이 없고, 밤이 덮인 프레임에는 늘 있다.
            while (!SummaryPanel.IsOpen)
            {
                Assert.AreEqual(Night.IsShown, File.Exists(path), "하루를 넘기는 것과 저장이 한 프레임에 있지 않다");
                Assert.Less(Time.realtimeSinceStartup, deadline, "정산 패널이 뜨지 않는다");
                yield return null;
            }

            // 정산이 열린 것을 처음 본 프레임이다. 저장이 정산보다 먼저 끝나 있어야 한다.
            Assert.IsTrue(File.Exists(path), "정산이 떴는데 세이브 파일이 없다");
            StringAssert.Contains("\"_day\":2", PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_InBed_WakesWhereItStood()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));

            // FromFarm 에서 출발하면 BedSide 칸에 서게 돼 "옮기지 않았다"를 구별하지 못한다. 침대 오른쪽 칸에 서게 한다.
            Mover.Teleport(World.CurrentRegion.CellToWorld(new Vector2Int(ElsewhereCellX, ElsewhereCellY)));
            Bed bed = FindBed();
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(BedSideSpawnId, out Vector3 wakeSpot));

            // 깨어나는 자리(BedSide)가 아닌, 침대에 닿는 가로·세로 옆 칸에 서서 침대를 보고 동작한다.
            Vector2Int bedCell = region.WorldToCell(bed.transform.position);
            Vector2Int stand = default;
            bool found = false;
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
            {
                Vector2Int candidate = bedCell + side;
                if (region.WalkGrid.IsWalkable(candidate) && candidate != region.WorldToCell(wakeSpot))
                {
                    stand = candidate;
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, "전제: 침대 옆에 깨어나는 자리가 아닌 걸을 수 있는 칸이 있다");
            StandFacing(stand, bedCell - stand);
            Assert.IsTrue(Act(), "침대 옆에서 침대를 본 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "침대 옆에서 확인 패널이 뜸");
            Vector2Int stoodAt = PlayerCell;
            Assert.AreNotEqual(region.WorldToCell(wakeSpot), stoodAt, "전제: 깨어나는 자리가 아닌 칸에 서서 자야 한다");

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            Assert.AreSame(region, World.CurrentRegion, "침대에서 잤는데 지역을 다시 만들었다");
            Assert.AreEqual(stoodAt, PlayerCell, "걸어가 선 그 칸에서 깨어나야 한다");

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_RequestedTwice_RunsOnce()
        {
            yield return LoadGameFrozen();

            RequestSleep(false);
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            AssertClock(2, 360);

            yield return CloseSummary();

            // 둘째 요청이 뒤늦게 흐름을 한 번 더 돌리지 않는다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.IsFalse(Cycle.IsBusy);
            Assert.IsFalse(SleepConfirm.IsOpen);
            AssertClock(2, 360);
        }

        [UnityTest]
        public IEnumerator Midnight_ForcesSleepAndWakesBesideHomeBed()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);

            ReachMidnight();
            yield return WaitForSummaryWithoutConfirm();

            AssertClock(2, 360);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
            AssertPlayerOnSpawn(BedSideSpawnId);
            StringAssert.Contains(ForcedSleepWord, SummaryText);
            StringAssert.Contains("\"_day\":2", PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));

            // 옮긴 뒤에 저장한다. 정산 화면에서 앱이 죽어도 집 침대 옆에서 다음 날을 맞는다.
            Vector2Int wakeCell = PlayerCell;
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(HomeRegionId, wakeCell.x, wakeCell.y),
                PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Midnight_WhileWalking_StopsCat()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Vector3 origin = Player.transform.position;
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 farTarget));

            // 먼 칸 쪽으로 스틱을 민 채 출발 지점에서 벗어난다 (M10d S4b: 탭 길의 RequestMoveTo 대신).
            yield return WalkToCell(
                World.CurrentRegion.WorldToCell(farTarget),
                until: () => Vector3.Distance(Player.transform.position, origin) > WalkedAwayDistance);
            Assert.IsTrue(Mover.IsMoving, "전제: 아직 걷는 중이다");

            ReachMidnight();

            // 같은 호출 안에서 고양이가 멈추고 입력이 잠긴다. 지역은 화면이 가려진 뒤에 바뀐다.
            Assert.IsFalse(Mover.IsMoving, "하루의 끝인데 계속 걷는다");
            Assert.IsFalse(Player.enabled);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);

            yield return WaitForSummaryWithoutConfirm();

            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Midnight_InsideHome_DoesNotRebuildRegion()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            Region home = World.CurrentRegion;

            ReachMidnight();
            yield return WaitForSummaryWithoutConfirm();

            Assert.AreSame(home, World.CurrentRegion, "이미 집에 있는데 지역을 다시 만들었다");
            AssertPlayerOnSpawn(BedSideSpawnId);
            AssertClock(2, 360);

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Midnight_ReachedWhileConfirmOpen_SleepsAfterPanelCloses()
        {
            yield return LoadGameFrozen();
            yield return OpenSleepConfirm();

            // 패널이 떠 있는 동안 하루의 끝에 닿는다. 흐름이 돌고 있어 지금은 아무 일도 일어나지 않는다.
            Cycle.SetTime(1, BedtimeMinute);
            Assert.IsTrue(SleepConfirm.IsOpen);

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);

            // 하루의 끝은 한 번뿐인 이벤트가 아니라 상태다. 패널이 닫히면 다음 Advance 가 강제 취침을 요청한다.
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "패널을 닫은 뒤 강제 취침의 정산이 뜸");

            AssertClock(2, 360);
            Assert.IsFalse(SleepConfirm.IsOpen);

            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator DayEnded_SubscriberLine_AppearsInSummary()
        {
            yield return LoadGameFrozen();
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe<DayEnded>(OnDayEnded);
            try
            {
                ReachMidnight();
                yield return WaitForSummaryWithoutConfirm();

                StringAssert.Contains(TestLineText, SummaryText);

                yield return CloseSummary();
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<DayEnded>(OnDayEnded);
            }
        }

        [UnityTest]
        public IEnumerator Sleep_FlowThrows_RecoversScreenAndInput()
        {
            yield return LoadGameFrozen();
            CanvasGroup fader = Object.FindAnyObjectByType<ScreenFader>().GetComponent<CanvasGroup>();
            _pendingShow = new CancellationTokenSource();
            try
            {
                // 정산 패널을 테스트가 먼저 열어 둔다 (결과는 기다리지 않는다).
                // 흐름이 같은 패널을 띄우려는 순간, 곧 화면이 검고 하루가 이미 넘어간 뒤에 InvalidOperationException 이 난다.
                SummaryPanel.ShowAsync("Busy", "Busy", _pendingShow.Token);
                LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));

                RequestSleep(true);
                Assert.IsTrue(Cycle.IsBusy);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "예외 뒤에 흐름이 잠금을 풂");

                Assert.AreEqual(0f, fader.alpha, "검은 화면에 갇혔다");
                Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
                AssertClock(2, 360);
                Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);

                // 예외는 고양이가 침대에 든 뒤에 났다 (M10h). 깨우는 한 곳이 침대의 자는 그림도 끄고 고양이의 제 그림도 켠다.
                BedSleepSpot spot = FindBed().SleepSpot;
                Assert.IsNotNull(spot, "집의 침대에 자는 자리가 없다");
                Assert.IsFalse(spot.IsShown, "예외 뒤에 침대에 자는 그림이 남았다");
                var cat = Player.GetComponent<CatStateDriver>();
                Assert.IsFalse(cat.IsPictureHidden, "예외 뒤에 고양이의 그림이 꺼진 채다");
                Assert.IsFalse(cat.IsAsleep, "예외 뒤에 자고 있다");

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

        // ---- M10e S3: 하루의 사건 ----

        [UnityTest]
        public IEnumerator DayShown_EnteringGame_PublishedOnceWhenControlStarts()
        {
            // 씬보다 먼저 듣는다. 들어온 뒤 첫 프레임에 나간다.
            using (var shown = new EventLog<DayShown>())
            {
                yield return LoadGameFrozen();
                yield return null;
                Cycle.Advance(GameMinuteSeconds);
                Cycle.Advance(GameMinuteSeconds);

                Assert.AreEqual(1, shown.Count, "들어와서 하루가 보인 수");
                Assert.AreEqual(DayShownKind.Entered, shown.Last.Kind);
                Assert.AreEqual(FirstDay, shown.Last.Day);
                Assert.AreEqual(WakeMinute, shown.Last.MinuteOfDay, "들어온 그 시각이다");
            }
        }

        [UnityTest]
        public IEnumerator Sleep_Accepted_PublishesSleepSummaryMorningAndWindowsOnce()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return null;

            EventBus bus = Services.Get<EventBus>();
            _wasBusyAtDayShown = null;
            using (var started = new EventLog<SleepStarted>())
            using (var summaries = new EventLog<DaySummaryShown>())
            using (var shown = new EventLog<DayShown>())
            using (var windows = new EventLog<WindowToggled>())
            {
                bus.Subscribe<DayShown>(OnDayShownRecordBusy);
                try
                {
                    yield return OpenSleepConfirm();
                    Assert.AreEqual(0, started.Count, "확인 창이 떴을 뿐인데 잠이 시작됐다");

                    PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                    yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

                    Assert.AreEqual(1, started.Count, "잠이 시작된 수");
                    Assert.IsFalse(started.Last.IsForced, "침대의 잠은 강제가 아니다");
                    Assert.AreEqual(1, summaries.Count, "정산 창이 뜬 수");
                    Assert.IsFalse(summaries.Last.Summary.IsAway, "잠의 정산이다");
                    Assert.AreEqual(FirstDay, summaries.Last.Summary.EndedDay);
                    Assert.AreEqual(0, summaries.Last.Summary.CoinsEarned, "판 것이 없는 날이다");
                    Assert.AreEqual(0, shown.Count, "정산 창이 떠 있는데 하루가 보였다");

                    yield return CloseSummary();

                    Assert.AreEqual(1, shown.Count, "아침이 보인 수");
                    Assert.AreEqual(DayShownKind.Slept, shown.Last.Kind);
                    Assert.AreEqual(SecondDay, shown.Last.Day);
                    Assert.AreEqual(WakeMinute, shown.Last.MinuteOfDay);
                    Assert.AreEqual(false, _wasBusyAtDayShown, "입력이 풀리기 전에 아침이 보였다");

                    // 그 뒤로는 더 나지 않는다.
                    Cycle.Advance(GameMinuteSeconds);
                    yield return null;
                    Assert.AreEqual(1, started.Count);
                    Assert.AreEqual(1, summaries.Count);
                    Assert.AreEqual(1, shown.Count);

                    // 확인 창이 뜨고 닫히고, 정산 창이 뜨고 닫혔다.
                    AssertWindowSequence(windows, true, false, true, false);
                }
                finally
                {
                    bus.Unsubscribe<DayShown>(OnDayShownRecordBusy);
                }
            }
        }

        [UnityTest]
        public IEnumerator Sleep_Declined_PublishesNoSleepOrMorning()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return null;

            using (var started = new EventLog<SleepStarted>())
            using (var summaries = new EventLog<DaySummaryShown>())
            using (var shown = new EventLog<DayShown>())
            using (var windows = new EventLog<WindowToggled>())
            {
                yield return OpenSleepConfirm();
                PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");

                Assert.AreEqual(0, started.Count, "아니오인데 잠이 시작됐다");
                Assert.AreEqual(0, summaries.Count, "아니오인데 정산 창이 떴다");
                Assert.AreEqual(0, shown.Count, "아니오인데 아침이 보였다");
                AssertWindowSequence(windows, true, false);
            }
        }

        [UnityTest]
        public IEnumerator Midnight_PublishesForcedSleepOnce()
        {
            yield return LoadGameFrozen();
            yield return null;

            using (var started = new EventLog<SleepStarted>())
            using (var shown = new EventLog<DayShown>())
            {
                ReachMidnight();
                yield return WaitForSummaryWithoutConfirm();

                Assert.AreEqual(1, started.Count, "강제 취침이 시작된 수");
                Assert.IsTrue(started.Last.IsForced, "하루의 끝의 잠은 강제다");

                yield return CloseSummary();
                Assert.AreEqual(1, started.Count);
                Assert.AreEqual(1, shown.Count, "아침이 보인 수");
                Assert.AreEqual(DayShownKind.Slept, shown.Last.Kind);
            }
        }

        [UnityTest]
        public IEnumerator Away_ThreeDays_PublishesOneSummaryAndOneMorning()
        {
            yield return LoadGameFrozen();
            yield return null;

            using (var started = new EventLog<SleepStarted>())
            using (var newDays = new EventLog<DayStarted>())
            using (var summaries = new EventLog<DaySummaryShown>())
            using (var shown = new EventLog<DayShown>())
            {
                Assert.IsTrue(Cycle.SkipAhead(ThreeAwayDays, true), "한가한데 날을 넘기지 못했다");
                yield return WaitForAwaySummary();

                Assert.AreEqual(ThreeAwayDays, newDays.Count, "전제: 넘긴 날마다 새 날이 났다");
                Assert.AreEqual(0, started.Count, "그동안은 잠이 아니다");
                Assert.AreEqual(1, summaries.Count, "넘긴 날이 여럿이어도 그동안 창은 하나다");
                Assert.IsTrue(summaries.Last.Summary.IsAway);
                Assert.AreEqual(ThreeAwayDays, summaries.Last.Summary.AwayDays);
                Assert.AreEqual(0, shown.Count, "그동안 창이 떠 있는데 아침이 보였다");

                yield return CloseSummary();

                Assert.AreEqual(1, shown.Count, "넘긴 날이 여럿이어도 아침은 하나다");
                Assert.AreEqual(DayShownKind.Away, shown.Last.Kind);
                Assert.AreEqual(DayAfterThreeAway, shown.Last.Day);
                Assert.AreEqual(WakeMinute, shown.Last.MinuteOfDay);
            }
        }

        // 창이 뜨고 닫힌 순서가 이것이다 (true 가 뜸).
        private static void AssertWindowSequence(EventLog<WindowToggled> windows, params bool[] expected)
        {
            Assert.AreEqual(expected.Length, windows.Count, "창이 뜨고 닫힌 수");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], windows.Events[i].IsOpen, "창의 사건 " + i);
            }
        }

        private void OnDayShownRecordBusy(DayShown message)
        {
            _wasBusyAtDayShown = Cycle.IsBusy;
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

        private static ClockHud FindHud()
        {
            ClockHud hud = Object.FindAnyObjectByType<ClockHud>();
            Assert.IsNotNull(hud, "게임 씬에 ClockHud 가 없다");
            return hud;
        }

        private static CanvasGroup FindFader()
        {
            ScreenFader fader = Object.FindAnyObjectByType<ScreenFader>();
            Assert.IsNotNull(fader, "게임 씬에 ScreenFader 가 없다");
            return fader.GetComponent<CanvasGroup>();
        }

        // 침대에 도착한 것처럼 잠자기를 요청하고 확인 패널이 뜰 때까지 기다린다.
        private IEnumerator OpenSleepConfirm()
        {
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
        }

        // 하루의 끝 1분 전으로 옮긴 뒤 게임 1분을 흘려 하루의 끝에 닿게 한다. 같은 호출 안에서 강제 취침이 시작된다.
        private void ReachMidnight()
        {
            Cycle.SetTime(1, LastMinuteOfDay);
            Cycle.Advance(GameMinuteSeconds);
            Assert.IsTrue(Cycle.IsBusy, "하루의 끝에 닿았는데 잠자기 흐름이 시작되지 않았다");
        }

        // 강제 취침은 묻지 않는다. 정산이 뜰 때까지 확인 패널이 한 번도 열리지 않는지 프레임마다 본다.
        private IEnumerator WaitForSummaryWithoutConfirm()
        {
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (!SummaryPanel.IsOpen)
            {
                Assert.IsFalse(SleepConfirm.IsOpen, "강제 취침인데 확인 패널이 떴다");
                Assert.Less(Time.realtimeSinceStartup, deadline, "정산 패널이 뜨지 않는다");
                yield return null;
            }

            Assert.IsFalse(SleepConfirm.IsOpen, "강제 취침인데 확인 패널이 떴다");
        }

        // 정산 패널을 버튼으로 닫고 화면이 다 밝아져 흐름이 끝날 때까지 기다린다.
        private IEnumerator CloseSummary()
        {
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 닫은 뒤 흐름이 끝남");
            Assert.IsFalse(SummaryPanel.IsOpen);
        }

        private void AssertPlayerOnSpawn(string spawnId)
        {
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(spawnId, out Vector3 spawn), "스폰 지점이 없다: " + spawnId);
            Assert.AreEqual(region.WorldToCell(spawn), PlayerCell, "고양이가 스폰 지점에 있어야 한다: " + spawnId);
        }

        private static void OnDayEnded(DayEnded message)
        {
            message.Summary.AddLine(TestLineLabel, TestLineValue);
        }

        private Bed FindBed()
        {
            Bed bed = World.CurrentRegion.GetComponentInChildren<Bed>();
            Assert.IsNotNull(bed, "Home 에 침대가 없다");
            return bed;
        }
    }
}
