namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 칸이 전부 익는 중인 공방의 설비를 들여다봤다 (M11b S18). 아무것도 바뀌지 않았다. 안내 한 줄 (언제 다 되는지) 이 듣는다.
    /// </summary>
    public readonly struct StationBusy
    {
        public StationBusy(string stationId, int nightsLeft)
        {
            StationId = stationId;
            NightsLeft = nightsLeft;
        }

        /// <summary>그 설비의 id.</summary>
        public string StationId { get; }

        /// <summary>가장 먼저 다 되는 칸까지 남은 밤의 수 (1 이면 내일 아침).</summary>
        public int NightsLeft { get; }
    }
}
