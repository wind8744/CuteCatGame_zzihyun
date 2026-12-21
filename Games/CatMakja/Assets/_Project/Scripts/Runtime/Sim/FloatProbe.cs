using System.Runtime.CompilerServices;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 이 빌드가 float 셈을 IEEE 754 의 단정밀도 그대로 하는지 본다 (M2 §3.2). 시뮬은 셈 하나마다 float 으로 반올림된다고 믿는다.
    /// 곱하고 더하기를 한 번에 반올림하거나 (FMA) 중간값을 double 로 들고 가면, 같은 입력에서도 빌드·기기마다 궤적이 갈린다.
    /// 온라인은 둘 중 하나라도 참인 빌드를 막는다. 골든 트레이스가 머리에 적는다.
    /// </summary>
    public static class FloatProbe
    {
        // a = b = 1 + 2^-12 면 a·b = 1 + 2^-11 + 2^-24. 곱을 float 으로 반올림하면 2^-24 가 짝수 쪽으로 사라져 a·b + c 가 0 이 되고,
        // 한 번에 반올림하거나 double 로 들고 가면 2^-24 가 남는다.
        private const float Near = 1.000244140625f;
        private const float Minus = -1.00048828125f;

        // 1 + 2^-30 은 float 에서 1 이다. 곱이 없으므로 FMA 와 상관없이 중간값의 넓이만 본다.
        private const float One = 1f;
        private const float Speck = 9.3132257461547852e-10f;

        /// <summary>a·b+c 가 한 번에 반올림되면 (FMA 든 넓은 중간값이든) 참.</summary>
        public static bool FusesMultiplyAdd()
        {
            return MultiplyAdd(Near, Near, Minus) != 0f;
        }

        /// <summary>곱이 없는 a+b−a 에서도 중간값이 float 보다 넓으면 참 (FMA 가 아니라 셈 전체가 넓다).</summary>
        public static bool WidensIntermediates()
        {
            return AddThenSubtract(One, Speck) != 0f;
        }

        // 인라인되면 상수 접기가 컴파일러의 규칙이 아니라 접는 쪽의 규칙으로 셈할 수 있다. 시뮬의 코드처럼 따로 컴파일되게 한다.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float MultiplyAdd(float a, float b, float c)
        {
            return a * b + c;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float AddThenSubtract(float a, float b)
        {
            return a + b - a;
        }
    }
}
