namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 결과 뒤의 뜻. 결과를 본 사람이 모두 한 판 더면 새 경기가 열리고, 하나라도 방으로면 모두 방으로 돌아간다.
    /// 결과를 보지 못한 사람 (그 판이 제 기기에서 접혔거나 혼자 끝냈다) 은 남들을 따른다: 막지도 끌지도 않는다.
    /// </summary>
    public enum RoomVote : byte
    {
        None = 0,
        Again = 1,
        Lobby = 2,

        /// <summary>남들을 따른다. 결과를 본 사람이 하나도 없으면 (모두 따른다) 모두 방으로 돌아간다.</summary>
        Follow = 3,
    }
}
