namespace CatGames.CatVillage.Core
{
    /// <summary>출하 요청이 끝났다. 가방에서 출하 상자로 옮긴 아이템(수확물, 또는 확인을 받은 고른 칸의 묶음)의 수와, 의뢰에 낼 것이라 남긴 수를 싣는다.</summary>
    public readonly struct ProduceShipped
    {
        public ProduceShipped(int count, int kept = 0)
        {
            Count = count;
            Kept = kept;
        }

        /// <summary>옮긴 아이템의 수. 0 이면 옮길 것이 없었다.</summary>
        public int Count { get; }

        /// <summary>의뢰에 아직 모자라 가방에 남긴 수확물의 수 (결정 201). 확인을 받고 옮긴 때에는 0 이다.</summary>
        public int Kept { get; }
    }
}
