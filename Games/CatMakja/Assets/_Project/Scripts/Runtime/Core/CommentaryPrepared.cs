namespace CatGames.CatMakja.Core
{
    /// <summary>경기의 중계 문구가 갖춰졌다. 자막이 달리는 도중에 글꼴의 글자를 처음 그리지 않게 미리 알린다.</summary>
    public readonly struct CommentaryPrepared
    {
        public CommentaryPrepared(string letters)
        {
            Letters = letters;
        }

        /// <summary>나올 수 있는 모든 글을 이은 것.</summary>
        public string Letters { get; }
    }
}
