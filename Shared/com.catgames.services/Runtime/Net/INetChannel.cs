using System;

namespace CatGames.Net
{
    /// <summary>
    /// 방 하나의 연결 (M2 §3.6). 별 모양이다: 방장은 손님 모두에게, 손님은 방장에게만 보낸다 (릴레이가 그렇다).
    /// 손님의 것을 다른 손님에게 넘기는 일은 게임 규약이 한다. 시계와 왕복 시간은 여기 없다: 게임 규약이 묶음에 실은 시각으로 스스로 잰다.
    /// 구현: 가짜 (시험), Unity Transport 의 직접 UDP 와 릴레이 (S3b·S5·S8).
    /// <para>
    /// 구현이 지킬 약속 (Unity Transport 의 사실은 Documentation~/net-channel.md 에 출처와 함께 있다):
    /// </para>
    /// <para>
    /// 번호. LocalId, HostId, NetEvent.Peer 는 0 이상 NetLimits.MaxPeers 미만의 작은 번호다. 방장이 정하고, 방이 사는 동안 한 기기의 번호는
    /// 바뀌지 않으며, 나간 기기의 번호는 PeerLeft 를 내보낸 뒤에야 다시 쓴다. 전송의 연결 핸들을 그대로 내놓지 않는다.
    /// State 가 Open 이 되기 전에는 LocalId 와 HostId 가 −1 이다 (손님은 방장에게서 제 번호를 받아야 안다).
    /// </para>
    /// <para>
    /// 주인은 하나다. 한 채널을 한 주인이 렌더 프레임마다 Pump → Poll (거짓이 나올 때까지) → Send … → Flush 의 차례로 부른다.
    /// 끌어온 것은 돌려놓을 수 없으니 Poll 을 부르는 곳이 둘이면 서로의 메시지를 삼킨다. 받은 프레임에 보낸 것은 그 프레임의 Flush 로 나간다:
    /// 손님 → 방장 → 손님의 넘겨주기가 홉마다 한 프레임씩 늦지 않는다.
    /// </para>
    /// <para>
    /// 최대 크기. MaxPayload 는 Open 인 동안 바뀌지 않고 모든 상대에게 같다 (연결마다 다른 전송은 가장 작은 값이나 정해 둔 값을 준다).
    /// </para>
    /// </summary>
    public interface INetChannel
    {
        /// <summary>채널의 상태. 번호와 최대 크기는 Open 일 때만 뜻이 있다.</summary>
        NetChannelState State { get; }

        /// <summary>나의 번호. 방 안에서 서로 다르다. Open 전에는 −1.</summary>
        int LocalId { get; }

        /// <summary>방장의 번호. Open 전에는 −1.</summary>
        int HostId { get; }

        bool IsHost { get; }

        /// <summary>그 길로 한 번에 보낼 수 있는 가장 큰 바이트 수. Open 인 동안 바뀌지 않는다.</summary>
        int MaxPayload(NetDelivery delivery);

        /// <summary>
        /// 프레임의 앞에서 한 번. 전송을 돌려 그동안 닿은 것을 Poll 로 끌어올 수 있게 한다. Pump 를 부르지 않은 프레임에는 Poll 이 새것을 내지 않는다.
        /// </summary>
        void Pump();

        /// <summary>
        /// 바이트를 보낼 줄에 넣는다. 결과를 꼭 본다: 신뢰 창이 차면 Busy 이고 그 메시지는 넘어가지 않았다.
        /// 실제로 나가는 것은 다음 Flush 때다.
        /// </summary>
        NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload);

        /// <summary>
        /// 쌓인 것을 하나 끌어온다. 없으면 거짓. Data 의 바이트는 buffer 에 담긴다 (buffer 는 두 길의 최대 크기보다 작지 않아야 한다).
        /// 주인 하나가 Pump 뒤에 거짓이 나올 때까지 부른다.
        /// </summary>
        bool Poll(byte[] buffer, out NetEvent netEvent);

        /// <summary>프레임의 뒤에서 한 번. 이 프레임에 Send 한 것을 전송에 밀어낸다.</summary>
        void Flush();

        /// <summary>
        /// 채널을 닫는다. 끊는다는 말을 전송에 한 번 보내고 기다리지 않는다: 닿으면 남들은 까닭이 Closed 인 PeerLeft 를 받는다.
        /// Flush 까지 한 것만 나갔고, 아직 확인받지 못한 신뢰 메시지는 닿는다는 보장이 없다. 꼭 전할 말은 주인이 닫기 전에 보내고 Flush 한다.
        /// 게임 규약은 마지막 말이 사라져도 서지 않아야 한다 (PeerLeft 와 침묵으로도 나감을 안다).
        /// </summary>
        void Close();
    }
}
