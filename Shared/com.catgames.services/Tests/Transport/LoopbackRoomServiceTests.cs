using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 개발용 루프백 방 (LoopbackRoomService) 이 방 서비스의 계약을 진짜 전송으로 지키는가: 코드가 포트다, 들어가면 채널이 이어진다,
    /// 실패가 까닭으로 갈린다. 그리고 이 방은 에디터와 Development 빌드에만 있다: 직접 UDP 를 여는 줄이 모두 그 조건 안에 있다.
    /// </summary>
    public sealed class LoopbackRoomServiceTests
    {
        private const uint Protocol = 0xCA7u;
        private const int WaitMs = 5000;
        private const string DevOnly = "#if UNITY_EDITOR || DEVELOPMENT_BUILD";

        private readonly Stopwatch _watch = Stopwatch.StartNew();
        private LoopbackRoomService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new LoopbackRoomService { ConnectTimeoutMs = 100, MaxConnectAttempts = 5 };
        }

        [TearDown]
        public void TearDown()
        {
            TransportChannel.CloseAll();
            Assert.AreEqual(0, TransportChannel.LiveCount);
        }

        [Test]
        public void Create_OpensAtOnce_AndTheCodeIsThePort()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));

            Assert.IsTrue(_service.IsAvailable, "에디터에는 있다");
            Assert.AreEqual(RoomEntryState.Open, host.State);
            Assert.IsTrue(host.IsHost);
            Assert.IsTrue(_service.CodeShape.Fits(host.Code), "코드 " + host.Code);
            Assert.AreEqual(((TransportChannel)host.Channel).Port, _service.PortOf(host.Code));
            Assert.AreEqual(LoopbackRoomService.CodeLength, host.Code.Length);
        }

        [Test]
        public void Create_WithAHostPort_ListensThere_AndTheCodeSaysSo()
        {
            // 따로 뜬 프로세스가 미리 정한 코드로 만난다: 방금 비운 포트를 정해 준다
            IRoomEntry probe = _service.Create(new RoomRequest(2, Protocol));
            int port = _service.PortOf(probe.Code);
            probe.Close();

            _service.HostPort = port;
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Open, host.State, "까닭 " + host.Failure);
            Assert.AreEqual(LoopbackRoomService.CodeOf(port), host.Code);
            Assert.AreEqual(port, ((TransportChannel)host.Channel).Port);
            IRoomEntry guest = _service.Join(host.Code, new RoomRequest(2, Protocol));
            Run(host, guest, () => guest.State != RoomEntryState.Entering, "정한 포트로 들어간다");
            Assert.AreEqual(RoomEntryState.Open, guest.State, "까닭 " + guest.Failure);
        }

        [Test]
        public void Create_OnAPortSomeoneHolds_FailsWithNoConnection()
        {
            IRoomEntry first = _service.Create(new RoomRequest(2, Protocol));
            _service.HostPort = _service.PortOf(first.Code);

            // 전송이 스스로 오류를 적는다 (주소가 쓰이는 중). 우리가 보는 것은 그것이 까닭이 되어 돌아오는가다
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new Regex("Failed to bind UDP socket"));
            IRoomEntry second = _service.Create(new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Closed, second.State);
            Assert.AreEqual(RoomFailure.NoConnection, second.Failure);
            Assert.IsNull(second.Channel);
            Assert.AreEqual(RoomEntryState.Open, first.State, "먼저 연 방은 그대로다");
        }

        [Test]
        public void Join_WithTheCode_OpensAChannelThatCarriesData()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));
            IRoomEntry guest = _service.Join(" " + host.Code + " ", new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Entering, guest.State);
            Assert.IsNull(guest.Channel, "열리기 전에는 채널을 내놓지 않는다");
            Run(host, guest, () => guest.State != RoomEntryState.Entering, "손님이 들어간다");

            Assert.AreEqual(RoomEntryState.Open, guest.State, "까닭 " + guest.Failure);
            Assert.AreEqual(host.Code, guest.Code);
            Assert.AreEqual(1, guest.Channel.LocalId);
            Assert.AreEqual(NetSendResult.Sent, guest.Channel.Send(0, NetDelivery.Reliable, new byte[] { 42 }));
            guest.Channel.Flush();
            var buffer = new byte[TransportChannel.PayloadSize];
            bool heard = false;
            long deadline = _watch.ElapsedMilliseconds + WaitMs;
            while (!heard && _watch.ElapsedMilliseconds < deadline)
            {
                // 열린 뒤의 채널은 주인이 돌린다: Update 는 채널을 건드리지 않는다
                host.Update(Now());
                guest.Update(Now());
                host.Channel.Pump();
                while (host.Channel.Poll(buffer, out NetEvent e))
                {
                    if (e.Kind == NetEventKind.Data && e.Peer == 1 && buffer[0] == 42) heard = true;
                }

                host.Channel.Flush();
                guest.Channel.Pump();
                guest.Channel.Flush();
                Thread.Sleep(1);
            }

            Assert.IsTrue(heard, "손님이 보낸 것이 방장에게 닿는다");
        }

        [Test]
        public void Join_WithACodeOfTheWrongShape_FailsAtOnce_WithoutOpeningASocket(
            [Values(null, "", "1234", "123456", "12a45", "99999", "00000", "-1234")] string code)
        {
            int opened = TransportChannel.OpenedCount;

            IRoomEntry guest = _service.Join(code, new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Closed, guest.State);
            Assert.AreEqual(RoomFailure.BadCode, guest.Failure);
            Assert.AreEqual(opened, TransportChannel.OpenedCount, "전송을 열지 않는다");
        }

        [Test]
        public void Join_WhereNoRoomListens_FailsWithBadCode()
        {
            // 방금 닫은 방의 포트: 아무도 듣지 않는다
            IRoomEntry gone = _service.Create(new RoomRequest(2, Protocol));
            string code = gone.Code;
            gone.Close();

            IRoomEntry guest = _service.Join(code, new RoomRequest(2, Protocol));
            Run(null, guest, () => guest.State != RoomEntryState.Entering, "답 없는 포트를 그만 두드린다");

            Assert.AreEqual(RoomEntryState.Closed, guest.State);
            Assert.AreEqual(RoomFailure.BadCode, guest.Failure);
            Assert.AreEqual((int)NetOpenFailure.Unreachable, guest.Detail);
        }

        [Test]
        public void Join_WhenTheRoomIsFull_FailsWithRoomFull()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));
            IRoomEntry first = _service.Join(host.Code, new RoomRequest(2, Protocol));
            Run(host, first, () => first.State == RoomEntryState.Open, "첫 손님이 들어간다");

            IRoomEntry second = _service.Join(host.Code, new RoomRequest(2, Protocol));
            Run(host, second, () => second.State != RoomEntryState.Entering, "둘째 손님이 답을 듣는다", first);

            Assert.AreEqual(RoomFailure.RoomFull, second.Failure);
        }

        [Test]
        public void Join_WithAnotherProtocol_FailsWithVersionMismatch()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));

            IRoomEntry guest = _service.Join(host.Code, new RoomRequest(2, Protocol + 1u));
            Run(host, guest, () => guest.State != RoomEntryState.Entering, "손님이 답을 듣는다");

            Assert.AreEqual(RoomFailure.VersionMismatch, guest.Failure);
        }

        [Test]
        public void Close_WhileEntering_Cancels_AndClosesTheSocket()
        {
            IRoomEntry gone = _service.Create(new RoomRequest(2, Protocol));
            string code = gone.Code;
            gone.Close();
            IRoomEntry guest = _service.Join(code, new RoomRequest(2, Protocol));
            guest.Update(Now());
            Assert.AreEqual(1, TransportChannel.LiveCount);

            guest.Close();
            guest.Update(Now() + 100.0);

            Assert.AreEqual(RoomEntryState.Closed, guest.State);
            Assert.AreEqual(RoomFailure.Canceled, guest.Failure);
            Assert.AreEqual(0, TransportChannel.LiveCount);
        }

        [Test]
        public void Join_PastItsDeadline_TimesOut()
        {
            IRoomEntry gone = _service.Create(new RoomRequest(2, Protocol));
            string code = gone.Code;
            gone.Close();
            _service.ConnectTimeoutMs = 1000;
            _service.MaxConnectAttempts = 30;

            IRoomEntry guest = _service.Join(code, new RoomRequest(2, Protocol, 0.2));
            Run(null, guest, () => guest.State != RoomEntryState.Entering, "기한이 지난다");

            Assert.AreEqual(RoomFailure.TimedOut, guest.Failure);
            Assert.AreEqual(0, TransportChannel.LiveCount);
        }

        [Test]
        public void HostClosing_IsLostForTheGuest_AndNoFailureForTheHost()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));
            IRoomEntry guest = _service.Join(host.Code, new RoomRequest(2, Protocol));
            Run(host, guest, () => guest.State == RoomEntryState.Open, "손님이 들어간다");
            INetChannel channel = guest.Channel;
            var buffer = new byte[TransportChannel.PayloadSize];

            host.Close();
            long deadline = _watch.ElapsedMilliseconds + WaitMs;
            while (guest.State == RoomEntryState.Open && _watch.ElapsedMilliseconds < deadline)
            {
                channel.Pump();
                while (channel.Poll(buffer, out _))
                {
                }

                channel.Flush();
                guest.Update(Now());
                Thread.Sleep(1);
            }

            Assert.AreEqual(RoomFailure.None, host.Failure);
            Assert.AreEqual(RoomEntryState.Closed, host.State);
            Assert.AreEqual(RoomEntryState.Closed, guest.State);
            Assert.AreEqual(RoomFailure.Lost, guest.Failure);
        }

        [Test]
        public void EveryWayIntoDirectUdp_IsCompiledOnlyInEditorAndDevelopmentBuilds()
        {
            // 배포 빌드에는 직접 UDP 로 가는 길이 없다: 채널을 만드는 줄, 그 입구를 부르는 줄, "쓸 수 있다" 고 답하는 줄이 모두 조건 안에 있다
            string folder = SourceFolder();
            var guarded = new Regex(@"\bHostLoopback\(|\bJoinLoopback\(|new TransportChannel\(|new LoopbackRoomEntry\(|IsAvailable => true");
            int found = 0;
            foreach (string path in Directory.GetFiles(folder, "*.cs"))
            {
                int depth = 0;
                bool isInside = false;
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("#if", StringComparison.Ordinal))
                    {
                        if (depth == 0 && line == DevOnly) isInside = true;
                        depth++;
                    }
                    else if (line.StartsWith("#else", StringComparison.Ordinal) || line.StartsWith("#elif", StringComparison.Ordinal))
                    {
                        if (depth == 1) isInside = false;
                    }
                    else if (line.StartsWith("#endif", StringComparison.Ordinal))
                    {
                        depth--;
                        if (depth == 0) isInside = false;
                    }
                    else if (!line.StartsWith("//", StringComparison.Ordinal) && guarded.IsMatch(line))
                    {
                        found++;
                        Assert.IsTrue(isInside, Path.GetFileName(path) + ":" + (i + 1) + " 이 개발 빌드의 조건 밖에 있다: " + line);
                    }
                }
            }

            Assert.GreaterOrEqual(found, 6, "지킬 줄을 찾지 못했다 (입구 둘의 선언과 생성, 방의 입장, 쓸 수 있음)");
        }

        private static string SourceFolder([CallerFilePath] string here = "")
        {
            // 이 파일은 <패키지>/Tests/Transport 에 있다
            string folder = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Runtime", "Net", "Transport"));
            Assert.IsTrue(Directory.Exists(folder), "전송의 소스 폴더가 없다: " + folder);
            return folder;
        }

        private double Now()
        {
            return _watch.Elapsed.TotalSeconds;
        }

        // 입장들을 조건이 설 때까지 돌린다. 열린 것 (방장, 이미 들어온 손님) 의 채널은 주인인 시험이 돌린다.
        private void Run(IRoomEntry host, IRoomEntry entering, Func<bool> until, string what, IRoomEntry other = null)
        {
            long deadline = _watch.ElapsedMilliseconds + WaitMs;
            while (!until())
            {
                if (_watch.ElapsedMilliseconds > deadline) throw new TimeoutException("기다리던 일이 일어나지 않았다: " + what);
                Drive(host);
                Drive(other);
                entering.Update(Now());
                Thread.Sleep(1);
            }
        }

        private void Drive(IRoomEntry entry)
        {
            if (entry == null) return;
            entry.Update(Now());
            INetChannel channel = entry.Channel;
            if (channel == null) return;
            channel.Pump();
            channel.Flush();
        }
    }
}
