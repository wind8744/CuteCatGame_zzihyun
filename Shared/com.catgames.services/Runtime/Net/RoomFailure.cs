namespace CatGames.Net
{
    /// <summary>
    /// 방에 들어가지 못한 (또는 들어간 뒤에 잃은) 까닭. 방 화면이 까닭마다 한 줄을 보인다. 서비스의 오류 번호는 IRoomEntry.Detail 에 따로 있다 (기록용).
    /// </summary>
    public enum RoomFailure : byte
    {
        /// <summary>실패하지 않았다 (들어가는 중이거나, 열렸거나, 열린 것을 스스로 닫았다).</summary>
        None = 0,

        /// <summary>코드가 틀렸다: 모양이 코드가 아니거나, 그런 방이 없다 (이미 닫힌 방 포함).</summary>
        BadCode,

        /// <summary>방이 찼다.</summary>
        RoomFull,

        /// <summary>연결이 없다: 서비스나 방장에게 닿지 못했다, 이 기기에서 전송을 열지 못했다.</summary>
        NoConnection,

        /// <summary>청한 쪽의 기한 (RoomRequest.TimeoutSeconds) 안에 답이 오지 않았다.</summary>
        TimedOut,

        /// <summary>서비스가 받아 주지 않았다: 로그인 실패, 한도, 금지, 이 빌드에서 쓸 수 없는 서비스, 그 밖의 서비스 오류.</summary>
        Refused,

        /// <summary>들어가는 중에 스스로 그만뒀다 (Entering 에서 Close).</summary>
        Canceled,

        /// <summary>앱의 규약 번호 (RoomRequest.Protocol) 가 방장과 다르다.</summary>
        VersionMismatch,

        /// <summary>열린 뒤에 방이 죽었다: 서비스가 방을 닫았거나 이 기기를 뺐다 (자리를 비운 사이의 일 포함). 채널도 닫힌다.</summary>
        Lost,
    }
}
