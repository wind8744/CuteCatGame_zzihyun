using System;

namespace CatGames.Net.Transport
{
    /// <summary>
    /// 개발용 루프백 방 (M2 §3.6): 이 컴퓨터 안 (127.0.0.1) 의 직접 UDP 로 만나는 방 서비스. 방 코드가 방장의 포트다 (다섯 자리 숫자).
    /// 계정도 서비스도 없이 한 컴퓨터의 여러 프로세스 (또는 한 프로세스의 시험) 가 진짜 전송으로 만난다.
    /// <para>
    /// 에디터와 Development 빌드에만 있다. 그 밖의 빌드에서는 IsAvailable 이 거짓이고 Create·Join 이 닫힌 것 (Refused) 을 돌려주며,
    /// 전송을 여는 코드 (TransportChannel.HostLoopback·JoinLoopback 과 그것을 부르는 곳) 가 아예 컴파일되지 않는다:
    /// 배포 빌드에는 직접 UDP 로 가는 길이 없다 (같은 와이파이의 직접 연결을 하지 않아 로컬 네트워크 권한 창이 없다).
    /// </para>
    /// </summary>
    public sealed class LoopbackRoomService : IRoomService
    {
        /// <summary>코드의 길이 (포트를 다섯 자리로 적는다).</summary>
        public const int CodeLength = 5;

        private const int MinPeers = 2;

        /// <summary>이 빌드에 루프백 방이 들어 있는가 (에디터와 Development 빌드).</summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public RoomCodeShape CodeShape => new RoomCodeShape(CodeLength, CodeLength, true);

        /// <summary>손님이 맺기를 다시 두드리는 틈 (밀리초) 과 횟수. 다 쓰면 그 포트에 방이 없는 것이다 (BadCode).</summary>
        public int ConnectTimeoutMs { get; set; } = 500;
        public int MaxConnectAttempts { get; set; } = 10;

        /// <summary>전송이 침묵을 끊김으로 보는 시간 (밀리초). 쓰는 쪽의 침묵 한도보다 길게 둔다.</summary>
        public int DisconnectTimeoutMs { get; set; } = 30000;

        /// <summary>
        /// 방장이 묶을 포트 (곧 방 코드). 0 이면 빈 포트를 운영체제가 고른다 (기본). 따로 뜬 프로세스가 미리 정한 코드로 만날 때 준다:
        /// 그 포트를 다른 것이 쓰고 있으면 방이 열리지 않는다 (NoConnection).
        /// </summary>
        public int HostPort { get; set; }

        /// <summary>흉내 지연·손실. 이 서비스로 연 채널이 보내는 묶음에 건다.</summary>
        public TransportLinkSim Sim { get; set; }

        public IRoomEntry Create(RoomRequest request)
        {
            Check(request);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return new LoopbackRoomEntry(Settings(request, HostPort), true, request.TimeoutSeconds);
#else
            return new ClosedRoomEntry(RoomFailure.Refused, true);
#endif
        }

        public IRoomEntry Join(string code, RoomRequest request)
        {
            Check(request);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            int port = PortOf(code);
            if (port == 0) return new ClosedRoomEntry(RoomFailure.BadCode, false);
            return new LoopbackRoomEntry(Settings(request, port), false, request.TimeoutSeconds);
#else
            return new ClosedRoomEntry(RoomFailure.Refused, false);
#endif
        }

        /// <summary>포트를 코드로 적는다 (다섯 자리, 앞을 0 으로 채운다).</summary>
        public static string CodeOf(int port)
        {
            if (port <= 0 || port > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(port));
            return port.ToString("D" + CodeLength, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>코드가 가리키는 포트. 코드의 모양이 아니거나 포트의 범위 밖이면 0 이다.</summary>
        public int PortOf(string code)
        {
            if (!CodeShape.Fits(code)) return 0;
            int port = 0;
            foreach (char c in code.Trim())
            {
                port = (port * 10) + (c - '0');
            }

            return port > ushort.MaxValue ? 0 : port;
        }

        private static void Check(RoomRequest request)
        {
            if (request.MaxPeers < MinPeers || request.MaxPeers > NetLimits.MaxPeers) throw new ArgumentOutOfRangeException(nameof(request), "MaxPeers 는 2 이상 " + NetLimits.MaxPeers + " 이하다");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private TransportSettings Settings(RoomRequest request, int port)
        {
            return new TransportSettings
            {
                Port = port,
                Protocol = request.Protocol,
                MaxPeers = request.MaxPeers,
                ConnectTimeoutMs = ConnectTimeoutMs,
                MaxConnectAttempts = MaxConnectAttempts,
                DisconnectTimeoutMs = DisconnectTimeoutMs,
                Sim = Sim,
            };
        }
#endif
    }
}
