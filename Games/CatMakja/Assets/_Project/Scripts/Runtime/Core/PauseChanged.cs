namespace CatGames.CatMakja.Core
{
    /// <summary>경기가 멈췄거나, 계속을 눌러 멈춤이 풀렸다.</summary>
    public readonly struct PauseChanged
    {
        public PauseChanged(bool isPaused)
        {
            IsPaused = isPaused;
        }

        public bool IsPaused { get; }
    }
}
