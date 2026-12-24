using System;

namespace CatGames.Net
{
    /// <summary>
    /// 방 하나의 연결 (M2 §3.6). 별 모양이다: 방장은 손님 모두에게, 손님은 방장에게만 보낸다 (릴레이가 그렇다).
    /// 손님의 것을 다른 손님에게 넘기는 일은 게임 규약이 한다. 시계와 왕복 시간은 여기 없다: 게임 규약이 묶음에 실은 시각으로 스스로 잰다.
    /// 구현: 가짜 (시험), Unity Transport 의 직접 UDP 와 릴레이 (S3b·S5·S8).
    /// </summary>
    public interface INetChannel
    {
        /// <summary>나의 번호. 방 안에서 서로 다르다.</summary>
        int LocalId { get; }

        /// <summary>방장의 번호.</summary>
        int HostId { get; }

        bool IsHost { get; }

        /// <summary>그 길로 한 번에 보낼 수 있는 가장 큰 바이트 수.</summary>
        int MaxPayload(NetDelivery delivery);

        /// <summary>바이트를 보낸다. 결과를 꼭 본다: 신뢰 창이 차면 Busy 이고 그 메시지는 넘어가지 않았다.</summary>
        NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload);

        /// <summary>
        /// 쌓인 것을 하나 끌어온다. 없으면 거짓. Data 의 바이트는 buffer 에 담긴다 (buffer 는 두 길의 최대 크기보다 작지 않아야 한다).
        /// 갱신마다 거짓이 나올 때까지 부른다.
        /// </summary>
        bool Poll(byte[] buffer, out NetEvent netEvent);

        /// <summary>채널을 닫는다. 남들은 PeerLeft 를 받는다 (전송이 알릴 수 있으면).</summary>
        void Close();
    }
}
