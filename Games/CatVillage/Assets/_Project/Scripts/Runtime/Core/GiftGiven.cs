namespace CatGames.CatVillage.Core
{
    /// <summary>선물이 주민에게 건네졌다. 맛과 무관하게 나간다 (거르는 것은 듣는 쪽이다).</summary>
    public readonly struct GiftGiven
    {
        public GiftGiven(string residentId, string itemId)
        {
            ResidentId = residentId;
            ItemId = itemId;
        }

        /// <summary>선물을 받은 주민의 id.</summary>
        public string ResidentId { get; }

        /// <summary>건넨 아이템의 id.</summary>
        public string ItemId { get; }
    }
}
