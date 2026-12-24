namespace CatGames.CatGolf.Progress
{
    /// <summary>규칙서의 부칙 넷 (허브 §10). 차례가 부칙의 번호이고 저장에 쓰이므로 바꾸지 않는다.</summary>
    public enum RuleExtra
    {
        /// <summary>오늘의 홀을 처음 넣었다.</summary>
        FirstDaily,

        /// <summary>물에 처음 빠졌다.</summary>
        FirstSplash,

        /// <summary>한 홀에서 8타를 쳤다.</summary>
        EighthStroke,

        /// <summary>도장을 다 모았다.</summary>
        EveryStamp,
    }
}
