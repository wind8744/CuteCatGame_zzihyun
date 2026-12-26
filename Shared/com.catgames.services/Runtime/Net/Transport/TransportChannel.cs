using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Analytics;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Utilities;

namespace CatGames.Net.Transport
{
    /// <summary>
    /// Unity Transport 위의 채널 (M2 §3.6, 계약은 Documentation~/net-channel.md). 드라이버 하나가 방 하나다: 방장은 듣고, 손님은 방장에게만 맺는다.
    /// 전송의 타입 (드라이버, 연결 핸들, 파이프라인) 은 이 어셈블리 밖으로 나가지 않는다. 쓰는 쪽은 INetChannel 과 이 타입의 차림·통계만 본다.
    /// <para>
    /// 번호는 첫 인사로 정한다: 손님이 맺자마자 규약을 말하고 (Hello), 방장이 가장 작은 빈 번호를 돌려준다 (Welcome) 또는 거절한다 (Refuse).
    /// 손님은 그 답을 받아야 Open 이다. 인사는 Pump 안에서 주고받고 곧바로 밀어내니, 쓰는 쪽은 Open 이 될 때까지 Pump 만 불러도 된다.
    /// </para>
    /// <para>
    /// Pump 는 드라이버의 갱신 (받기, 시간 초과, 다시 보내기, ack) 이고 닿은 것을 이 채널의 줄에 옮겨 담는다: 드라이버는 다음 갱신에 앞의 것을 지우기 때문이다.
    /// Flush 는 줄 세운 것을 소켓으로 밀어내기만 한다. 그래서 받은 프레임에 보낸 답이 그 프레임에 나간다.
    /// 꾸준한 상태에서 관리 힙에 할당하지 않는다. 드라이버는 네이티브 자원이라 Close 로 꼭 닫는다 (플레이 모드를 나가거나 스크립트를 다시 읽을 때는 남은 것을 스스로 닫는다).
    /// </para>
    /// </summary>
    public sealed partial class TransportChannel : INetChannel, IDisposable
    {
        /// <summary>
        /// 두 길의 최대 크기 (바이트). 정해 둔 값이다: 경로의 사정은 맺은 뒤에야 알 수 있어 채널마다 달라지지 않게 고정했다.
        /// 전송의 한 묶음은 1232 바이트 (IPv6 의 최소 MTU 1280 에서 IP·UDP 머리를 뺀 값) 이고, 남는 132 바이트가 전송·신뢰 길·릴레이·암호화의 머리다.
        /// </summary>
        public const int PayloadSize = 1100;

        /// <summary>첫 인사의 판. 인사의 모양이 바뀌면 올린다.</summary>
        public const int WireVersion = 1;

        private const int HostNumber = 0;
        private const int NoNumber = -1;
        private const int MessageSize = 1232;
        private const int QueueCapacity = 256;
        private const int SimPackets = 128;
        private const int MaxPending = 8;
        private const int RefuseLingerMs = 1000;
        private const int MinPeers = 2;
        private const int MinWindow = 4;
        private const int MaxWindow = 256;
        private const uint Magic = 0x434E4743u;
        private const int HelloKind = 1;
        private const int WelcomeKind = 2;
        private const int RefuseKind = 3;
        private const int HelloBytes = 14;
        private const int WelcomeBytes = 9;
        private const int RefuseBytes = 7;
        private const int FirstEvents = 64;
        private const int FirstInboxBytes = 16 * 1024;
        private const int InboxSoftCap = 4 * 1024 * 1024;
        private const int QueueFull = (int)StatusCode.NetworkSendQueueFull;
        private const int PacketOverflow = (int)StatusCode.NetworkPacketOverflow;

        private readonly int _maxPeers;
        private readonly uint _protocol;
        private readonly long _greetTicks;
        private readonly long _lingerTicks;
        private readonly byte[] _scratch = new byte[HelloBytes];

        // 방장: 번호마다의 연결, 그리고 아직 인사를 마치지 않은 연결
        private readonly NetworkConnection[] _peers = new NetworkConnection[NetLimits.MaxPeers];
        private readonly bool[] _isPeerOpen = new bool[NetLimits.MaxPeers];
        private readonly NetworkConnection[] _pending = new NetworkConnection[MaxPending];
        private readonly long[] _pendingUntil = new long[MaxPending];
        private readonly bool[] _isPendingUsed = new bool[MaxPending];
        private readonly bool[] _isPendingRefused = new bool[MaxPending];

