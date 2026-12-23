namespace CatGames.CatGolf.Bots
{
    /// <summary>홀 보고에서 무엇을 얼마나 돌리나.</summary>
    public sealed class ReportOptions
    {
        /// <summary>보이는 봇의 판 수.</summary>
        public int SightEpisodes { get; set; } = 300;

        /// <summary>계획하는 봇의 판 수.</summary>
        public int PlanEpisodes { get; set; } = 200;

        /// <summary>계획하는 봇이 칸의 값을 고치는 횟수.</summary>
        public int PlanPasses { get; set; } = 5;

        /// <summary>남길 길의 수.</summary>
        public int Routes { get; set; } = 3;

        /// <summary>계획하는 봇 다섯을 모두 돌린다 (M1 §7.3). 아니면 긴 홀에서만 둘을 돌린다.</summary>
        public bool WithAllPlans { get; set; }
    }
}
