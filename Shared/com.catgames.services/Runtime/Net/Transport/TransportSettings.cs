namespace CatGames.Net.Transport
{
    /// <summary>
    /// 전송 채널 하나의 차림. 방장과 손님이 Protocol 과 ReliableWindow 를 같게 줘야 한다 (다르면 첫 인사에서 거절되거나 신뢰 길이 어긋난다).
    /// 시간 값의 기본은 Unity Transport 의 기본에서 맺는 시간만 줄인 것이다 (기본은 1 초 × 60 번).
    /// </summary>
    public sealed class TransportSettings
    {
        /// <summary>방장: 묶을 포트 (0 이면 빈 포트를 운영체제가 고른다. 고른 값은 TransportChannel.Port). 손님: 방장의 포트.</summary>
        public int Port { get; set; }

        /// <summary>앱의 규약 번호. 방장과 다르면 들어가지 못한다 (NetOpenFailure.VersionMismatch).</summary>
        public uint Protocol { get; set; }

        /// <summary>방의 기기 수의 상한 (방장 포함). 2 이상 NetLimits.MaxPeers 이하. 방장의 값이 쓰인다.</summary>
        public int MaxPeers { get; set; } = 4;

        /// <summary>손님이 맺기를 다시 두드리는 틈 (밀리초) 과 횟수. 다 쓰면 NetOpenFailure.Unreachable 이다.</summary>
        public int ConnectTimeoutMs { get; set; } = 500;
        public int MaxConnectAttempts { get; set; } = 10;

        /// <summary>
        /// 이만큼 (밀리초) 아무것도 오지 않으면 전송이 끊는다 (PeerLeft, 까닭 TimedOut). 쓰는 쪽의 침묵 한도보다 길게 둔다:
        /// 앱이 잠깐 뒤로 간 기기를 전송이 먼저 끊지 않는다.
        /// </summary>
        public int DisconnectTimeoutMs { get; set; } = 30000;

        /// <summary>조용한 연결에 전송이 스스로 두드리는 틈 (밀리초).</summary>
        public int HeartbeatMs { get; set; } = 500;

        /// <summary>방장: 맺고도 이만큼 (밀리초) 첫 인사를 하지 않는 연결을 끊는다.</summary>
        public int GreetTimeoutMs { get; set; } = 5000;

        /// <summary>신뢰 길에 한 번에 날릴 수 있는 묶음의 수 (상대마다). 차면 Send 가 Busy 다. 2 의 거듭제곱 (전송의 기본 32).</summary>
        public int ReliableWindow { get; set; } = 32;

        /// <summary>흉내 지연·손실 (개발용). 기본은 끔.</summary>
        public TransportLinkSim Sim { get; set; }
    }
}
