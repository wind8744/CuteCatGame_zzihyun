namespace CatGames.CatVillage.Core
{
    /// <summary>납품 한 번의 결과. 낸 것이 없으면 둘 다 0 이다. 그 납품으로 의뢰가 완수됐으면 IsCompleted 가 true 다.</summary>
    public readonly struct QuestDelivered
    {
        public QuestDelivered(int itemCount, int coins, bool isCompleted, bool areCoinsEarly = false)
        {
            ItemCount = itemCount;
            Coins = coins;
            IsCompleted = isCompleted;
            AreCoinsEarly = areCoinsEarly;
        }

        /// <summary>가방에서 나간 아이템의 수 (모든 줄의 합).</summary>
        public int ItemCount { get; }

        /// <summary>지갑에서 나간 재화. 재화는 한 번에 내므로 0 이거나 필요한 재화 전부다.</summary>
        public int Coins { get; }

        /// <summary>이 납품으로 의뢰가 완수됐으면 true.</summary>
        public bool IsCompleted { get; }

        /// <summary>재화는 다 있는데 재료가 모자라 받지 않았으면 true (결정 202). 낸 것이 없는 까닭을 말할 때 쓴다.</summary>
        public bool AreCoinsEarly { get; }
    }
}
