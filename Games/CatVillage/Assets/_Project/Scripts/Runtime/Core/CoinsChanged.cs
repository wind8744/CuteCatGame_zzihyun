namespace CatGames.CatVillage.Core
{
    /// <summary>가진 재화의 지금 값. Game 씬이 시작할 때 한 번, 그 뒤로는 판매로 늘거나 구매로 줄 때 발행된다.</summary>
    public readonly struct CoinsChanged
    {
        public CoinsChanged(int coins)
        {
            Coins = coins;
        }

        /// <summary>바뀐 뒤의 재화.</summary>
        public int Coins { get; }
    }
}
