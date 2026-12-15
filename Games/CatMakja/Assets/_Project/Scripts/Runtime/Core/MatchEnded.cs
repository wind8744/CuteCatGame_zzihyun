namespace CatGames.CatMakja.Core
{
    /// <summary>경기의 승패가 났다.</summary>
    public readonly struct MatchEnded
    {
        public MatchEnded(bool playerWon)
        {
            PlayerWon = playerWon;
        }

        /// <summary>우리 팀이 이겼는가.</summary>
        public bool PlayerWon { get; }
    }
}
