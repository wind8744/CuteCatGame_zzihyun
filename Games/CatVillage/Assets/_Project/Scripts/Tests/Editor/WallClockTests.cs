using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>지금의 실제 시각을 주는 서비스를 확인한다. 기기의 시계와 견주는 테스트는 이 픽스처의 하나뿐이다.</summary>
    public sealed class WallClockTests
    {
        // 기기의 시계를 두 번 읽는 사이에 초가 넘어가도 되는 폭.
        private const long SystemClockToleranceSeconds = 2L;

        [Test]
        public void GetUtcNowUnix_InjectedFunction_ReturnsItsValue()
        {
            long now = 1800000000L;
            var clock = new WallClock(() => now);

            Assert.AreEqual(1800000000L, clock.GetUtcNowUnix());

            now += 540L;

            Assert.AreEqual(1800000540L, clock.GetUtcNowUnix(), "읽을 때마다 넣은 함수에 묻는다");
        }

        [Test]
        public void GetUtcNowUnix_NegativeValue_ReturnsZero()
        {
            var clock = new WallClock(() => -5L);

            Assert.AreEqual(0L, clock.GetUtcNowUnix());
        }

        [Test]
        public void GetUtcNowUnix_SystemClock_MatchesSystemTimeWithoutAllocating()
        {
            var clock = new WallClock();

            long systemNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long clockNow = clock.GetUtcNowUnix();

            Assert.LessOrEqual(Math.Abs(clockNow - systemNow), SystemClockToleranceSeconds, "기기의 시계와 같은 눈금이다");

            // 프레임마다 읽는다. 재는 람다 자체를 미리 한 번 부른다.
            // 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            long read = 0L;
            TestDelegate measured = () => { read = clock.GetUtcNowUnix(); };
            measured();
            Assert.Greater(read, 0L, "준비: 미리 부른 호출이 시각을 읽었다");
            read = 0L;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.Greater(read, 0L, "재는 호출이 돌지 않았다");
        }
    }
}
