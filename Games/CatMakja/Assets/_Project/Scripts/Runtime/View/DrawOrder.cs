using UnityEngine;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 그리는 순서(sortingOrder)를 정하는 유일한 곳. 서 있는 것은 발바닥의 y 로 앞뒤를 가른다: 화면 아래(y 가 작은) 것이 앞이다.
    /// 전부 0 보다 작아서 화면 공간의 캔버스(0 부터)는 언제나 판 위에 그려진다.
    /// </summary>
    internal static class DrawOrder
    {
        public const int Outside = -32000;
        public const int Ground = -31900;
        public const int Seam = -31800;
        public const int Decal = -31700;
        public const int Trail = -31650;
        public const int Line = -31600;
        public const int Side = -31500;
        public const int Flat = -31400;
        public const int Shadow = -31300;
        public const int Ring = -31200;
        public const int Star = -200;
        public const int Badge = -100;
        public const int Word = -50;

        // 같은 깊이 안의 겹: 뒤광, 몸 바로 밑(내 고양이의 흰 받침, 부딪친 자리의 별), 몸, 앞에 드는 것, 그 위의 깃발
        public const int Behind = 0;
        public const int Under = 1;
        public const int Body = 2;
        public const int Front = 3;
        public const int Top = 4;

        private const int Layers = 5;
        private const int StepsPerUnit = 50;
        private const int DepthZero = -5000;

        /// <summary>발바닥이 y 에 있는 것의 순서. 0.02 u 마다 한 단계이고, 코스(−18..90 u)에서 다른 묶음과 겹치지 않는다.</summary>
        public static int Depth(float y)
        {
            return DepthZero - Mathf.RoundToInt(y * StepsPerUnit) * Layers;
        }
    }
}
