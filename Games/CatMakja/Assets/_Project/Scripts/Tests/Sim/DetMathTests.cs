using System;
using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>기기마다 같은 비트를 내는 초월함수와 FMA 탐지 (M2 §3.2).</summary>
    public sealed class DetMathTests
    {
        // float 의 반올림 하나 (1 근처 2^-23) 의 두 배쯤
        private const double SinCosTolerance = 2.5e-7;
        private const double LogRelativeTolerance = 2.5e-7;
        private const int Samples = 200000;

        [Test]
        public void SinCos_AcrossTheRange_MatchTheLibraryWithinOneRounding()
        {
            double worst = 0.0;
            for (int i = 0; i <= Samples; i++)
            {
                float x = (float)(-200.0 + 400.0 * i / Samples);
                worst = Math.Max(worst, Math.Abs(DetMath.Sin(x) - Math.Sin(x)));
                worst = Math.Max(worst, Math.Abs(DetMath.Cos(x) - Math.Cos(x)));
            }

            Assert.Less(worst, SinCosTolerance);
        }

        [Test]
        public void SinCos_SmallAndSpecialAngles_AreExactWhereTheyShouldBe()
        {
            Assert.AreEqual(0f, DetMath.Sin(0f));
            Assert.AreEqual(1f, DetMath.Cos(0f));
            Assert.AreEqual(1e-20f, DetMath.Sin(1e-20f), "아주 작은 각은 그 자신");
            Assert.AreEqual(-DetMath.Sin(0.7f), DetMath.Sin(-0.7f), "홀함수");
            Assert.AreEqual(DetMath.Cos(0.7f), DetMath.Cos(-0.7f), "짝함수");
        }

        [Test]
        public void SinCos_OutOfRangeOrNaN_GiveNaN()
        {
            // NaN 을 정수로 바꾸는 값은 기기마다 다르다. 범위를 넘으면 사분면을 셈하지 않는다
            Assert.IsNaN(DetMath.Sin(float.NaN));
            Assert.IsNaN(DetMath.Cos(float.PositiveInfinity));
            Assert.IsNaN(DetMath.Sin(DetMath.MaxAngle * 2f));
            Assert.IsFalse(float.IsNaN(DetMath.Cos(DetMath.MaxAngle)));
        }

        [Test]
        public void Log_AcrossTheRange_MatchesTheLibraryWithinOneRounding()
        {
            double worst = 0.0;
            for (int i = 1; i <= Samples; i++)
            {
                // 난수의 u 가 사는 (0, 1] 과 그 밖
                float x = (float)Math.Pow(2.0, -30.0 + 40.0 * i / Samples);
                double expected = Math.Log(x);
                double error = Math.Abs(DetMath.Log(x) - expected) / Math.Max(1.0, Math.Abs(expected));
                worst = Math.Max(worst, error);
            }

            Assert.Less(worst, LogRelativeTolerance);
            Assert.AreEqual(0f, DetMath.Log(1f));
        }

        [Test]
        public void Log_Specials_FollowTheLibrary()
        {
            Assert.AreEqual(float.NegativeInfinity, DetMath.Log(0f));
            Assert.AreEqual(float.PositiveInfinity, DetMath.Log(float.PositiveInfinity));
            Assert.IsNaN(DetMath.Log(-1f));
            Assert.IsNaN(DetMath.Log(float.NaN));
            Assert.Less(Math.Abs(DetMath.Log(float.Epsilon) - Math.Log(float.Epsilon)), 1e-4, "float 의 아주 작은 수도 된다");
        }

        [Test]
        public void Bits_KnownInputs_StayTheSame()
        {
            // 이 비트가 바뀌면 시뮬의 궤적이 모두 바뀐다 (결정성 해시, 골든 트레이스). 함수를 일부러 바꿨을 때만 고친다.
            Assert.AreEqual(0x3f71aa5b, BitConverter.SingleToInt32Bits(DetMath.Sin(1.2345678f)));
            Assert.AreEqual(0x3ea8ec7b, BitConverter.SingleToInt32Bits(DetMath.Cos(1.2345678f)));
            Assert.AreEqual(unchecked((int)0xc0276b59), BitConverter.SingleToInt32Bits(DetMath.Log(0.0731f)));
        }

        [Test]
        public void FloatProbe_EditorMono_KeepsWideIntermediates()
        {
            // 실측 (2026-12-21, 6000.6.3f1, Apple Silicon): 에디터의 Mono 는 float 셈의 중간값을 double 로 들고 간다 (곱이 없는 a+b−a 도).
            // 그래서 에디터의 판은 IL2CPP 빌드 (단정밀도 그대로) 와 비트가 다르고, 에디터는 온라인의 결정성 부류가 되지 못한다 (M2 §3.2).
            // 이것이 바뀌면 (CoreCLR 등) 에디터의 결정성 해시와 골든 트레이스가 모두 바뀐다. 그때 이 시험과 그 값들을 함께 고친다.
            Assert.IsTrue(FloatProbe.WidensIntermediates());
            Assert.IsTrue(FloatProbe.FusesMultiplyAdd(), "넓은 중간값이면 a·b+c 도 한 번에 반올림된다");
        }
    }
}
