using System;
using NUnit.Framework;
using CatGames.Net.TestSupport;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>가짜 기기의 시계: 기기마다 시계의 영점이 다르고, 렌더 주기와 멎음이 사정대로 나온다.</summary>
    public sealed class FakeDeviceClockTests
    {
        [Test]
        public void Clocks_OfDifferentDevices_ShareNoZero()
        {
            var a = new FakeDeviceClock(1, FakeDeviceProfile.Steady);
            var b = new FakeDeviceClock(2, FakeDeviceProfile.Steady);

            Assert.Greater(Math.Abs(a.Offset - b.Offset), 1.0, "두 기기의 시계가 우연히 맞으면 시계 맞추기를 시험하지 못한다");
            Assert.AreEqual(5.0 + a.Offset, a.Local(5.0), 1e-9);
        }

        [Test]
        public void SteadyDevice_UpdatesAtItsRate()
        {
            var clock = new FakeDeviceClock(3, new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.25 });

            Assert.AreEqual(0.25, clock.NextUpdate, 1e-9, "첫 갱신은 시작 어긋남만큼 늦다");
            for (int i = 0; i < 300; i++) clock.Advance();

            Assert.AreEqual(0.25 + 10.0, clock.NextUpdate, 1e-6);
            Assert.AreEqual(0, clock.Hiccups);
        }

        [Test]
        public void Jitter_KeepsTheMeanRate()
        {
            var clock = new FakeDeviceClock(4, new FakeDeviceProfile { Hz = 60.0, PeriodJitter = 0.4 });
            double shortest = double.MaxValue;
            double longest = 0.0;
            for (int i = 0; i < 6000; i++)
            {
                double before = clock.NextUpdate;
                clock.Advance();
                shortest = Math.Min(shortest, clock.NextUpdate - before);
                longest = Math.Max(longest, clock.NextUpdate - before);
            }

            Assert.AreEqual(100.0, clock.NextUpdate, 2.0);
            Assert.Less(shortest, 0.7 / 60.0);
            Assert.Greater(longest, 1.3 / 60.0);
            Assert.GreaterOrEqual(shortest, 0.59 / 60.0);
        }

        [Test]
        public void HiccupsAndAways_ComeAsOftenAndAsLongAsTheProfileSays()
        {
            var clock = new FakeDeviceClock(5, new FakeDeviceProfile
            {
                Hz = 60.0, HiccupChance = 0.05, HiccupMin = 0.1, HiccupMax = 0.2, AwayChance = 0.01, AwayMin = 2.0, AwayMax = 3.0,
            });
            const int Updates = 4000;
            for (int i = 0; i < Updates; i++) clock.Advance();

            Assert.That(clock.Hiccups, Is.InRange(Updates * 0.03, Updates * 0.07));
            Assert.That(clock.Aways, Is.InRange(Updates * 0.004, Updates * 0.02));
            double extra = clock.NextUpdate - (Updates / 60.0);
            Assert.That(extra, Is.InRange((clock.Hiccups * 0.1) + (clock.Aways * 2.0), (clock.Hiccups * 0.2) + (clock.Aways * 3.0)));
        }

        [Test]
        public void Freeze_DelaysTheNextUpdateOnce()
        {
            var clock = new FakeDeviceClock(6, FakeDeviceProfile.Steady);
            clock.Advance();
            double before = clock.NextUpdate;

            clock.Freeze(0.5);
            clock.Freeze(-1.0);

            Assert.AreEqual(before + 0.5, clock.NextUpdate, 1e-9);
            clock.Advance();
            Assert.AreEqual(before + 0.5 + (1.0 / 60.0), clock.NextUpdate, 1e-9);
        }

        [Test]
        public void Sleep_DelaysTheNextUpdate_ButTheDeviceClockDoesNotSeeIt()
        {
            var clock = new FakeDeviceClock(8, FakeDeviceProfile.Steady);
            clock.Advance();
            double updateBefore = clock.NextUpdate;
            double localBefore = clock.Local(clock.NextUpdate);

            clock.Sleep(2.0);

            Assert.AreEqual(updateBefore + 2.0, clock.NextUpdate, 1e-9);
            Assert.AreEqual(localBefore, clock.Local(clock.NextUpdate), 1e-9, "잠든 동안 기기의 시계는 가지 않았다");
        }

        [Test]
        public void Profile_NeedsARate()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FakeDeviceClock(7, default));
            var clock = new FakeDeviceClock(7, FakeDeviceProfile.Steady);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetProfile(default));
        }

        [Test]
        public void Random_SameSeedSameNumbers_AndStaysInRange()
        {
            var a = new FakeRandom(9);
            var b = new FakeRandom(9);
            for (int i = 0; i < 1000; i++)
            {
                double value = a.Range(2.0, 3.0);
                Assert.AreEqual(value, b.Range(2.0, 3.0));
                Assert.That(value, Is.InRange(2.0, 3.0));
                int below = a.Below(7);
                Assert.AreEqual(below, b.Below(7));
                Assert.That(below, Is.InRange(0, 6));
            }

            Assert.IsFalse(a.Chance(0.0));
            Assert.IsTrue(a.Chance(1.0));
        }
    }
}
