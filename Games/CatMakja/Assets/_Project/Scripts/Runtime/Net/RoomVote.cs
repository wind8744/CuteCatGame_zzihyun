namespace CatGames.CatMakja.Net
{
    /// <summary>결과 뒤의 뜻. 모두가 한 판 더면 새 경기가 열리고, 하나라도 방으로면 모두 방으로 돌아간다.</summary>
    public enum RoomVote : byte
    {
        None = 0,
        Again = 1,
        Lobby = 2,
    }
}
