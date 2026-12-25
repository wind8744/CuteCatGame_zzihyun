using NUnit.Framework;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 함께 시작하기 (M2 S6b). 방장이 시작한 경기는 방의 사람이 모두 "판을 차렸다" 고 알릴 때까지 흐르지 않는다: 씬을 십몇 초 늦게 여는 기기와 만나도
    /// 먼저 연 쪽이 혼자 턴을 열고 접지 않는다. 여는 동안에는 말이 없어도 (씬을 읽는 기기는 멎는다) 기한 (LoadSeconds) 까지 기다리고,
    /// 기한을 넘긴 손님은 까닭 (SlowLoad) 과 함께 방에서 빠지며 그 경기는 거둔다. 흐르기 전에 사람이 빠진 경기도 거둔다.
    /// </summary>
    public sealed class RoomLoadTests
    {
        private const int Guest = 1;
        private const int GuestSeat = 2;
        private const double LoadSeconds = 25.0;
        private const double SilenceSeconds = 10.0;

        [Test]
        public void Match_DoesNotFlow_UntilEveryPersonSaysItLoaded()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.IsFalse(bed.HostRoom.State.IsLive);
            Assert.IsFalse(bed.Rooms[Guest].State.IsLive);

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());
            bed.Sync();
            Assert.IsTrue(bed.Rooms[Guest].State.IsLoaded(bed.HostRoom.MySeat), "방장이 차린 것을 손님도 안다");
            Assert.IsFalse(bed.HostRoom.State.IsLive, "한 사람만으로는 흐르지 않는다");

            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[Guest].AskLoaded());
            bed.Sync();
            Assert.IsTrue(bed.HostRoom.State.IsLive);
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive, "흐른다는 것은 방장의 상태로 온다");
            Assert.AreEqual(0, bed.Logs[RoomBed.Host].Cancels + bed.Logs[Guest].Cancels);
            RoomBed.AssertSound(bed.HostRoom.State, "모두 차린 뒤");
        }

        [Test]
        public void Guest_ThatLoadsTwentySecondsLate_StillPlays()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());

            // 손님의 기기가 씬을 읽느라 20 초 멎는다: 받지도 보내지도 않는다
            bed.Frozen[Guest] = true;
            bed.Run(20.0);
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat), "여는 동안의 침묵으로 자리를 잃지 않는다");
            Assert.AreEqual(0, bed.HostRoom.Stats.Dropped);
            Assert.IsFalse(bed.HostRoom.State.IsLive, "방장은 혼자 시작하지 않는다");

            bed.Frozen[Guest] = false;
            bed.Run(0.5);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[Guest].Status, "제 기기가 멎었던 시간으로 방장을 잃지 않는다");
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[Guest].AskLoaded());
            bed.Sync();

            Assert.IsTrue(bed.HostRoom.State.IsLive);
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive);
            Assert.AreEqual(0, bed.Logs[RoomBed.Host].Cancels + bed.Logs[Guest].Cancels);
            CollectionAssert.IsEmpty(bed.Logs[Guest].Ends);
        }

        [Test]
        public void Host_ThatLoadsTwentySecondsLate_DoesNotLoseTheGuest()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[Guest].AskLoaded());
            bed.Run(0.5);

            // 방장의 기기가 씬을 읽느라 20 초 멎는다. 손님은 판을 차려 두고 기다린다: 평소의 침묵 한도 (10 초) 로 방을 닫지 않는다.
            bed.Frozen[RoomBed.Host] = true;
            bed.Run(20.0);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[Guest].Status);
            CollectionAssert.IsEmpty(bed.Logs[Guest].Ends);

            bed.Frozen[RoomBed.Host] = false;
            bed.Run(0.5);
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat), "제 기기가 멎었던 시간으로 손님을 잃지 않는다");
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());
            bed.Sync();
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive);
            Assert.AreEqual(0, bed.Logs[RoomBed.Host].Cancels + bed.Logs[Guest].Cancels);
        }

        [Test]
        public void Guest_ThatNeverFinishesLoading_IsLetGoWithTheReason_AndTheMatchIsCanceled()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());

            // 손님은 살아 있고 말도 하지만 (방의 Tick 이 돈다) 판을 끝내 차리지 못한다
            bed.Run(LoadSeconds - 1.5);
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, "기한 전에는 기다린다");
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat));
            bed.Run(2.0);

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(RoomPhase.Lobby, s.Phase, "열지 못한 경기는 거둔다");
            Assert.IsFalse(s.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            Assert.AreEqual(RoomStartBlock.NeedPeople, bed.HostRoom.StartBlock);
            RoomBed.AssertSound(s, "거둔 뒤");
            Assert.AreEqual(RoomStatus.Closed, bed.Rooms[Guest].Status);
            CollectionAssert.AreEqual(new[] { RoomEnd.SlowLoad }, bed.Logs[Guest].Ends, "까닭이 함께 간다");
        }

        [Test]
        public void Guest_VanishingWhileLoading_IsWaitedForUntilTheDeadline_ThenTheMatchIsCanceled()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Ready(bed);

            // 방장이 누른 그때 손님이 말없이 사라졌다: 씬을 읽는 기기와 가를 수 없으니 기한까지 기다린다
            bed.Kill(Guest, false);
            Assert.AreEqual(RoomStartBlock.None, bed.HostRoom.Start());
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());
            bed.Run(LoadSeconds - 1.5);
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.AreEqual(0, bed.HostRoom.Stats.Dropped);
            bed.Run(2.0);

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(1, bed.HostRoom.Stats.Dropped);
            Assert.AreEqual(RoomPhase.Lobby, s.Phase);
            Assert.IsFalse(s.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            RoomBed.AssertSound(s, "사라진 뒤");
        }

        [Test]
        public void Guest_LeavingWhileLoading_CancelsTheMatchAtOnce([Values(false, true)] bool leavesByItself)
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());

            if (leavesByItself)
            {
                // 기다림의 나가기를 눌렀다: 방을 닫고 연결을 닫는다
                bed.Rooms[Guest].Leave();
                bed.Links[Guest].Close();
                bed.Frozen[Guest] = true;
            }
            else
            {
                // 앱이 꺼졌다: 전송이 끊김을 알린다
                bed.Kill(Guest, true);
            }

            bed.Run(1.0);
            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(RoomPhase.Lobby, s.Phase, "남은 사람이 처음부터 AI 와 하게 두지 않는다");
            Assert.IsFalse(s.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            RoomBed.AssertSound(s, "나간 뒤");
        }

        // 사람 셋 (S6c): 기한을 넘긴 손님 하나를 내보내면 경기를 거두며 모두의 "열었다" 가 지워진다. 그 뒤에 물으면 이미 연 손님까지 못 연 것으로 보였다.
        [Test]
        public void AmongThree_OnlyTheGuestThatNeverLoaded_IsLetGo([Values(1, 2)] int slow)
        {
            RoomBed bed = RoomBed.Crowd(3, opensTeams: true);
            int quick = 3 - slow;
            int slowSeat = bed.Rooms[slow].MySeat;
            int quickSeat = bed.Rooms[quick].MySeat;
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[quick].AskLoaded());
            bed.Sync();
            Assert.IsTrue(bed.HostRoom.State.IsLoaded(quickSeat));
            Assert.IsFalse(bed.HostRoom.State.IsLive, "한 사람이 아직 열지 못했다");

            bed.Run(LoadSeconds + 0.5);
            bed.Sync();

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(RoomPhase.Lobby, s.Phase, "열지 못한 경기는 거둔다");
            Assert.IsFalse(s.IsHuman(slowSeat), "못 연 손님의 자리는 비운다");
            Assert.AreEqual(RoomStatus.Closed, bed.Rooms[slow].Status);
            CollectionAssert.AreEqual(new[] { RoomEnd.SlowLoad }, bed.Logs[slow].Ends);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[quick].Status, "이미 연 손님은 방에 남는다\n" + bed.Describe());
            Assert.AreEqual(quick, s.Peer(quickSeat));
            CollectionAssert.IsEmpty(bed.Logs[quick].Ends);
            Assert.AreEqual(1, bed.HostRoom.Stats.Dropped, "내보낸 것은 하나다");
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            Assert.AreEqual(1, bed.Logs[quick].Cancels, "남은 손님도 거둔 것을 안다");
            Assert.AreEqual(2, s.PeopleCount);
            RoomBed.AssertSound(s, "하나만 내보낸 뒤");
        }

        // 여는 동안 이미 연 손님 둘이 함께 말이 없어졌다: 앞 번호를 내보내며 경기를 거둔 그 고리에서 뒤 번호의 침묵이 처음부터 다시 세어졌다
        [Test]
        public void AmongThree_GuestsThatFallSilentTogetherWhileOpening_AreLetGoTogether()
        {
            RoomBed bed = RoomBed.Crowd(3, opensTeams: true);
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskLoaded());
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskLoaded());
            bed.Sync();
            Assert.IsFalse(bed.HostRoom.State.IsLive, "방장이 아직 열지 못했다");

            bed.Kill(1, false);
            bed.Kill(2, false);
            bed.Run(SilenceSeconds - 0.5);
            Assert.AreEqual(0, bed.HostRoom.Stats.Dropped, "침묵의 한도 전에는 기다린다");
            bed.Run(1.0);

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(2, bed.HostRoom.Stats.Dropped, "둘의 침묵은 같은 때 한도를 넘는다\n" + bed.Describe());
            Assert.AreEqual(1, s.PeopleCount);
            Assert.AreEqual(RoomPhase.Lobby, s.Phase);
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            RoomBed.AssertSound(s, "둘이 사라진 뒤");
        }

        [Test]
        public void Host_ThatNeverFinishesLoading_CancelsForEveryone_AndTheRoomCanStartAgain()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Open(bed);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[Guest].AskLoaded());
            bed.Run(LoadSeconds + 1.0);
            bed.Sync();

            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[Guest].Status, "차린 손님은 방에 남는다");
            Assert.IsTrue(bed.HostRoom.State.IsHuman(GuestSeat));
            Assert.AreEqual(1, bed.Logs[RoomBed.Host].Cancels);
            Assert.AreEqual(1, bed.Logs[Guest].Cancels, "손님도 거둔 것을 안다");
            Assert.IsFalse(bed.HostRoom.State.IsReady(GuestSeat), "거둔 뒤에는 다시 준비한다");

            RoomMoves.Begin(bed);
            Assert.AreEqual(2, bed.Logs[Guest].Starts.Count);
            Assert.AreNotEqual(bed.Logs[Guest].Starts[0].Number, bed.Logs[Guest].Starts[1].Number);
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive);
        }

        [Test]
        public void Rematch_WaitsForEveryoneToLoadAgain()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[Guest].AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();

            RoomState s = bed.HostRoom.State;
            Assert.AreEqual(RoomPhase.Match, s.Phase);
            Assert.IsFalse(s.IsLive, "앞 경기에서 차렸다는 말은 새 경기로 넘어오지 않는다");
            Assert.IsFalse(s.IsLoaded(GuestSeat));
            Assert.IsFalse(s.IsLoaded(bed.HostRoom.MySeat));
            RoomMoves.Load(bed);
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive);
        }

        [Test]
        public void Loaded_IsRefused_OutsideAnOpeningMatch()
        {
            RoomBed bed = RoomBed.Pair();
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.AskLoaded(), "고르는 단계");
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.Rooms[Guest].AskLoaded());

            RoomMoves.Open(bed);
            RoomState s = bed.HostRoom.State;
            RoomSetup setup = bed.Setup();
            int number = s.Match.Number & byte.MaxValue;
            Assert.AreEqual(RoomAnswer.Ok, setup.Rules.Judge(s, RoomBed.Limits(), Guest, RoomBed.Host, RoomAsk.Loaded, number, 0));
            Assert.AreEqual(
                RoomAnswer.Stale, setup.Rules.Judge(s, RoomBed.Limits(), Guest, RoomBed.Host, RoomAsk.Loaded, (number + 1) & byte.MaxValue, 0),
                "앞 경기에서 늦게 온 말이 새 경기를 열지 못한다");

            RoomMoves.Load(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.Rooms[Guest].AskLoaded(), "결과 단계");
        }

        [Test]
        public void WithoutALoadDeadline_TheMatchFlowsAtOnce()
        {
            var bed = new RoomBed(5u);
            bed.Add(bed.Setup(setup => setup.LoadSeconds = 0.0));
            bed.Add();
            bed.Sync();
            RoomMoves.Open(bed);

            Assert.IsTrue(bed.HostRoom.State.IsLive);
            Assert.IsTrue(bed.Rooms[Guest].State.IsLive);
        }
    }
}
