namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 판을 많이 치며 세는 것들 (M2 §3.6, §5.7).</summary>
    internal enum CaromTally
    {
        Games,
        WinsOfA,
        WinsOfFirst,

        /// <summary>한도까지 끝나지 않아 그만둔 판. 아무도 이기지 않은 것으로 센다.</summary>
        Endless,
        Shots,
        ShotsOfA,
        PointsOfA,
        PointsOfB,
        FirstShots,
        FirstShotsMade,

        /// <summary>찜한 공을 둘째로 맞혀 점수가 아니었던 샷.</summary>
        HeldMisses,
        FewCushions,
        Moves,
        GameMillis,

        /// <summary>A 가 보기만 하는 때: 공이 구르고, 앞발이 나오고, B 가 겨누고 앉는 동안.</summary>
        WatchMillis,
        Count,
    }
}
