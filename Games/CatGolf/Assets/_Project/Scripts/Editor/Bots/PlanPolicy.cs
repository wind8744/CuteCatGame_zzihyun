namespace CatGames.CatGolf.Bots
{
    /// <summary>계획하는 봇이 덮치기를 쓰는 방식 (M1 §7.3 의 다섯 줄).</summary>
    public enum PlanPolicy
    {
        /// <summary>안 쓴다.</summary>
        NoPounce,

        /// <summary>안 쓰는 봇과 같은 톡을 하고, 덮칠 수 있는 첫 순간에 무조건 잡는다.</summary>
        RecklessCatch,

        /// <summary>안 쓰는 봇과 같은 톡을 하고, 덮칠 수 있는 첫 순간에 무조건 컵 쪽으로 친다.</summary>
        RecklessBat,

        /// <summary>잡기만, 때를 골라 쓴다.</summary>
        CatchOnly,

        /// <summary>때와 방향을 고른다.</summary>
        Full,
    }
}
