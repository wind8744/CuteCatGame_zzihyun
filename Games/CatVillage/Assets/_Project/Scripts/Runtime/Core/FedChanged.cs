namespace CatGames.CatVillage.Core
{
    /// <summary>먹은 상태가 정해졌다. Game 씬이 시작할 때(첫 시각)와 날짜가 바뀔 때, 먹었을 때 지금의 값으로 발행된다.</summary>
    public readonly struct FedChanged
    {
        public FedChanged(bool isFed)
        {
            IsFed = isFed;
        }

        /// <summary>오늘 요리를 먹었으면 true.</summary>
        public bool IsFed { get; }
    }
}
