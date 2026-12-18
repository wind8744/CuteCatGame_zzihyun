namespace CatGames.CatMakja.UI
{
    /// <summary>두 기록이 무엇으로 갈렸는가. 결과 카드와 중계가 이것에 맞는 말을 고른다.</summary>
    internal enum MarginKind
    {
        /// <summary>똑같다.</summary>
        Tie,

        /// <summary>둘 다 완주했다: 초의 차이.</summary>
        FinishTime,

        /// <summary>완주하지 못한 기록을 후반이 넘어 그 자리에서 끝났다: 남긴 시간.</summary>
        TimeLeft,

        /// <summary>한 팀만 완주했다: 다른 팀이 시간이 다 됐을 때 남은 거리.</summary>
        ShortOfLine,

        /// <summary>둘 다 시간을 다 쓰고 완주하지 못했다: 간 거리의 차이.</summary>
        Distance,
    }
}
