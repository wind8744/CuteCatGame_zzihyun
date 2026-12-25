namespace CatGames.Net.Transport
{
    /// <summary>처음부터 닫힌 입장: 전송을 열어 보기도 전에 까닭이 정해진 청 (모양이 틀린 코드, 이 빌드에 없는 서비스).</summary>
    internal sealed class ClosedRoomEntry : IRoomEntry
    {
        public ClosedRoomEntry(RoomFailure failure, bool isHost)
        {
            Failure = failure;
            IsHost = isHost;
        }

        public RoomEntryState State => RoomEntryState.Closed;
        public RoomFailure Failure { get; }
        public int Detail => 0;
        public bool IsHost { get; }
        public string Code => null;
        public INetChannel Channel => null;

        public void Update(double now)
        {
        }

        public void Close()
        {
        }
    }
}
