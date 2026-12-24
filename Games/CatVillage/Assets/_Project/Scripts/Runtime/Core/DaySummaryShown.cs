namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 정산 창이 뜬다 (M10e S3). 잠의 하루 정산과 "그동안" 창 모두다 (Summary.IsAway 로 가른다). 창을 띄우기 바로 앞에 한 번 온다.
    /// 정산 징글이 듣고, 번 것(Summary.CoinsEarned)이나 자리를 비운 사이 일꾼이 가져온 것(Summary.ItemsBrought)이 있을 때만 소리를 낸다.
    /// </summary>
    public readonly struct DaySummaryShown
    {
        public DaySummaryShown(DaySummary summary)
        {
            Summary = summary;
        }

        /// <summary>창에 보이는 정산. 듣는 쪽은 고치지 않는다.</summary>
        public DaySummary Summary { get; }
    }
}
