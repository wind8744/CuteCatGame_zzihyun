namespace CatGames.CatMakja.Core
{
    /// <summary>결과 카드의 큰 단추가 하는 일.</summary>
    public enum ResultNext
    {
        /// <summary>같은 경기를 다시 한다.</summary>
        Again,

        /// <summary>결승의 다음 경기.</summary>
        NextGame,

        /// <summary>판을 이겼다: 소품을 받고 대진표로.</summary>
        Advance,

        /// <summary>결승을 처음 이겼다: 시상식으로.</summary>
        Ending,

        /// <summary>온라인 경기: 나간다 (한 판 더는 방의 일이다).</summary>
        Leave,
    }
}
