using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 실제 시각의 틈을 넘길 날 수로 바꾸는 규칙을 Unity 없이 확인한다.
    /// 하루는 540초, 한 번에 넘기는 상한은 3일로 만든다 (계산하기 쉬운 값이다. 에셋의 하루는 더 길다).
    /// </summary>
    public sealed class AwayTrackerTests
    {
        private const int SecondsPerDay = 540;
        private const int MaxDays = 3;

        // 세이브의 저장 시각으로 쓰는 값. 0 보다 크면 "본 적 있음"이다.
        private const long SavedAt = 1000L;

        // 플레이 모드 테스트의 시계가 시작하는 시각과 같은 크기의 값.
        private const long RealisticNow = 1800000000L;

        [TestCase(0L, MaxDays, 0)]
        [TestCase(539L, MaxDays, 0)]
        [TestCase(540L, MaxDays, 1)]
        [TestCase(1079L, MaxDays, 1)]
        [TestCase(1080L, MaxDays, 2)]
        [TestCase(1620L, MaxDays, 3)]
        [TestCase(1621L, MaxDays, 3)]
        [TestCase(100000000L, MaxDays, 3)]
        [TestCase(-1L, MaxDays, 0)]
        [TestCase(-100000L, MaxDays, 0)]
        [TestCase(long.MaxValue, MaxDays, 3)]
        [TestCase(540L, 0, 0)]
        public void CountDays_ElapsedSeconds_ReturnsWholeDaysUpToCap(long elapsedSeconds, int maxDays, int expectedDays)
        {
            int days = AwayTracker.CountDays(elapsedSeconds, SecondsPerDay, maxDays);

            Assert.AreEqual(expectedDays, days);
        }

        [TestCase(0, MaxDays)]
        [TestCase(SecondsPerDay, -1)]
        public void CountDays_InvalidSettings_Throws(int secondsPerDay, int maxDays)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AwayTracker.CountDays(SecondsPerDay, secondsPerDay, maxDays));
        }

        [TestCase(0, MaxDays)]
        [TestCase(SecondsPerDay, -1)]
        public void Constructor_InvalidSettings_Throws(int secondsPerDay, int maxDays)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AwayTracker(secondsPerDay, maxDays));
        }

        [Test]
        public void Observe_NoSavedTime_OnlyRemembersNow()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(0L);

            tracker.Observe(RealisticNow);

            Assert.AreEqual(0, tracker.PendingDays, "본 적 없는 시계는 1970년부터의 틈을 세지 않는다");

            tracker.Observe(RealisticNow + SecondsPerDay);

            Assert.AreEqual(1, tracker.PendingDays, "한 번 본 뒤로는 틈을 센다");
        }

        [Test]
        public void Observe_GapOfTwoDays_AddsTwoPendingDays()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);
            Assert.AreEqual(0, tracker.PendingDays, "준비: 틈을 보기 전에는 대기가 없다");

            tracker.Observe(TwoDayGapNow());

            Assert.AreEqual(2, tracker.PendingDays, "온전한 하루만 센다. 나머지 100초는 날이 되지 않는다");
        }

        [Test]
        public void Observe_PartialDayGaps_AreDiscardedEachTime()
        {
            const int gapSeconds = 300;
            const int gapCount = 5;
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);

            // 틈의 합은 1500초다. 하루에 못 미친 나머지를 모으는 구현은 2일이 된다.
            long now = SavedAt;
            for (int i = 0; i < gapCount; i++)
            {
                now += gapSeconds;
                tracker.Observe(now);

                Assert.AreEqual(0, tracker.PendingDays, "하루에 못 미치는 틈은 그때마다 버려진다");
            }
        }

        [Test]
        public void Observe_ClockMovedBackwards_AddsNothingAndRestartsFromNow()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(10000L);

            tracker.Observe(4000L);

            Assert.AreEqual(0, tracker.PendingDays, "시계를 뒤로 돌린 음수의 틈은 0일이다");

            tracker.Observe(4540L);

            Assert.AreEqual(1, tracker.PendingDays, "돌린 뒤의 시각부터 다시 센다");
        }

        [Test]
        public void Observe_SameInstantAgain_CountsGapOnce()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);

            tracker.Observe(1540L);

            Assert.AreEqual(1, tracker.PendingDays);

            tracker.Observe(1540L);

            Assert.AreEqual(1, tracker.PendingDays, "한 번 센 틈은 다시 세지 않는다");
        }

        [Test]
        public void Observe_SecondAbsenceBeforeTaking_AccumulatesUpToCap()
        {
            const long twoDays = 1080L;
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);

            tracker.Observe(1540L);

            Assert.AreEqual(1, tracker.PendingDays);

            tracker.Observe(1540L + twoDays);

            Assert.AreEqual(3, tracker.PendingDays, "가져가기 전의 둘째 틈은 대기에 더해진다");

            tracker.Observe(1540L + twoDays + twoDays);

            Assert.AreEqual(MaxDays, tracker.PendingDays, "대기는 상한에서 멈춘다");
        }

        [Test]
        public void TakePending_AfterGap_ReturnsDaysAndClears()
        {
            AwayTracker tracker = CreateTrackerWithTwoPendingDays();

            int taken = tracker.TakePending();

            Assert.AreEqual(2, taken);
            Assert.AreEqual(0, tracker.PendingDays);

            tracker.Observe(TwoDayGapNow());

            Assert.AreEqual(0, tracker.PendingDays, "같은 시간을 두 번 세지 않는다");
        }

        [Test]
        public void Restart_NegativeSavedTime_IsTreatedAsNone()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(-5L);

            tracker.Observe(1000000L);

            Assert.AreEqual(0, tracker.PendingDays, "음수의 저장 시각은 본 적 없음이다");
        }

        [Test]
        public void Restart_WhilePending_ClearsPendingDays()
        {
            AwayTracker tracker = CreateTrackerWithTwoPendingDays();
            Assert.AreEqual(2, tracker.PendingDays, "준비: 대기 2일");

            tracker.Restart(5000L);

            Assert.AreEqual(0, tracker.PendingDays);
        }

        [Test]
        public void Observe_EveryFrame_DoesNotAllocate()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);

            // 프레임마다 도는 경로다. 재는 람다 자체를 미리 한 번 부른다.
            // 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            long now = SavedAt;
            TestDelegate measured = () =>
            {
                now++;
                tracker.Observe(now);
            };
            measured();
            long warmedUpNow = now;
            Assert.AreEqual(SavedAt + 1L, warmedUpNow, "준비: 미리 부른 호출이 시각을 1초 올렸다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.Greater(now, warmedUpNow, "재는 호출이 돌지 않았다");
            Assert.AreEqual(0, tracker.PendingDays, "1초씩의 틈은 하루가 되지 않는다");
        }

        [Test]
        public void AnchorUnix_NeverSeen_IsZero()
        {
            // 0 은 "없음"이다. 새 게임이 한 번도 보기 전에 저장하면 기준 시각을 싣지 않는다.
            AwayTracker tracker = CreateTracker();
            Assert.AreEqual(0L, tracker.AnchorUnix, "만들자마자");

            tracker.Restart(0L);
            Assert.AreEqual(0L, tracker.AnchorUnix, "본 적 없음으로 시작한 뒤");

            tracker.Restart(-5L);
            Assert.AreEqual(0L, tracker.AnchorUnix, "음수의 시각으로 시작한 뒤");
        }

        [Test]
        public void AnchorUnix_NothingPending_IsLastSeen()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);
            Assert.AreEqual(SavedAt, tracker.AnchorUnix, "시작한 시각이 기준이다");

            // 하루에 못 미친 틈은 버려진다. 기준도 지금으로 따라온다 (플레이한 시간은 틈이 아니다).
            tracker.Observe(SavedAt + SecondsPerDay - 1L);
            Assert.AreEqual(SavedAt + SecondsPerDay - 1L, tracker.AnchorUnix);
        }

        [Test]
        public void AnchorUnix_DaysPending_IsLastSeenMinusThoseDays()
        {
            AwayTracker tracker = CreateTrackerWithTwoPendingDays();

            Assert.AreEqual(TwoDayGapNow() - (2L * SecondsPerDay), tracker.AnchorUnix);
        }

        [Test]
        public void AnchorUnix_AfterTakingPending_IsNow()
        {
            // 날을 넘긴 직후의 저장은 "지금"을 기준으로 싣는다. 같은 날을 다시 세지 않는다.
            AwayTracker tracker = CreateTrackerWithTwoPendingDays();

            tracker.TakePending();

            Assert.AreEqual(TwoDayGapNow(), tracker.AnchorUnix);
            AwayTracker relaunched = CreateTracker();
            relaunched.Restart(tracker.AnchorUnix);
            relaunched.Observe(TwoDayGapNow() + SecondsPerDay - 1L);
            Assert.AreEqual(0, relaunched.PendingDays, "넘긴 날을 다시 셌다");
        }

        [Test]
        public void AnchorUnix_PendingLargerThanLastSeen_StaysSeen()
        {
            // 유닉스 0 초 언저리의 시계: 뺀 값이 0 이하가 되어도 "본 적 없음"(0)으로 바뀌지 않는다.
            AwayTracker tracker = CreateTracker();
            tracker.Restart(1L);
            tracker.Observe(1L + (2L * SecondsPerDay));
            tracker.Observe(SecondsPerDay);
            Assert.AreEqual(2, tracker.PendingDays, "준비: 대기 2일, 마지막으로 본 시각은 하루");

            Assert.AreEqual(1L, tracker.AnchorUnix);
        }

        // 기다리던 날 p, 그 뒤의 틈 g 초. 저장한 기준 시각에서 다시 센 날 = min(상한, p + floor(g / 하루)).
        [TestCase(0, 0L, 0)]
        [TestCase(0, 539L, 0)]
        [TestCase(0, 540L, 1)]
        [TestCase(1, 0L, 1)]
        [TestCase(1, 539L, 1)]
        [TestCase(1, 540L, 2)]
        [TestCase(1, 1079L, 2)]
        [TestCase(1, 1080L, 3)]
        [TestCase(1, 100000000L, 3)]
        [TestCase(2, 539L, 2)]
        [TestCase(2, 540L, 3)]
        [TestCase(3, 0L, 3)]
        [TestCase(3, 539L, 3)]
        [TestCase(3, 540L, 3)]
        [TestCase(3, 100000000L, 3)]
        public void AnchorUnix_RelaunchAfterGap_CountsPendingDaysPlusWholeDaysOfGap(int pendingDays, long gapSeconds, int expectedDays)
        {
            AwayTracker before = CreateTrackerWithPendingDays(pendingDays);
            long savedLastSeen = before.LastSeenUnix;

            AwayTracker relaunched = CreateTracker();
            relaunched.Restart(before.AnchorUnix);
            Assert.AreEqual(0, relaunched.PendingDays, "다시 켠 것은 보기 전에 대기가 없다");
            relaunched.Observe(savedLastSeen + gapSeconds);

            Assert.AreEqual(expectedDays, relaunched.PendingDays, "저장한 기준에서 다시 센 날");

            // 끄지 않고 그 틈을 본 것과 같다 (두 길이 같은 날 수를 낸다).
            before.Observe(savedLastSeen + gapSeconds);
            Assert.AreEqual(expectedDays, before.PendingDays, "끄지 않고 본 날");

            // 한 번 센 틈은 소비된다. 같은 시각을 다시 봐도 더하지 않는다.
            relaunched.Observe(savedLastSeen + gapSeconds);
            Assert.AreEqual(expectedDays, relaunched.PendingDays, "같은 틈을 두 번 셌다");
        }

        [Test]
        public void AnchorUnix_SavedAgainWhileStillPending_CountsSameDays()
        {
            // 창이 떠 있어 날을 넘기지 못한 채 저장과 다시 켜기가 되풀이돼도 날이 늘거나 줄지 않는다.
            // 하루에 못 미친 틈은 다시 켤 때마다 버려진다 (Observe 의 뜻 그대로). 네 번의 합은 하루를 넘지만 날이 되지 않는다.
            const int gapSeconds = SecondsPerDay / 3;
            const int relaunchCount = 4;
            Assert.Greater(relaunchCount * gapSeconds, SecondsPerDay, "준비: 틈의 합이 하루를 넘는다");
            AwayTracker tracker = CreateTrackerWithPendingDays(1);
            long now = tracker.LastSeenUnix;
            for (int i = 0; i < relaunchCount; i++)
            {
                long anchor = tracker.AnchorUnix;
                now += gapSeconds;
                tracker = CreateTracker();
                tracker.Restart(anchor);
                tracker.Observe(now);

                Assert.AreEqual(1, tracker.PendingDays, "되풀이 " + i);
            }
        }

        // 기다리던 날 p 를 저장한 뒤 시계를 되돌리고 다시 켠다. 기준 시각보다 앞이면 0 일이고 음수가 되지 않는다.
        // 기준과 저장한 시각 사이로 되돌리면 되돌린 만큼 덜 센다 (기준 한 칸에서 다시 세기 때문이다. 늘지는 않는다).
        [TestCase(1, 1L, 0)]
        [TestCase(1, 540L, 0)]
        [TestCase(1, 100000L, 0)]
        [TestCase(3, 1L, 2)]
        [TestCase(3, 540L, 2)]
        [TestCase(3, 541L, 1)]
        [TestCase(3, 1620L, 0)]
        [TestCase(3, 1621L, 0)]
        [TestCase(3, 100000000L, 0)]
        public void AnchorUnix_ClockMovedBackwardsBeforeRelaunch_NeverCountsMore(int pendingDays, long backSeconds, int expectedDays)
        {
            AwayTracker before = CreateTrackerWithPendingDays(pendingDays);

            AwayTracker relaunched = CreateTracker();
            relaunched.Restart(before.AnchorUnix);
            relaunched.Observe(before.LastSeenUnix - backSeconds);

            Assert.AreEqual(expectedDays, relaunched.PendingDays);
            Assert.LessOrEqual(relaunched.PendingDays, pendingDays, "시계를 되돌렸는데 날이 늘었다");
        }

        [TestCase(long.MaxValue)]
        [TestCase(RealisticNow + 1L)]
        [TestCase(RealisticNow + 100000000L)]
        public void Restart_AnchorInTheFuture_CountsNothingAndRestartsFromNow(long anchorUnix)
        {
            // 저장된 기준이 미래다 (시계를 되돌렸거나 값이 망가졌다). 0 일이고 넘치지 않는다.
            AwayTracker tracker = CreateTracker();
            tracker.Restart(anchorUnix);

            tracker.Observe(RealisticNow);

            Assert.AreEqual(0, tracker.PendingDays);
            Assert.AreEqual(RealisticNow, tracker.AnchorUnix, "지금부터 다시 세지 않았다");
        }

        [Test]
        public void Restart_AncientAnchor_StopsAtCap()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(1L);

            tracker.Observe(RealisticNow);

            Assert.AreEqual(MaxDays, tracker.PendingDays);
        }

        private static AwayTracker CreateTracker()
        {
            return new AwayTracker(SecondsPerDay, MaxDays);
        }

        // 저장 시각에서 이틀하고 100초가 지난 지금. 나머지 100초는 버려진다.
        private static long TwoDayGapNow()
        {
            return SavedAt + 1080L + 100L;
        }

        // 저장 시각으로 시작해 이틀의 틈을 한 번 본 것. 대기가 2일이다.
        private static AwayTracker CreateTrackerWithTwoPendingDays()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(SavedAt);
            tracker.Observe(TwoDayGapNow());
            return tracker;
        }

        // 실제 크기의 시각에서 시작해 pendingDays 일과 100초의 틈을 한 번 본 것. 대기가 pendingDays 일이다 (상한 이하로 준다).
        private static AwayTracker CreateTrackerWithPendingDays(int pendingDays)
        {
            AwayTracker tracker = CreateTracker();
            tracker.Restart(RealisticNow);
            tracker.Observe(RealisticNow + ((long)pendingDays * SecondsPerDay) + 100L);
            Assert.AreEqual(pendingDays, tracker.PendingDays, "준비: 대기 중인 날");
            return tracker;
        }
    }
}
