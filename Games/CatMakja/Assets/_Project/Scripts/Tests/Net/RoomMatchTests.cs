using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 시작과 한 판 더 (M2 §3.7): 방장이 시작하면 모든 기기가 같은 경기의 조건을 받는다. 결과 뒤에 모두가 한 판 더를 고르면 새 경기가 열린다:
    /// 씨앗이 새로 나오고, 달리는 차례가 바뀌고, 턴 번호가 앞 판과 겹치지 않는다. 하나라도 방으로를 고르면 모두 방으로 돌아간다.
    /// </summary>
    public sealed class RoomMatchTests
    {
        [Test]
        public void Start_GivesEveryDeviceTheSameMatch()
        {
            RoomBed bed = RoomBed.Pair();
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskFur(1));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskFur(2));
            bed.Sync();
            RoomMoves.Begin(bed);

            Assert.AreEqual(1, bed.Logs[0].Starts.Count);
            Assert.AreEqual(1, bed.Logs[1].Starts.Count);
            Assert.AreEqual(bed.Logs[0].Starts[0].ToString(), bed.Logs[1].Starts[0].ToString());
            RoomMatch m = bed.Rooms[1].State.Match;
            Assert.AreEqual(0, m.Number);
            Assert.AreNotEqual(0u, m.Seed);
            Assert.AreEqual(0, m.FirstTurn);
            Assert.AreEqual(1, m.Level, "보통");
            Assert.IsTrue(RoomBed.Limits().HasCourse(m.Course), "아무거나는 고를 수 있는 코스 가운데서 나온다: " + m.Course);
            Assert.AreEqual(0, m.Peer(0));
            Assert.AreEqual(1, m.Fur(0));
            Assert.AreEqual(ItemKind.Yarn, m.Item(0));
            Assert.AreEqual(1, m.Peer(2));
            Assert.AreEqual(2, m.Fur(2));
            Assert.AreEqual(RoomState.NoPeer, m.Peer(1));
            Assert.AreEqual(bed.HostRoom.State.Mate(1), m.Mate(1));
            Assert.AreEqual(ItemKind.None, m.Item(1), "AI 짝꿍은 소품을 들지 않는다");
            Assert.AreNotEqual(m.Mate(1), m.Mate(3), "두 팀의 짝꿍은 다른 고양이다");
            Assert.AreEqual(1, m.PeopleOn(0));
            Assert.AreEqual(1, m.PeopleOn(1));
            Assert.AreEqual(new RollbackTuning().MinDelay, m.Delay, "지연이 없는 링크");
        }

        [Test]
        public void Match_FreezesTheRoom()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            uint revision = bed.HostRoom.State.Revision;

            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.SetCourse(2));
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.AskSeat(1));
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.Rooms[1].AskFur(1));
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.Rooms[1].AskReady(false));
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.Rooms[1].AskVote(RoomVote.Again), "경기가 끝나기 전의 한 판 더");
            Assert.AreEqual(RoomStartBlock.WrongPhase, bed.HostRoom.Start());
            bed.Ask(1, 77, RoomAsk.Ready, 0);
            bed.Run(0.2);

            Assert.AreEqual(revision, bed.HostRoom.State.Revision);
            Assert.AreEqual(1, bed.HostRoom.Stats.Rejected, "시작과 엇갈려 온 청은 받지 않는다");
            Assert.AreEqual(1, bed.Logs[0].Starts.Count);
        }

        [Test]
        public void Start_UsesThePickedCourse()
        {
            RoomBed bed = RoomBed.Pair();
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.SetCourse(4));
            bed.Sync();
            RoomMoves.Begin(bed);

            Assert.AreEqual(4, bed.Rooms[1].State.Match.Course);
            Assert.AreEqual(4, bed.Rooms[1].State.Course, "방의 고른 코스는 그대로다");
        }

        [Test]
        public void Start_PicksTheDelayFromTheMeasuredLink()
        {
            RoomBed bed = RoomBed.Pair(15u, new FakeLinkProfile { Delay = 0.1, Resend = 0.1 });
            bed.Run(2.0);
            RoomMoves.Begin(bed);

            var tuning = new RollbackTuning();
            double oneWay = bed.Links[0].Clock(1).Rtt * 0.5;
            Assert.AreEqual(0.1, oneWay, 0.03, "잰 한쪽 지연");
            Assert.AreEqual(tuning.DelayFor(oneWay), bed.Rooms[1].State.Match.Delay);
            Assert.Greater(bed.Rooms[1].State.Match.Delay, tuning.MinDelay);
        }

        [Test]
        public void Start_WaitsUntilTheLinkIsMeasured()
        {
            // 신뢰 없는 말이 하나도 건너지 못하는 링크: 방의 말 (신뢰 있는 줄) 은 오가도 지연은 재지 못한다
            RoomBed bed = RoomBed.Pair(19u, new FakeLinkProfile { Loss = 1.0, Resend = 0.05 });
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskReady(true));
            bed.Sync();

            Assert.AreEqual(0, bed.Links[0].Clock(1).Samples, "전제: 잰 적이 없다");
            Assert.AreEqual(RoomStartBlock.Measuring, bed.HostRoom.StartBlock);
            Assert.AreEqual(RoomStartBlock.None, bed.Rooms[1].StartBlock, "쟀는지는 방장만 안다");
            Assert.AreEqual(RoomStartBlock.Measuring, bed.HostRoom.Start());
            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
            Assert.AreEqual(0, bed.Logs[0].Starts.Count);

            bed.Net.SetProfile(1, new FakeLinkProfile { Delay = 0.03 });
            Assert.IsTrue(bed.RunUntil(() => bed.HostRoom.StartBlock == RoomStartBlock.None, 3.0), bed.Describe());
            Assert.AreEqual(RoomStartBlock.None, bed.HostRoom.Start());
            bed.Sync();
            Assert.AreEqual(new RollbackTuning().DelayFor(bed.Links[0].Clock(1).Rtt * 0.5), bed.Rooms[1].State.Match.Delay);
        }

        [Test]
        public void Host_WithoutASeed_CannotOpenTheRoom()
        {
            // 방의 씨앗을 잊으면 모든 방의 첫 판이 같은 판이 된다: 조용히 가지 않고 던진다. 손님의 것은 쓰이지 않는다.
            var bed = new RoomBed(23u);
            int host = bed.AddLink();
            Assert.Throws<System.ArgumentException>(() => new Room(bed.Links[host], bed.Setup(s => s.Seed = 0u)));
            Assert.IsNull(bed.Links[host].Room, "던진 방이 링크에 남았다");
            bed.Rooms[host] = new Room(bed.Links[host], bed.Setup());
            bed.Logs[host] = new RoomLog(bed.Rooms[host]);
            int guest = bed.Add(bed.Setup(s => s.Seed = 0u));
            bed.Sync();
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[guest].Status);
        }

        [Test]
        public void TwoRooms_WithDifferentSeeds_PlayDifferentFirstMatches()
        {
            var seeds = new HashSet<uint>();
            for (uint roomSeed = 1u; roomSeed <= 20u; roomSeed++)
            {
                var bed = new RoomBed(5u);
                bed.Add(bed.Setup(s => s.Seed = roomSeed));
                bed.Add();
                bed.Sync();
                RoomMoves.Begin(bed);
                Assert.AreNotEqual(0u, bed.Rooms[1].State.Match.Seed);
                Assert.IsTrue(seeds.Add(bed.Rooms[1].State.Match.Seed), "방의 씨앗 " + roomSeed);
            }
        }

        [Test]
        public void Again_ByEveryone_OpensANewMatch_WithNewSeedSwappedOrderAndNewTurns()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            RoomMoves.Again(bed);
            RoomMoves.Again(bed);

            Assert.AreEqual(RoomPhase.Match, bed.Rooms[1].State.Phase);
            List<RoomLog.Start> host = bed.Logs[0].Starts;
            List<RoomLog.Start> guest = bed.Logs[1].Starts;
            Assert.AreEqual(3, host.Count);
            Assert.AreEqual(3, guest.Count);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(host[i].ToString(), guest[i].ToString(), "경기 " + i);
                Assert.AreEqual(i, host[i].Number);
                Assert.AreEqual(i * 2, host[i].FirstTurn, "전반과 후반이 번호를 둘 쓴다");
            }

            Assert.AreNotEqual(host[0].Seed, host[1].Seed);
            Assert.AreNotEqual(host[1].Seed, host[2].Seed);
            Assert.AreNotEqual(host[0].Seed, host[2].Seed);
            Assert.AreEqual(1 - host[0].FirstTeam, host[1].FirstTeam, "달리는 차례가 바뀐다");
            Assert.AreEqual(host[0].FirstTeam, host[2].FirstTeam);
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                Assert.AreEqual(RoomVote.None, bed.HostRoom.State.Vote(seat), "새 경기는 뜻을 지운다");
            }
        }

        [Test]
        public void Again_WaitsForEveryone()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.Rooms[1].State.Phase);

            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Again));
            bed.Sync();

            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase, "방장이 아직 고르지 않았다");
            Assert.AreEqual(RoomVote.Again, bed.HostRoom.State.Vote(2), "방장의 화면이 상대의 뜻을 본다");
            Assert.AreEqual(1, bed.Logs[1].Starts.Count);
            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.AskVote(RoomVote.None));
        }

        [Test]
        public void Lobby_ByAnyone_TakesEveryoneBack_AndReadyStartsOver([Values(false, true)] bool isHostWhoLeaves)
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(0));
            bed.Sync();

            if (isHostWhoLeaves)
            {
                Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Again));
                bed.Sync();
                Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Lobby));
            }
            else
            {
                Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
                Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Lobby));
            }

            bed.Sync();

            Assert.AreEqual(RoomPhase.Lobby, bed.Rooms[1].State.Phase);
            Assert.IsFalse(bed.HostRoom.State.IsReady(2), "앞 판의 준비는 남지 않는다");
            Assert.AreEqual(RoomStartBlock.NotReady, bed.HostRoom.Start());
            Assert.AreEqual(1, bed.Logs[0].Starts.Count);
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.AskVote(RoomVote.Again), "방에서는 한 판 더가 없다");

            // 방에서 다시 준비하고 시작하면 다음 번호의 경기다
            RoomMoves.Begin(bed);
            Assert.AreEqual(1, bed.Rooms[1].State.Match.Number);
            Assert.AreEqual(2, bed.Rooms[1].State.Match.FirstTurn);
        }

        [Test]
        public void TurnNumbers_NeverRepeatTheLastMatch_AcrossTheWrap()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            var seeds = new HashSet<uint> { bed.HostRoom.State.Match.Seed };
            int last = bed.HostRoom.State.Match.FirstTurn;
            for (int n = 1; n <= 130; n++)
            {
                RoomMoves.Again(bed);
                RoomMatch m = bed.Rooms[1].State.Match;
                Assert.AreEqual(n, m.Number);
                Assert.AreEqual((n * 2) % 256, m.FirstTurn);
                Assert.AreNotEqual(last, m.FirstTurn);
                Assert.AreNotEqual((last + 1) % 256, m.FirstTurn, "앞 판의 후반과도 다르다");
                Assert.IsTrue(seeds.Add(m.Seed), "씨앗이 되풀이됐다: 경기 " + n);
                last = m.FirstTurn;
            }

            Assert.AreEqual(131, bed.Logs[1].Starts.Count);
        }

        [Test]
        public void AnyCourse_DrawsFromTheWholeList()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            var drawn = new HashSet<int> { bed.HostRoom.State.Match.Course };
            for (int n = 0; n < 40; n++)
            {
                RoomMoves.Again(bed);
                drawn.Add(bed.HostRoom.State.Match.Course);
            }

            CollectionAssert.AreEquivalent(new[] { 0, 2, 4, 6 }, drawn);
        }
    }
}
