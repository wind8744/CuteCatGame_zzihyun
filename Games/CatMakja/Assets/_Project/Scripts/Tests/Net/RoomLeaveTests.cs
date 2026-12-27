using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 나감과 끊김 (M2 §3.8): 어느 때도 멈춰 서지 않는다. 손님이 나가거나 오래 말이 없으면 방장이 그 자리를 AI 로 돌리고, 방장이 나가거나 말이 없으면
    /// 손님의 방이 까닭과 함께 닫힌다. 시작하는 순간에 누가 나가고 들어와도 방장의 판정 하나로 정해진다. 이 기기가 멎었던 시간으로 남을 잃지 않는다.
    /// </summary>
    public sealed class RoomLeaveTests
    {
        private const int GuestSeat = 2;

        [Test]
        public void Guest_Leaving_GivesTheSeatBackToAnAi_AndUndoesReady()
        {
            RoomBed bed = RoomBed.Crowd(3);
            RoomMoves.Ready(bed);
            int stamp = bed.HostRoom.State.Stamp;

            bed.Rooms[1].Leave();
            bed.Links[1].Close();
            bed.Frozen[1] = true;
            bed.Sync();

            RoomState s = bed.HostRoom.State;
            Assert.IsFalse(s.IsHuman(GuestSeat));
            Assert.AreEqual(2, s.PeopleCount);
            Assert.AreEqual(1, bed.HostRoom.Stats.Departed);
            Assert.AreNotEqual(stamp, s.Stamp);
            Assert.IsFalse(s.IsReady(s.SeatOf(2)), "사람이 바뀌면 남은 사람도 다시 준비한다");
            RoomBed.AssertSound(s, "손님이 나간 뒤");
            Assert.IsTrue(bed.Rooms[2].State.SameAs(s));
            CollectionAssert.AreEqual(new[] { RoomEnd.Left }, bed.Logs[1].Ends);
            Assert.IsNull(bed.Links[1].Room, "닫힌 방은 링크에서 떨어진다");
        }

        [Test]
        public void Guest_LeavingJustBeforeStart_BlocksIt()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Ready(bed);
            Assert.AreEqual(RoomStartBlock.None, bed.HostRoom.StartBlock);

            bed.Links[1].Close();
            bed.Frozen[1] = true;
            bed.Run(0.1);

            Assert.AreEqual(RoomStartBlock.NeedPeople, bed.HostRoom.Start());
            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
            Assert.AreEqual(0, bed.Logs[0].Starts.Count);
        }

        [Test]
        public void Guest_VanishingInTheMatch_KeepsItsPlaceInTheMatch_AndLosesItsSeatInTheRoom()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);

            // 경기가 흐르는 가운데 손님이 말없이 사라졌다: 방장은 아직 모른다
            bed.Kill(1, false);
            bed.Run(9.0);
            Assert.AreEqual(1, bed.HostRoom.State.Peer(GuestSeat), "아직 기다린다");
            Assert.Greater(bed.HostRoom.QuietSeconds(GuestSeat), 8.0);
            bed.Run(2.0);

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(1, bed.HostRoom.Stats.Dropped);
            Assert.IsFalse(s.IsHuman(GuestSeat), "방의 자리는 AI 로 돌아간다");
            Assert.AreEqual(RoomPhase.Match, s.Phase, "경기는 그대로 간다");
            Assert.IsTrue(s.IsLive, "흐르던 경기는 사람이 빠져도 흐른다");
            Assert.AreEqual(1, s.Match.Peer(GuestSeat), "경기의 조건은 시작할 때 그대로다: 감독이 그 자리를 대신한다");
            Assert.AreEqual(0, bed.Logs[0].Cancels);
            RoomBed.AssertSound(s, "사라진 뒤");

            // 혼자 남은 방장: 한 판 더를 골라도 열 수 없으니 방으로 간다
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            Assert.AreEqual(RoomPhase.Lobby, s.Phase);
            Assert.AreEqual(RoomStartBlock.NeedPeople, bed.HostRoom.StartBlock);
        }

        [Test]
        public void Guest_LeavingTheResult_LetsTheOthersVoteSettle()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase);

            // 방장은 한 판 더를 골라 두고 기다리는데 손님이 나간다
            bed.Links[1].Close();
            bed.Frozen[1] = true;
            bed.Run(0.2);

            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase, "기다릴 사람이 없다");
            Assert.AreEqual(1, bed.Logs[0].Starts.Count);
        }

        [Test]
        public void SomeoneJoining_AtTheMomentOfStart_IsDecidedByTheHost([Values(false, true)] bool isHelloFirst)
        {
            var bed = new RoomBed(31u, 3);
            bed.Add();
            bed.Add();
            bed.Sync();
            RoomMoves.Ready(bed);
            int late = bed.Add();

            if (isHelloFirst)
            {
                // 인사가 먼저 닿았다: 사람이 늘어 준비가 풀리고 모양이 바뀐다
                bed.Run(0.1);
                Assert.AreNotEqual(RoomStartBlock.None, bed.HostRoom.Start());
                bed.Sync();
                Assert.AreEqual(RoomStatus.Joined, bed.Rooms[late].Status);
                Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
                Assert.IsFalse(bed.HostRoom.State.IsReady(GuestSeat));
            }
            else
            {
                // 시작이 먼저다: 늦은 인사는 받지 않는다
                Assert.AreEqual(RoomStartBlock.None, bed.HostRoom.Start());
                Assert.IsTrue(bed.RunUntil(() => bed.Rooms[late].Status == RoomStatus.Closed), bed.Describe());
                Assert.AreEqual(RoomEnd.MatchRunning, bed.Rooms[late].End);
                Assert.AreEqual(1, bed.Logs[1].Starts.Count);
                Assert.AreEqual(2, bed.HostRoom.State.PeopleCount);
            }
        }

        [Test]
        public void SilentGuest_IsDroppedAfterTheSilenceLimit_NotBefore()
        {
            RoomBed bed = RoomBed.Pair();
            bed.Kill(1, false);

            bed.Run(9.5);
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat));
            Assert.AreEqual(0, bed.HostRoom.Stats.Dropped);
            bed.Run(1.0);

            Assert.IsFalse(bed.HostRoom.State.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.HostRoom.Stats.Dropped);
            Assert.AreEqual(0.0, bed.HostRoom.QuietSeconds(GuestSeat));
        }

        [Test]
        public void GuestWhoWasAwayTooLong_LearnsItWasDropped_WhenItComesBack()
        {
            // 손님이 앱을 떠났다 (돌지 않는다). 전송은 아직 이어져 있다.
            RoomBed bed = RoomBed.Pair();
            bed.Frozen[1] = true;
            bed.Run(11.0);
            Assert.IsFalse(bed.HostRoom.State.IsHuman(GuestSeat));

            bed.Frozen[1] = false;
            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[1].Status == RoomStatus.Closed, 2.0), bed.Describe());

            Assert.AreEqual(RoomEnd.Dropped, bed.Rooms[1].End);
            CollectionAssert.AreEqual(new[] { RoomEnd.Dropped }, bed.Logs[1].Ends);

            // 그 연결은 방장이 끊었다 (S7c): 다시 들어오려면 코드로 새로 들어온다. 끊겨야 그 번호가 빈다.
            Assert.AreEqual(1, bed.HostRoom.Stats.Kicked);
            Assert.IsFalse(bed.Links[RoomBed.Host].IsConnected(1));
            Assert.AreEqual(NetChannelState.Closed, bed.Channels[1].State);
            Assert.AreEqual(1, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void GuestDroppedWhileTheHostKeptChanging_StillLearnsItWasDropped()
        {
            // 손님이 앱을 떠난 사이 방장이 프레임마다 많이 바꾼다: 그 손님에게 갈 줄은 상태로 차지 않고 (가장 새것 하나), 내보낼 때 까닭이 실린다.
            RoomBed bed = RoomBed.Pair();
            bed.Frozen[1] = true;
            bed.Run(9.5);
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat));
            int fur = 0;
            for (int frame = 0; frame < 120 && bed.HostRoom.State.IsHuman(GuestSeat); frame++)
            {
                for (int i = 0; i < 100; i++)
                {
                    fur = (fur + 1) % 3;
                    Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskFur(fur));
                }

                Assert.LessOrEqual(bed.Links[RoomBed.Host].PendingReliable, 1, "상태는 가장 새것 하나만 줄에 선다");
                bed.Step();
            }

            Assert.IsFalse(bed.HostRoom.State.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.HostRoom.Stats.Dropped);

            bed.Frozen[1] = false;
            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[1].Status == RoomStatus.Closed, 3.0), bed.Describe());
            Assert.AreEqual(RoomEnd.Dropped, bed.Rooms[1].End);
            CollectionAssert.AreEqual(new[] { RoomEnd.Dropped }, bed.Logs[1].Ends);
        }

        [Test]
        public void Host_Leaving_ClosesEveryGuestsRoom()
        {
            RoomBed bed = RoomBed.Crowd(3);

            bed.HostRoom.Leave();
            bed.Links[0].Close();
            bed.Frozen[0] = true;
            bed.Run(0.2);

            for (int i = 1; i < 3; i++)
            {
                Assert.AreEqual(RoomStatus.Closed, bed.Rooms[i].Status, "기기 " + i);
                Assert.AreEqual(RoomEnd.HostLeft, bed.Rooms[i].End);
                CollectionAssert.AreEqual(new[] { RoomEnd.HostLeft }, bed.Logs[i].Ends);
                Assert.AreEqual(RoomAnswer.NotJoined, bed.Rooms[i].AskFur(1), "닫힌 방에서는 아무 일도 못 한다");
                Assert.AreEqual(RoomState.NoSeat, bed.Rooms[i].MySeat);
            }

            CollectionAssert.AreEqual(new[] { RoomEnd.Left }, bed.Logs[0].Ends);
        }

        [Test]
        public void SilentHost_ClosesTheGuestsRoom_AfterTheSilenceLimit([Values(RoomPhase.Lobby, RoomPhase.Match, RoomPhase.Result)] RoomPhase phase)
        {
            RoomBed bed = RoomBed.Pair();
            if (phase != RoomPhase.Lobby) RoomMoves.Begin(bed);
            if (phase == RoomPhase.Result)
            {
                bed.HostRoom.EndMatch(0);
                bed.Sync();
            }

            bed.Kill(0, false);
            bed.Run(9.5);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status);
            Assert.Greater(bed.Rooms[1].QuietSeconds(0), 9.0);
            bed.Run(1.0);

            Assert.AreEqual(RoomStatus.Closed, bed.Rooms[1].Status);
            Assert.AreEqual(RoomEnd.HostSilent, bed.Rooms[1].End);
        }

        [Test]
        public void OwnStall_IsNotCountedAsTheOthersSilence()
        {
            RoomBed bed = RoomBed.Pair();

            // 방장의 앱이 5 초 멎었다 돌아온다 (그동안 온 것은 돌아온 첫 Pump 가 읽는다), 그리고 시계가 한꺼번에 뛴다
            bed.Frozen[0] = true;
            bed.Run(5.0);
            bed.Frozen[0] = false;
            bed.Step();
            bed.HostRoom.Tick(bed.ClockOf(0) + 500.0);
            bed.Rooms[1].Tick(bed.ClockOf(1) + 500.0);
            bed.Run(1.0);

            Assert.AreEqual(0, bed.HostRoom.Stats.Dropped);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status);
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat));
            Assert.Less(bed.HostRoom.QuietSeconds(GuestSeat), 1.0);
        }

        [Test]
        public void Leave_ClosesOnce_AndNothingFollows()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];
            int changes = bed.Logs[1].Changes;

            guest.Leave();
            guest.Leave();
            CollectionAssert.AreEqual(new[] { RoomEnd.Left }, bed.Logs[1].Ends, "스스로 나간 것은 그 자리에서 알린다");
            bed.HostRoom.AskFur(1);
            bed.Run(0.5);

            Assert.AreEqual(RoomStatus.Closed, guest.Status);
            Assert.AreEqual(RoomEnd.Left, guest.End);
            CollectionAssert.AreEqual(new[] { RoomEnd.Left }, bed.Logs[1].Ends);
            Assert.AreEqual(changes, bed.Logs[1].Changes, "닫힌 뒤에는 알리지 않는다");
            Assert.AreEqual(RoomAnswer.NotJoined, guest.AskReady(true));
        }

        [Test]
        public void DeviceTurnedAway_HearsWhy_AndIsThenCutOff()
        {
            // 받지 않은 기기를 이어 둔 채 두면 채널의 번호를 차지한다 (S7c): 까닭이 닿을 틈을 준 뒤에 끊는다
            RoomBed bed = RoomBed.Pair();
            int raw = bed.AddRaw();
            bed.Run(0.2);
            bed.Hello(raw);
            bed.Run(0.5);
            Assert.AreEqual(RoomEnd.RoomFull, bed.Raws[raw].LastRefusal, "까닭이 먼저 닿는다");
            Assert.AreEqual(NetChannelState.Open, bed.Channels[raw].State, "까닭이 줄을 떠난 뒤 KickSeconds 를 기다린다");
            Assert.AreEqual(0, bed.HostRoom.Stats.Kicked);

            bed.Run(1.0);

            Assert.AreEqual(1, bed.HostRoom.Stats.Kicked);
            Assert.AreEqual(NetChannelState.Closed, bed.Channels[raw].State);
            Assert.IsFalse(bed.Links[RoomBed.Host].IsConnected(raw));
            Assert.AreEqual(2, bed.HostRoom.State.PeopleCount, "방의 사람은 그대로다");
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status);
            bed.Run(3.0);
            Assert.AreEqual(1, bed.HostRoom.Stats.Kicked, "한 번만 끊는다");
        }

        [Test]
        public void DeviceThatNeverTakesTheRefusal_IsCutAnyway()
        {
            // 거절의 까닭이 줄을 떠나지 못한다 (그 기기에게 가는 창이 찼다): KickGiveUpSeconds 뒤에는 기다리지 않고 끊는다
            RoomBed bed = RoomBed.Pair();
            int raw = bed.AddRaw();
            bed.Run(0.2);
            bed.Hello(raw);
            bed.Net.ReliableWindow = 0;
            bed.Run(4.5);
            Assert.AreEqual(0, bed.HostRoom.Stats.Kicked);

            bed.Run(1.0);

            Assert.AreEqual(1, bed.HostRoom.Stats.Kicked);
            Assert.IsFalse(bed.Links[RoomBed.Host].IsConnected(raw));
        }

        [Test]
        public void DeviceThatNeverSaysHello_IsCutAfterTheHelloLimit_NotBefore([Values(false, true)] bool sendsBrokenHellos)
        {
            // 이어지기만 하고 인사하지 않는 기기 (또는 읽을 수 없는 인사만 보내는 기기) 는 방에 받지도 거절하지도 못한다: 예전에는 전송이 끊을 때까지
            // 번호를 쥐고 있었다. 기한 (HelloSeconds) 뒤에 방장이 끊는다 (S7d). 기한은 손님이 답을 기다리는 시간보다 넉넉히 길다.
            RoomBed bed = RoomBed.Pair();
            var setup = new RoomSetup(RoomBed.Limits(), default);
            Assert.Greater(setup.HelloSeconds, setup.GreetSeconds * 1.5, "느린 망의 손님이 스스로 그만두기 전에 끊는다");
            int raw = bed.AddRaw();
            double limit = setup.HelloSeconds;
            for (double t = 0.0; t < limit - 1.0; t += 1.0)
            {
                // 깨진 인사: 규약 번호와 빌드 번호뿐이다 (뒤가 없다)
                if (sendsBrokenHellos) bed.SendRaw(raw, RoomBed.Host, RoomWire.Hello, RoomWire.Version, 0, 0, 0, RoomBed.Build);
                bed.Run(1.0);
            }

            Assert.AreEqual(0, bed.HostRoom.Stats.Unmet, "기한 전에 끊었다");
            Assert.AreEqual(NetChannelState.Open, bed.Channels[raw].State);
            if (sendsBrokenHellos) Assert.Greater(bed.HostRoom.Stats.Broken, 0, "전제: 깨진 인사였다");

            bed.Run(1.5);

            Assert.AreEqual(1, bed.HostRoom.Stats.Unmet);
            Assert.AreEqual(0, bed.HostRoom.Stats.Kicked + bed.HostRoom.Stats.TurnedAway, "거절한 것이 아니다");
            Assert.AreEqual(NetChannelState.Closed, bed.Channels[raw].State);
            Assert.IsFalse(bed.Links[RoomBed.Host].IsConnected(raw));
            Assert.AreEqual(2, bed.HostRoom.State.PeopleCount, "방의 사람은 그대로다");
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status);
            bed.Run(setup.HelloSeconds + 2.0);
            Assert.AreEqual(1, bed.HostRoom.Stats.Unmet, "한 번만 끊는다");
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status, "방 안의 손님은 인사의 기한과 상관없다");
        }

        [Test]
        public void GuestOnASlowLink_IsAdmitted_LongBeforeTheHelloLimit()
        {
            // 인사가 몇 초 걸려 닿는 느린 망의 정상 손님은 끊기지 않는다: 받은 뒤로는 인사의 기한을 세지 않는다
            var bed = new RoomBed(9u) { Profile = FakeLinkProfile.Lossy(2.5, 0.2, 0.2) };
            bed.Add();
            int guest = bed.Add();
            Assert.IsTrue(bed.RunUntil(() => bed.Rooms[guest].Status == RoomStatus.Joined, 8.0), bed.Describe());
            bed.Run(new RoomSetup(RoomBed.Limits(), default).HelloSeconds + 5.0);

            Assert.AreEqual(0, bed.HostRoom.Stats.Unmet);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[guest].Status);
            Assert.AreEqual(2, bed.HostRoom.State.PeopleCount);
        }

        [Test]
        public void RoomService_KillingTheRoomWhileEveryoneIsAway_ClosesBothSides()
        {
            // 방장이 코드를 보내러 다른 앱에 간 사이 서비스가 방을 닫았다 (M2 검토 6.1): 돌아오면 입장도 방도 까닭을 말한다
            var service = new FakeRoomService(41u);
            IRoomEntry hostEntry = service.Create(new RoomRequest(RoomRules.OpenPeople, Room.RequestProtocol));
            hostEntry.Update(0.0);
            IRoomEntry guestEntry = service.Join(hostEntry.Code, new RoomRequest(RoomRules.OpenPeople, Room.RequestProtocol));
            guestEntry.Update(0.0);
            var bed = new RoomBed(41u);
            var hostLink = new NetLink(hostEntry.Channel);
            var guestLink = new NetLink(guestEntry.Channel);
            var host = new Room(hostLink, bed.Setup());
            var guest = new Room(guestLink, bed.Setup());
            double now = 0.0;
            for (int i = 0; i < 30; i++)
            {
                now += RoomBed.Frame;
                service.AdvanceTo(now);
                Turn(guestLink, guest, guestEntry, now);
                Turn(hostLink, host, hostEntry, now);
                Turn(guestLink, guest, guestEntry, now);
            }

            Assert.AreEqual(RoomStatus.Joined, guest.Status);
            Assert.AreEqual(2, host.State.PeopleCount);

            // 아무도 돌지 않는 사이
            now += 60.0;
            service.AdvanceTo(now);
            Assert.IsTrue(service.KillRoom(hostEntry.Code));
            for (int i = 0; i < 5; i++)
            {
                now += RoomBed.Frame;
                service.AdvanceTo(now);
                Turn(guestLink, guest, guestEntry, now);
                Turn(hostLink, host, hostEntry, now);
            }

            Assert.AreEqual(RoomFailure.Lost, hostEntry.Failure);
            Assert.AreEqual(RoomFailure.Lost, guestEntry.Failure);
            Assert.AreEqual(RoomStatus.Closed, guest.Status);
            Assert.AreEqual(RoomEnd.HostLeft, guest.End);

            // 방장의 채널은 말없이 죽었다: 방을 잃은 것은 입장이 말하고, 주인이 방과 링크를 닫는다
            Assert.AreEqual(RoomStatus.Joined, host.Status);
            host.Leave();
            Assert.AreEqual(RoomEnd.Left, host.End);
        }

        [Test]
        public void Tick_InSteadyState_AllocatesNothing([Values(2, 4)] int devices)
        {
            RoomBed bed = devices == 2 ? RoomBed.Pair(51u, FakeLinkProfile.Lossy(0.05, 0.02, 0.03)) : RoomBed.Crowd(devices, 51u, FakeLinkProfile.Lossy(0.05, 0.02, 0.03));

            // 둘이면 경기가 도는 동안을, 넷이면 방에 모여 있는 동안을 잰다
            if (devices == 2) RoomMoves.Begin(bed);
            bed.Run(10.0);

            TestDelegate run = () =>
            {
                for (int i = 0; i < 600; i++) bed.Step();
            };

            Assert.That(run, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(devices, bed.HostRoom.State.PeopleCount);
        }

        private static void Turn(NetLink link, Room room, IRoomEntry entry, double now)
        {
            link.Pump(now);
            room.Tick(now);
            link.Flush();
            entry.Update(now);
        }
    }
}
