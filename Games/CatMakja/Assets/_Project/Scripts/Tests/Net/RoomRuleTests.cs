using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 방 안의 일 (M2 §3.7): 각자 제 자리, 제 털, 제 팀의 AI 짝꿍, 제 준비를 정하고 방장만 코스를 고른다. 손님의 청은 방장이 검사한다:
    /// 찬 자리, 남의 것, 방장만 하는 일은 까닭과 함께 받지 않는다. 경기에 닿는 설정이 바뀌면 모두의 준비가 풀리고, 옛 설정을 보고 한 준비는 받지 않는다.
    /// </summary>
    public sealed class RoomRuleTests
    {
        private const int HostSeat = 0;
        private const int HostMateSeat = 1;
        private const int GuestSeat = 2;
        private const int GuestMateSeat = 3;

        [Test]
        public void Seat_ToAnEmptyOne_MovesThePerson_AndTheAiTakesTheOldSeat()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];
            int mate = guest.State.Mate(GuestMateSeat);

            Assert.AreEqual(RoomAnswer.Ok, guest.Can(RoomAsk.Seat, GuestMateSeat));
            Assert.AreEqual(RoomAnswer.Sent, guest.AskSeat(GuestMateSeat));
            Assert.IsTrue(guest.IsPending);
            bed.Sync();

            Assert.IsFalse(guest.IsPending);
            CollectionAssert.AreEqual(new[] { RoomAnswer.Ok }, bed.Logs[1].Answers);
            Assert.AreEqual(GuestMateSeat, guest.MySeat);
            Assert.AreEqual(mate, guest.State.Mate(GuestSeat), "자리를 맞바꾼다");
            RoomBed.AssertSound(bed.HostRoom.State, "자리를 옮긴 뒤");
        }

        [Test]
        public void Seat_OfAnotherPerson_IsTaken()
        {
            RoomBed bed = RoomBed.Pair();
            Assert.AreEqual(RoomAnswer.SeatTaken, bed.Rooms[1].AskSeat(HostSeat), "내가 쥔 상태로도 안다 (보내지 않는다)");
            Assert.AreEqual(RoomAnswer.SeatTaken, bed.HostRoom.AskSeat(GuestSeat));

            // 방의 검사를 거치지 않고 보낸 청
            RoomBed forged = RawPair(out int raw);
            forged.Ask(raw, 1, RoomAsk.Seat, HostSeat);
            forged.Run(0.2);

            Assert.AreEqual(RoomAnswer.SeatTaken, forged.Raws[raw].LastAnswer, "방장의 검사");
            Assert.AreEqual(0, forged.HostRoom.State.Peer(HostSeat));
            Assert.AreEqual(raw, forged.HostRoom.State.Peer(GuestSeat));
            Assert.AreEqual(1, forged.HostRoom.Stats.Rejected);
        }

        [Test]
        public void TwoGuests_AskingTheSameSeatAtOnce_OneGetsItAndTheOtherIsTold([Values(false, true)] bool isLaggy)
        {
            RoomBed bed = RoomBed.Crowd(3, 9u, isLaggy ? FakeLinkProfile.Lossy(0.08, 0.03, 0.2) : (FakeLinkProfile?)null);
            const int Free = 3;
            Assert.IsFalse(bed.HostRoom.State.IsHuman(Free));

            // 두 손님 모두 제 상태로는 빈 자리다
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskSeat(Free));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskSeat(Free));
            bed.Sync();

            int winner = bed.HostRoom.State.Peer(Free);
            Assert.IsTrue(winner == 1 || winner == 2, "자리의 주인 " + winner);
            int loser = 3 - winner;
            CollectionAssert.AreEqual(new[] { RoomAnswer.Ok }, bed.Logs[winner].Answers);
            CollectionAssert.AreEqual(new[] { RoomAnswer.SeatTaken }, bed.Logs[loser].Answers);
            Assert.AreNotEqual(Free, bed.Rooms[loser].MySeat);
            Assert.AreEqual(1, bed.HostRoom.Stats.Rejected);
            RoomBed.AssertSound(bed.HostRoom.State, "같은 자리를 청한 뒤");
            for (int i = 1; i < 3; i++)
            {
                Assert.IsTrue(bed.Rooms[i].State.SameAs(bed.HostRoom.State), "기기 " + i + "\n" + bed.Describe());
            }
        }

        [Test]
        public void Fur_IsEachPersonsOwn_AndDoesNotUndoAnyonesReady()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Ready(bed);

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskFur(2));
            bed.Sync();

            Assert.AreEqual(2, bed.Rooms[1].State.Fur(HostSeat));
            Assert.IsTrue(bed.HostRoom.State.IsReady(GuestSeat), "털은 그림일 뿐이다: 준비를 풀지 않는다");
            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.AskFur(3), "없는 털");
            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.AskFur(-1));
        }

        [Test]
        public void Mate_IsPickedByThePersonOnThatTeam()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];
            int free = 3 - bed.HostRoom.State.Mate(HostMateSeat) - bed.HostRoom.State.Mate(GuestMateSeat);

            Assert.AreEqual(RoomAnswer.Sent, guest.AskMate(GuestMateSeat, free));
            bed.Sync();
            Assert.AreEqual(free, bed.HostRoom.State.Mate(GuestMateSeat));

            // 남의 팀의 짝꿍, 사람이 앉은 자리, 남의 짝꿍인 고양이
            Assert.AreEqual(RoomAnswer.NotYours, guest.AskMate(HostMateSeat, free));
            Assert.AreEqual(RoomAnswer.NotYours, bed.HostRoom.AskMate(GuestMateSeat, free));
            Assert.AreEqual(RoomAnswer.NotYours, guest.AskMate(HostSeat, free));
            Assert.AreEqual(RoomAnswer.MateTaken, guest.AskMate(GuestMateSeat, bed.HostRoom.State.Mate(HostMateSeat)));
            Assert.AreEqual(RoomAnswer.Invalid, guest.AskMate(GuestMateSeat, 3));
            RoomBed.AssertSound(bed.HostRoom.State, "짝꿍을 고른 뒤");

            // 방의 검사를 거치지 않고 보낸 청
            RoomBed forged = RawPair(out int raw);
            RoomState s = forged.HostRoom.State;
            uint revision = s.Revision;
            forged.Ask(raw, 1, RoomAsk.Mate, HostMateSeat, 3 - s.Mate(HostMateSeat) - s.Mate(GuestMateSeat));
            forged.Run(0.2);
            Assert.AreEqual(RoomAnswer.NotYours, forged.Raws[raw].LastAnswer, "방장의 검사");
            forged.Ask(raw, 2, RoomAsk.Mate, GuestMateSeat, s.Mate(HostMateSeat));
            forged.Run(0.2);
            Assert.AreEqual(RoomAnswer.MateTaken, forged.Raws[raw].LastAnswer);
            forged.Ask(raw, 3, RoomAsk.Mate, GuestMateSeat, 200);
            forged.Run(0.2);
            Assert.AreEqual(RoomAnswer.Invalid, forged.Raws[raw].LastAnswer);
            Assert.AreEqual(revision, s.Revision);
            Assert.AreEqual(3, forged.HostRoom.Stats.Rejected);
        }

        [Test]
        public void Mate_HeldByASeatNobodyOwns_IsSwapped()
        {
            // 방장 혼자: AI 셋이 고양이 셋을 다 쥐고 있다. 고르면 그 고양이를 쥔 자리와 맞바꾼다.
            var bed = new RoomBed(8u);
            bed.Add();
            Room host = bed.HostRoom;
            int mine = host.State.Mate(HostMateSeat);
            int other = host.State.Mate(GuestMateSeat);

            Assert.AreEqual(RoomAnswer.Ok, host.AskMate(HostMateSeat, other));

            Assert.AreEqual(other, host.State.Mate(HostMateSeat));
            Assert.AreEqual(mine, host.State.Mate(GuestMateSeat));
            Assert.AreEqual(RoomAnswer.Ok, host.AskMate(GuestSeat, other), "사람이 없는 팀의 AI 는 방장이 고른다");
            RoomBed.AssertSound(host.State, "맞바꾼 뒤");
        }

        [Test]
        public void Ready_IsTheGuests_AndTheHostHasNone()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];

            Assert.AreEqual(RoomStartBlock.NotReady, bed.HostRoom.StartBlock);
            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(true));
            bed.Sync();
            Assert.IsTrue(bed.HostRoom.State.IsReady(GuestSeat));
            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.AskReady(true), "방장에게는 준비가 없다: 시작이 방장의 준비다");
            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(false));
            bed.Sync();

            Assert.IsFalse(bed.HostRoom.State.IsReady(GuestSeat));
            Assert.AreEqual(RoomStartBlock.NotReady, bed.HostRoom.StartBlock);
        }

        [Test]
        public void Ready_LocksThatPersonsChoices_UntilUndone()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];
            RoomMoves.Ready(bed);

            Assert.AreEqual(RoomAnswer.Locked, guest.AskSeat(GuestMateSeat));
            Assert.AreEqual(RoomAnswer.Locked, guest.AskFur(1));
            Assert.AreEqual(RoomAnswer.Locked, guest.AskMate(GuestMateSeat, 1));

            // 방의 검사를 거치지 않고 보낸 청
            RoomBed forged = RawPair(out int raw);
            forged.Ask(raw, 1, RoomAsk.Ready, 1, forged.HostRoom.State.Stamp);
            forged.Run(0.2);
            Assert.AreEqual(RoomAnswer.Ok, forged.Raws[raw].LastAnswer);
            Assert.IsTrue(forged.HostRoom.State.IsReady(GuestSeat));
            uint revision = forged.HostRoom.State.Revision;
            RoomAsk[] asks = { RoomAsk.Seat, RoomAsk.Fur, RoomAsk.Mate };
            int[] values = { GuestMateSeat, 1, GuestMateSeat };
            for (int i = 0; i < asks.Length; i++)
            {
                forged.Ask(raw, 2 + i, asks[i], values[i], 1);
                forged.Run(0.2);
                Assert.AreEqual(RoomAnswer.Locked, forged.Raws[raw].LastAnswer, "방장의 검사: " + asks[i]);
            }

            Assert.AreEqual(revision, forged.HostRoom.State.Revision);

            // 풀면 다시 고를 수 있다
            forged.Ask(raw, 9, RoomAsk.Ready, 0);
            forged.Ask(raw, 10, RoomAsk.Fur, 1);
            forged.Run(0.2);
            Assert.AreEqual(RoomAnswer.Ok, forged.Raws[raw].LastAnswer);
            Assert.AreEqual(1, forged.HostRoom.State.Fur(GuestSeat));
        }

        [Test]
        public void SettingsChange_UndoesEveryonesReady_AndChangesTheStamp([Values(0, 1, 2)] int what)
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Ready(bed);
            int stamp = bed.HostRoom.State.Stamp;
            int free = 3 - bed.HostRoom.State.Mate(HostMateSeat) - bed.HostRoom.State.Mate(GuestMateSeat);

            RoomAnswer answer = what == 0 ? bed.HostRoom.SetCourse(2)
                : what == 1 ? bed.HostRoom.AskMate(HostMateSeat, free)
                : bed.HostRoom.AskSeat(HostMateSeat);
            bed.Sync();

            Assert.AreEqual(RoomAnswer.Ok, answer);
            Assert.AreNotEqual(stamp, bed.Rooms[1].State.Stamp);
            Assert.IsFalse(bed.Rooms[1].State.IsReady(GuestSeat), "준비한 뒤에 설정이 바뀌면 다시 준비한다");
            Assert.AreNotEqual(RoomStartBlock.None, bed.HostRoom.StartBlock);
            Assert.AreNotEqual(RoomStartBlock.None, bed.HostRoom.Start(), "풀린 준비로는 시작하지 못한다");
        }

        [Test]
        public void Ready_SentWhileTheSettingsWereChanging_IsStale()
        {
            // 손님이 준비를 누른 그때 방장이 코스를 바꿨다: 준비는 옛 설정을 본 것이라 방장이 받지 않는다
            RoomBed bed = RoomBed.Pair(11u, new FakeLinkProfile { Delay = 0.1, Resend = 0.1 });
            Room guest = bed.Rooms[1];

            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(true));
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.SetCourse(4));
            bed.Sync();

            CollectionAssert.AreEqual(new[] { RoomAnswer.Stale }, bed.Logs[1].Answers);
            Assert.IsFalse(bed.HostRoom.State.IsReady(GuestSeat));
            Assert.AreEqual(4, guest.State.Course);
            Assert.AreEqual(RoomStartBlock.NotReady, bed.HostRoom.Start());

            // 새 설정을 보고 다시 준비하면 된다
            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(true));
            bed.Sync();
            Assert.IsTrue(bed.HostRoom.State.IsReady(GuestSeat));
        }

        [Test]
        public void Course_Start_AndEndMatch_AreTheHostsAlone()
        {
            RoomBed bed = RoomBed.Pair();
            Room guest = bed.Rooms[1];
            RoomMoves.Ready(bed);

            Assert.AreEqual(RoomAnswer.NotHost, guest.SetCourse(2));
            Assert.AreEqual(RoomAnswer.NotHost, guest.Can(RoomAsk.Start));
            Assert.AreEqual(RoomStartBlock.NotHost, guest.Start());
            Assert.AreEqual(RoomAnswer.NotHost, guest.EndMatch(0));

            // 방의 검사를 거치지 않고 보낸 청도 방장이 받지 않는다 (준비한 손님이 스스로 시작하려 한다)
            RoomBed forged = RawPair(out int raw);
            forged.Ask(raw, 1, RoomAsk.Ready, 1, forged.HostRoom.State.Stamp);
            forged.Run(1.0);
            Assert.AreEqual(RoomStartBlock.None, forged.HostRoom.StartBlock, "방장은 시작할 수 있는 방이다");
            uint revision = forged.HostRoom.State.Revision;
            foreach (RoomAsk ask in new[] { RoomAsk.Course, RoomAsk.Start, RoomAsk.EndMatch })
            {
                forged.Ask(raw, 10 + (int)ask, ask, 2);
                forged.Run(0.2);
                Assert.AreEqual(RoomAnswer.NotHost, forged.Raws[raw].LastAnswer, ask.ToString());
            }

            Assert.AreEqual(3, forged.HostRoom.Stats.Rejected);
            Assert.AreEqual(revision, forged.HostRoom.State.Revision);
            Assert.AreEqual(RoomPhase.Lobby, forged.HostRoom.State.Phase);
            Assert.AreEqual(RoomState.AnyCourse, forged.HostRoom.State.Course);
        }

        [Test]
        public void Course_IsOneOfTheListOrAny()
        {
            var bed = new RoomBed(12u);
            bed.Add();
            Room host = bed.HostRoom;

            Assert.AreEqual(RoomAnswer.Ok, host.SetCourse(6));
            Assert.AreEqual(6, host.State.Course);
            Assert.AreEqual(RoomAnswer.Invalid, host.SetCourse(1), "B 코스는 방에서 고르지 않는다");
            Assert.AreEqual(RoomAnswer.Invalid, host.SetCourse(8));
            Assert.AreEqual(RoomAnswer.Ok, host.SetCourse(RoomState.AnyCourse));
            Assert.AreEqual(RoomState.AnyCourse, host.State.Course);
        }

        [Test]
        public void StartBlock_OpensOnlyOneAgainstOne()
        {
            // 혼자
            var alone = new RoomBed(13u);
            alone.Add();
            Assert.AreEqual(RoomStartBlock.NeedPeople, alone.HostRoom.StartBlock);
            Assert.AreEqual(RoomStartBlock.NeedPeople, alone.HostRoom.Start());

            // 둘이 한 팀 (협동)
            RoomBed coop = RoomBed.Pair();
            Assert.AreEqual(RoomAnswer.Sent, coop.Rooms[1].AskSeat(HostMateSeat));
            coop.Sync();
            RoomMoves.Ready(coop);
            Assert.AreEqual(RoomStartBlock.ModeClosed, coop.HostRoom.StartBlock);
            Assert.AreEqual(RoomStartBlock.ModeClosed, coop.Rooms[1].StartBlock, "손님도 같은 까닭을 본다");
            Assert.AreEqual(RoomStartBlock.ModeClosed, coop.HostRoom.Start());
            Assert.AreEqual(RoomPhase.Lobby, coop.HostRoom.State.Phase);

            // 셋, 넷 (2:2)
            foreach (int people in new[] { 3, 4 })
            {
                RoomBed crowd = RoomBed.Crowd(people);
                RoomMoves.Ready(crowd);
                Assert.AreEqual(RoomStartBlock.ModeClosed, crowd.HostRoom.Start(), people + " 명");
                Assert.AreEqual(RoomPhase.Lobby, crowd.HostRoom.State.Phase);
            }

            // 1:1
            RoomBed pair = RoomBed.Pair();
            RoomMoves.Ready(pair);
            Assert.AreEqual(RoomStartBlock.None, pair.HostRoom.StartBlock);
            Assert.AreEqual(RoomStartBlock.None, pair.Rooms[1].StartBlock);
            Assert.Greater(pair.Links[0].Clock(1).Samples, 0, "지연을 잰 뒤에야 열린다");
        }

        [Test]
        public void Alerts_ComeOnlyFromTick_OncePerTick()
        {
            RoomBed bed = RoomBed.Pair();
            int changes = bed.Logs[0].Changes;

            // 손님의 청 둘이 방장의 한 Pump 에 닿는다
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskFur(1));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskFur(2));
            bed.Links[1].Flush();
            bed.Net.AdvanceTo(bed.Net.Now + RoomBed.Frame);
            double now = bed.ClockOf(0);
            bed.Links[0].Pump(now);

            Assert.AreEqual(2, bed.HostRoom.State.Fur(GuestSeat), "상태는 받는 대로 바뀐다");
            Assert.AreEqual(changes, bed.Logs[0].Changes, "알림은 Tick 이 낸다");
            bed.HostRoom.Tick(now);
            Assert.AreEqual(changes + 1, bed.Logs[0].Changes, "한 Tick 에 한 번");
            bed.HostRoom.Tick(now);
            Assert.AreEqual(changes + 1, bed.Logs[0].Changes);
        }

        [Test]
        public void Alerts_OnTheGuest_AlsoWaitForTick()
        {
            RoomBed bed = RoomBed.Pair();
            int changes = bed.Logs[1].Changes;
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskFur(1));
            bed.Links[1].Flush();
            bed.Net.AdvanceTo(bed.Net.Now + RoomBed.Frame);
            bed.Links[0].Pump(bed.ClockOf(0));
            bed.HostRoom.Tick(bed.ClockOf(0));
            bed.Links[0].Flush();
            bed.Net.AdvanceTo(bed.Net.Now + RoomBed.Frame);

            // 방장의 답이 손님의 Pump 에 닿는다: 상태는 바뀌고 알림 둘 (바뀜, 답) 은 Tick 을 기다린다
            bed.Links[1].Pump(bed.ClockOf(1));
            Assert.AreEqual(1, bed.Rooms[1].State.Fur(GuestSeat));
            Assert.IsFalse(bed.Rooms[1].IsPending);
            Assert.AreEqual(changes, bed.Logs[1].Changes, "받는 도중에 알렸다");
            Assert.AreEqual(0, bed.Logs[1].Answers.Count, "받는 도중에 답을 알렸다");
            bed.Rooms[1].Tick(bed.ClockOf(1));
            Assert.AreEqual(changes + 1, bed.Logs[1].Changes);
            CollectionAssert.AreEqual(new[] { RoomAnswer.Ok }, bed.Logs[1].Answers);
        }

        [Test]
        public void Host_ChangingManyTimesInAFrame_QueuesOnlyTheLatestState_AndLandsIt()
        {
            RoomBed bed = RoomBed.Pair();

            // 한 프레임에 링크의 한 상대 몫 (64) 보다 많이 바꾼다: 상태는 통째로 가니 그 손님에게 갈 줄에는 가장 새것 하나만 선다 (S7c).
            // 줄이 상태로 차면 같은 손님에게 갈 경기의 말이 설 자리가 없다.
            for (int i = 0; i < 150; i++)
            {
                Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskFur((i + 1) % 3));
            }

            Assert.AreEqual(1, bed.Links[RoomBed.Host].PendingReliable, "못 보낸 옛 상태는 새 상태에 밀려 나간다");
            Assert.AreEqual(0, bed.Links[RoomBed.Host].Stats.ReliableOverflowed);
            bed.Sync();

            Assert.AreEqual(bed.HostRoom.State.Revision, bed.Rooms[1].State.Revision);
            Assert.AreEqual(150 % 3, bed.Rooms[1].State.Fur(0));
            Assert.AreEqual(0, bed.Rooms[1].Stats.Broken + bed.Rooms[1].Stats.Stale);
        }

        [Test]
        public void Guest_AskingMoreThanTheLinkHolds_HearsBusy_AndEndsWithNothingPending()
        {
            // 줄이 넘치는 것만 본다: 방장이 너무 잦은 청을 가리지 않게 둔다 (그것은 Guest_AskingTooOften 이 본다)
            var bed = new RoomBed(5u);
            bed.Add(bed.Setup(s => s.AskBurst = 1000));
            bed.Add();
            bed.Sync();
            int sent = 0;
            int busy = 0;
            int last = 0;
            for (int i = 0; i < 150; i++)
            {
                int fur = 1 + (i % 2);
                RoomAnswer answer = bed.Rooms[1].AskFur(fur);
                if (answer == RoomAnswer.Sent)
                {
                    sent++;
                    last = fur;
                }
                else
                {
                    Assert.AreEqual(RoomAnswer.Busy, answer);
                    busy++;
                }
            }

            Assert.Greater(sent, 0);
            Assert.Greater(busy, 0, "전제: 줄이 넘쳤다");
            Assert.IsTrue(bed.Rooms[1].IsPending);
            bed.Sync();

            Assert.IsFalse(bed.Rooms[1].IsPending);
            Assert.AreEqual(last, bed.HostRoom.State.Fur(GuestSeat), "나간 청 가운데 마지막 것이 남는다");
            CollectionAssert.AreEqual(new[] { RoomAnswer.Ok }, bed.Logs[1].Answers, "답은 마지막 청의 것 하나다");
            Assert.AreEqual(0, bed.HostRoom.Stats.Broken + bed.HostRoom.Stats.Unknown + bed.HostRoom.Stats.Stale);
        }

        [Test]
        public void Guest_AskingTooOften_IsAnsweredBusy_AndTheOthersAreNotFloodedWithStates()
        {
            // 답을 기다리지 않고 청을 쏟아내는 손님 (고장 났거나 못된 기기): 받아 주면 청마다 모두에게 상태가 돈다. 한도를 넘는 청은 넣지 않고
            // 그 손님에게만 Busy 로 답한다 (S7c).
            RoomBed bed = RoomBed.Crowd(3, 27u);
            var burst = new RoomSetup(RoomBed.Limits(), default).AskBurst;
            const int Asks = 60;
            int applied = bed.Rooms[2].Stats.StatesApplied;
            for (int i = 0; i < Asks; i++)
            {
                bed.Ask(1, 100 + i, RoomAsk.Fur, 1 + (i % 2));

                // 전송의 창 (32) 을 넘지 않게 세 프레임에 나눠 쏟는다
                if (i % 20 == 19) bed.Step();
            }

            bed.Run(0.2);

            Assert.GreaterOrEqual(bed.HostRoom.Stats.Throttled, Asks - burst - 2);
            Assert.LessOrEqual(bed.HostRoom.Stats.Throttled, Asks - burst);
            Assert.LessOrEqual(bed.Rooms[2].Stats.StatesApplied - applied, burst + 2, "다른 손님이 받은 상태는 받아 준 청만큼이다");
            Assert.AreEqual(0, bed.HostRoom.Stats.Broken + bed.HostRoom.Stats.Stale);

            // 조금 쉬면 다시 받는다: 사람의 손은 막지 않는다
            bed.Run(2.0);
            int furBefore = bed.HostRoom.State.Fur(bed.Rooms[1].MySeat);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskFur((furBefore + 1) % 3));
            bed.Sync();
            Assert.AreEqual((furBefore + 1) % 3, bed.HostRoom.State.Fur(bed.Rooms[1].MySeat));
            Assert.AreEqual(RoomAnswer.Ok, bed.Logs[1].Answers[bed.Logs[1].Answers.Count - 1]);
        }

        [Test]
        public void GuestOutOfAsks_StillGetsLoadedAndItsFirstVoteThrough()
        {
            // 청의 몫을 다 쓴 손님 (고르는 동안 단추를 마구 눌렀다) 의 "경기를 열었다" 와 결과 뒤의 첫 뜻은 몫과 상관없이 받는다 (S7d):
            // 예전에는 Busy 로 답하고 말아, 다시 보내지 않는 손님은 여는 기한에 방에서 내보내졌다. 몫은 다시 차지 않게 둔다 (시간에 기대지 않는다).
            var bed = new RoomBed(31u);
            bed.Add(bed.Setup(s => s.AskRefillPerSecond = 0.0));
            bed.Add();
            bed.Sync();
            RoomMoves.Open(bed);
            Room guest = bed.Rooms[1];
            int burst = new RoomSetup(RoomBed.Limits(), default).AskBurst;
            for (int i = 0; i < burst + 8; i++) bed.Ask(1, 100 + i, RoomAsk.Fur, 1 + (i % 2));
            bed.Run(0.2);
            int throttled = bed.HostRoom.Stats.Throttled;
            Assert.GreaterOrEqual(throttled, 8, "전제: 몫을 다 썼다");

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskLoaded());
            Assert.AreEqual(RoomAnswer.Sent, guest.AskLoaded());
            bed.Sync();

            Assert.IsTrue(bed.HostRoom.State.IsLive, "몫이 없다고 열었다는 말을 받지 않았다\n" + bed.Describe());
            Assert.AreEqual(RoomAnswer.Ok, bed.Logs[1].Answers[bed.Logs[1].Answers.Count - 1]);
            Assert.AreEqual(throttled, bed.HostRoom.Stats.Throttled);

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();
            Assert.AreEqual(RoomAnswer.Sent, guest.AskVote(RoomVote.Again));
            bed.Sync();

            Assert.AreEqual(RoomVote.Again, bed.HostRoom.State.Vote(guest.MySeat), "몫이 없다고 결과 뒤의 첫 뜻을 받지 않았다");
            Assert.AreEqual(throttled, bed.HostRoom.Stats.Throttled);

            // 뜻을 바꾸는 것은 몫을 쓴다: 몫이 없으면 Busy 다 (손님의 방 주인이 다시 낸다)
            Assert.AreEqual(RoomAnswer.Sent, guest.AskVote(RoomVote.Follow));
            bed.Sync();
            Assert.AreEqual(RoomVote.Again, bed.HostRoom.State.Vote(guest.MySeat));
            Assert.AreEqual(RoomAnswer.Busy, bed.Logs[1].Answers[bed.Logs[1].Answers.Count - 1]);
            Assert.AreEqual(throttled + 1, bed.HostRoom.Stats.Throttled);
        }

        [Test]
        public void GuestFloodingLoadedAndVotes_DoesNotFloodTheOthersWithStates()
        {
            // 몫을 쓰지 않는 청을 쏟아 내는 못된 기기 (S7d): 열었다는 말은 한 경기에 한 번만 상태를 바꾸고 (되풀이는 그 기기에게만 답한다),
            // 뜻을 번갈아 바꾸는 것은 첫 뜻만 몫 밖이라 몫만큼만 퍼진다.
            RoomBed bed = RoomBed.Crowd(3, 33u, null, true);
            RoomMoves.Open(bed);
            int burst = new RoomSetup(RoomBed.Limits(), default).AskBurst;
            int number = bed.HostRoom.State.Match.Number;
            int applied = bed.Rooms[2].Stats.StatesApplied;
            const int Asks = 60;
            for (int i = 0; i < Asks; i++)
            {
                bed.Ask(1, 100 + i, RoomAsk.Loaded, number);
                if (i % 20 == 19) bed.Step();
            }

            bed.Run(0.2);
            Assert.AreEqual(1, bed.Rooms[2].Stats.StatesApplied - applied, "되풀이한 열었다는 말이 다른 손님에게 퍼졌다");
            Assert.AreEqual(0, bed.HostRoom.Stats.Throttled, "열었다는 말은 몫을 쓰지 않는다");

            RoomMoves.Load(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();
            applied = bed.Rooms[2].Stats.StatesApplied;
            for (int i = 0; i < Asks; i++)
            {
                bed.Ask(1, 10 + i, RoomAsk.Vote, i % 2 == 0 ? (int)RoomVote.Again : (int)RoomVote.Follow);
                if (i % 20 == 19) bed.Step();
            }

            bed.Run(0.2);
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase);
            Assert.LessOrEqual(bed.Rooms[2].Stats.StatesApplied - applied, burst + 3, "번갈아 바꾼 뜻이 몫을 넘어 퍼졌다");
            Assert.GreaterOrEqual(bed.HostRoom.Stats.Throttled, Asks - burst - 3);
        }

        [Test]
        public void OneGuestThatStoppedAcking_DoesNotKeepTheOthersFromHearingTheRoom()
        {
            // 넷이 있는 방에서 손님 3 에게 가는 길만 막혔다 (그 손님은 살아 있다: 제 말은 계속 올라온다). 방장이 한참 바꿔도 다른 손님들은
            // 새 상태를 받는다: 줄을 함께 쓰면 막힌 손님의 몫이 줄을 다 차지해 아무에게도 새 상태가 서지 못한다 (S7c).
            RoomBed bed = RoomBed.Crowd(4, 23u, opensTeams: true);
            bed.Net.Block(RoomBed.Host, 3, FakeNet.Forever);
            int fur = 0;
            for (int round = 0; round < 60; round++)
            {
                for (int i = 0; i < 5; i++)
                {
                    fur = (fur + 1) % 3;
                    Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskFur(fur));
                }

                bed.Run(0.05);
            }

            bed.Run(0.5);
            Assert.IsTrue(bed.Rooms[1].State.SameAs(bed.HostRoom.State), bed.Describe());
            Assert.IsTrue(bed.Rooms[2].State.SameAs(bed.HostRoom.State), bed.Describe());
            Assert.IsFalse(bed.Rooms[3].State.SameAs(bed.HostRoom.State), "전제: 막힌 손님은 받지 못했다");
            Assert.IsTrue(bed.HostRoom.State.IsHuman(bed.HostRoom.State.SeatOf(3)), "살아 있는 손님을 내보내지는 않는다");
            Assert.AreEqual(0, bed.Links[RoomBed.Host].Stats.ReliableOverflowed);
            Assert.LessOrEqual(bed.Links[RoomBed.Host].PendingReliable, 1, "막힌 손님에게 갈 것은 가장 새 상태 하나다");
        }

        [Test]
        public void Ask_WithTheSameNumberAgain_AnUnknownKind_OrATail_IsCountedAndDropped()
        {
            RoomBed bed = RawPair(out int raw);
            RoomStats stats = bed.HostRoom.Stats;
            bed.Ask(raw, 5, RoomAsk.Fur, 1);
            bed.Run(0.2);
            Assert.AreEqual(1, bed.HostRoom.State.Fur(GuestSeat));
            uint revision = bed.HostRoom.State.Revision;
            int answers = bed.Raws[raw].Count(RoomWire.State);
            int stale = stats.Stale;
            int unknown = stats.Unknown;
            int broken = stats.Broken;
            int rejected = stats.Rejected;

            // 같은 번호의 청이 다른 값으로 또 온다 (신뢰 있는 줄에서는 없는 일이다): 두 번 판정하지 않는다
            bed.Ask(raw, 5, RoomAsk.Fur, 2);
            bed.Run(0.2);
            Assert.AreEqual(1, bed.HostRoom.State.Fur(GuestSeat));
            Assert.AreEqual(stale + 1, stats.Stale);

            // 없는 일 (0 과 목록 뒤): 판정까지 가지 않고 번호도 쓰지 않는다
            bed.SendRaw(raw, RoomBed.Host, RoomWire.Ask, 6, 0, 2, 0);
            bed.SendRaw(raw, RoomBed.Host, RoomWire.Ask, 6, (byte)((int)RoomAsk.Gentle + 1), 2, 0);
            bed.Run(0.2);
            Assert.AreEqual(unknown + 2, stats.Unknown);

            // 꼬리가 붙은 청
            bed.SendRaw(raw, RoomBed.Host, RoomWire.Ask, 6, (byte)RoomAsk.Fur, 2, 0, 0);
            bed.Run(0.2);
            Assert.AreEqual(broken + 1, stats.Broken);

            Assert.AreEqual(1, bed.HostRoom.State.Fur(GuestSeat));
            Assert.AreEqual(revision, bed.HostRoom.State.Revision);
            Assert.AreEqual(rejected, stats.Rejected, "버린 것은 판정하지 않는다");
            Assert.AreEqual(answers, bed.Raws[raw].Count(RoomWire.State), "버린 것에는 답하지 않는다");

            // 그 번호의 바른 청은 여전히 받는다
            bed.Ask(raw, 6, RoomAsk.Fur, 2);
            bed.Run(0.2);
            Assert.AreEqual(2, bed.HostRoom.State.Fur(GuestSeat));
        }

        // 방장과, 방 규약을 거치지 않고 날것을 보내는 손님 하나 (둘째 팀의 자리에 앉는다)
        private static RoomBed RawPair(out int raw)
        {
            var bed = new RoomBed(21u);
            bed.Add();
            raw = bed.AddRaw();
            bed.Hello(raw);
            bed.Run(0.2);
            Assert.AreEqual(GuestSeat, bed.HostRoom.State.SeatOf(raw), "날것의 손님이 들어오지 못했다\n" + bed.Describe());
            return bed;
        }
    }
}
