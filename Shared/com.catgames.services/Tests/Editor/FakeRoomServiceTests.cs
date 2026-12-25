using NUnit.Framework;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>
    /// 방 서비스의 계약 (Documentation~/room-service.md) 을 가짜 서비스로 본다: 코드로 만들고 들어가 채널을 얻는다, 답은 뒤에 온다,
    /// 실패는 까닭으로 갈린다 (틀린 코드, 찬 방, 연결 없음, 시간 넘음, 서비스의 거절, 취소, 다른 규약), 자리를 비운 사이 방이 죽으면 돌아와서 안다.
    /// </summary>
    public sealed class FakeRoomServiceTests
    {
        private const uint Protocol = 7u;

        private FakeRoomService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new FakeRoomService(11u);
        }

        [Test]
        public void Create_OnAnswer_OpensWithACodeAndAHostChannel()
        {
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Entering, host.State);
            Assert.IsNull(host.Code);
            Assert.IsNull(host.Channel, "열리기 전에는 채널을 내놓지 않는다");
            host.Update(0.0);

            Assert.AreEqual(RoomEntryState.Open, host.State);
            Assert.AreEqual(RoomFailure.None, host.Failure);
            Assert.IsTrue(host.IsHost);
            Assert.IsTrue(_service.CodeShape.Fits(host.Code), "코드 " + host.Code);
            Assert.AreEqual(NetChannelState.Open, host.Channel.State);
            Assert.IsTrue(host.Channel.IsHost);
        }

        [Test]
        public void Join_WithTheCode_ConnectsTheTwoChannels()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));

            // 사람이 옮겨 적은 코드: 소문자와 앞뒤 빈칸
            IRoomEntry guest = _service.Join(" " + host.Code.ToLowerInvariant() + " ", new RoomRequest(2, Protocol));
            guest.Update(0.0);

            Assert.AreEqual(RoomEntryState.Open, guest.State);
            Assert.IsFalse(guest.IsHost);
            Assert.AreEqual(host.Code, guest.Code, "코드는 서비스의 바른 모양으로 나온다");
            Assert.AreEqual(1, guest.Channel.LocalId);
            Assert.AreEqual(NetSendResult.Sent, guest.Channel.Send(0, NetDelivery.Reliable, new byte[] { 42 }));
            guest.Channel.Flush();
            _service.AdvanceTo(1.0);
            host.Channel.Pump();
            var buffer = new byte[64];
            bool heard = false;
            while (host.Channel.Poll(buffer, out NetEvent e))
            {
                if (e.Kind == NetEventKind.Data && e.Peer == 1 && buffer[0] == 42) heard = true;
            }

            Assert.IsTrue(heard, "손님이 보낸 것이 방장에게 닿는다");
        }

        [Test]
        public void Update_AfterOpen_LeavesTheChannelToItsOwner()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));
            FakeNet net = _service.NetOf(host.Code);
            int pumps = net.Pumps(0);

            // 열린 채널을 끌어오는 것은 주인 하나다 (INetChannel 의 약속): 입장이 끌어오면 주인이 받을 것이 사라진다
            for (int i = 0; i < 10; i++)
            {
                host.Update(i);
            }

            Assert.AreEqual(pumps, net.Pumps(0));
            Assert.AreEqual(RoomEntryState.Open, host.State);
        }

        [Test]
        public void SlowService_KeepsEntering_UntilItsAnswerArrives()
        {
            _service.CreateSeconds = 3.0;
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol, 10.0));

            for (int i = 0; i < 29; i++)
            {
                _service.AdvanceTo(i * 0.1);
                host.Update(i * 0.1);
                Assert.AreEqual(RoomEntryState.Entering, host.State, "t=" + (i * 0.1));
            }

            _service.AdvanceTo(3.0);
            host.Update(3.0);

            Assert.AreEqual(RoomEntryState.Open, host.State);
        }

        [Test]
        public void SilentService_TimesOut_OnTheCallersClock()
        {
            _service.IsSilent = true;
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol, 5.0));

            // 기기의 시계는 서비스의 시계와 다른 데서 센다
            host.Update(100.0);
            host.Update(104.9);
            Assert.AreEqual(RoomEntryState.Entering, host.State);
            host.Update(105.0);

            Assert.AreEqual(RoomEntryState.Closed, host.State);
            Assert.AreEqual(RoomFailure.TimedOut, host.Failure);
            Assert.AreEqual(0, _service.Created, "답하지 않은 청은 방을 남기지 않는다");
        }

        [Test]
        public void Offline_FailsWithNoConnection()
        {
            _service.IsOnline = false;

            Assert.AreEqual(RoomFailure.NoConnection, Settle(_service.Create(new RoomRequest(2, Protocol))).Failure);
            Assert.AreEqual(RoomFailure.NoConnection, Settle(_service.Join("ABCDEF", new RoomRequest(2, Protocol))).Failure);
        }

        [Test]
        public void ServiceRefusal_FailsThatOneRequestOnly()
        {
            _service.NextFailure = RoomFailure.Refused;

            IRoomEntry first = Settle(_service.Create(new RoomRequest(2, Protocol)));
            IRoomEntry second = Settle(_service.Create(new RoomRequest(2, Protocol)));

            Assert.AreEqual(RoomFailure.Refused, first.Failure);
            Assert.AreEqual(RoomEntryState.Closed, first.State);
            Assert.AreEqual(RoomEntryState.Open, second.State);
        }

        [Test]
        public void UnavailableService_RefusesAtOnce()
        {
            _service.IsAvailable = false;

            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Closed, host.State, "Update 를 기다리지 않는다");
            Assert.AreEqual(RoomFailure.Refused, host.Failure);
            Assert.AreEqual(RoomFailure.Refused, _service.Join("ABCDEF", new RoomRequest(2, Protocol)).Failure);
        }

        [Test]
        public void Join_WithACodeOfTheWrongShape_FailsAtOnceWithBadCode([Values(null, "", "ABC", "ABCDEFG", "ABC-EF", "가나다라마바")] string code)
        {
            IRoomEntry guest = _service.Join(code, new RoomRequest(2, Protocol));

            Assert.AreEqual(RoomEntryState.Closed, guest.State);
            Assert.AreEqual(RoomFailure.BadCode, guest.Failure);
        }

        [Test]
        public void Join_WithACodeNoRoomHas_FailsWithBadCode()
        {
            Open(_service.Create(new RoomRequest(2, Protocol)));

            IRoomEntry guest = Settle(_service.Join("ZZZZZZ", new RoomRequest(2, Protocol)));

            Assert.AreEqual(RoomFailure.BadCode, guest.Failure);
        }

        [Test]
        public void Join_WhenTheRoomIsFull_FailsWithRoomFull_AndASeatFreesWhenSomeoneLeaves()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));
            IRoomEntry first = Settle(_service.Join(host.Code, new RoomRequest(2, Protocol)));

            IRoomEntry second = Settle(_service.Join(host.Code, new RoomRequest(2, Protocol)));

            Assert.AreEqual(RoomEntryState.Open, first.State);
            Assert.AreEqual(RoomFailure.RoomFull, second.Failure);
            first.Close();
            Assert.AreEqual(RoomEntryState.Open, Settle(_service.Join(host.Code, new RoomRequest(2, Protocol))).State, "나간 자리에 들어간다");
        }

        [Test]
        public void Join_WithAnotherProtocol_FailsWithVersionMismatch()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));

            IRoomEntry guest = Settle(_service.Join(host.Code, new RoomRequest(2, Protocol + 1u)));

            Assert.AreEqual(RoomFailure.VersionMismatch, guest.Failure);
        }

        [Test]
        public void Close_WhileEntering_CancelsAndLeavesNoRoomBehind()
        {
            _service.CreateSeconds = 2.0;
            IRoomEntry host = _service.Create(new RoomRequest(2, Protocol));
            host.Update(0.0);

            host.Close();
            _service.AdvanceTo(5.0);
            host.Update(5.0);

            Assert.AreEqual(RoomEntryState.Closed, host.State);
            Assert.AreEqual(RoomFailure.Canceled, host.Failure);
            Assert.IsNull(host.Channel);
            Assert.AreEqual(0, _service.Alive, "취소한 뒤에 방이 만들어지지 않는다");
        }

        [Test]
        public void Close_WhenOpen_IsNotAFailure_AndTheHostsCloseEndsTheRoom()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));
            IRoomEntry guest = Settle(_service.Join(host.Code, new RoomRequest(2, Protocol)));
            INetChannel guestChannel = guest.Channel;

            host.Close();
            host.Close();
            guest.Update(1.0);

            Assert.AreEqual(RoomEntryState.Closed, host.State);
            Assert.AreEqual(RoomFailure.None, host.Failure, "스스로 닫은 것은 실패가 아니다");
            Assert.AreEqual(RoomFailure.Lost, guest.Failure, "방장이 닫으면 손님은 방을 잃는다");
            Assert.AreEqual(NetChannelState.Closed, guestChannel.State);
            Assert.IsNull(guest.Channel);
            Assert.AreEqual(RoomFailure.BadCode, Settle(_service.Join(host.Code, new RoomRequest(2, Protocol))).Failure, "닫힌 방의 코드는 없는 코드다");
        }

        [Test]
        public void KillRoom_WhileEveryoneIsAway_IsLearnedOnTheFirstUpdateBack()
        {
            IRoomEntry host = Open(_service.Create(new RoomRequest(2, Protocol)));
            IRoomEntry guest = Settle(_service.Join(host.Code, new RoomRequest(2, Protocol)));
            string code = host.Code;
            INetChannel hostChannel = host.Channel;
            INetChannel guestChannel = guest.Channel;

            // 방장이 코드를 보내러 다른 앱에 간 사이 (아무도 Update 를 부르지 않는다) 서비스가 방을 닫는다
            _service.AdvanceTo(60.0);
            Assert.IsTrue(_service.KillRoom(code));
            Assert.AreEqual(RoomEntryState.Open, host.State, "돌아와 Update 를 부르기 전에는 모른다");
            host.Update(61.0);
            guest.Update(61.0);

            Assert.AreEqual(RoomEntryState.Closed, host.State);
            Assert.AreEqual(RoomFailure.Lost, host.Failure);
            Assert.AreEqual(RoomFailure.Lost, guest.Failure);
            Assert.AreEqual(NetChannelState.Closed, hostChannel.State, "채널도 닫힌다");
            Assert.AreEqual(NetChannelState.Closed, guestChannel.State);
            Assert.AreEqual(RoomFailure.BadCode, Settle(_service.Join(code, new RoomRequest(2, Protocol))).Failure);
            Assert.IsFalse(_service.KillRoom(code), "이미 죽은 방");
        }

        [Test]
        public void CodeShape_Fits_ChecksLengthAndLetters()
        {
            var letters = new RoomCodeShape(4, 6, false);
            var digits = new RoomCodeShape(5, 5, true);

            Assert.IsTrue(letters.Fits("AB12"));
            Assert.IsTrue(letters.Fits("  ab12cd "));
            Assert.IsFalse(letters.Fits("AB1"));
            Assert.IsFalse(letters.Fits("AB12CD3"));
            Assert.IsFalse(letters.Fits("AB 12"));
            Assert.IsFalse(letters.Fits(null));
            Assert.IsTrue(digits.Fits("04321"));
            Assert.IsFalse(digits.Fits("0432A"));
            Assert.IsFalse(digits.Fits("1234"));
        }

        private static IRoomEntry Settle(IRoomEntry entry)
        {
            entry.Update(0.0);
            Assert.AreNotEqual(RoomEntryState.Entering, entry.State, "답이 나와야 한다");
            return entry;
        }

        private static IRoomEntry Open(IRoomEntry entry)
        {
            Settle(entry);
            Assert.AreEqual(RoomEntryState.Open, entry.State, "열려야 한다: " + entry.Failure);
            return entry;
        }
    }
}
