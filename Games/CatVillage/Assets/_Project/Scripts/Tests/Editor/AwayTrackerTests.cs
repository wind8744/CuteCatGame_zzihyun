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
        public void Resume_FromAnotherTracker_KeepsPendingDaysAndCountsOnFromItsLastSeen()
        {
            // M10d R5: Game 을 떠났다 돌아온 새 추적기가 앞의 것이 보던 시각과 쌓아 둔 날을 이어받는다.
            AwayTracker before = CreateTrackerWithTwoPendingDays();
            AwayTracker after = CreateTracker();

            after.Resume(before.LastSeenUnix, before.PendingDays);

            Assert.AreEqual(TwoDayGapNow(), after.LastSeenUnix, "마지막으로 본 시각을 이어받지 않았다");
            Assert.AreEqual(2, after.PendingDays, "쌓아 둔 날을 이어받지 않았다");

            // 그 뒤의 틈은 이어받은 시각부터 센다: 하루에 못 미치면 그대로, 하루면 하나 더.
            after.Observe(TwoDayGapNow() + SecondsPerDay - 1L);
            Assert.AreEqual(2, after.PendingDays, "하루에 못 미친 틈이 날로 세어졌다");
            after.Observe(TwoDayGapNow() + 2L * SecondsPerDay - 1L);
            Assert.AreEqual(MaxDays, after.PendingDays, "이어받은 뒤의 하루가 더해지지 않았다");
        }

        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(MaxDays, MaxDays)]
        [TestCase(MaxDays + 1, MaxDays)]
        [TestCase(int.MaxValue, MaxDays)]
        public void Resume_PendingDaysOutOfRange_AreClamped(int pendingDays, int expectedDays)
        {
            AwayTracker tracker = CreateTracker();

            tracker.Resume(SavedAt, pendingDays);

            Assert.AreEqual(expectedDays, tracker.PendingDays);
            Assert.AreEqual(expectedDays, tracker.TakePending(), "가져간 날 수가 다르다");
        }

        [Test]
        public void Resume_NeverSeen_KeepsDaysAndOnlyRemembersNow()
        {
            // 본 적 없는 시각(0)을 이어받으면 첫 관찰은 틈을 세지 않는다. 이어받은 날은 남는다.
            AwayTracker tracker = CreateTracker();

            tracker.Resume(-5L, 1);
            tracker.Observe(RealisticNow);

            Assert.AreEqual(1, tracker.PendingDays);
            Assert.AreEqual(RealisticNow, tracker.LastSeenUnix);
        }

        [Test]
        public void Restart_AfterResume_DropsPendingDays()
        {
            AwayTracker tracker = CreateTracker();
            tracker.Resume(SavedAt, 2);

            tracker.Restart(0L);

            Assert.AreEqual(0, tracker.PendingDays, "새로 시작했는데 이어받은 날이 남았다");
            Assert.AreEqual(0L, tracker.LastSeenUnix, "새 게임은 본 적 없음이다");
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
    }
}
