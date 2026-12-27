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

        /// <summary>온라인 경기: 나간다 (방이 없거나 닫혔다).</summary>
        Leave,

        /// <summary>방에서 한 경기인데 상대가 없다: 방으로 돌아간다.</summary>
        Room,

        /// <summary>방에서 한 경기: 한 판 더 (모두가 누르면 새 경기가 열린다). 작은 단추 둘이 방으로와 나가기다.</summary>
        OnlineAgain,

        /// <summary>방에서 하는 시리즈의 도중: 다음 판 (모두가 누르면 열린다). 작은 단추 둘은 한 판 더와 같다.</summary>
        OnlineNext,

        /// <summary>방장이 함께 끝낸 사람 없이 끝내 세지 않은 시리즈의 판: 같은 판을 다시 한다 (모두가 누르면 열린다). 작은 단추 둘은 한 판 더와 같다.</summary>
        OnlineRetry,
    }
}
