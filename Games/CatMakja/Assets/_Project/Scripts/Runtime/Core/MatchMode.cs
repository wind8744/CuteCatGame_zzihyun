namespace CatGames.CatMakja.Core
{
    /// <summary>Game 씬에서 무엇을 하는가.</summary>
    public enum MatchMode
    {
        /// <summary>자유 대전: 고른 그대로 한 판.</summary>
        Free,

        /// <summary>제1회 골목대장배의 판.</summary>
        Cup,
        Practice,

        /// <summary>매운맛 리그의 판.</summary>
        League,

        /// <summary>오늘의 골목.</summary>
        Daily,
    }
}
