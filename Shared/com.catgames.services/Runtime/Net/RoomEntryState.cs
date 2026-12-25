namespace CatGames.Net
{
    /// <summary>방에 들어가는 일 (IRoomEntry) 의 상태. 뒤로만 간다: 들어가는 중 → 열림 → 닫힘, 또는 들어가는 중 → 닫힘.</summary>
    public enum RoomEntryState : byte
    {
        /// <summary>서비스의 답을 기다린다 (로그인, 방 만들기, 채널 맺기). 채널과 코드는 아직 없다.</summary>
        Entering = 0,

        /// <summary>들어왔다. Channel 이 열려 있고 Code 가 정해졌다.</summary>
        Open,

        /// <summary>닫혔다: 들어가지 못했거나 (Failure 가 까닭), 스스로 닫았거나, 열린 뒤에 방이 죽었다 (Failure 가 Lost). 다시 열리지 않는다.</summary>
        Closed,
    }
}
