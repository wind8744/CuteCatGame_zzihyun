namespace CatGames.CatMakja.Core
{
    /// <summary>이 경기의 결과 카드가 무엇을 내놓을지 정해졌다. MatchEnded 보다 먼저 온다.</summary>
    public struct ResultReady
    {
        public MatchMode Mode { get; set; }
        public ResultNext Next { get; set; }

        /// <summary>"순한 맛으로 다시" 를 함께 보인다.</summary>
        public bool OffersGentle { get; set; }

        /// <summary>3판 2선승인가, 그렇다면 지금까지의 승수.</summary>
        public bool IsSeries { get; set; }
        public int OurWins { get; set; }
        public int TheirWins { get; set; }

        /// <summary>새로 얻은 것들.</summary>
        public MatchNews News { get; set; }

        /// <summary>온라인 경기의 결과에 붙는 한마디. 없으면 None.</summary>
        public ResultNote Note { get; set; }
    }
}
