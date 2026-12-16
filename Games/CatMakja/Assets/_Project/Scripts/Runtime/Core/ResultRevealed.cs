namespace CatGames.CatMakja.Core
{
    /// <summary>결과 카드에서 두 기록이 다 달려 이겼는지가 드러났다. 소리와 진동은 이 순간에 맞춘다.</summary>
    public readonly struct ResultRevealed
    {
        public ResultRevealed(bool playerWon)
        {
            PlayerWon = playerWon;
        }

        public bool PlayerWon { get; }
    }
}
