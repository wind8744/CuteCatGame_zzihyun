namespace CatGames.CatPool.Bots
{
    /// <summary>봇의 버릇 한 벌 (M1 §7.1). 손의 오차와 따로다.</summary>
    public sealed class BotStyle
    {
        /// <summary>보이는 봇이 바로 넣기를 받기보다 쳐주는 배수의 바탕값.</summary>
        public const double UsualDirectWeight = 1.3;

        private const double UsualForesight = 0.7;

        /// <summary>앞을 내다보고 샷을 고른다. 끄면 보이는 대로 고른다.</summary>
        public bool IsPlanner { get; set; }
        public SeatHabit Seat { get; set; }
        public ShotHabit Shots { get; set; }

        /// <summary>보이는 봇이 바로 넣기의 확률에 곱하는 값. 크면 바로 넣기를, 작으면 받기를 좋아한다.</summary>
        public double DirectWeight { get; set; } = UsualDirectWeight;

        /// <summary>가장 센 샷의 이 몫보다 약하게는 치지 않는다.</summary>
        public double SlowestShare { get; set; }

        /// <summary>내다보는 봇이 다음 차례의 어림에 곱하는 값. 0 이면 앞날을 안 본다.</summary>
        public double Foresight { get; set; } = UsualForesight;

        /// <summary>상대 고양이가 없는 셈 치고 샷을 고른다. 고양이의 무게를 재는 데만 쓴다.</summary>
        public bool IgnoresRivalCat { get; set; }

        /// <summary>사람 대역: 보이는 대로 치고 요령대로 앉는다.</summary>
        public static BotStyle Sight(SeatHabit seat = SeatHabit.ReachOrBlock)
        {
            return new BotStyle { Seat = seat };
        }

        /// <summary>내다보는 봇.</summary>
        public static BotStyle Planner(SeatHabit seat = SeatHabit.LookAhead)
        {
            return new BotStyle { IsPlanner = true, Seat = seat };
        }
    }
}
