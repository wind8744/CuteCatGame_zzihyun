namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 공방의 설비에 넣으려 했는데 그 설비의 재료가 가방에 없다 (M11b). 아무것도 바뀌지 않았다.
    /// 안내 한 줄 (무엇을 넣으면 무엇이 되는지) 과 고양이의 갸웃이 듣는다.
    /// </summary>
    public readonly struct StationIngredientMissing
    {
        public StationIngredientMissing(string stationId)
        {
            StationId = stationId;
        }

        /// <summary>그 설비의 id.</summary>
        public string StationId { get; }
    }
}