        private NetworkDriver _driver;
        private NetworkPipeline _unreliable;
        private NetworkPipeline _reliable;
        private NetworkConnection _toHost;
        private NetChannelState _state = NetChannelState.Connecting;
        private TransportStats _stats;
        private bool _hasDriver;
        private bool _saidInPump;

        // 끌어올 것의 줄: Pump 가 채우고 Poll 이 비운다. 다 비면 처음부터 다시 쓴다.
        private Entry[] _entries = new Entry[FirstEvents];
        private byte[] _inbox = new byte[FirstInboxBytes];
        private int _entryCount;
        private int _entryRead;
        private int _inboxUsed;

        private TransportChannel(TransportSettings settings, bool isHost)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.MaxPeers < MinPeers || settings.MaxPeers > NetLimits.MaxPeers) throw new ArgumentOutOfRangeException(nameof(settings), "MaxPeers 는 2 이상 " + NetLimits.MaxPeers + " 이하다");
            if (settings.Port < 0 || settings.Port > ushort.MaxValue || (!isHost && settings.Port == 0)) throw new ArgumentOutOfRangeException(nameof(settings), "포트가 범위 밖이다");
            if (settings.ReliableWindow < MinWindow || settings.ReliableWindow > MaxWindow) throw new ArgumentOutOfRangeException(nameof(settings), "ReliableWindow 는 4 이상 256 이하다");
            IsHost = isHost;
            _maxPeers = settings.MaxPeers;
            _protocol = settings.Protocol;
            _greetTicks = settings.GreetTimeoutMs * Stopwatch.Frequency / 1000;
            _lingerTicks = RefuseLingerMs * Stopwatch.Frequency / 1000;
            Open(settings);
        }

        public NetChannelState State => _state;
        public int LocalId { get; private set; } = NoNumber;
        public int HostId { get; private set; } = NoNumber;
        public bool IsHost { get; }

        /// <summary>열리지 못하고 닫혔다면 그 까닭. 열린 뒤의 끊김은 PeerLeft 가 말한다.</summary>
        public NetOpenFailure OpenFailure { get; private set; }

        /// <summary>이 채널의 소켓이 묶인 포트 (방장이 0 을 줬으면 운영체제가 고른 값). 묶지 못했으면 0.</summary>
        public int Port { get; private set; }

        /// <summary>지금 이어진 상대의 수 (방장: 인사를 마친 손님. 손님: 열려 있으면 1).</summary>
        public int PeerCount
        {
            get
            {
                if (!IsHost) return _state == NetChannelState.Open ? 1 : 0;
                int count = 0;
                for (int i = 0; i < _isPeerOpen.Length; i++)
                {
                    if (_isPeerOpen[i]) count++;
                }

                return count;
            }
        }

        // 직접 UDP 의 입구 둘은 에디터와 Development 빌드에만 있다: 배포 빌드에는 이 채널을 만드는 길이 없다 (릴레이의 입구는 S8 이 따로 더한다).
        // 이 둘을 부르는 줄도 같은 조건 안에만 둔다 (LoopbackRoomServiceTests 가 본다).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 이 컴퓨터 안에서만 듣는 방을 연다 (127.0.0.1, 직접 UDP). 개발용이다: 밖에서는 닿지 않는다.
        /// 묶지 못하면 닫힌 채널이 나온다 (OpenFailure 가 LocalError).
        /// </summary>
        public static TransportChannel HostLoopback(TransportSettings settings)
        {
            return new TransportChannel(settings, true);
        }

        /// <summary>이 컴퓨터의 방 (127.0.0.1 의 그 포트) 에 들어간다. Open 이 될 때까지 Pump 를 부른다.</summary>
        public static TransportChannel JoinLoopback(TransportSettings settings)
        {
            return new TransportChannel(settings, false);
        }
