namespace CatGames.CatMakja.Core
{
    /// <summary>대진 카드에서 맵이나 상대를 다음 것으로 바꾸라고 했다. 대회(M1 S5)가 들어오면 사라질 임시 길이다.</summary>
    public readonly struct MatchChoiceRequested
    {
        public MatchChoiceRequested(MatchChoice choice)
        {
            Choice = choice;
        }

        public MatchChoice Choice { get; }
    }
}
