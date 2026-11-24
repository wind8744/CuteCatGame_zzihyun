using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>하루 시계의 순수 로직을 Unity 없이 확인한다. 기본 시계는 06:00~24:00, 게임 1분이 0.5초다.</summary>
    public sealed class GameClockTests
    {
        private const int WakeMinute = 360;
        private const int BedtimeMinute = 1440;
        private const float SecondsPerGameMinute = 0.5f;

        // 60 fps 의 한 프레임.
        private const float FrameSeconds = 1f / 60f;

        // 기본 수치로 하루가 걸리는 실제 시간 (9분, 결정 1) 과 그 허용 오차.
        private const double FullDaySeconds = 540.0;
        private const double FullDayToleranceSeconds = 1.0;

        // 시계가 끝나지 않을 때 테스트가 멈추지 않게 하는 상한 (20분어치 프레임).
        private const int MaxFrames = 72000;

        private static GameClock CreateClock()
        {
            return new GameClock(WakeMinute, BedtimeMinute, SecondsPerGameMinute);
        }

        [Test]
        public void Constructor_StartsOnDayOneAtWakeTime()
        {
            GameClock clock = CreateClock();

            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(360, clock.MinuteOfDay);
            Assert.IsFalse(clock.IsDayOver);
        }

        [TestCase(360, 360, 0.5f)]
        [TestCase(-1, 1440, 0.5f)]
        [TestCase(360, 1440, 0f)]
        [TestCase(360, 1440, -1f)]
        [TestCase(360, 1440, float.NaN)]
        public void Constructor_InvalidArguments_Throw(int wakeMinute, int bedtimeMinute, float secondsPerGameMinute)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GameClock(wakeMinute, bedtimeMinute, secondsPerGameMinute));
        }

        [Test]
        public void Tick_LessThanOneMinute_ReturnsFalse()
        {
            GameClock clock = CreateClock();

            bool changed = clock.Tick(0.49f);

            Assert.IsFalse(changed);
            Assert.AreEqual(360, clock.MinuteOfDay);
        }

        [Test]
        public void Tick_AccumulatesAcrossCalls()
        {
            GameClock clock = CreateClock();

            bool first = clock.Tick(0.49f);
            bool second = clock.Tick(0.02f);

            Assert.IsFalse(first);
            Assert.IsTrue(second, "두 번에 걸쳐 쌓인 시간이 1분을 넘겼다");
            Assert.AreEqual(361, clock.MinuteOfDay);
        }

        [Test]
        public void Tick_LargeDelta_AdvancesSeveralMinutes()
        {
            GameClock clock = CreateClock();

            bool changed = clock.Tick(1.67f);

            Assert.IsTrue(changed);
            Assert.AreEqual(363, clock.MinuteOfDay);
            Assert.AreEqual(1, clock.Day);
        }

        [Test]
        public void Tick_PastBedtime_StopsAtBedtimeAndIsDayOver()
        {
            GameClock clock = CreateClock();
            clock.Set(1, 1439);

            bool changed = clock.Tick(5f);

            Assert.IsTrue(changed);
            Assert.AreEqual(1440, clock.MinuteOfDay);
            Assert.IsTrue(clock.IsDayOver);
            Assert.AreEqual(1, clock.Day, "날짜는 Tick 으로 넘어가지 않는다");
        }

        [Test]
        public void Tick_AfterDayOver_DoesNothing()
        {
            GameClock clock = CreateClock();
            clock.Set(1, 1440);
            Assert.IsTrue(clock.IsDayOver);

            bool changed = clock.Tick(5f);

            Assert.IsFalse(changed);
            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(1440, clock.MinuteOfDay);
            Assert.IsTrue(clock.IsDayOver);
        }

        [Test]
        public void Tick_ZeroNegativeOrNaN_DoesNothing()
        {
            GameClock clock = CreateClock();

            Assert.IsFalse(clock.Tick(0f));
            Assert.IsFalse(clock.Tick(-1f));
            Assert.IsFalse(clock.Tick(float.NaN));

            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(360, clock.MinuteOfDay);

            // 잘못된 값이 분 사이의 누적을 망가뜨리지 않았다. 정확히 1분을 넣으면 1분이 간다.
            Assert.IsTrue(clock.Tick(0.5f));
            Assert.AreEqual(361, clock.MinuteOfDay);
        }

        [Test]
        public void Tick_OneHugeDelta_StopsAtBedtime()
        {
            GameClock clock = CreateClock();

            bool changed = clock.Tick(600f);

            Assert.IsTrue(changed);
            Assert.AreEqual(1440, clock.MinuteOfDay);
            Assert.IsTrue(clock.IsDayOver);
            Assert.AreEqual(1, clock.Day, "날짜는 Tick 으로 넘어가지 않는다");
        }

        [Test]
        public void StartNextDay_IncrementsDayAndReturnsToWakeTime()
        {
            GameClock clock = CreateClock();
            clock.Tick(600f);
            Assert.IsTrue(clock.IsDayOver);

            clock.StartNextDay();

            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(360, clock.MinuteOfDay);
            Assert.IsFalse(clock.IsDayOver);
        }

        [Test]
        public void StartNextDay_DropsPartialMinute()
        {
            GameClock clock = CreateClock();
            Assert.IsFalse(clock.Tick(0.4f));

            clock.StartNextDay();
            bool changed = clock.Tick(0.2f);

            // 0.4초가 남아 있었다면 0.6초가 되어 1분이 갔을 것이다.
            Assert.IsFalse(changed);
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(360, clock.MinuteOfDay);
        }

        [Test]
        public void StartNextDay_AtMaxDay_StaysAtMaxDay()
        {
            GameClock clock = CreateClock();
            clock.Set(GameClock.MaxDay, 400);

            clock.StartNextDay();

            Assert.AreEqual(GameClock.MaxDay, clock.Day);
            Assert.AreEqual(360, clock.MinuteOfDay);
        }

        [TestCase(0, 5, 1, 360)]
        [TestCase(3, 99999, 3, 1440)]
        [TestCase(-4, 0, 1, 360)]
        [TestCase(int.MaxValue, 359, GameClock.MaxDay, 360)]
        public void Set_OutOfRange_ClampsDayAndMinute(int day, int minuteOfDay, int expectedDay, int expectedMinute)
        {
            GameClock clock = CreateClock();

            clock.Set(day, minuteOfDay);

            Assert.AreEqual(expectedDay, clock.Day);
            Assert.AreEqual(expectedMinute, clock.MinuteOfDay);
        }

        [Test]
        public void FullDay_TakesConfiguredRealSeconds()
        {
            GameClock clock = CreateClock();
            int frames = 0;

            while (!clock.IsDayOver && frames < MaxFrames)
            {
                clock.Tick(FrameSeconds);
                frames++;
            }

            Assert.IsTrue(clock.IsDayOver, "상한 안에 하루가 끝나지 않았다");
            Assert.AreEqual(1440, clock.MinuteOfDay);
            Assert.AreEqual(FullDaySeconds, frames * (double)FrameSeconds, FullDayToleranceSeconds);
        }
    }
}
