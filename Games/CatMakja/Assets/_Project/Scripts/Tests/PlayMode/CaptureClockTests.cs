using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>그림을 남기는 실행의 시계 (CaptureClock) 가 기대는 것: 프레임마다 판의 시간과 화면의 시간이 1/60 초씩 흐르고, 씬을 읽는 동안에는 화면의 시간이 선다.</summary>
    public sealed class CaptureClockTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 1e-6f;

        [UnityTest]
        public IEnumerator Frames_WhileTakingPictures_AreSixtiethsInEveryClock()
        {
            if (!CaptureClock.IsOn) Assert.Ignore(CaptureClock.DirVariable + " 이 없다");
            CaptureClock.Begin();
            try
            {
                yield return null;
                yield return null;
                Assert.AreEqual(0f, ScreenClock.Now, "씬을 읽는 동안에는 서 있다");
                Assert.AreEqual(0f, ScreenClock.Delta);
                CaptureClock.Thaw();
                yield return null;
                float before = ScreenClock.Now;
                yield return null;
                Assert.AreEqual(Frame, Time.deltaTime, Tolerance, "판의 시간");
                Assert.AreEqual(Frame, ScreenClock.Delta, Tolerance, "화면의 시간");
                Assert.AreEqual(before + Frame, ScreenClock.Now, Tolerance, "화면의 시각");
            }
            finally
            {
                CaptureClock.End();
            }

            yield return null;
            Assert.AreEqual(Time.unscaledTime, ScreenClock.Now, "끝나면 앱의 시각으로 돌아간다");
        }
    }
}
