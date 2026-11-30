namespace CatGames.CatVillage.Core
{
    /// <summary>받는 상자의 것이 가방으로 옮겨졌다. 하나도 옮기지 못했으면 발행되지 않는다.</summary>
    public readonly struct WorkCrateTaken
    {
        public WorkCrateTaken(int count)
        {
            Count = count;
        }

        /// <summary>가방으로 옮겨진 아이템의 수 (1 이상).</summary>
        public int Count { get; }
    }
}