#endif

        public int MaxPayload(NetDelivery delivery)
        {
            return PayloadSize;
        }

        /// <summary>지금까지의 통계 (전송이 센 값을 읽어 온다. 닫힌 뒤에는 닫을 때의 값이다).</summary>
        public TransportStats ReadStats()
        {
            if (_hasDriver) ReadDriverStats();
            return _stats;
        }

        public void Pump()
        {
            if (!_hasDriver) return;
            _saidInPump = false;
            _driver.ScheduleUpdate().Complete();
            if (IsHost) AcceptNew();
            NetworkEvent.Type type;
            while ((type = _driver.PopEvent(out NetworkConnection connection, out DataStreamReader reader, out NetworkPipeline pipe)) != NetworkEvent.Type.Empty)
            {
                if (IsHost) OnHostEvent(type, connection, ref reader, pipe);
                else OnGuestEvent(type, connection, ref reader, pipe);
            }

            if (IsHost) ExpirePending();

            // 인사는 주인의 Flush 를 기다리지 않는다
            if (_saidInPump) _driver.ScheduleFlushSend().Complete();
        }

        public NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload)
        {
            if (_state != NetChannelState.Open || !_hasDriver) return NetSendResult.NotConnected;
            if (toPeer < 0 || toPeer >= NetLimits.MaxPeers || toPeer == LocalId) return NetSendResult.NotConnected;
            NetworkConnection connection;
            if (IsHost)
            {
                if (!_isPeerOpen[toPeer]) return NetSendResult.NotConnected;
                connection = _peers[toPeer];
            }
            else
            {
                if (toPeer != HostId) return NetSendResult.NotAllowed;
                connection = _toHost;
            }

            if (payload.Length > PayloadSize) return NetSendResult.TooLarge;
            NetSendResult result = Write(connection, delivery == NetDelivery.Reliable ? _reliable : _unreliable, payload);
            if (result == NetSendResult.Sent)
            {
                _stats.MessagesSent++;
                _stats.PayloadSent += payload.Length;
            }
            else if (result == NetSendResult.Busy)
            {
                _stats.Busy++;
            }

            return result;
        }

        public bool Poll(byte[] buffer, out NetEvent netEvent)
        {
            netEvent = default;
            if (_entryRead == _entryCount) return false;
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            Entry entry = _entries[_entryRead];
            if (entry.Length > buffer.Length) throw new ArgumentException("버퍼가 채널의 최대 크기보다 작다", nameof(buffer));
            _entryRead++;
            if (entry.Length > 0) Buffer.BlockCopy(_inbox, entry.Offset, buffer, 0, entry.Length);
            netEvent = new NetEvent(entry.Kind, entry.Peer, entry.Length, entry.Delivery, entry.Reason);
            if (_entryRead == _entryCount)
            {
                _entryRead = 0;
                _entryCount = 0;
                _inboxUsed = 0;
            }

            return true;
        }

        public void Flush()
        {
            if (!_hasDriver) return;
            _driver.ScheduleFlushSend().Complete();
        }

        public void Disconnect(int peer)
        {
            if (!IsHost || _state != NetChannelState.Open || !_hasDriver) return;
            if (peer <= HostNumber || peer >= NetLimits.MaxPeers || !_isPeerOpen[peer]) return;

            // 끊는다는 말은 전송이 다음 갱신 (다음 Pump, 또는 Close) 에서 만들어 보낸다. Flush 는 줄 세운 것만 밀어내 그 말을 싣지 못하고,
            // 여기서 갱신을 돌리면 그때 닿은 사건이 주인의 Pump 밖에서 줄에 선다. 한 프레임의 차이라 기다린다.
            _driver.Disconnect(_peers[peer]);
            _isPeerOpen[peer] = false;

            // 이미 줄에 옮겨 둔 그 상대의 말은 버린다: 끊은 뒤에는 그 번호의 Data 가 나오지 않는다. 들어옴 같은 다른 사건은 차례 그대로 둔다.
            int kept = _entryRead;
            for (int i = _entryRead; i < _entryCount; i++)
            {
                Entry entry = _entries[i];
                if (entry.Kind == NetEventKind.Data && entry.Peer == peer) continue;
                _entries[kept++] = entry;
            }

            _entryCount = kept;

            // 전송은 내가 끊은 연결의 사건을 내게 주지 않는다. 나감을 스스로 줄에 넣는다: 번호를 받는 새 기기의 들어옴은 그 뒤에 선다.
            Push(NetEventKind.PeerLeft, peer, NetDelivery.Reliable, NetLeaveReason.Closed, default, 0);
        }

        public void Close()
        {
            _state = NetChannelState.Closed;
            _entryRead = 0;
            _entryCount = 0;
            _inboxUsed = 0;
            if (!_hasDriver) return;
            if (IsHost)
            {
                for (int i = 0; i < _peers.Length; i++)
                {
                    if (_isPeerOpen[i]) _driver.Disconnect(_peers[i]);
                    _isPeerOpen[i] = false;
                }

                for (int i = 0; i < MaxPending; i++)
                {
                    if (_isPendingUsed[i]) _driver.Disconnect(_pending[i]);
                    _isPendingUsed[i] = false;
                }
            }
            else if (_toHost.IsCreated)
            {
                _driver.Disconnect(_toHost);
            }

            // 끊는다는 말은 드라이버를 한 번 돌려야 나간다. 답은 기다리지 않는다.
            _driver.ScheduleUpdate().Complete();
            ReleaseDriver();
        }

        public void Dispose()
        {
            Close();
        }

        private void Open(TransportSettings settings)
        {
            var network = new NetworkSettings(Allocator.Temp);
            network.WithNetworkConfigParameters(
                connectTimeoutMS: settings.ConnectTimeoutMs,
                maxConnectAttempts: settings.MaxConnectAttempts,
                disconnectTimeoutMS: settings.DisconnectTimeoutMs,
                heartbeatTimeoutMS: settings.HeartbeatMs,
                receiveQueueCapacity: QueueCapacity,
                sendQueueCapacity: QueueCapacity,
                maxMessageSize: MessageSize);
            network.WithReliableStageParameters(windowSize: settings.ReliableWindow);
            TransportLinkSim sim = settings.Sim;
            if (sim.IsOn)
            {
                network.WithSimulatorStageParameters(
                    maxPacketCount: SimPackets,
                    maxPacketSize: MessageSize,
                    mode: ApplyMode.SentPacketsOnly,
                    packetDelayMs: sim.DelayMs,
                    packetJitterMs: sim.JitterMs,
                    packetDropPercentage: sim.DropPercent,
                    packetDuplicationPercentage: sim.DuplicatePercent,
                    randomSeed: sim.Seed);
            }

            _driver = NetworkDriver.Create(new UDPNetworkInterface(), network);
            _hasDriver = true;
            Register(this);

            // 두 파이프라인의 차례가 양쪽에서 같아야 한다 (번호가 묶음에 실린다). 흉내를 켠 기기와 끈 기기가 섞여도 번호가 같게 비신뢰 길에도 단계를 하나 둔다.
            _unreliable = sim.IsOn ? _driver.CreatePipeline(typeof(SimulatorPipelineStage)) : _driver.CreatePipeline(typeof(NullPipelineStage));
            _reliable = sim.IsOn
                ? _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage), typeof(SimulatorPipelineStage))
                : _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            int room = MessageSize - Math.Max(_driver.MaxHeaderSize(_reliable), _driver.MaxHeaderSize(_unreliable));
            if (room < PayloadSize)
            {
                Fail(NetOpenFailure.LocalError);
                return;
            }

            // 밖에 열지 않는다: 방장도 손님도 127.0.0.1 에만 묶는다 (묶지 않고 맺으면 전송이 0.0.0.0 에 묶는다)
            NetworkEndpoint local = NetworkEndpoint.LoopbackIpv4.WithPort(IsHost ? (ushort)settings.Port : (ushort)0);
            if (_driver.Bind(local) != 0 || (IsHost && _driver.Listen() != 0))
            {
                Fail(NetOpenFailure.LocalError);
                return;
            }

            Port = _driver.GetLocalEndpoint().Port;
            if (IsHost)
            {
                LocalId = HostNumber;
                HostId = HostNumber;
                _state = NetChannelState.Open;
                return;
            }

            _toHost = _driver.Connect(NetworkEndpoint.LoopbackIpv4.WithPort((ushort)settings.Port));
            if (!_toHost.IsCreated) Fail(NetOpenFailure.LocalError);
        }

        private void Fail(NetOpenFailure failure)
        {
            if (OpenFailure == NetOpenFailure.None) OpenFailure = failure;
            _state = NetChannelState.Closed;
            if (_hasDriver && !IsHost && _toHost.IsCreated) _driver.Disconnect(_toHost);
            if (failure == NetOpenFailure.LocalError) ReleaseDriver();
        }

        private void ReleaseDriver()
        {
            if (!_hasDriver) return;
            ReadDriverStats();
            _hasDriver = false;
            _driver.Dispose();
            Unregister(this);
        }

        private void ReadDriverStats()
        {
            DriverStatistics driver = _driver.GetStatistics();
            _stats.PacketsSent = (long)driver.TxTotalPackets;
            _stats.BytesSent = (long)driver.TxTotalBytes;
            _stats.PacketsReceived = (long)driver.RxTotalPackets;
            _stats.BytesReceived = (long)driver.RxTotalBytes;
        }

        private void AcceptNew()
        {
            NetworkConnection connection;
            while ((connection = _driver.Accept()).IsCreated)
            {
                int slot = Array.IndexOf(_isPendingUsed, false);
                if (slot < 0)
                {
                    // 인사를 기다리는 자리가 다 찼다: 받지 않는다 (그쪽은 Refused 로 안다)
                    _stats.Refused++;
                    _driver.Disconnect(connection);
                    continue;
                }

                _pending[slot] = connection;
                _isPendingUsed[slot] = true;
                _isPendingRefused[slot] = false;
                _pendingUntil[slot] = Stopwatch.GetTimestamp() + _greetTicks;
            }
        }

        private void ExpirePending()
        {
            long now = Stopwatch.GetTimestamp();
            for (int i = 0; i < MaxPending; i++)
            {
                if (!_isPendingUsed[i] || now < _pendingUntil[i]) continue;
                if (!_isPendingRefused[i]) _stats.GreetTimeouts++;
                _driver.Disconnect(_pending[i]);
                _isPendingUsed[i] = false;
            }
        }

        private void OnHostEvent(NetworkEvent.Type type, NetworkConnection connection, ref DataStreamReader reader, NetworkPipeline pipe)
        {
            int peer = PeerOf(connection);
            int slot = peer < 0 ? PendingOf(connection) : -1;
            if (peer < 0 && slot < 0)
            {
                _stats.Stray++;
                return;
            }

            if (type == NetworkEvent.Type.Disconnect)
            {
                if (slot >= 0)
                {
                    _isPendingUsed[slot] = false;
                    return;
                }

                // 번호를 비우면서 나감을 줄에 넣는다: 같은 Pump 에 그 번호를 받는 새 기기의 들어옴은 줄에서 그 뒤에 선다
                _isPeerOpen[peer] = false;
                Push(NetEventKind.PeerLeft, peer, NetDelivery.Reliable, LeaveReason(ref reader), default, 0);
                return;
            }

            if (type != NetworkEvent.Type.Data) return;
            if (peer >= 0)
            {
                PushData(peer, ref reader, pipe);
                return;
            }

            // 인사 전의 연결: 신뢰 길의 첫 메시지가 Hello 여야 한다. 비신뢰 길의 것은 버린다.
            if (_isPendingRefused[slot] || pipe != _reliable)
            {
                _stats.EarlyDropped++;
                return;
            }

            Greet(slot, ref reader);
        }

        private void Greet(int slot, ref DataStreamReader reader)
        {
            NetworkConnection connection = _pending[slot];
            NetOpenFailure failure = ReadHello(ref reader);
            int number = NoNumber;
            if (failure == NetOpenFailure.None)
            {
                for (int i = HostNumber + 1; i < _maxPeers && number < 0; i++)
                {
                    if (!_isPeerOpen[i]) number = i;
                }

                if (number < 0) failure = NetOpenFailure.RoomFull;
            }

            if (failure != NetOpenFailure.None)
            {
                // 까닭을 말해 주고 그쪽이 끊기를 잠깐 기다린다 (곧바로 끊으면 까닭이 닿는다는 보장이 없다)
                _stats.Refused++;
                var refuse = new NetWriter(_scratch);
                refuse.UInt(Magic);
                refuse.Byte(WireVersion);
                refuse.Byte(RefuseKind);
                refuse.Byte((int)failure);
                Say(connection, refuse.AsSpan());
                _isPendingRefused[slot] = true;
                _pendingUntil[slot] = Stopwatch.GetTimestamp() + _lingerTicks;
                return;
            }

            _isPendingUsed[slot] = false;
            _peers[number] = connection;
            _isPeerOpen[number] = true;
            var welcome = new NetWriter(_scratch);
            welcome.UInt(Magic);
            welcome.Byte(WireVersion);
            welcome.Byte(WelcomeKind);
            welcome.Byte(number);
            welcome.Byte(HostNumber);
            welcome.Byte(_maxPeers);
            Say(connection, welcome.AsSpan());
            Push(NetEventKind.PeerJoined, number, NetDelivery.Reliable, NetLeaveReason.Unknown, default, 0);
        }

        private NetOpenFailure ReadHello(ref DataStreamReader reader)
        {
            if (reader.Length != HelloBytes) return NetOpenFailure.Refused;
            reader.ReadBytes(new Span<byte>(_scratch, 0, HelloBytes));
            var r = new NetReader(_scratch, HelloBytes);
            if (r.UInt() != Magic) return NetOpenFailure.Refused;
            int version = r.Byte();
            int kind = r.Byte();
            uint protocol = r.UInt();
            int reliable = r.Byte() | (r.Byte() << 8);
            int unreliable = r.Byte() | (r.Byte() << 8);
            if (version != WireVersion || protocol != _protocol || reliable != PayloadSize || unreliable != PayloadSize) return NetOpenFailure.VersionMismatch;
            return kind == HelloKind && !r.IsBroken ? NetOpenFailure.None : NetOpenFailure.Refused;
        }

        private void OnGuestEvent(NetworkEvent.Type type, NetworkConnection connection, ref DataStreamReader reader, NetworkPipeline pipe)
        {
            if (connection != _toHost || _state == NetChannelState.Closed)
            {
                _stats.Stray++;
                return;
            }

            switch (type)
            {
                case NetworkEvent.Type.Connect:
                    var hello = new NetWriter(_scratch);
                    hello.UInt(Magic);
                    hello.Byte(WireVersion);
                    hello.Byte(HelloKind);
                    hello.UInt(_protocol);
                    hello.Byte(PayloadSize & 0xFF);
                    hello.Byte(PayloadSize >> 8);
                    hello.Byte(PayloadSize & 0xFF);
                    hello.Byte(PayloadSize >> 8);
                    Say(connection, hello.AsSpan());
                    break;
                case NetworkEvent.Type.Disconnect:
                    NetLeaveReason reason = LeaveReason(ref reader);
                    if (_state == NetChannelState.Open)
                    {
                        Push(NetEventKind.PeerLeft, HostId, NetDelivery.Reliable, reason, default, 0);
                        _state = NetChannelState.Closed;
                    }
                    else
                    {
                        // 맺지도 못했으면 답이 없는 것이고, 맺은 뒤 인사 중에 끊겼으면 받아 주지 않은 것이다
                        _toHost = default;
                        Fail(reason == NetLeaveReason.Closed ? NetOpenFailure.Refused : NetOpenFailure.Unreachable);
                    }

                    break;
                case NetworkEvent.Type.Data:
                    if (_state == NetChannelState.Open) PushData(HostId, ref reader, pipe);
                    else if (pipe == _reliable) OnAnswer(ref reader);
                    else _stats.EarlyDropped++;
                    break;
            }
        }

        // 손님: 방장의 첫 답 (Welcome 또는 Refuse)
        private void OnAnswer(ref DataStreamReader reader)
        {
            int length = reader.Length;
            if (length != WelcomeBytes && length != RefuseBytes)
            {
                Fail(NetOpenFailure.Refused);
                return;
            }

            reader.ReadBytes(new Span<byte>(_scratch, 0, length));
            var r = new NetReader(_scratch, length);
            uint magic = r.UInt();
            int version = r.Byte();
            int kind = r.Byte();
            if (magic != Magic)
            {
                Fail(NetOpenFailure.Refused);
                return;
            }

            if (version != WireVersion)
            {
                Fail(NetOpenFailure.VersionMismatch);
                return;
            }

            if (kind == RefuseKind && length == RefuseBytes)
            {
                int said = r.Byte();
                Fail(said == (int)NetOpenFailure.RoomFull || said == (int)NetOpenFailure.VersionMismatch ? (NetOpenFailure)said : NetOpenFailure.Refused);
                return;
            }

            int mine = r.Byte();
            int host = r.Byte();
            int maxPeers = r.Byte();
            if (kind != WelcomeKind || length != WelcomeBytes || r.IsBroken || host != HostNumber || mine <= HostNumber || mine >= maxPeers || maxPeers > NetLimits.MaxPeers)
            {
                Fail(NetOpenFailure.Refused);
                return;
            }

            LocalId = mine;
            HostId = host;
            _state = NetChannelState.Open;
            Push(NetEventKind.PeerJoined, host, NetDelivery.Reliable, NetLeaveReason.Unknown, default, 0);
        }

        private void PushData(int peer, ref DataStreamReader reader, NetworkPipeline pipe)
        {
            int length = reader.Length;
            if (length > PayloadSize)
            {
                // 우리 채널은 이만큼 보내지 않는다. 쓰는 쪽의 버퍼가 이 크기라 넘기지 않는다.
                _stats.Oversized++;
                return;
            }

            Push(NetEventKind.Data, peer, pipe == _reliable ? NetDelivery.Reliable : NetDelivery.Unreliable, NetLeaveReason.Unknown, reader, length);
        }

        private void Push(NetEventKind kind, int peer, NetDelivery delivery, NetLeaveReason reason, DataStreamReader reader, int length)
        {
            // 주인이 Pump 만 부르고 끌어오지 않으면 줄이 자란다. 한도를 넘으면 겹쳐 보내는 것 (비신뢰) 부터 버린다.
            if (kind == NetEventKind.Data && delivery == NetDelivery.Unreliable && _inboxUsed + length > InboxSoftCap)
            {
                _stats.EarlyDropped++;
                return;
            }

            if (_entryCount == _entries.Length) Array.Resize(ref _entries, _entries.Length * 2);
            if (_inboxUsed + length > _inbox.Length) Array.Resize(ref _inbox, Math.Max(_inbox.Length * 2, _inboxUsed + length));
            if (length > 0) reader.ReadBytes(new Span<byte>(_inbox, _inboxUsed, length));
            _entries[_entryCount++] = new Entry
            {
                Kind = kind,
                Peer = (byte)peer,
                Delivery = delivery,
                Reason = reason,
                Offset = _inboxUsed,
                Length = length,
            };
            _inboxUsed += length;
        }

        // 인사 (Hello, Welcome, Refuse) 를 신뢰 길로 보낸다
        private void Say(NetworkConnection connection, ReadOnlySpan<byte> message)
        {
            Write(connection, _reliable, message);
            _saidInPump = true;
        }

        private NetSendResult Write(NetworkConnection connection, NetworkPipeline pipe, ReadOnlySpan<byte> payload)
        {
            int code = _driver.BeginSend(pipe, connection, out DataStreamWriter writer, payload.Length);
            if (code != 0) return SendResult(code);
            if (payload.Length > 0) writer.WriteBytes(MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(payload), payload.Length));
            code = _driver.EndSend(writer);
            return code < 0 ? SendResult(code) : NetSendResult.Sent;
        }

        private static NetSendResult SendResult(int code)
        {
            if (code == QueueFull) return NetSendResult.Busy;
            return code == PacketOverflow ? NetSendResult.TooLarge : NetSendResult.NotConnected;
        }

        private static NetLeaveReason LeaveReason(ref DataStreamReader reader)
        {
            if (reader.Length < 1) return NetLeaveReason.Unknown;
            switch ((DisconnectReason)reader.ReadByte())
            {
                case DisconnectReason.ClosedByRemote:
                    return NetLeaveReason.Closed;
                case DisconnectReason.Timeout:
                    return NetLeaveReason.TimedOut;
                case DisconnectReason.Default:
                    return NetLeaveReason.Unknown;
                default:
                    return NetLeaveReason.Failed;
            }
        }

        private int PeerOf(NetworkConnection connection)
        {
            for (int i = HostNumber + 1; i < _maxPeers; i++)
            {
                if (_isPeerOpen[i] && _peers[i] == connection) return i;
            }

            return -1;
        }

        private int PendingOf(NetworkConnection connection)
        {
            for (int i = 0; i < MaxPending; i++)
            {
                if (_isPendingUsed[i] && _pending[i] == connection) return i;
            }

            return -1;
        }

        private struct Entry
        {
            public NetEventKind Kind { get; set; }
            public byte Peer { get; set; }
            public NetDelivery Delivery { get; set; }
            public NetLeaveReason Reason { get; set; }
            public int Offset { get; set; }
            public int Length { get; set; }
        }
    }
}
