namespace CatGames.Net.Transport
{
    /// <summary>
    /// 전송 채널 하나의 통계. 바이트는 전송이 센 값이다: Unity Transport 의 머리와 어림한 IP·UDP 머리를 포함하고, 스스로 보낸 묶음
    /// (맺기, 살아 있음, ack, 다시 보내기) 도 든다. 화면에 닿지 않는다.
    /// </summary>
    public struct TransportStats
    {
        /// <summary>소켓으로 나간 묶음과 바이트, 들어온 묶음과 바이트.</summary>
        public long PacketsSent { get; set; }
        public long BytesSent { get; set; }
        public long PacketsReceived { get; set; }
        public long BytesReceived { get; set; }

        /// <summary>Send 가 받아 준 메시지와 그 바이트 (머리 빼고), Busy 로 거절한 횟수.</summary>
        public long MessagesSent { get; set; }
        public long PayloadSent { get; set; }
        public long Busy { get; set; }

        /// <summary>받고도 넘기지 않은 것: 정해 둔 최대 크기를 넘는 것, 아직 첫 인사를 마치지 않은 연결의 것, 모르는 연결의 것.</summary>
        public long Oversized { get; set; }
        public long EarlyDropped { get; set; }
        public long Stray { get; set; }

        /// <summary>방장: 거절한 첫 인사 (규약이 다름, 방이 참, 읽을 수 없음), 인사 없이 기한을 넘긴 연결.</summary>
        public long Refused { get; set; }
        public long GreetTimeouts { get; set; }
    }
}
