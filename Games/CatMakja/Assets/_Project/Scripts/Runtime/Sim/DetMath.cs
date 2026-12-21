using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 기기와 빌드가 달라도 같은 비트를 내는 초월함수 (M2 §3.2). 사칙연산과 IEEE 754 가 정확히 반올림하는 연산(바닥, 비트 읽기)만 쓴다.
    /// MathF.Sin 같은 것은 런타임의 C 라이브러리를 부르므로 Mono 와 IL2CPP, 기기마다 마지막 비트가 다를 수 있다. 시뮬은 이것만 쓴다.
    /// 안은 double 로 셈하고 float 으로 한 번 반올림한다. 오차는 float 의 반올림 하나 안팎이다.
    /// </summary>
    public static class DetMath
    {
        /// <summary>Sin·Cos 이 정확한 인자의 크기. 넘으면 NaN 을 낸다 (NaN 의 정수 변환은 기기마다 달라 받지 않는다).</summary>
        public const float MaxAngle = 65536f;

        private const double TwoOverPi = 0.63661977236758134;

        // π/2 를 둘로 나눈 것: 앞의 것은 아래 21 비트가 0 이라 k 가 2^20 아래면 k·앞 이 정확하다 (Cody–Waite)
        private const double HalfPiHigh = 1.57079632673412561417;
        private const double HalfPiLow = 6.07710050650619224932e-11;

        private const double Ln2 = 0.69314718055994530942;
        private const double Sqrt2 = 1.41421356237309504880;
        private const int MantissaBits = 52;
        private const long MantissaMask = (1L << MantissaBits) - 1;
        private const long ExponentOfOne = 1023L << MantissaBits;
        private const int ExponentMask = 0x7FF;
        private const int ExponentBias = 1023;

        // 테일러 계수 1/n!. |r| ≤ π/4 에서 마지막 항 뒤의 나머지가 1e-16 아래다.
        private const double S3 = -1.0 / 6.0;
        private const double S5 = 1.0 / 120.0;
        private const double S7 = -1.0 / 5040.0;
        private const double S9 = 1.0 / 362880.0;
        private const double S11 = -1.0 / 39916800.0;
        private const double S13 = 1.0 / 6227020800.0;
        private const double C2 = -1.0 / 2.0;
        private const double C4 = 1.0 / 24.0;
        private const double C6 = -1.0 / 720.0;
        private const double C8 = 1.0 / 40320.0;
        private const double C10 = -1.0 / 3628800.0;
        private const double C12 = 1.0 / 479001600.0;
        private const double C14 = -1.0 / 87178291200.0;

        /// <summary>sin(x), x 는 라디안. |x| ≤ MaxAngle 가 아니면 NaN.</summary>
        public static float Sin(float x)
        {
            if (!Reduce(x, out double r, out int quadrant)) return float.NaN;
            switch (quadrant)
            {
                case 0: return (float)SinKernel(r);
                case 1: return (float)CosKernel(r);
                case 2: return (float)-SinKernel(r);
                default: return (float)-CosKernel(r);
            }
        }

        /// <summary>cos(x), x 는 라디안. |x| ≤ MaxAngle 가 아니면 NaN.</summary>
        public static float Cos(float x)
        {
            if (!Reduce(x, out double r, out int quadrant)) return float.NaN;
            switch (quadrant)
            {
                case 0: return (float)CosKernel(r);
                case 1: return (float)-SinKernel(r);
                case 2: return (float)-CosKernel(r);
                default: return (float)SinKernel(r);
            }
        }

        /// <summary>자연로그. 0 이면 −∞, 음수와 NaN 이면 NaN, +∞ 이면 +∞.</summary>
        public static float Log(float x)
        {
            if (x > float.MaxValue) return float.PositiveInfinity;
            if (x == 0f) return float.NegativeInfinity;
            if (!(x > 0f)) return float.NaN;

            // x = m·2^e, m ∈ [√½, √2). float 의 아주 작은 수도 double 에서는 보통 수라 지수 읽기 하나로 된다.
            long bits = BitConverter.DoubleToInt64Bits(x);
            int e = (int)((bits >> MantissaBits) & ExponentMask) - ExponentBias;
            double m = BitConverter.Int64BitsToDouble((bits & MantissaMask) | ExponentOfOne);
            if (m > Sqrt2)
            {
                m *= 0.5;
                e++;
            }

            // log m = 2·atanh(f), f = (m−1)/(m+1), |f| ≤ 0.1716. s^10 까지 더하면 나머지가 1e-16 아래다.
            double f = (m - 1.0) / (m + 1.0);
            double s = f * f;
            double series = 1.0 + s * (1.0 / 3.0 + s * (1.0 / 5.0 + s * (1.0 / 7.0 + s * (1.0 / 9.0 + s * (1.0 / 11.0
                + s * (1.0 / 13.0 + s * (1.0 / 15.0 + s * (1.0 / 17.0 + s * (1.0 / 19.0 + s * (1.0 / 21.0))))))))));
            return (float)(e * Ln2 + 2.0 * f * series);
        }

        // x = k·π/2 + r, |r| ≤ π/4 쯤. 사분면은 k 의 아래 두 비트다.
        private static bool Reduce(float x, out double r, out int quadrant)
        {
            if (!(x <= MaxAngle && x >= -MaxAngle))
            {
                r = 0.0;
                quadrant = 0;
                return false;
            }

            double k = Math.Floor(x * TwoOverPi + 0.5);
            r = x - k * HalfPiHigh - k * HalfPiLow;
            quadrant = (int)k & 3;
            return true;
        }

        private static double SinKernel(double r)
        {
            double r2 = r * r;
            return r + r * r2 * (S3 + r2 * (S5 + r2 * (S7 + r2 * (S9 + r2 * (S11 + r2 * S13)))));
        }

        private static double CosKernel(double r)
        {
            double r2 = r * r;
            return 1.0 + r2 * (C2 + r2 * (C4 + r2 * (C6 + r2 * (C8 + r2 * (C10 + r2 * (C12 + r2 * C14))))));
        }
    }
}
