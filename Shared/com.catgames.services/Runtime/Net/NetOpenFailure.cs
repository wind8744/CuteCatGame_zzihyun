namespace CatGames.Net
{
    /// <summary>
    /// 채널이 열리지 못하고 닫힌 까닭. 열린 뒤의 끊김은 PeerLeft 의 NetLeaveReason 이 말하고, 이것은 번호를 받기 전 (Connecting → Closed) 의 일만 말한다:
    /// 그때는 상대의 번호를 몰라 PeerLeft 를 낼 수 없다. 방 화면이 "방을 찾지 못했어요", "방이 찼어요", "버전이 달라요" 를 가를 때 쓴다.
    /// </summary>
    public enum NetOpenFailure : byte
    {
        /// <summary>실패하지 않았다 (아직 맺는 중이거나, 열렸다).</summary>
        None = 0,

        /// <summary>답이 없다: 주소나 포트가 틀렸거나, 방장이 이미 없다.</summary>
        Unreachable,

        /// <summary>방장이 받아 주지 않았다 (까닭을 듣지 못했거나, 첫 인사가 규약에 맞지 않았다).</summary>
        Refused,

        /// <summary>방이 찼다.</summary>
        RoomFull,

        /// <summary>채널의 규약이나 앱의 규약 번호, 최대 크기가 방장과 다르다.</summary>
        VersionMismatch,

        /// <summary>이 기기에서 전송을 열지 못했다 (포트를 다른 곳이 쓰고 있다, 소켓을 만들지 못했다).</summary>
        LocalError,
    }
}
