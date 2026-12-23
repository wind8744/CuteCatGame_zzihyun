using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 실행 환경이 달라도 같은 값이 나오는 삼각함수. 사칙만 쓴다.
    /// Math.Sin 은 환경마다 마지막 자리가 다를 수 있어 (Mono, .NET, IL2CPP) 각도를 단위 벡터로 바꾸는 일은 전부 여기로 온다.
    /// </summary>
    public static class DetMath
    {
        private const double FullTurn = 360.0;
        private const double Quarters = 4.0;
        private const double Half = 0.5;
        private const double HalfPi = 1.5707963267948966;

        /// <summary>각도(도, 오른쪽이 0, 반시계)의 단위 벡터. 90도의 배수는 꼭 떨어진다.</summary>
        public static void UnitFromDegrees(double degrees, out double x, out double y)
        {
            double turns = degrees / FullTurn;
            turns -= Math.Floor(turns);
            double quarters = turns * Quarters;
            int quadrant = (int)quarters;
            double part = quarters - quadrant;

            // 급수는 45도 안에서만 쓴다. 그 너머는 사인과 코사인을 바꿔 읽는다.
            bool mirrored = part > Half;
            double angle = (mirrored ? 1.0 - part : part) * HalfPi;
            double sin = mirrored ? CosSeries(angle) : SinSeries(angle);
            double cos = mirrored ? SinSeries(angle) : CosSeries(angle);
            switch (quadrant)
            {
                case 1:
                    x = -sin;
                    y = cos;
                    break;
                case 2:
                    x = -cos;
                    y = -sin;
                    break;
                case 3:
                    x = sin;
                    y = -cos;
                    break;
                default:
                    x = cos;
                    y = sin;
                    break;
            }
        }

        // 테일러 급수 (45도 안에서 남는 오차가 double 의 마지막 자리 아래다)
        private static double SinSeries(double a)
        {
            double q = a * a;
            return a * (1.0 - q / 6.0 * (1.0 - q / 20.0 * (1.0 - q / 42.0 * (1.0 - q / 72.0 * (1.0 - q / 110.0 * (1.0 - q / 156.0 * (1.0 - q / 210.0)))))));
        }

        private static double CosSeries(double a)
        {
            double q = a * a;
            return 1.0 - q / 2.0 * (1.0 - q / 12.0 * (1.0 - q / 30.0 * (1.0 - q / 56.0 * (1.0 - q / 90.0 * (1.0 - q / 132.0 * (1.0 - q / 182.0 * (1.0 - q / 240.0)))))));
        }
    }
}
