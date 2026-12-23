namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 축제에 낸 것의 등수가 나왔다 (M10e S3). 출품 한 번 (하루에 한 번) 에 한 번, 창이 결과를 보인 뒤에 온다.
    /// 창을 다시 열어 결과가 다시 보여도 오지 않는다.
    /// </summary>
    public readonly struct FestivalJudged
    {
        public FestivalJudged(int rank, int entrantCount, int tickets)
        {
            Rank = rank;
            EntrantCount = entrantCount;
            Tickets = tickets;
        }

        /// <summary>등수 (1 부터).</summary>
        public int Rank { get; }

        /// <summary>함께 겨룬 수 (경쟁자와 플레이어).</summary>
        public int EntrantCount { get; }

        /// <summary>그 등수로 받은 표의 수.</summary>
        public int Tickets { get; }
    }
}
