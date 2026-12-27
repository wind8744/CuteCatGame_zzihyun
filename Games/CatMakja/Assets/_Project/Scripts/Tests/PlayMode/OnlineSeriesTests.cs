using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 사람 2–4명의 온라인 시리즈 (M2 S7a, D4·D5): 가짜 방 서비스 위의 화면 없는 기기들이 진짜 방, 진짜 감독, 진짜 시뮬로 시리즈를 끝까지 한다.
    /// 2:2, 2 대 1+AI, 협동 (2 대 AI) 에서 판마다 모든 기기의 확정 해시와 방의 시리즈 상태가 같고, 사람이 둘인 팀의 두 사람이 모두 달린다.
    /// 도중에 누가 나가도 (달리는 사람, 막는 사람, 쉬는 사람, 여는 중) 남은 기기들은 같은 판을 끝까지 하고 시리즈를 잇는다.
    /// 씬은 열지 않는다: 화면이 넷·협동에서 도는지는 AutoDuelTests 가 본다.
    /// </summary>
    public sealed class OnlineSeriesTests
    {
        public enum Shape
        {
            TwoOnTwo,
            TwoOnOne,
            Coop,
        }

        public enum Role
        {
            Runner,
            Blocker,
            Rester,
        }

        private const float Tick = 1f / 60f;
        private const double StepSeconds = 1.0 / 60.0;
        private const double ClockStride = 311.25;
        private const double GameSeconds = 420.0;
        private const double RoomSeconds = 30.0;
        private const float LeaveAt = 2f;
        private const uint RoomSeed = 20261226u;
        private const int MeasuredSteps = 240;

        private readonly List<RoomPeer> _peers = new List<RoomPeer>();
        private readonly List<bool> _gone = new List<bool>();
        private FakeRoomService _service;
        private long _frames;

        private double Now => _frames * StepSeconds;
        private RoomPeer Host => _peers[0];

        [TearDown]
        public void ReleasePeers()
        {
            foreach (RoomPeer peer in _peers) peer.Release();
            _peers.Clear();
            _gone.Clear();
            _service = null;
            _frames = 0;
        }

        [Test]
        public void Series_GoesToTheEnd_WithTheSameHashesAndSeriesOnEveryDevice([Values] Shape shape, [Values] bool isLossy)
        {
            Meet(shape, 3u + (uint)shape, isLossy);
            StartFirst();
            RoomMatch series = Host.Room.State.Match;
            Assert.AreEqual(RoomMatch.SeriesGames, series.Games, "한 팀에 사람이 둘이면 3판 2선승이다");
            var ran = new HashSet<int>();
            var hashes = new HashSet<uint>();
            int games = 0;

            while (true)
            {
                Assert.AreEqual(games, Host.Room.State.Match.Number);
                PlayGame("판 " + games);
                OnlinePlan plan = Host.Plans[games];
                for (int team = 0; team < OnlinePlan.TeamCount; team++)
                {
                    if (plan.PeopleOn(team) > 0) ran.Add(plan.Owner(plan.Runner(team)));
                }

                Assert.IsTrue(hashes.Add(AssertSameGame("판 " + games)), "앞 판과 같은 판이다");
                games++;
                Assert.LessOrEqual(games, RoomMatch.SeriesGames);
                if (series.IsSeriesOver) break;
                Again("판 " + games);
            }

            Assert.GreaterOrEqual(games, 2);
            Assert.AreEqual(series.WinsNeeded, Math.Max(series.Wins(0), series.Wins(1)));
            Assert.AreEqual(_peers.Count, ran.Count, "모든 사람이 한 번은 달렸다");
            TestContext.WriteLine("[series] " + shape + (isLossy ? " (손실)" : string.Empty) + ": " + games + " 판, " + series.Wins(0) + ":" + series.Wins(1) + ", 걸음 " + _frames);
        }

        [Test]
        public void SomeoneLeavingMidGame_LeavesTheRestOnTheSameGame_AndTheSeriesGoesOn([Values] Role role, [Values] bool isSilent)
        {
            Meet(Shape.TwoOnTwo, 21u + (uint)role, false);
            StartFirst();
            OnlinePlan plan = Host.Plans[0];

            // 방장이 아닌 사람 가운데 그 구실을 하는 사람과 그 반을 찾는다 (방장이 나가면 방이 닫힌다: 다른 시험이 본다)
            int half = 0;
            int place = PlaceOf(plan, role, half);
            if (plan.Owner(place) == 0)
            {
                half = 1;
                place = PlaceOf(plan, role, half);
            }

            int device = plan.Owner(place);
            Assert.AreNotEqual(0, device);
            int wanted = half;
            RunUntil(() => Everyone(p => p.IsPlaying && p.Match.Half == wanted && p.Match.Stage == MatchStage.Run && p.Match.StageTime > LeaveAt), GameSeconds, "달리는 중 (반 " + half + ")");

            // 그 사람이 정말 그 구실을 하고 있다: 쉬는 사람은 판에 없고, 달리는 사람은 달리는 자리에, 막는 사람은 판 위의 다른 자리에 있다
            int cat = _peers[device].Match.PlayerCat;
            if (role == Role.Rester)
            {
                Assert.AreEqual(MatchSeat.Absent, cat, "쉬는 사람이 판 위에 있다");
            }
            else if (role == Role.Runner)
            {
                Assert.AreEqual(OnlinePlan.RunnerSeat, cat, "달리는 사람이 달리는 자리에 없다");
            }
            else
            {
                Assert.AreNotEqual(MatchSeat.Absent, cat, "막는 사람이 판에 없다");
                Assert.AreNotEqual(OnlinePlan.RunnerSeat, cat, "막는 사람이 달리는 자리에 있다");
            }

            var sessions = new List<RollbackSession>();
            var stalls = new List<int>();
            for (int i = 0; i < _peers.Count; i++)
            {
                if (i == device) continue;
                sessions.Add(_peers[i].Match.Session);
                stalls.Add(_peers[i].Match.Session.Stats.Stalls);
            }

            int seat = _peers[device].Match.PlayerCat;
            Drop(device, isSilent);
            if (role != Role.Rester)
            {
                // 판 위의 사람이 나가면 그 반이 끝나기 전에 모든 기기가 안다 (AI 가 이어받은 프레임에 알림이 온다): 중계가 그 고양이의 이름을 부른다
                RunUntil(() => Everyone(p => p.Match.IsAnyoneGone) || !Everyone(p => p.Match.Half == wanted && p.Match.Stage == MatchStage.Run), GameSeconds, "나간 것의 알림");
                foreach (RoomPeer peer in Live())
                {
                    Assert.IsTrue(peer.Match.IsAnyoneGone, "그 반이 끝나도록 나간 것을 알리지 않았다\n" + Describe());
                    Assert.AreEqual(seat, peer.Match.GoneCat, "나간 사람이 서 있던 판 위의 자리");
                    Assert.AreEqual(OnlinePlan.TeamOfPlace(place) != peer.Match.MyTeam, peer.Match.IsRivalGone, "상대 편이 나갔을 때만 상대가 나갔다고 한다");
                }
            }

            PlayGame("나간 판");

            uint first = AssertSameGame("나간 판");
            foreach (RoomPeer peer in Live())
            {
                if (role != Role.Rester) Assert.IsTrue(peer.Match.IsAnyoneGone, "판 위의 사람이 나간 것을 알린다");
                Assert.IsFalse(peer.Match.IsAlone);
            }

            if (role == Role.Rester)
            {
                // 쉬는 사람은 입력 자리가 아니다: 말없이 사라져도 그 반에서 아무도 멈추지 않는다
                for (int i = 0; i < sessions.Count; i++) Assert.AreEqual(stalls[i], sessions[i].Stats.Stalls, "쉬는 사람이 나가자 멈췄다");
            }

            RoomMatch series = Host.Room.State.Match;
            Assert.AreEqual(3, Host.Room.State.PeopleCount);
            Assert.AreEqual(RoomMatch.SeriesGames, series.Games);
            Assert.IsFalse(series.IsSeriesOver);
            int team = OnlinePlan.TeamOfPlace(place);

            // 시리즈는 남은 셋이 잇는다: 나간 사람의 팀에서는 남은 사람이 매 판 달린다
            var seen = new HashSet<uint> { first };
            for (int game = 1; !series.IsSeriesOver; game++)
            {
                Again("판 " + game);
                Assert.AreEqual(game, series.Game);
                Assert.AreEqual(place ^ 1, series.Runner(team), "남은 사람이 달린다");
                PlayGame("판 " + game);
                Assert.IsTrue(seen.Add(AssertSameGame("판 " + game)));
                foreach (RoomPeer peer in Live()) Assert.IsFalse(peer.Match.IsAnyoneGone, "새 판에는 나간 사람이 없다");
            }
        }

        [Test]
        public void GuestWhoseLineIsClogged_IsCutWhenTheNextTurnCannotReachIt_AndTheRestPlayOn()
        {
            // 막힌 손님 하나의 온 길을 한 번에 본다 (S7d): 그 손님에게 가는 신뢰 줄이 찼다 → 빠지면 안 되는 말 (후반의 차림) 을 싣지 못한다 →
            // 방장의 링크가 그 손님을 끊는다 → 세션이 그 자리를 AI 에 넘긴다 → 방이 그 자리를 비운다 → 남은 셋이 같은 판을 끝내고 시리즈를 잇는다.
            // 말이 없어서 내보내는 길 (방의 SilenceSeconds, 세션의 GraceSeconds) 보다 먼저, 차림을 보내는 바로 그때 끊는다.
            const int FillerKind = 63;
            Meet(Shape.TwoOnTwo, 77u, false);
            StartFirst();
            OnlinePlan plan = Host.Plans[0];
            int place = PlaceOf(plan, Role.Runner, 1);
            if (plan.Owner(place) == 0) place = PlaceOf(plan, Role.Blocker, 1);
            int device = plan.Owner(place);
            Assert.AreNotEqual(0, device);
            int seat = Host.Room.State.SeatOf(device);
            RunUntil(() => Host.IsPlaying && Host.Match.Half == 0 && Host.Match.Stage == MatchStage.Swap, GameSeconds, "방장의 교대 카드");

            // 그 손님의 망이 멎었다 (앱은 살아 있다: 전송은 끊김을 한참 뒤에야 안다). 방장의 줄에 그 손님 몫의 말이 쌓여 찬다.
            long blockedAt = _frames;
            _service.NetOf(Host.Entry.Code).BlockBoth(device, FakeNet.Forever);
            _peers[device].IsFrozen = true;
            _gone[device] = true;
            int filler = 0;
            for (int round = 0; round < 8; round++)
            {
                while (filler < 1000 && Host.Link.SendRoom(device, Host.Link.BeginRoom(FillerKind))) filler++;
                StepOnce();
            }

            Assert.GreaterOrEqual(filler, new LinkTuning().OutboxCapacity, "전제: 그 손님의 몫을 다 채웠다");
            Assert.IsFalse(Host.Link.SendRoom(device, Host.Link.BeginRoom(FillerKind)), "전제: 줄이 찼다");
            Assert.IsTrue(Host.Link.IsConnected(device), "전제: 방의 말이 밀린 것만으로는 끊지 않는다");
            Assert.AreEqual(0, Host.Link.Stats.Clogged);
            Assert.AreEqual(4, Host.Room.State.PeopleCount);
            Assert.AreEqual(MatchStage.Swap, Host.Match.Stage, "전제: 후반의 차림은 아직 보내지 않았다");

            RunUntil(() => !Host.Link.IsConnected(device), RoomSeconds, "막힌 손님을 끊기");
            Assert.AreEqual(1, Host.Link.Stats.Clogged, "차림을 싣지 못해서가 아니라 다른 까닭으로 끊겼다\n" + Describe());
            double took = (_frames - blockedAt) * StepSeconds;
            Assert.Less(took, RoomRig.Kit.Feel.SwapSeconds + 0.5, "차림을 보내는 그때 끊지 않았다");
            RunUntil(() => Host.Room.State.PeopleCount == 3, 1.0, "방이 그 자리를 비우기");
            Assert.IsFalse(Host.Room.State.IsHuman(seat));
            Assert.AreEqual(1, Host.Room.Stats.Departed, "채널이 알린 나감으로 다룬다");
            Assert.AreEqual(0, Host.Room.Stats.Dropped, "방의 기한으로 내보낸 것이 아니다");

            // 후반은 그 자리를 AI 가 맡아 남은 셋이 같은 판을 본다. 다른 손님은 끊기지 않았다.
            PlayGame("막힌 판");
            AssertSameGame("막힌 판");
            Assert.AreEqual(1, Host.Link.Stats.Clogged, "멀쩡한 손님까지 끊었다");
            foreach (RoomPeer peer in Live())
            {
                Assert.IsTrue(peer.Match.IsAnyoneGone, "끊긴 사람의 자리를 AI 가 이었다고 알리지 않았다\n" + Describe());
                Assert.IsFalse(peer.Match.IsAlone);
            }

            RoomMatch series = Host.Room.State.Match;
            Assert.AreEqual(RoomMatch.SeriesGames, series.Games);
            Assert.AreEqual(1, series.Wins(0) + series.Wins(1), "끝까지 함께한 판은 센다");
            Again("다음 판");
            Assert.AreEqual(1, series.Game);
            PlayGame("다음 판");
            AssertSameGame("다음 판");
        }

        [Test]
        public void SomeoneWhoNeverOpensTheNextGame_IsLetGo_AndTheRestStartANewSeries()
        {
            Meet(Shape.TwoOnTwo, 31u, false);
            StartFirst();
            PlayGame("첫 판");
            AssertSameGame("첫 판");

            // 둘째 판을 여는 중: 한 기기가 열지 못한 채 나간다 (앱을 껐다)
            _peers[2].LoadSeconds = double.PositiveInfinity;
            foreach (RoomPeer peer in Live()) peer.Room.AskVote(RoomVote.Again);
            RunUntil(() => Host.Room.State.Phase == RoomPhase.Match && Host.Plans.Count == 2, RoomSeconds, "둘째 판의 시작");
            RunUntil(() => Everyone(p => p == _peers[2] || p.Match != null), RoomSeconds, "판을 차린 셋");
            Assert.IsFalse(Host.Room.State.IsLive, "한 사람이 아직 열지 못했다");
            Drop(2, false);
            RunUntil(() => Everyone(p => p.Room.State.Phase == RoomPhase.Lobby && p.Match == null), RoomSeconds, "거둔 경기");
            foreach (RoomPeer peer in Live()) Assert.AreEqual(1, peer.Cancels);

            // 남은 셋 (팀 0 은 방장 혼자, 팀 1 은 둘) 이 다시 시작한다: 새 시리즈의 첫 판이다
            StartFirst();
            RoomMatch series = Host.Room.State.Match;
            Assert.AreEqual(0, series.Game);
            Assert.AreEqual(0, series.Wins(0) + series.Wins(1), "거둔 시리즈의 승수가 남았다");
            Assert.AreEqual(RoomMatch.SeriesGames, series.Games);
            PlayGame("새 시리즈의 첫 판");
            AssertSameGame("새 시리즈의 첫 판");
        }

        // 넷이 달리는 턴 (셋은 판 위에, 한 사람은 쉰다) 의 꾸준한 프레임: 손실이 있는 링크에서 되감아 가며 돌아도 할당하지 않는다.
        // 사람 여럿을 훑는 길 (나간 사람 살피기, 소품 받아 적기, 쉬는 기기의 세션) 이 프레임마다 도는 곳이다.
        [Test]
        public void TwoOnTwo_SteadyRunFrames_AllocateNothing_OnAnyDevice()
        {
            Meet(Shape.TwoOnTwo, 41u, true);
            StartFirst();
            RunUntil(() => Everyone(p => p.IsPlaying && p.Match.Stage == MatchStage.Run && p.Match.StageTime > LeaveAt), GameSeconds, "달리는 중");
            int resting = 0;
            int rollbacks = 0;
            foreach (RoomPeer peer in _peers)
            {
                if (peer.Match.PlayerCat == MatchSeat.Absent) resting++;
                rollbacks -= peer.Match.Session.Stats.Rollbacks;
            }

            Assert.AreEqual(1, resting, "전제: 한 사람이 쉰다");
            TestDelegate step = StepOnce;
            for (int i = 0; i < MeasuredSteps; i++) step();

            int allocating = 0;
            for (int i = 0; i < MeasuredSteps; i++)
            {
                if (Allocations(step) > 0) allocating++;
            }

            foreach (RoomPeer peer in _peers) rollbacks += peer.Match.Session.Stats.Rollbacks;
            Assert.IsTrue(Everyone(p => p.Match.Stage == MatchStage.Run), "재는 동안 턴이 끝났다");
            Assert.AreEqual(0, allocating, "할당한 프레임의 수 (" + MeasuredSteps + " 프레임 가운데)");
            Assert.Greater(rollbacks, 20, "재는 동안 되감기가 거의 없었다");
        }

        // 방을 열고 모두 들어와 자리를 잡는다. 털은 기기 번호로 돌려 쓴다 (넷이면 같은 털이 둘 나온다).
        private void Meet(Shape shape, uint seed, bool isLossy)
        {
            int people = shape == Shape.TwoOnTwo ? 4 : (shape == Shape.TwoOnOne ? 3 : 2);
            OnlineKitAsset kit = RoomRig.Kit;
            _service = new FakeRoomService(seed);
            for (int i = 0; i < people; i++)
            {
                var setup = new RoomSetup(RoomPlans.LimitsOf(kit.Menu, kit.Furs, ItemKind.Yarn), new RoomIdentity(1u, 2u, 1))
                {
                    Seed = RoomSeed + seed,
                    Fur = i % kit.Furs.Count,
                    Rules = new RoomRules { MaxPeople = people, MaxPerTeam = RoomState.SeatsPerTeam },
                };
                var peer = new RoomPeer(setup, kit.BuildConfig, kit.Feel) { People = people, Pick = (ItemKind)(1 + (i % 5)) };
                _peers.Add(peer);
                _gone.Add(false);
                if (i == 0) peer.Create(_service);
                else peer.Join(_service, Host.Entry.Code);
                int count = i + 1;
                RunUntil(() => peer.IsJoined && Host.Room.State.PeopleCount == count && peer.Room.State.PeopleCount == count, RoomSeconds, "기기 " + i + " 의 입장");
            }

            if (shape == Shape.Coop)
            {
                Assert.AreEqual(RoomAnswer.Sent, _peers[1].Room.AskSeat(1));
                RunUntil(() => Host.Room.State.PeopleOn(0) == 2 && _peers[1].Room.MySeat == 1, RoomSeconds, "같은 팀으로 옮기기");
            }

            if (!isLossy) return;
            FakeNet net = _service.NetOf(Host.Entry.Code);
            for (int i = 1; i < people; i++) net.SetProfile(i, FakeLinkProfile.Lossy(0.04 + (0.01 * i), 0.012, 0.04));
        }

        // 손님들이 준비하고 방장이 시작한다. 모두가 그 경기의 차림을 받을 때까지 돌린다.
        private void StartFirst()
        {
            int plans = Host.Plans.Count;
            for (int i = 1; i < _peers.Count; i++)
            {
                if (!_gone[i]) Assert.AreEqual(RoomAnswer.Sent, _peers[i].Room.AskReady(true), "기기 " + i);
            }

            RunUntil(() => Host.Room.StartBlock == RoomStartBlock.None, RoomSeconds, "시작할 수 있는 방 (" + Host.Room.StartBlock + ")");
            Assert.AreEqual(RoomStartBlock.None, Host.Room.Start());
            RunUntil(() => Everyone(p => p.Plans.Count > plans), RoomSeconds, "시작 알림");
        }

        // 결과에서 남은 모두가 한 판 더를 고른다. 새 판의 차림이 모두에게 올 때까지 돌린다.
        private void Again(string what)
        {
            int plans = Host.Plans.Count;
            foreach (RoomPeer peer in Live()) Assert.AreNotEqual(RoomAnswer.Busy, peer.Room.AskVote(RoomVote.Again), what);
            RunUntil(() => Everyone(p => p.Plans.Count > plans), RoomSeconds, what + " 의 시작 알림");
        }

        // 남은 모든 기기가 결과까지 가고 방이 결과 단계가 될 때까지
        private void PlayGame(string what)
        {
            RunUntil(() => Everyone(p => p.Match != null && (p.Match.Stage == MatchStage.Result || p.Match.IsFolded) && p.Room.State.Phase == RoomPhase.Result), GameSeconds, what + " 의 결과");
        }

        // 남은 모든 기기가 같은 판을 봤다: 두 반의 확정 해시, 이긴 팀, 방의 상태 (시리즈의 자리). 그 판의 지문 (두 해시) 을 돌려준다.
        private uint AssertSameGame(string what)
        {
            OnlineDirector host = Host.Match;
            RoomMatch series = Host.Room.State.Match;
            Assert.IsFalse(host.IsFolded, what + ": 방장의 판이 접혔다 (" + host.FoldReason + ")");
            Assert.AreNotEqual(0u, host.EndHash(0), what);
            Assert.AreNotEqual(0u, host.EndHash(1), what);
            Assert.AreNotEqual(host.EndHash(0), host.EndHash(1), what + ": 두 반이 같은 해시다");
            Assert.AreEqual(host.WinnerTeam, series.Winner, what + ": 방이 아는 이긴 팀");
            for (int i = 1; i < _peers.Count; i++)
            {
                if (_gone[i]) continue;
                RoomPeer peer = _peers[i];
                string who = what + " 기기 " + i;
                Assert.IsFalse(peer.Match.IsFolded, who + " 의 판이 접혔다 (" + peer.Match.FoldReason + ")");
                Assert.AreEqual(host.EndHash(0), peer.Match.EndHash(0), who + " 전반의 해시");
                Assert.AreEqual(host.EndHash(1), peer.Match.EndHash(1), who + " 후반의 해시");
                Assert.AreEqual(host.WinnerTeam, peer.Match.WinnerTeam, who + " 가 아는 이긴 팀");
                Assert.AreEqual(peer.Match.MyTeam == host.WinnerTeam, peer.Match.PlayerWon, who);
                Assert.IsTrue(peer.Room.State.SameAs(Host.Room.State), who + " 의 방 상태");
                RoomMatch theirs = peer.Room.State.Match;
                Assert.AreEqual(series.Game, theirs.Game, who);
                Assert.AreEqual(series.Wins(0), theirs.Wins(0), who);
                Assert.AreEqual(series.Wins(1), theirs.Wins(1), who);
                Assert.AreEqual(series.Runner(0), theirs.Runner(0), who);
                Assert.AreEqual(series.Runner(1), theirs.Runner(1), who);
                Assert.AreEqual(Host.Plans.Count, peer.Plans.Count, who + " 가 받은 차림의 수");
            }

            return host.EndHash(0) ^ (host.EndHash(1) * 31u);
        }

        // 2:2 의 그 반에서 그 구실을 하는 방의 자리: 달리는 사람, 막는 사람 (방장이 아닌 쪽), 쉬는 사람 (달리는 사람의 짝)
        private static int PlaceOf(OnlinePlan plan, Role role, int half)
        {
            int running = plan.RunningTeam(half);
            if (role == Role.Runner) return plan.Runner(running);
            if (role == Role.Rester) return plan.Runner(running) ^ 1;
            int blocker = plan.PlaceAt(running, OnlinePlan.BlockerSeat);
            return plan.Owner(blocker) == 0 ? plan.PlaceAt(running, OnlinePlan.MateSeat) : blocker;
        }

        // 그 기기가 방을 떠난다: 나간다고 말하고 나가거나 (isSilent 가 아니면), 말없이 사라진다 (앱이 죽었다)
        private void Drop(int device, bool isSilent)
        {
            _gone[device] = true;
            if (isSilent)
            {
                _peers[device].IsFrozen = true;
                _service.NetOf(Host.Entry.Code).Kill(device, false);
            }
            else
            {
                _peers[device].Leave();
                _peers[device].IsFrozen = true;
            }
        }

        private IEnumerable<RoomPeer> Live()
        {
            for (int i = 0; i < _peers.Count; i++)
            {
                if (!_gone[i]) yield return _peers[i];
            }
        }

        private bool Everyone(Func<RoomPeer, bool> isSo)
        {
            for (int i = 0; i < _peers.Count; i++)
            {
                if (!_gone[i] && !isSo(_peers[i])) return false;
            }

            return true;
        }

        private void RunUntil(Func<bool> isDone, double maxSeconds, string what)
        {
            long limit = _frames + (long)(maxSeconds / StepSeconds);
            while (!isDone())
            {
                if (_frames >= limit) Assert.Fail("기다리다 넘었다: " + what + "\n" + Describe());
                StepOnce();
            }
        }

        // 한 걸음: 시계가 가고, 서비스가 나르고, 기기들이 돈다 (기기의 시계는 저마다 다른 데서 센다)
        private void StepOnce()
        {
            _frames++;
            _service.AdvanceTo(Now);
            for (int i = 0; i < _peers.Count; i++) _peers[i].Step(Tick, Now + (i * ClockStride));
        }

        // 그 일이 낸 GC 할당의 수 (UnityEngine.TestTools 의 Is.AllocatingGCMemory 가 재는 것과 같은 길)
        private static int Allocations(TestDelegate work)
        {
            UnityEngine.Profiling.Recorder recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            try
            {
                work();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }

            return recorder.sampleBlockCount;
        }

        private string Describe()
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < _peers.Count; i++)
            {
                RoomPeer p = _peers[i];
                text.Append("기기 ").Append(i).Append(_gone[i] ? " (나감)" : string.Empty);
                if (p.Room != null) text.Append(" 방 ").Append(p.Room.State.Phase).Append(" 사람 ").Append(p.Room.State.PeopleCount).Append(" 판 ").Append(p.Room.State.Match.Game);
                if (p.Match != null)
                {
                    text.Append(" 경기 반 ").Append(p.Match.Half).Append(' ').Append(p.Match.Stage).Append(' ').Append(p.Match.StageTime.ToString("0.0"))
                        .Append(p.Match.IsFolded ? " 접힘 " + p.Match.FoldReason : string.Empty).Append(p.Match.IsStalled ? " 멈춤" : string.Empty);
                }

                text.Append('\n');
            }

            return text.ToString();
        }
    }
}
