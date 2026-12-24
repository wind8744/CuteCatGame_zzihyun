using System.Linq;
using System.Net;
using System.Net.Sockets;
using NUnit.Framework;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 첫 인사가 어긋나는 길: 규약이 다른 손님, 방이 참, 답 없는 주소, 그리고 우리 채널이 아닌 것이 보낸 바이트 (망가진 인사, 인사 없는 연결, 날 UDP).
    /// 어느 것도 방장을 세우거나 번호를 차지하지 못한다.
    /// </summary>
    public sealed class TransportGreetingTests
    {
        private const int HelloBytes = 14;

        private TransportRoom _room;
        private RawPeer _raw;

        [TearDown]
        public void TearDown()
        {
            _raw?.Dispose();
            _raw = null;
            _room?.Dispose();
            _room = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        [Test]
        public void Guest_WithAnotherProtocol_IsRefusedWithVersionMismatch()
        {
            _room = new TransportRoom();
            TransportChannel stranger = _room.Join(s => s.Protocol = TransportRoom.Protocol + 1);

            Assert.AreEqual(NetChannelState.Closed, stranger.State);
            Assert.AreEqual(NetOpenFailure.VersionMismatch, stranger.OpenFailure);
            Assert.AreEqual(-1, stranger.LocalId);
            _room.RunFor(50);
            Assert.AreEqual(0, _room.SeenBy(_room.Host).Count, "방장은 들어옴을 내지 않는다");
            Assert.AreEqual(0, _room.SeenBy(stranger).Count);
            Assert.AreEqual(0, _room.Host.PeerCount);
            Assert.AreEqual(1, _room.Host.ReadStats().Refused);

            // 거절이 번호를 쓰지 않았다
            Assert.AreEqual(1, _room.Join().LocalId);
        }

        [Test]
        public void Guest_WhenTheRoomIsFull_IsRefusedWithRoomFull()
        {
            _room = new TransportRoom(s => s.MaxPeers = 3);
            Assert.AreEqual(1, _room.Join().LocalId);
            TransportChannel second = _room.Join();
            Assert.AreEqual(2, second.LocalId);

            TransportChannel third = _room.Join();
            Assert.AreEqual(NetChannelState.Closed, third.State);
            Assert.AreEqual(NetOpenFailure.RoomFull, third.OpenFailure);

            // 자리가 나면 들어간다
            second.Close();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 나감을 안다");
            Assert.AreEqual(2, _room.Join().LocalId);
        }

        [Test]
        public void Guest_WithNobodyListening_FailsAsUnreachable()
        {
            _room = new TransportRoom(s =>
            {
                s.ConnectTimeoutMs = 50;
                s.MaxConnectAttempts = 4;
            });
            int port = _room.Host.Port;
            _room.Host.Close();

            TransportChannel guest = TransportChannel.JoinLoopback(_room.Settings(port));
            _room.All.Add(guest);
            _room.Seen.Add(new System.Collections.Generic.List<TransportRoom.Heard>());
            _room.Run(() => guest.State == NetChannelState.Closed, "손님이 포기한다");
            Assert.AreEqual(NetOpenFailure.Unreachable, guest.OpenFailure);
            Assert.AreEqual(0, _room.SeenBy(guest).Count);
        }

        [Test]
        public void RawPeer_SayingGarbageFirst_IsRefusedAndDropped([Values(1, HelloBytes, 200)] int length)
        {
            _room = new TransportRoom();
            _raw = new RawPeer(_room.Host.Port);
            Wait(() => _raw.IsConnected, "맨 손님이 맺는다");

            Assert.GreaterOrEqual(_raw.Send(true, TransportRoom.Bytes(length, 9)), 0);
            Wait(() => _raw.IsDisconnected, "방장이 끊는다");
            Assert.IsNotNull(_raw.LastData, "끊기 전에 거절의 까닭을 들었다");
            Assert.AreEqual(0, _room.SeenBy(_room.Host).Count);
            Assert.AreEqual(1, _room.Host.ReadStats().Refused);
            Assert.AreEqual(1, _room.Join().LocalId, "방은 그대로 손님을 받는다");
        }

        [Test]
        public void RawPeer_WithTheWrongWireVersion_IsRefused()
        {
            _room = new TransportRoom();
            _raw = new RawPeer(_room.Host.Port);
            Wait(() => _raw.IsConnected, "맨 손님이 맺는다");

            _raw.Send(true, Hello(TransportChannel.WireVersion + 1, TransportRoom.Protocol));
            Wait(() => _raw.LastData != null, "거절을 듣는다");
            Assert.AreEqual((int)NetOpenFailure.VersionMismatch, _raw.LastData[_raw.LastData.Length - 1]);
            Assert.AreEqual(0, _room.Host.PeerCount);
        }

        [Test]
        public void RawPeer_NeverGreeting_IsDroppedAfterTheDeadline()
        {
            _room = new TransportRoom(s => s.GreetTimeoutMs = 300);
            _raw = new RawPeer(_room.Host.Port);
            Wait(() => _raw.IsConnected, "맨 손님이 맺는다");

            // 인사 전에 비신뢰 길로 보낸 것은 버려진다
            _raw.Send(false, TransportRoom.Bytes(50, 1));
            Wait(() => _raw.IsDisconnected, "방장이 끊는다");
            TransportStats stats = _room.Host.ReadStats();
            Assert.AreEqual(1, stats.GreetTimeouts);
            Assert.AreEqual(1, stats.EarlyDropped);
            Assert.AreEqual(0, _room.SeenBy(_room.Host).Count);
        }

        [Test]
        public void RawPeer_AfterAValidHello_OversizedMessageIsNotDelivered()
        {
            _room = new TransportRoom();
            _raw = new RawPeer(_room.Host.Port);
            Wait(() => _raw.IsConnected, "맨 손님이 맺는다");
            _raw.Send(true, Hello(TransportChannel.WireVersion, TransportRoom.Protocol));
            Wait(() => _room.Host.PeerCount == 1, "인사가 받아들여진다");
            Assert.AreEqual(NetEventKind.PeerJoined, _room.SeenBy(_room.Host).Single().Kind);

            // 우리 채널은 보내지 않는 크기다 (전송의 한 묶음에는 든다). 쓰는 쪽의 버퍼를 넘으니 넘기지 않고 센다.
            Assert.GreaterOrEqual(_raw.Send(false, TransportRoom.Bytes(TransportChannel.PayloadSize + 40, 2)), 0);
            _raw.Send(false, TransportRoom.Bytes(10, 3));
            Wait(() => _room.SeenBy(_room.Host).Count == 2, "작은 것은 닿는다");
            Assert.AreEqual(10, _room.SeenBy(_room.Host)[1].Bytes.Length);
            Assert.AreEqual(1, _room.Host.ReadStats().Oversized);
        }

        [Test]
        public void RawDatagrams_ToTheHostPort_AreIgnored()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                var target = new IPEndPoint(IPAddress.Loopback, _room.Host.Port);
                for (int i = 0; i < 64; i++)
                {
                    byte[] junk = TransportRoom.Bytes(1 + ((i * 53) % 1400), i);
                    socket.Send(junk, junk.Length, target);
                }
            }

            _room.RunFor(100);
            _room.SeenBy(_room.Host).Clear();
            guest.Send(0, NetDelivery.Reliable, new byte[] { 5 });
            _room.Run(() => _room.SeenBy(_room.Host).Count == 1, "쓰레기 뒤에도 손님의 말이 닿는다");
            Assert.AreEqual(1, _room.Host.PeerCount);
            Assert.AreEqual(NetChannelState.Open, guest.State);
        }

        private void Wait(System.Func<bool> until, string what)
        {
            _room.Run(
                () =>
                {
                    _raw.Pump();
                    return until();
                },
                what);
        }

        // 채널의 첫 인사와 같은 모양 (리틀 엔디언): 표식, 판, 종류, 앱의 규약, 두 길의 최대 크기
        private static byte[] Hello(int version, uint protocol)
        {
            var bytes = new byte[HelloBytes];
            var w = new NetWriter(bytes);
            w.UInt(0x434E4743u);
            w.Byte(version);
            w.Byte(1);
            w.UInt(protocol);
            w.Byte(TransportChannel.PayloadSize & 0xFF);
            w.Byte(TransportChannel.PayloadSize >> 8);
            w.Byte(TransportChannel.PayloadSize & 0xFF);
            w.Byte(TransportChannel.PayloadSize >> 8);
            return bytes;
        }
    }
}
