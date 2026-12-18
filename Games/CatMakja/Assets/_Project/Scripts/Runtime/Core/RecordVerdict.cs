namespace CatGames.CatMakja.Core
{
    /// <summary>후반이 끝난 까닭: 나중에 달린 팀이 전반의 기록을 넘었는가.</summary>
    public enum RecordVerdict
    {
        /// <summary>아직 가려지지 않았다.</summary>
        None,

        /// <summary>기록을 넘었다.</summary>
        Broken,

        /// <summary>기록을 지켜 냈다.</summary>
        Held,

        /// <summary>똑같은 기록이다.</summary>
        Tied,
    }
}
