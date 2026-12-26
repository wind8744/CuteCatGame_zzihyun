using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 링크에서 방 층의 것을 받는 쪽 (M2 §3.7, 방은 S6). 턴이 도는 중에도 닿는다: 세션이 채널을 혼자 끌어오지 않는다.
    /// 링크의 Pump 안에서 불린다. r 은 부르는 동안만 읽을 수 있다.
    /// </summary>
    public interface IRoomListener
    {
        /// <summary>방의 메시지 하나. kind 는 방 층 안의 종류 (0..63), r 은 그 뒤의 바이트다. 남이 보낸 값이라 믿지 않는다.</summary>
        void OnRoomMessage(int from, int kind, ref NetReader r);

        /// <summary>그 기기가 방 안의 기기인가 (방장: 받아 준 손님. 손님: 방장). 링크가 방 밖의 기기의 이모트와 소품 고르기를 가린다.</summary>
        bool IsMember(int peer);

        /// <summary>누가 들어왔다 (방장에게는 손님마다, 손님에게는 방장).</summary>
        void OnPeerJoined(int peer);

        /// <summary>누가 나갔다. reason 은 전송이 아는 까닭이다.</summary>
        void OnPeerLeft(int peer, NetLeaveReason reason);
    }
}
