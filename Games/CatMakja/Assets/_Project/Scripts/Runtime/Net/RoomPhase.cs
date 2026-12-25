namespace CatGames.CatMakja.Net
{
    /// <summary>방이 지금 무엇을 하는가. 방장이 정하고 모든 기기가 같은 값을 본다.</summary>
    public enum RoomPhase : byte
    {
        /// <summary>자리, 털, 짝꿍, 코스를 고르고 준비한다.</summary>
        Lobby = 0,

        /// <summary>경기가 돈다. 방의 설정은 바뀌지 않고 새로 들어오지 못한다.</summary>
        Match,

        /// <summary>경기가 끝났다. 한 판 더 할지, 방으로 돌아갈지 고른다.</summary>
        Result,
    }
}
