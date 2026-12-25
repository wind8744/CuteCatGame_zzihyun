namespace CatGames.CatMakja.Net
{
    /// <summary>이 기기와 방의 사이.</summary>
    public enum RoomStatus : byte
    {
        /// <summary>손님이 인사를 보내고 방장의 답을 기다린다. 방의 상태는 아직 없다.</summary>
        Greeting = 0,

        /// <summary>방 안에 있다.</summary>
        Joined,

        /// <summary>방이 닫혔다 (까닭은 Room.End). 다시 열리지 않는다.</summary>
        Closed,
    }
}
