namespace CatGames.CatGolf.Bots
{
    /// <summary>오늘의 홀의 갈래. 요일이 고른다 (허브 §9.2).</summary>
    public enum DailyKind
    {
        /// <summary>긴 홀의 변형. 토요일.</summary>
        Long,

        /// <summary>컵 있던 데에서 티 있던 데로 거꾸로 치는 방. 일요일.</summary>
        Reversed,

        /// <summary>티와 컵을 조금 옮긴 짧은 홀. 월요일부터 금요일까지.</summary>
        Shifted,
    }
}
