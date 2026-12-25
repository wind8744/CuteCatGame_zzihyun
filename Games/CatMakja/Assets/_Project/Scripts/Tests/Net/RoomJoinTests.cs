using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 방에 들어오기 (M2 §3.7): 방장의 방이 서고, 손님이 인사하면 방장이 빌드와 기기의 부류를 견줘 받거나 까닭을 알리고 받지 않는다.
    /// 받은 손님은 다른 팀의 자리에 앉아 방장과 같은 상태를 본다. 찬 방, 도는 경기, 답 없는 방장에도 손님은 서 있지 않는다.
    /// </summary>
    public sealed class RoomJoinTests
    {
        [Test]
        public void Host_Alone_SitsFirst_WithThreeDifferentMates()
        {
            var bed = new RoomBed(1u);
            bed.Add();
            bed.Step();
            Room host = bed.HostRoom;

            Assert.AreEqual(RoomStatus.Joined, host.Status);
            Assert.IsTrue(host.IsHost);
            Assert.AreEqual(0, host.MySeat);
            Assert.AreEqual(RoomPhase.Lobby, host.State.Phase);
            Assert.AreEqual(RoomState.AnyCourse, host.State.Course);
            Assert.AreEqual(1, host.State.PeopleCount);
            RoomBed.AssertSound(host.State, "혼자인 방");
            Assert.AreEqual(1, bed.Logs[0].Changes, "방이 선 것을 한 번 알린다");
        }

        [Test]
        public void Guest_OnHello_TakesTheOtherTeam_AndSeesTheHostsState()
        {
            var bed = new RoomBed(2u);
            bed.Add();
            int guest = bed.Add(bed.Setup(s => s.Fur = 2));
            Assert.AreEqual(RoomStatus.Greeting, bed.Rooms[guest].Status);
            Assert.AreEqual(RoomState.NoSeat, bed.Rooms[guest].MySeat);

            bed.Sync();

            Room room = bed.Rooms[guest];
            Assert.AreEqual(RoomStatus.Joined, room.Status);
            Assert.IsFalse(room.IsHost);
            Assert.AreEqual(2, room.MySeat, "둘이면 서로 다른 팀이다");
            Assert.AreEqual(1, RoomState.TeamOf(room.MySeat));
            Assert.AreEqual(2, room.State.Fur(2), "인사에 실은 털");
            Assert.AreEqual(0, room.State.Peer(0));
            Assert.AreEqual(guest, bed.HostRoom.State.Peer(2));
            Assert.IsTrue(room.State.SameAs(bed.HostRoom.State));
            RoomBed.AssertSound(room.State, "둘인 방");
            Assert.AreEqual(1, bed.HostRoom.Stats.StatesSent);
            Assert.AreEqual(1, room.Stats.StatesApplied);
        }

        [Test]
        public void FourDevices_FillBothTeams_InTurn()
        {
            RoomBed bed = RoomBed.Crowd(4);

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(0, s.Peer(0));
            Assert.AreEqual(1, s.Peer(2));
            Assert.AreEqual(2, s.Peer(1));
            Assert.AreEqual(3, s.Peer(3));
            for (int i = 1; i < 4; i++)
            {
                Assert.IsTrue(bed.Rooms[i].State.SameAs(s), "기기 " + i);
            }
        }

        [Test]
        public void Hello_FromAnotherBuild_IsTurnedAwayWithTheHostsBuildNumber([Values(0, 1, 2)] int what)
        {
            var bed = new RoomBed(3u);
            bed.Add();
            var lists = new RoomLimits(new[] { 0, 2, 4 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.None);
            RoomSetup setup = what == 0 ? bed.Setup(simPrint: RoomBed.SimPrint + 1u, build: 11)
                : what == 1 ? bed.Setup(limits: lists, build: 11)
                : bed.Setup(simPrint: RoomBed.SimPrint ^ 0x80000000u, build: 14);
            int guest = bed.Add(setup);

            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[guest].Status == RoomStatus.Closed), bed.Describe());
            bed.Run(0.1);

            Assert.AreEqual(RoomEnd.Version, bed.Rooms[guest].End);
            Assert.AreEqual(RoomBed.Build, bed.Rooms[guest].HostBuild, "낮은 쪽이 업데이트할 차례임을 알 수 있다");
            CollectionAssert.AreEqual(new[] { RoomEnd.Version }, bed.Logs[guest].Ends);
            CollectionAssert.AreEqual(new[] { RoomEnd.Version }, bed.Logs[0].Aways, "방장도 까닭을 안다");
            CollectionAssert.AreEqual(new[] { what == 2 ? 14 : 11 }, bed.Logs[0].AwayBuilds);
            Assert.AreEqual(1, bed.HostRoom.State.PeopleCount, "받지 않은 손님은 자리를 얻지 않는다");
            Assert.AreEqual(1, bed.HostRoom.Stats.TurnedAway);
        }

        [Test]
        public void Hello_FromAnotherFloatClass_IsTurnedAwayAsDeviceClass()
        {
            var bed = new RoomBed(4u);
            bed.Add();
            int guest = bed.Add(bed.Setup(floatClass: RoomBed.FloatClass + 1u));

            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[guest].Status == RoomStatus.Closed), bed.Describe());

            Assert.AreEqual(RoomEnd.DeviceClass, bed.Rooms[guest].End, "빌드는 같고 소수 계산의 부류만 다르다");
            Assert.AreEqual(1, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void Hello_WithAnotherProtocolNumber_IsTurnedAwayWhateverFollows([Values(0, 3, 40)] int extraBytes)
        {
            // 규약 번호와 빌드 번호는 어느 버전에서나 맨 앞이다: 뒤의 모양이 달라도 "버전이 다르다" 고 답한다
            var bed = new RoomBed(5u);
            bed.Add();
            int raw = bed.AddRaw();
            var body = new byte[5 + extraBytes];
            body[0] = RoomWire.Version + 1;
            body[1] = 99;
            bed.SendRaw(raw, RoomBed.Host, RoomWire.Hello, body);
            bed.Run(0.2);

            Assert.AreEqual(RoomEnd.Version, bed.Raws[raw].LastRefusal);
            CollectionAssert.AreEqual(new[] { 99 }, bed.Logs[0].AwayBuilds);
            Assert.AreEqual(1, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void ThirdDevice_IntoAFullRoom_IsTurnedAwayAsRoomFull()
        {
            RoomBed bed = RoomBed.Pair();
            uint revision = bed.HostRoom.State.Revision;
            int third = bed.Add();

            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[third].Status == RoomStatus.Closed), bed.Describe());

            Assert.AreEqual(RoomEnd.RoomFull, bed.Rooms[third].End);
            Assert.AreEqual(revision, bed.HostRoom.State.Revision, "방은 그대로다");
            Assert.AreEqual(RoomRules.OpenPeople, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void Hello_WhileAMatchRunsOrShowsItsResult_IsTurnedAwayAsMatchRunning([Values(false, true)] bool isResult)
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            if (isResult)
            {
                Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
                bed.Sync();
            }

            int late = bed.Add();
            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[late].Status == RoomStatus.Closed), bed.Describe());

            Assert.AreEqual(RoomEnd.MatchRunning, bed.Rooms[late].End);
            Assert.AreEqual(isResult ? RoomPhase.Result : RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.AreEqual(2, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void Hello_ToAHostThatNeverAnswers_GivesUp()
        {
            var bed = new RoomBed(6u);
            bed.AddLink();
            int guest = bed.Add();

            bed.Run(7.5);
            Assert.AreEqual(RoomStatus.Greeting, bed.Rooms[guest].Status);
            bed.Run(1.0);

            Assert.AreEqual(RoomStatus.Closed, bed.Rooms[guest].Status);
            Assert.AreEqual(RoomEnd.NoAnswer, bed.Rooms[guest].End);
            Assert.AreEqual(1, bed.Links[RoomBed.Host].Stats.RoomDropped, "방이 없는 방장의 링크는 인사를 세고 버린다");
        }

        [Test]
        public void SecondHello_AndAsksFromOutside_AreCountedAndDropped()
        {
            RoomBed bed = RoomBed.Pair();
            int raw = bed.AddRaw();
            uint revision = bed.HostRoom.State.Revision;

            // 방 안의 손님이 또 인사한다, 인사하지 않은 기기가 자리를 청한다
            bed.Hello(1);
            bed.Ask(raw, 1, RoomAsk.Seat, 3);
            bed.Run(0.2);

            Assert.AreEqual(2, bed.HostRoom.Stats.Unwelcome);
            Assert.AreEqual(revision, bed.HostRoom.State.Revision);
            Assert.AreEqual(0, bed.Raws[raw].Kinds.Count, "방 밖의 기기에게는 답하지 않는다");
        }

        [Test]
        public void Hello_ThatDidNotFitTheLink_GoesOutOnALaterTick()
        {
            // 방을 열기 전에 그 링크의 줄이 차 있었다 (방장이 멎어 있어 비지 않는다): 인사를 싣지 못한 방은 줄이 비는 대로 다시 싣는다
            var bed = new RoomBed(13u);
            bed.Add();
            int guest = bed.AddLink();
            bed.Run(0.2);
            bed.Frozen[RoomBed.Host] = true;
            const int UnknownKind = 9;
            NetLink link = bed.Links[guest];
            int filled = 0;
            while (filled < 1000 && link.SendRoom(RoomBed.Host, link.BeginRoom(UnknownKind))) filled++;
            Assert.Less(filled, 1000, "전제: 줄이 찼다");

            bed.Rooms[guest] = new Room(bed.Links[guest], bed.Setup());
            bed.Logs[guest] = new RoomLog(bed.Rooms[guest]);
            bed.Run(1.0);
            Assert.AreEqual(RoomStatus.Greeting, bed.Rooms[guest].Status);

            bed.Frozen[RoomBed.Host] = false;
            bed.Sync();
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[guest].Status, bed.Describe());
            Assert.AreNotEqual(RoomState.NoSeat, bed.HostRoom.State.SeatOf(guest));
            Assert.AreEqual(filled, bed.HostRoom.Stats.Unknown, "방장은 모르는 말을 세고 버렸다");
        }

        [Test]
        public void ReusedPeerNumber_DoesNotInheritTheSeat()
        {
            // 전송은 나간 손님의 번호를 새 손님에게 다시 준다: 나감을 못 들은 채 들어옴을 들어도 앞 손님의 자리를 물려주지 않는다
            RoomBed bed = RoomBed.Pair();

            ((IRoomListener)bed.HostRoom).OnPeerJoined(1);

            Assert.AreEqual(RoomState.NoSeat, bed.HostRoom.State.SeatOf(1));
            Assert.AreEqual(1, bed.HostRoom.State.PeopleCount);
            RoomBed.AssertSound(bed.HostRoom.State, "번호를 다시 쓴 뒤");
        }

        [Test]
        public void Room_OnALinkThatAlreadyHasOne_IsRefused()
        {
            var bed = new RoomBed(7u);
            bed.Add();

            Assert.Throws<System.InvalidOperationException>(() => new Room(bed.Links[0], bed.Setup()));
        }
    }
}
