namespace CatGames.CatVillage.Core
{
    /// <summary>출하 요청이 끝났다. 가방에서 출하 상자로 옮긴 아이템(수확물, 또는 확인을 받은 고른 칸의 씨앗이나 가구)의 수를 싣는다.</summary>
    public readonly struct ProduceShipped
    {
        public ProduceShipped(int count)
        {
            Count = count;
        }

        /// <summary>옮긴 아이템의 수. 0 이면 옮길 것이 없었다.</summary>
        public int Count { get; }
    }
}
