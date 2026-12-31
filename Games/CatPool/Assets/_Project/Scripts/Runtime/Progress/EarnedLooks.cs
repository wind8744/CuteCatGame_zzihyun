using System;
using CatGames.CatPool.Data;

namespace CatGames.CatPool.Progress
{
    /// <summary>얻은 색 (허브 §10.3). 따로 적지 않고 밤과 한 수에서 셈한다. 털 셋은 처음부터 있다.</summary>
    public static class EarnedLooks
    {
        /// <summary>벽돌색과 새벽 보라를 주는, 푼 한 수의 수.</summary>
        public const int SolvedForBrick = 18;
        public const int SolvedForDawnViolet = OneShotBook.ProblemCount;

        public static bool Has(ClothChoice cloth, NightBook night, OneShotBook oneShots)
        {
            return cloth == ClothChoice.Navy ? night.IsEndingSeen : oneShots.SolvedCount >= SolvedFor(cloth);
        }

        /// <summary>그 시각을 이겼으면 있다. 두고 간 시각은 아니다. 엔딩 뒤에 진심인 상대를 이겨도 된다.</summary>
        public static bool Has(ChalkChoice chalk, NightBook night)
        {
            int hour = HourOf(chalk);
            if (hour == NightHours.None) return true;
            HourMark mark = night.MarkOf(hour);
            return mark.IsWon || mark.IsHardWon;
        }

        /// <summary>그 천을 주는 푼 한 수의 수. 한 수로 얻는 것이 아니면 0 이다.</summary>
        public static int SolvedFor(ClothChoice cloth)
        {
            switch (cloth)
            {
                case ClothChoice.Green:
                case ClothChoice.Navy: return 0;
                case ClothChoice.Brick: return SolvedForBrick;
                case ClothChoice.DawnViolet: return SolvedForDawnViolet;
                default: throw new ArgumentOutOfRangeException(nameof(cloth), cloth, "없는 천이다");
            }
        }

        /// <summary>그 초크를 주는 시각. 처음부터 있는 것이면 NightHours.None 이다.</summary>
        public static int HourOf(ChalkChoice chalk)
        {
            switch (chalk)
            {
                case ChalkChoice.Blue: return NightHours.None;
                case ChalkChoice.Pink: return 1;
                case ChalkChoice.Orange: return 4;
                case ChalkChoice.Yellow: return 5;
                case ChalkChoice.White: return 6;
                default: throw new ArgumentOutOfRangeException(nameof(chalk), chalk, "없는 초크다");
            }
        }
    }
}
