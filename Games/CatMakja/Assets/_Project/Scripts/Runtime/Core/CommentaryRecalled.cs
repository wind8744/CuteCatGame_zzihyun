namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 이 경기의 가장 큰 장면을 말한 중계 한 줄 (허브 §12.1). 경기가 끝나 결과 카드가 뜰 때 온다: 달리는 동안에는 읽지 못한 줄을 손이 쉴 때 다시 보인다.
    /// 말할 만한 장면이 없던 경기에는 오지 않는다. 글은 지금 언어와 말투의 표에서 이름까지 넣은 것이다.
    /// </summary>
    public readonly struct CommentaryRecalled
    {
        public CommentaryRecalled(string text)
        {
            Text = text;
        }

        public string Text { get; }
    }
}
