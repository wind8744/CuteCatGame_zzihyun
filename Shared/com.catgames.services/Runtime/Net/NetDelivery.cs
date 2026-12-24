namespace CatGames.Net
{
    /// <summary>보내는 길. 채널마다 최대 크기가 다를 수 있다 (INetChannel.MaxPayload).</summary>
    public enum NetDelivery : byte
    {
        /// <summary>사라지거나, 겹치거나, 순서가 바뀔 수 있다. 프레임마다 겹쳐 보내는 것 (입력) 에 쓴다.</summary>
        Unreliable = 0,

        /// <summary>빠짐없이, 보낸 순서로 닿는다. 창이 차면 보내기가 거절된다 (NetSendResult.Busy).</summary>
        Reliable = 1,
    }
}
