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

        /// <summary>방에서 한 시리즈 (M2 D5) 의 몇째 판이 끝났는가 (1 부터). 방의 시리즈가 아니면 0 이다. 승수는 이 판까지 센 것이다.</summary>
        public int RoomGame { get; set; }

        /// <summary>방의 시리즈가 이 판으로 끝났는가. 끝났으면 큰 단추는 한 판 더 (새 시리즈) 이고, 아니면 다음 판이다.</summary>
        public bool IsSeriesOver { get; set; }

        /// <summary>새로 얻은 것들.</summary>
        public MatchNews News { get; set; }

        /// <summary>온라인 경기의 결과에 붙는 한마디. 없으면 None.</summary>
        public ResultNote Note { get; set; }
    }
}
