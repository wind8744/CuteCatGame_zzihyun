namespace CatGames.CatVillage.Core
{
    /// <summary>도감의 칸이 있는 아이템이, 살아 있는 동안 가방에 들어와 처음 기록됐다. 안내가 듣는다 (문구는 듣는 쪽이 만든다).</summary>
    public readonly struct AlmanacItemDiscovered
    {
        public AlmanacItemDiscovered(string itemId)
        {
            ItemId = itemId;
        }

        /// <summary>처음 기록된 아이템의 id.</summary>
        public string ItemId { get; }
    }
}
