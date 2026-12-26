using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 시리즈 (M2 S7a, D4·D5): 한 팀에 사람이 둘이면 3판 2선승이고 판마다 달리는 사람이 바뀐다. 형식 (몇째 판, 달릴 자리, 승수) 은 방장이 정해 상태에 싣고,
    /// 누가 나가든 모든 기기에서 같다. 접힌 판은 같은 판 번호로 다시 한다. 방으로 돌아가면 시리즈는 버린다.
    /// </summary>
    public sealed class RoomSeriesTests
    {
        // 자리는 들어온 차례로 0, 2, 1, 3 이다 (팀을 번갈아 채운다): 넷이면 팀 0 = 기기 0·2, 팀 1 = 기기 1·3
        private const int LoadSeconds = 20;

        [Test]
        public void TwoOnTwo_IsABestOfThree_AndBothPeopleOfATeamRunWithinTwoGames([Values(5u, 6u, 7u)] uint seed)
        {
            RoomBed bed = Four(seed);
            RoomMoves.Begin(bed);

            RoomMatch m = bed.HostRoom.State.Match;
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
            Assert.AreEqual(0, m.Game);
            Assert.AreEqual(RoomMatch.Undecided, m.Winner);
            int[] first = Runners(m);
            AssertRunners(bed, "첫 판");

            End(bed, 0);
            Assert.IsFalse(m.IsSeriesOver);
            Assert.AreEqual(0, m.Winner);
            Assert.AreEqual(1, m.Wins(0));
            Again(bed);
            Assert.AreEqual(1, m.Game);
            Assert.AreEqual(1, m.Number, "경기 번호는 판마다 오른다");
            int[] second = Runners(m);
            AssertRunners(bed, "둘째 판");
            for (int team = 0; team < RoomState.TeamCount; team++)
            {
                Assert.AreNotEqual(first[team], second[team], "팀 " + team + " 에서 같은 사람이 두 판을 이어 달린다");
            }

            End(bed, 1);
            Assert.IsFalse(m.IsSeriesOver, "1 대 1");
            Again(bed);
            Assert.AreEqual(2, m.Game);
            CollectionAssert.AreEqual(first, Runners(m), "셋째 판은 첫 판의 사람이 다시 달린다");

            End(bed, 1);
            Assert.IsTrue(m.IsSeriesOver);
            Assert.AreEqual(1, m.Wins(0));
            Assert.AreEqual(2, m.Wins(1));
            Assert.AreEqual(1, m.Winner);
            for (int i = 0; i < bed.Rooms.Count; i++)
            {
                Assert.IsTrue(bed.Rooms[i].State.Match.IsSeriesOver, "기기 " + i);
                Assert.AreEqual(2, bed.Rooms[i].State.Match.Wins(1), "기기 " + i);
            }

            // 끝난 시리즈 뒤의 한 판 더는 새 시리즈다
            Again(bed);
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
            Assert.AreEqual(0, m.Game);
            Assert.AreEqual(0, m.Wins(0) + m.Wins(1));
            Assert.AreEqual(3, m.Number);
            for (int i = 0; i < bed.Rooms.Count; i++)
            {
                Assert.AreEqual(4, bed.Logs[i].Starts.Count, "기기 " + i);
                for (int n = 0; n < 4; n++) Assert.AreEqual(bed.Logs[0].Starts[n].ToString(), bed.Logs[i].Starts[n].ToString(), "기기 " + i + " 의 경기 " + n);
            }
        }

        [Test]
        public void Sweep_EndsTheSeriesAfterTwoGames()
        {
            RoomBed bed = Four(8u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;

            End(bed, 1);
            Again(bed);
            End(bed, 1);

            Assert.IsTrue(m.IsSeriesOver);
            Assert.AreEqual(1, m.Game, "둘째 판에서 끝났다");
            Assert.AreEqual(2, m.Wins(1));
            Assert.AreEqual(0, m.Wins(0));
        }

        [Test]
        public void TwoAgainstOne_IsABestOfThree_AndTheLonePersonRunsEveryGame()
        {
            // 사람 셋: 팀 0 = 기기 0·2, 팀 1 = 기기 1 과 AI. D5 의 글자 그대로 사람이 둘인 팀이 있으니 3판 2선승이다.
            RoomBed bed = RoomBed.Crowd(3, 9u, opensTeams: true);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            Assert.AreEqual(2, m.PeopleOn(0));
            Assert.AreEqual(1, m.PeopleOn(1));
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
            int lone = bed.Rooms[1].MySeat;
            var ran = new HashSet<int>();

            for (int game = 0; game < RoomMatch.SeriesGames; game++)
            {
                Assert.AreEqual(game, m.Game);
                Assert.AreEqual(lone, m.Runner(1), "혼자인 사람은 매 판 달린다");
                ran.Add(m.Peer(m.Runner(0)));
                AssertRunners(bed, "판 " + game);
                End(bed, game % 2);
                if (!m.IsSeriesOver) Again(bed);
            }

            Assert.IsTrue(m.IsSeriesOver);
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, ran, "사람이 둘인 팀의 두 사람이 모두 달렸다");
        }

        [Test]
        public void Coop_IsABestOfThree_AgainstTwoAi_ThatTakeTurnsToo()
        {
            RoomBed bed = Coop();
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            Assert.AreEqual(2, m.PeopleOn(0));
            Assert.AreEqual(0, m.PeopleOn(1));
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
            int[] first = Runners(m);
            Assert.AreEqual(1, RoomState.TeamOf(first[1]), "AI 팀도 제 자리가 달린다");

            End(bed, 0);
            Again(bed);
            Assert.AreNotEqual(first[0], m.Runner(0), "두 사람이 번갈아 달린다");
            Assert.AreNotEqual(first[1], m.Runner(1), "AI 둘도 번갈아 달린다");
            End(bed, 0);
            Assert.IsTrue(m.IsSeriesOver);
            Assert.AreEqual(0, m.Winner);
        }

        // 협동의 AI 수준 (M2 S7b): 방장만, 방 단계에서만 고르고, 협동으로 시작한 경기에만 실린다. 손님도 같은 값을 받는다.
        [Test]
        public void Gentle_IsTheHostsChoice_AndOnlyACoopMatchCarriesIt()
        {
            RoomBed bed = Coop();
            Room host = bed.HostRoom;
            Room guest = bed.Rooms[1];
            RoomLimits limits = RoomBed.Limits();
            Assert.AreNotEqual(limits.Level, limits.GentleLevel);
            Assert.IsTrue(host.State.IsCoop);
            Assert.IsFalse(host.State.IsGentle);

            Assert.AreEqual(RoomAnswer.NotHost, guest.SetGentle(true));
            RoomMoves.Ready(bed);
            int stamp = host.State.Stamp;
            Assert.AreEqual(RoomAnswer.Ok, host.SetGentle(true));
            Assert.AreEqual(RoomAnswer.Ok, host.SetGentle(true), "같은 값은 아무것도 바꾸지 않는다");
            bed.Run(0.5);
            Assert.IsTrue(guest.State.IsGentle, "손님도 같은 값을 받는다");
            Assert.AreNotEqual(stamp, host.State.Stamp, "방의 조건이 바뀌었다: 준비가 풀린다");
            Assert.IsFalse(host.State.IsReady(host.State.SeatOf(1)));

            RoomMoves.Begin(bed);
            Assert.AreEqual(limits.GentleLevel, host.State.Match.Level);
            Assert.AreEqual(limits.GentleLevel, guest.State.Match.Level);
            Assert.AreEqual(RoomAnswer.WrongPhase, host.SetGentle(false), "경기 중에는 바꾸지 않는다");
            Assert.AreEqual(0, guest.Stats.Broken);

            // 시리즈의 다음 판도 같은 수준이다
            End(bed, 0);
            Again(bed);
            Assert.AreEqual(limits.GentleLevel, guest.State.Match.Level);
        }

        [Test]
        public void Gentle_DoesNotTouchAMatchBetweenPeople()
        {
            RoomBed bed = RoomBed.Pair();
            Room host = bed.HostRoom;
            Assert.IsFalse(host.State.IsCoop);
            Assert.AreEqual(RoomAnswer.Ok, host.SetGentle(true));
            bed.Sync();
            RoomMoves.Begin(bed);
            Assert.AreEqual(RoomBed.Limits().Level, host.State.Match.Level, "사람끼리 겨루는 경기의 AI 는 늘 보통이다");
            Assert.AreEqual(RoomBed.Limits().Level, bed.Rooms[1].State.Match.Level);
            Assert.AreEqual(0, bed.Rooms[1].Stats.Broken);
        }

        [Test]
        public void OneAgainstOne_IsStillOneGame()
        {
            RoomBed bed = RoomBed.Pair();
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            Assert.AreEqual(RoomMatch.SingleGame, m.Games);
            Assert.AreEqual(bed.HostRoom.MySeat, m.Runner(0));
            Assert.AreEqual(bed.Rooms[1].MySeat, m.Runner(1));

            End(bed, 1);
            Assert.IsTrue(m.IsSeriesOver);
            Again(bed);
            Assert.AreEqual(0, m.Game);
            Assert.AreEqual(0, m.Wins(1), "한 판 더는 새 경기다");
            Assert.AreEqual(RoomMatch.SingleGame, m.Games);
        }

        [Test]
        public void VoidedGame_IsPlayedAgain_WithTheSameNumberAndRunners()
        {
            RoomBed bed = Four(10u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);
            Again(bed);
            int[] runners = Runners(m);
            uint seed = m.Seed;

            End(bed, RoomMatch.Voided);
            Assert.AreEqual(RoomPhase.Result, bed.Rooms[3].State.Phase);
            Assert.AreEqual(RoomMatch.Voided, bed.Rooms[3].State.Match.Winner);
            Assert.AreEqual(1, m.Wins(0));
            Assert.AreEqual(0, m.Wins(1), "접힌 판은 누구의 승도 아니다");
            Again(bed);

            Assert.AreEqual(1, m.Game, "같은 판을 다시 한다");
            CollectionAssert.AreEqual(runners, Runners(m), "달릴 차례를 잃지 않는다");
            Assert.AreNotEqual(seed, m.Seed, "씨앗은 새로 나온다");
            Assert.AreEqual(RoomMatch.Undecided, m.Winner);
        }

        [Test]
        public void Lobby_DropsTheSeries_AndTheNextStartIsANewOne()
        {
            RoomBed bed = Four(11u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskVote(RoomVote.Lobby));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);

            RoomMoves.Begin(bed);

            Assert.AreEqual(0, m.Game);
            Assert.AreEqual(0, m.Wins(0), "방으로 돌아가면 시리즈를 버린다");
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
        }

        // 도중에 나감: 달리는 사람, 막는 사람, 쉬는 사람. 방의 형식은 길이도 판 번호도 그대로고, 남은 사람이 매 판 달린다. 모든 기기가 같은 것을 본다.
        [Test]
        public void SomeoneLeavingMidSeries_KeepsTheFormat_OnEveryDevice([Values(0, 1, 2)] int who, [Values(false, true)] bool isSilent)
        {
            RoomBed bed = Four(12u + (uint)who);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;

            // 전반에 팀 FirstTeam 이 달린다: 그 팀의 달리는 사람, 상대 팀의 한 사람 (막는다), 달리는 팀의 다른 사람 (쉰다)
            int running = m.FirstTeam;
            int seat = who == 0 ? m.Runner(running) : (who == 1 ? m.Runner(1 - running) : m.Runner(running) ^ 1);
            int device = m.Peer(seat);
            if (device == RoomBed.Host)
            {
                // 방장은 나가면 방이 닫힌다: 같은 구실의 손님으로 본다 (팀을 바꿔 본다)
                seat = who == 1 ? m.Runner(1 - running) ^ 1 : (who == 0 ? m.Runner(1 - running) : seat ^ 1);
                device = m.Peer(seat);
            }

            Assert.AreNotEqual(RoomBed.Host, device);
            int team = RoomState.TeamOf(seat);
            if (isSilent)
            {
                bed.Kill(device, false);
                Assert.IsTrue(bed.RunUntil(() => bed.HostRoom.State.PeopleCount == 3, 15.0), bed.Describe());
            }
            else
            {
                bed.Rooms[device].Leave();
                bed.Links[device].Close();
                bed.Frozen[device] = true;
            }

            bed.Sync();
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, "나가도 경기는 흐른다");
            Assert.AreEqual(device, m.Peer(seat), "경기의 조건은 그대로다 (감독이 그 자리를 대신한다)");
            Assert.IsFalse(bed.HostRoom.State.IsHuman(seat));

            End(bed, 1 - team);
            Again(bed);

            Assert.AreEqual(RoomMatch.SeriesGames, m.Games, "길이는 시리즈가 시작될 때 굳는다");
            Assert.AreEqual(1, m.Game);
            Assert.AreEqual(1, m.Wins(1 - team));
            Assert.AreEqual(seat ^ 1, m.Runner(team), "남은 사람이 달린다");
            Assert.AreEqual(1, m.PeopleOn(team));
            AssertRunners(bed, "나간 뒤의 판");
            End(bed, 1 - team);
            Assert.IsTrue(m.IsSeriesOver);
            for (int i = 0; i < bed.Rooms.Count; i++)
            {
                if (i == device) continue;
                Assert.IsTrue(bed.Rooms[i].State.SameAs(bed.HostRoom.State), "기기 " + i + "\n" + bed.Describe());
                Assert.AreEqual(2, bed.Logs[i].Starts.Count, "기기 " + i);
                Assert.AreEqual(bed.Logs[0].Starts[1].ToString(), bed.Logs[i].Starts[1].ToString(), "기기 " + i);
            }
        }

        [Test]
        public void SomeoneLeavingAtTheResult_DoesNotHoldTheNextGame()
        {
            RoomBed bed = Four(15u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Again));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase, "한 사람이 아직 고르지 않았다");

            bed.Rooms[3].Leave();
            bed.Links[3].Close();
            bed.Frozen[3] = true;
            bed.Sync();

            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, "남은 모두가 한 판 더를 골랐다");
            Assert.AreEqual(1, m.Game);
            Assert.AreEqual(RoomState.NoPeer, m.Peer(3), "새 판의 조건에는 나간 사람이 없다");
            Assert.AreEqual(bed.Rooms[1].MySeat, m.Runner(1));
        }

        [Test]
        public void SomeoneLeavingWhileOpening_CancelsTheGame_AndDropsTheSeries()
        {
            var bed = new RoomBed(16u, 4, RoomState.SeatsPerTeam);
            for (int i = 0; i < 4; i++)
            {
                bed.Add(bed.Setup(s => s.LoadSeconds = LoadSeconds));
                bed.Sync();
            }

            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);

            // 둘째 판을 여는 중에 (아직 아무도 열었다고 하지 않았다) 한 사람이 나간다
            for (int i = 1; i < 4; i++) Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[i].AskVote(RoomVote.Again));
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.AreEqual(1, m.Game);
            Assert.IsFalse(bed.HostRoom.State.IsLive);
            bed.Rooms[2].Leave();
            bed.Links[2].Close();
            bed.Frozen[2] = true;
            bed.Sync();

            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase, "열기 전에 사람이 빠진 경기는 거둔다");
            for (int i = 0; i < 4; i++)
            {
                if (i != 2) Assert.AreEqual(1, bed.Logs[i].Cancels, "기기 " + i);
            }

            // 다시 시작하면 새 시리즈다: 팀 0 은 사람이 하나가 됐지만 팀 1 은 아직 둘이다
            RoomMoves.Begin(bed);
            Assert.AreEqual(0, m.Game);
            Assert.AreEqual(0, m.Wins(0), "거둔 시리즈의 승수가 남지 않는다");
            Assert.AreEqual(RoomMatch.SeriesGames, m.Games);
            Assert.AreEqual(bed.HostRoom.MySeat, m.Runner(0));
        }

        [Test]
        public void EndMatch_TakesOnlyTheHostsWord_AndOnlyAWinnerThatCanBe()
        {
            RoomBed bed = Four(17u);
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.EndMatch(0), "방에서는 끝낼 경기가 없다");
            RoomMoves.Begin(bed);
            uint revision = bed.HostRoom.State.Revision;

            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.EndMatch(RoomMatch.Voided + 1));
            Assert.AreEqual(RoomAnswer.Invalid, bed.HostRoom.EndMatch(-1));
            Assert.AreEqual(RoomAnswer.NotHost, bed.Rooms[1].EndMatch(1));

            // 손님이 규약을 지나쳐 제 팀이 이겼다고 날것으로 보낸다
            for (int winner = 0; winner <= RoomMatch.Voided; winner++) bed.Ask(1, 40 + winner, RoomAsk.EndMatch, winner);
            bed.Run(0.3);

            Assert.AreEqual(revision, bed.HostRoom.State.Revision);
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.AreEqual(0, bed.HostRoom.State.Match.Wins(0) + bed.HostRoom.State.Match.Wins(1));
            Assert.AreEqual(3, bed.HostRoom.Stats.Rejected);

            End(bed, 1);
            Assert.AreEqual(RoomAnswer.WrongPhase, bed.HostRoom.EndMatch(1), "한 판을 두 번 끝내지 않는다");
            Assert.AreEqual(1, bed.HostRoom.State.Match.Wins(1));
        }

        // 방장이 보내는 상태의 시리즈 칸이 앞뒤가 맞지 않으면 받지 않는다 (악의적이거나 망가진 방장)
        [TestCase(RoomPhase.Match, 3, 0, 0, 0, RoomMatch.Undecided, 0, 2, true, TestName = "Series_첫판")]
        [TestCase(RoomPhase.Match, 3, 2, 1, 1, RoomMatch.Undecided, 1, 3, true, TestName = "Series_셋째판")]
        [TestCase(RoomPhase.Match, 3, 1, 1, 0, RoomMatch.Undecided, 1, 2, true, TestName = "Series_둘째판")]
        [TestCase(RoomPhase.Result, 3, 1, 2, 0, 0, 0, 2, true, TestName = "Series_두판에끝")]
        [TestCase(RoomPhase.Result, 3, 2, 1, 2, 1, 0, 2, true, TestName = "Series_셋째판에끝")]
        [TestCase(RoomPhase.Result, 3, 1, 1, 0, RoomMatch.Voided, 0, 2, true, TestName = "Series_접힌판")]
        [TestCase(RoomPhase.Result, 1, 0, 0, 1, 1, 0, 2, true, TestName = "Series_한판의끝")]
        [TestCase(RoomPhase.Match, 3, 2, 2, 0, RoomMatch.Undecided, 0, 2, false, TestName = "Series_끝난뒤에흐른다")]
        [TestCase(RoomPhase.Match, 3, 3, 2, 1, RoomMatch.Undecided, 0, 2, false, TestName = "Series_넷째판")]
        [TestCase(RoomPhase.Match, 5, 0, 0, 0, RoomMatch.Undecided, 0, 2, false, TestName = "Series_없는길이")]
        [TestCase(RoomPhase.Match, 3, 0, 0, 0, RoomMatch.Undecided, 2, 0, false, TestName = "Series_팀이바뀐자리")]
        [TestCase(RoomPhase.Result, 3, 1, 2, 2, 0, 0, 2, false, TestName = "Series_둘다이겼다")]
        [TestCase(RoomPhase.Result, 3, 2, 3, 0, 0, 0, 2, false, TestName = "Series_세번이겼다")]
        [TestCase(RoomPhase.Result, 3, 1, 0, 2, 0, 0, 2, false, TestName = "Series_진팀이이겼다")]
        [TestCase(RoomPhase.Result, 3, 2, 2, 1, 1, 0, 2, false, TestName = "Series_끝난뒤에한판더")]
        [TestCase(RoomPhase.Result, 3, 1, 1, 0, RoomMatch.Undecided, 0, 2, false, TestName = "Series_결과에이긴팀이없다")]
        [TestCase(RoomPhase.Result, 3, 1, 2, 0, RoomMatch.Voided, 0, 2, false, TestName = "Series_끝난시리즈가접혔다")]
        [TestCase(RoomPhase.Result, 3, 0, 1, 0, 3, 0, 2, false, TestName = "Series_없는팀이이겼다")]
        [TestCase(RoomPhase.Result, 1, 0, 1, 1, 1, 0, 2, false, TestName = "Series_한판에둘다이겼다")]
        public void State_WithASeriesThatCannotBe_IsDropped(RoomPhase phase, int games, int game, int winsA, int winsB, int winner, int runnerA, int runnerB, bool isSound)
        {
            // 2:2 의 방: 날것의 방장 (0), 방을 가진 손님 (1), 나머지 둘은 이름뿐이다
            var bed = new RoomBed(18u, 4, RoomState.SeatsPerTeam);
            int host = bed.AddRaw();
            int guest = bed.Add();
            var state = new RoomState { Revision = 1u };
            state.SetHuman(0, host, 0);
            state.SetHuman(1, 2, 0);
            state.SetHuman(2, guest, 0);
            state.SetHuman(3, 3, 0);
            var bytes = new byte[96];
            Send(bed, bytes, state, guest);
            Room room = bed.Rooms[guest];
            Assert.AreEqual(RoomStatus.Joined, room.Status);

            state.Revision = 2u;
            state.Phase = phase;
            state.Match.Number = game;
            state.Match.Seed = 99u;
            state.Match.Course = 2;
            state.Match.Level = 1;
            state.Match.FirstTurn = game * 2;
            state.Match.Delay = 2;
            for (int seat = 0; seat < RoomState.SeatCount; seat++) state.Match.SetSeat(seat, state.Peer(seat), 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeries(games, game, winsA, winsB, winner);
            state.Match.SetRunner(0, runnerA);
            state.Match.SetRunner(1, runnerB);
            Send(bed, bytes, state, guest);

            Assert.AreEqual(isSound ? 2u : 1u, room.State.Revision);
            Assert.AreEqual(isSound ? 0 : 1, room.Stats.Broken);
            if (isSound) Assert.IsTrue(room.State.SameAs(state), "쓴 것과 읽은 것이 같다");
            else Assert.AreEqual(0, bed.Logs[guest].Starts.Count);
        }

        [Test]
        public void SeriesFields_ThatDiffer_MakeTwoStatesDiffer()
        {
            var a = new RoomState { Phase = RoomPhase.Match };
            var b = new RoomState { Phase = RoomPhase.Match };
            Assert.IsTrue(a.SameAs(b));

            b.Match.SetSeries(RoomMatch.SeriesGames, 0, 0, 0, RoomMatch.Undecided);
            Assert.IsFalse(a.SameAs(b), "길이");
            a.Match.SetSeries(RoomMatch.SeriesGames, 1, 1, 0, RoomMatch.Undecided);
            b.Match.SetSeries(RoomMatch.SeriesGames, 1, 0, 1, RoomMatch.Undecided);
            Assert.IsFalse(a.SameAs(b), "승수");
            b.Match.SetSeries(RoomMatch.SeriesGames, 1, 1, 0, RoomMatch.Undecided);
            Assert.IsTrue(a.SameAs(b));
            b.Match.SetRunner(0, 1);
            Assert.IsFalse(a.SameAs(b), "달리는 자리");
        }

        // 손실과 지연이 있는 링크에서 시리즈를 끝까지: 판마다 모든 기기가 같은 조건을 받는다
        [Test]
        public void Series_OverALossyLink_GivesEveryDeviceTheSameGames([Values(3, 4)] int devices)
        {
            RoomBed bed = RoomBed.Crowd(devices, 61u, FakeLinkProfile.Lossy(0.06, 0.02, 0.05), opensTeams: true);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            int games = 0;
            var ran = new HashSet<int>();
            for (int series = 0; series < 3; series++)
            {
                while (true)
                {
                    games++;
                    for (int team = 0; team < RoomState.TeamCount; team++) ran.Add(m.Peer(m.Runner(team)));
                    AssertRunners(bed, "시리즈 " + series + " 판 " + m.Game);
                    End(bed, (games + series) % 2);
                    bool isOver = m.IsSeriesOver;
                    Again(bed);
                    if (isOver) break;
                }

                Assert.AreEqual(devices, ran.Count, "시리즈 " + series + ": 모두 한 번은 달렸다");
                ran.Clear();
            }

            for (int i = 1; i < devices; i++)
            {
                Assert.AreEqual(games + 1, bed.Logs[i].Starts.Count, "기기 " + i);
                for (int n = 0; n <= games; n++) Assert.AreEqual(bed.Logs[0].Starts[n].ToString(), bed.Logs[i].Starts[n].ToString(), "기기 " + i + " 의 경기 " + n);
            }
        }

        // 따르는 사람 (S7c): 그 판이 제 기기에서 접혔거나 혼자 끝낸 사람은 결과를 보지 못했다. 막지도 끌지도 않고 남들이 고른 대로 간다.
        [Test]
        public void Follower_NeitherBlocksNorPulls_AndEntersTheNextGameWithTheOthers()
        {
            RoomBed bed = Four(31u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);

            // 기기 3 의 판은 도중에 접혔다: 방 화면으로 먼저 가 있다
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[3].AskVote(RoomVote.Follow));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase, "따르는 사람은 남들을 방으로 끌지 않는다");
            Assert.AreEqual(1, m.Wins(0), "시리즈는 그대로다");

            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Again));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase, "결과를 본 방장이 아직 고르지 않았다");
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();

            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, "결과를 본 사람이 모두 고르면 열린다: 따르는 사람을 기다리지 않는다");
            Assert.AreEqual(1, m.Game, "시리즈의 다음 판이다");
            Assert.AreEqual(1, m.Wins(0));
            Assert.AreEqual(4, m.PeopleOn(0) + m.PeopleOn(1), "따르는 사람도 다음 판의 사람이다");
            for (int i = 0; i < bed.Rooms.Count; i++) Assert.AreEqual(2, bed.Logs[i].Starts.Count, "기기 " + i + " 도 다음 판을 연다");
        }

        [Test]
        public void Follower_GoesToTheRoom_WhenSomeoneWhoSawTheResultChoosesTheRoom()
        {
            RoomBed bed = Four(32u);
            RoomMoves.Begin(bed);
            End(bed, 1);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[3].AskVote(RoomVote.Follow));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase);

            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskVote(RoomVote.Lobby));
            bed.Sync();

            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
            for (int i = 0; i < bed.Rooms.Count; i++) Assert.AreEqual(1, bed.Logs[i].Starts.Count, "기기 " + i);
        }

        [Test]
        public void EveryoneFollowing_GoesBackToTheRoom_SoNobodyIsStuck()
        {
            // 결과를 본 사람이 하나도 없다 (방장은 혼자 끝냈고 손님의 판은 접혔다): 고를 사람이 없으니 방으로 돌아간다
            RoomBed bed = Coop();
            RoomMoves.Begin(bed);
            End(bed, RoomMatch.Voided);
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Follow));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase, "방장이 아직 고를 수 있다");

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Follow));
            bed.Sync();

            Assert.AreEqual(RoomPhase.Lobby, bed.HostRoom.State.Phase);
            Assert.AreEqual(RoomPhase.Lobby, bed.Rooms[1].State.Phase);
        }

        [Test]
        public void VoidedGame_IsReplayedUnderTheSameNumber_WhenTheOnesWhoChooseAskAgain_AndTheFollowersComeAlong()
        {
            // 셋째 판 없이 1 대 0 에서 방장 쪽이 접혔다: 접힘 창에서 "다시 하기" 를 고른 사람들이 그 판을 다시 열고, 혼자 끝낸 사람 (따른다) 도 함께 간다
            RoomBed bed = Four(33u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);
            Again(bed);
            Assert.AreEqual(1, m.Game);
            int[] runners = Runners(m);

            End(bed, RoomMatch.Voided);
            Assert.AreEqual(RoomMatch.Voided, m.Winner);
            Assert.AreEqual(1, m.Wins(0) + m.Wins(1), "접힌 판은 세지 않는다");
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskVote(RoomVote.Follow));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[2].AskVote(RoomVote.Again));
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[3].AskVote(RoomVote.Follow));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Result, bed.HostRoom.State.Phase);
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();

            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
            Assert.AreEqual(1, m.Game, "같은 판 번호로 다시 한다");
            Assert.AreEqual(1, m.Wins(0));
            CollectionAssert.AreEqual(runners, Runners(m), "달리는 사람도 그 판 그대로다");
            Assert.AreEqual(2, m.Number, "경기 번호는 오른다 (씨앗과 턴 번호가 새것이다)");
            for (int i = 0; i < bed.Rooms.Count; i++) Assert.AreEqual(3, bed.Logs[i].Starts.Count, "기기 " + i);
        }

        [Test]
        public void EveryoneAgain_WhileTheHostIsMeasuringAGuestAfresh_StillOpensTheNextGame()
        {
            // 손님의 시계가 한 번 튀어 (잠든 사이 선 시계) 방장이 모아 둔 표본을 비웠다. 바로 그때 모두가 한 판 더를 냈다:
            // 예전에는 "지연을 못 쟀다" 며 방으로 돌려보내 시리즈를 버렸다. 잰 적이 있으면 앞의 값으로 연다 (S7c).
            RoomBed bed = Four(34u);
            RoomMoves.Begin(bed);
            RoomMatch m = bed.HostRoom.State.Match;
            End(bed, 0);
            for (int i = 1; i < bed.Rooms.Count; i++) Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[i].AskVote(RoomVote.Again));
            bed.Sync();

            // 손님 1 이 멎고 (날아가는 진짜 묶음이 없게), 왕복이 음수가 되는 묶음 하나가 닿는다
            bed.Frozen[1] = true;
            bed.Run(0.5);
            var bytes = new byte[64];
            var w = new NetWriter(bytes);
            w.Byte(Wire.Head(Wire.LinkLayer, Wire.LinkProbe));
            w.Long((long)(bed.ClockOf(1) * 1e6) + 1L);
            w.Long((long)((bed.Now + 5000.0) * 1e6));
            w.Int(0);
            Assert.AreEqual(NetSendResult.Sent, bed.Channels[1].Send(RoomBed.Host, NetDelivery.Unreliable, w.AsSpan()));
            bed.Channels[1].Flush();
            bed.Net.AdvanceTo(bed.Now + RoomBed.Frame);
            bed.Links[RoomBed.Host].Pump(bed.Now);
            Assert.AreEqual(0, bed.Links[RoomBed.Host].Clock(1).Samples, "전제: 방장이 손님 1 의 표본을 비웠다");

            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));

            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, "시리즈를 버리지 않는다");
            Assert.AreEqual(1, m.Game);
            Assert.AreEqual(1, m.Wins(0));
        }

        private static RoomBed Four(uint seed)
        {
            return RoomBed.Crowd(4, seed, opensTeams: true);
        }

        // 협동: 손님이 방장의 팀으로 옮겨 앉는다. 상대 편은 AI 둘이다.
        private static RoomBed Coop()
        {
            var bed = new RoomBed(19u, RoomRules.OpenPeople, RoomState.SeatsPerTeam);
            bed.Add();
            bed.Add();
            bed.Sync();
            Assert.AreEqual(RoomAnswer.Sent, bed.Rooms[1].AskSeat(1));
            bed.Sync();
            Assert.AreEqual(1, bed.Rooms[1].MySeat);
            return bed;
        }

        private static void End(RoomBed bed, int winner)
        {
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(winner), bed.Describe());
            bed.Sync();
        }

        // 방에 남은 모두가 한 판 더를 고르고 새 판을 연다
        private static void Again(RoomBed bed)
        {
            for (int i = 1; i < bed.Rooms.Count; i++)
            {
                Room room = bed.Rooms[i];
                if (room == null || room.Status != RoomStatus.Joined || bed.Frozen[i]) continue;
                Assert.AreEqual(RoomAnswer.Sent, room.AskVote(RoomVote.Again), "기기 " + i);
            }

            bed.Sync();
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase, bed.Describe());
            RoomMoves.Load(bed);
        }

        private static int[] Runners(RoomMatch m)
        {
            return new[] { m.Runner(0), m.Runner(1) };
        }

        // 달리는 자리는 제 팀의 자리고, 팀에 사람이 있으면 사람이다. 모든 기기가 같은 자리를 안다.
        private static void AssertRunners(RoomBed bed, string what)
        {
            RoomMatch m = bed.HostRoom.State.Match;
            for (int team = 0; team < RoomState.TeamCount; team++)
            {
                int seat = m.Runner(team);
                Assert.AreEqual(team, RoomState.TeamOf(seat), what + ": 팀 " + team + " 의 달리는 자리 " + seat);
                if (m.PeopleOn(team) > 0) Assert.AreNotEqual(RoomState.NoPeer, m.Peer(seat), what + ": 사람이 있는 팀에서 AI 가 달린다");
                for (int i = 1; i < bed.Rooms.Count; i++)
                {
                    Room room = bed.Rooms[i];
                    if (room == null || room.Status != RoomStatus.Joined || bed.Frozen[i]) continue;
                    Assert.AreEqual(seat, room.State.Match.Runner(team), what + ": 기기 " + i + " 가 아는 달리는 자리");
                    Assert.AreEqual(m.Game, room.State.Match.Game, what + ": 기기 " + i + " 가 아는 판 번호");
                }
            }
        }

        private static void Send(RoomBed bed, byte[] bytes, RoomState state, int to)
        {
            NetWriter w = Forged.Room(bytes, RoomWire.State);
            w.Byte(0);
            w.Byte((int)RoomAnswer.Ok);
            state.Write(ref w);
            Assert.AreEqual(NetSendResult.Sent, bed.Channels[RoomBed.Host].Send(to, NetDelivery.Reliable, bytes.AsSpan(0, w.Length)));
            bed.Channels[RoomBed.Host].Flush();
            bed.Run(0.2);
        }
    }
}
