namespace CatGames.Net
{
    /// <summary>보내기의 결과. 조용히 버려지는 일이 없게 부르는 쪽이 본다.</summary>
    public enum NetSendResult : byte
    {
        /// <summary>전송에 넘겼다 (비신뢰는 닿는다는 뜻이 아니다).</summary>
        Sent = 0,

        /// <summary>신뢰 창이 찼다. 다음 갱신에 다시 보낸다.</summary>
        Busy,

        /// <summary>그 길의 최대 크기를 넘는다. 다시 보내도 같다.</summary>
        TooLarge,

        /// <summary>받는 쪽이 없다 (나갔거나 채널이 닫혔다).</summary>
        NotConnected,

        /// <summary>별 모양이 아니다: 손님은 방장에게만 보낸다.</summary>
        NotAllowed,
    }
}
