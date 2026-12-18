namespace CatGames.CatMakja.Core
{
    /// <summary>중계 한 줄이 떴다. 글은 지금 언어의 표에서 이름과 숫자까지 넣은 것이다.</summary>
    public readonly struct CommentaryShown
    {
        public CommentaryShown(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }
}
