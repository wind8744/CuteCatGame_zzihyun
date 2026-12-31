using System;

namespace CatGames.CatPool.Progress
{
    /// <summary>얻은 색 (허브 §10.3). 따로 적지 않고 밤과 한 수에서 셈한다. 고르는 화면은 S7 이 얹는다.</summary>
    public static class EarnedLooks
    {
        /// <summary>벽돌색과 새벽 보라를 주는, 푼 한 수의 수.</summary>
        public const int SolvedForBrick = 18;
        public const int SolvedForDawnViolet = OneShotBook.ProblemCount;

        public static bool Has(ClothChoice cloth, NightBook night, OneShotBook oneShots)
        {
            switch (cloth)
            {
                case ClothChoice.Green: return true;
                case ClothChoice.Navy: return night.IsEndingSeen;
                case ClothChoice.Brick: return oneShots.SolvedCount >= SolvedForBrick;
                case ClothChoice.DawnViolet: return oneShots.SolvedCount >= SolvedForDawnViolet;
                default: throw new ArgumentOutOfRangeException(nameof(cloth), cloth, "없는 천이다");
            }
        }
    }
}
