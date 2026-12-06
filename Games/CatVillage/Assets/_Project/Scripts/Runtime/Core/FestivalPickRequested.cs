namespace CatGames.CatVillage.Core
{
    /// <summary>축제 창의 출품 칸 하나가 눌렸다. 고를 수 있는가는 받는 쪽이 정한다.</summary>
    public readonly struct FestivalPickRequested
    {
        public FestivalPickRequested(int entry)
        {
            Entry = entry;
        }

        /// <summary>출품 목록 안의 번호 (0 부터).</summary>
        public int Entry { get; }
    }
}
