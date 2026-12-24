namespace CatGames.Net
{
    /// <summary>PeerLeft 의 까닭. 전송이 아는 만큼만 가른다: 방이 "나갔어요" 와 "끊겼어요" 를 달리 말할 때 쓴다.</summary>
    public enum NetLeaveReason : byte
    {
        /// <summary>전송이 까닭을 모른다.</summary>
        Unknown = 0,

        /// <summary>그쪽이 스스로 닫았다 (Close).</summary>
        Closed,

        /// <summary>오래 아무것도 오지 않아 전송이 끊었다.</summary>
        TimedOut,

        /// <summary>그 밖의 전송 오류 (규약 오류, 인증 실패).</summary>
        Failed,
    }
}
