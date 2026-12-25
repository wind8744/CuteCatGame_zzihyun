using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.AutoDuel;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 자동 대전의 러너 (M2 S5a) 를 한 프로세스 안에서 본다: 방장은 진짜 씬 위의 기기 (앱에서 도는 것과 같은 SceneBoard), 손님은 화면 없는 기기이고
    /// 둘 사이는 이 컴퓨터 안의 진짜 UDP 소켓이다. 따로 뜬 프로세스 둘이 하는 일 (방 → 준비 → 경기 → 한 판 더 → 판정) 을 가상의 시계로 빨리 걷는다.
    /// 프로세스가 둘인 진짜 실행은 빌드한 앱으로 한다 (마일스톤 문서의 S5a 절).
    /// </summary>
    public sealed class AutoDuelTests : GameSceneTestBase
    {
        private const uint RoomSeed = 20261225u;
        private const float Tick = 1f / 60f;
        private const double StepSeconds = 1.0 / 60.0;
        private const double GuestClockOffset = 500.5;
        private const int StepsPerYield = 120;
        private const int MaxSteps = 60 * 900;
        private const double ShortMeetSeconds = 6.0;
        private const double RealMeetSeconds = 2.0;

        private SceneBoard _scene;
        private BareBoard _bare;
        private DuelPeer _host;
        private DuelPeer _guest;
        private long _steps;

        private double Now => _steps * StepSeconds;

        [TearDown]
        public void CloseEverything()
        {
            _host?.Stop(DuelVerdict.Error, "teardown");
            _guest?.Stop(DuelVerdict.Error, "teardown");
            _bare?.Release();
            _host = null;
            _guest = null;
            _bare = null;
            _scene = null;
            TransportChannel.CloseAll();
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫히지 않은 소켓이 남았다");
        }

        [UnityTest]
        public IEnumerator TwoPeers_PlayEveryMatchToTheResult_AndAgreeOnEveryHalf()
        {
            yield return Meet(2, 0.0, false);
            yield return RunUntil(() => _host.IsDone && _guest.IsDone, "두 기기의 끝");

            Assert.AreEqual(DuelVerdict.Pass, _host.Verdict, Tail(_host));
            Assert.AreEqual(DuelVerdict.Pass, _guest.Verdict, Tail(_guest));
            var hostResults = _host.Report.LinesOf("result");
            var guestResults = _guest.Report.LinesOf("result");
            Assert.AreEqual(2, hostResults.Count);
            Assert.AreEqual(2, guestResults.Count);
            for (int i = 0; i < hostResults.Count; i++)
            {
                foreach (string name in new[] { "match", "seed", "course", "delay", "hash0", "hash1" })
                {
                    Assert.AreEqual(DuelReport.ValueOf(hostResults[i], name), DuelReport.ValueOf(guestResults[i], name), "판 " + i + " 의 " + name);
                }

                Assert.AreNotEqual("00000000", DuelReport.ValueOf(hostResults[i], "hash0"), "확정 해시가 없다");
                Assert.AreNotEqual("00000000", DuelReport.ValueOf(hostResults[i], "hash1"), "확정 해시가 없다");
                Assert.AreNotEqual(DuelReport.ValueOf(hostResults[i], "won"), DuelReport.ValueOf(guestResults[i], "won"), "이긴 쪽이 둘이거나 없다");
                Assert.AreEqual("0", DuelReport.ValueOf(hostResults[i], "alone"));
                Assert.AreEqual("0", DuelReport.ValueOf(hostResults[i], "gone"));
                Assert.AreNotEqual(DuelReport.ValueOf(hostResults[i], "item"), DuelReport.ValueOf(guestResults[i], "item"), "두 손이 다른 소품을 고른다");
                Assert.AreEqual(DuelReport.ValueOf(hostResults[i], "item"), DuelReport.ValueOf(guestResults[i], "rival"), "고른 소품이 건너가지 않았다");
            }

            Assert.AreNotEqual(DuelReport.ValueOf(hostResults[0], "hash1"), DuelReport.ValueOf(hostResults[1], "hash1"), "두 판이 같은 판이다");
            var halves = _host.Report.LinesOf("half");
            Assert.AreEqual(4, halves.Count, "판마다 반 둘을 적는다");
            for (int i = 0; i < halves.Count; i++)
            {
                Assert.Greater(int.Parse(DuelReport.ValueOf(halves[i], "frames")), 60, halves[i]);
                Assert.AreEqual(DuelReport.ValueOf(halves[i], "end"), DuelReport.ValueOf(hostResults[i / 2], "hash" + (i % 2)), "결과의 해시가 그 반의 확정 해시가 아니다");
            }

            Assert.AreNotEqual(DuelReport.ValueOf(hostResults[0], "hash0"), DuelReport.ValueOf(hostResults[0], "hash1"), "두 반이 같은 해시다");
            Assert.AreEqual("0", DuelReport.ValueOf(_host.Report.LinesOf("errors")[0], "badWords"));
            Assert.AreEqual(1, _host.Report.LinesOf("verdict").Count);
            TestContext.WriteLine("[auto-duel] 걸음 " + _steps + "\n" + string.Join("\n", _host.Report.Lines) + "\n--\n" + string.Join("\n", _guest.Report.Lines));
        }

        [UnityTest]
        public IEnumerator Host_WhenNobodyComes_EndsInTime_WithNoPeer()
        {
            yield return BootToTitle();
            _scene = new SceneBoard(1);
            _host = new DuelPeer(DuelArgs.For(DuelRole.Host, 2, RoomSeed, 0.0, ShortMeetSeconds), _scene, new LoopbackRoomService(), new DuelReport());
            yield return RunUntil(() => _host.Code != null, "방장의 방");
            double openedAt = Now;
            Assert.AreEqual(1, TransportChannel.LiveCount);
            yield return RunUntil(() => _host.IsDone, "혼자 기다리던 방장의 끝");

            Assert.AreEqual(DuelVerdict.NoPeer, _host.Verdict, Tail(_host));
            Assert.Greater(Now - openedAt, ShortMeetSeconds - 0.5, "만날 기한 전에 그만뒀다");
            Assert.Less(Now - openedAt, ShortMeetSeconds + 0.5, "만날 기한을 넘겨 기다렸다");
            Assert.AreEqual(0, TransportChannel.LiveCount, "끝낸 기기가 소켓을 닫지 않았다");
        }

        [UnityTest]
        public IEnumerator Guest_WhenNoRoomListens_KeepsKnocking_ThenEndsWithNoPeer()
        {
            yield return BootToTitle();
            var probe = new LoopbackRoomService();
            CatGames.Net.IRoomEntry gone = probe.Create(new CatGames.Net.RoomRequest(2, Room.RequestProtocol));
            int port = probe.PortOf(gone.Code);
            gone.Close();

            // 전송이 두드리는 시간은 실제 시간이라 이 시험만 실제 시계로 돈다
            DuelArgs args = DuelArgs.For(DuelRole.Guest, 1, 0u, 0.0, RealMeetSeconds);
            args.Port = port;
            RoomLimits limits = RoomPlans.LimitsOf(Menu, Furs, ItemKind.Yarn);
            _bare = new BareBoard(limits, new RoomIdentity(1u, 2u, 1), () => null, null);
            _guest = new DuelPeer(args, _bare, new LoopbackRoomService { ConnectTimeoutMs = 20, MaxConnectAttempts = 3 }, new DuelReport());
            int opened = TransportChannel.OpenedCount;
            double startedAt = Time.realtimeSinceStartupAsDouble;
            while (!_guest.IsDone && Time.realtimeSinceStartupAsDouble - startedAt < RealMeetSeconds + 10.0)
            {
                _guest.Update(Time.realtimeSinceStartupAsDouble, Tick);
                yield return null;
            }

            Assert.AreEqual(DuelVerdict.NoPeer, _guest.Verdict, Tail(_guest));
            Assert.Greater(Time.realtimeSinceStartupAsDouble - startedAt, RealMeetSeconds - 0.1, "만날 기한 전에 그만뒀다");
            Assert.Greater(TransportChannel.OpenedCount, opened + 1, "한 번 두드리고 그만뒀다");
        }

        [UnityTest]
        public IEnumerator Peer_WhoVanishesMidMatch_LeavesTheOtherToEndInTime_WithPeerLost([Values] bool hostVanishes)
        {
            yield return Meet(2, 0.0, false);
            DuelPeer gone = hostVanishes ? _host : _guest;
            DuelPeer left = hostVanishes ? _guest : _host;
            IDuelBoard board = hostVanishes ? (IDuelBoard)_bare : _scene;
            yield return RunUntil(() => board.Match != null && board.Match.Stage == MatchStage.Run && board.Match.StageTime > 2f, "달리는 중");

            // 프로세스가 죽었다: 그 기기는 더 돌지 않고 소켓은 말이 없다 (닫는다는 말도 하지 않는다)
            double at = hostVanishes ? Now + GuestClockOffset : Now;
            for (int i = 0; i < MaxSteps && !left.IsDone; i++)
            {
                _steps++;
                StopSounds();
                if (hostVanishes) _guest.Update(Now + GuestClockOffset, Tick);
                else _host.Update(Now, Tick);
                if (i % StepsPerYield == StepsPerYield - 1) yield return null;
            }

            Assert.IsFalse(gone.IsDone);
            Assert.AreEqual(DuelVerdict.PeerLost, left.Verdict, Tail(left));

            // 남은 기기는 그 판을 끝까지 했다: 방장을 잃은 손님은 혼자, 손님을 잃은 방장은 AI 를 상대로. 다음 판은 열지 않는다.
            Assert.AreEqual(1, left.MatchesDone, Tail(left));
            string result = left.Report.LinesOf("result")[0];
            Assert.AreEqual(hostVanishes ? "1" : "0", DuelReport.ValueOf(result, "alone"), result);
            Assert.AreEqual(hostVanishes ? "0" : "1", DuelReport.ValueOf(result, "gone"), result);
            Assert.AreEqual("-", DuelReport.ValueOf(result, "folded"), result);
            Assert.AreEqual(1, TransportChannel.LiveCount, "남은 기기가 소켓을 닫지 않았다 (사라진 기기의 것 하나만 남는다)");
            double took = (hostVanishes ? Now + GuestClockOffset : Now) - at;
            Assert.Less(took, 120.0, "남은 기기가 너무 오래 걸렸다");
            TestContext.WriteLine("[auto-duel] " + (hostVanishes ? "host" : "guest") + " 가 사라진 뒤 " + took.ToString("0.0") + " 초\n" + string.Join("\n", left.Report.Lines));
        }

        [UnityTest]
        public IEnumerator Peers_WhoseWorldsDiverge_BothEndWithDesync_NotAPass()
        {
            // 지문은 같은데 (방이 받는다) 시뮬의 수치 하나가 다른 기기: 문이 막지 못한 어긋남이다. 경기의 해시 견주기가 잡고, 러너는 그것을 통과로 적지 않는다.
            yield return Meet(1, 0.0, false, config => config.Tuning.WalkSpeed *= 1.01f);
            yield return RunUntil(() => _host.IsDone && _guest.IsDone, "어긋난 두 기기의 끝");

            Assert.AreEqual(DuelVerdict.Desync, _host.Verdict, Tail(_host));
            Assert.AreEqual(DuelVerdict.Desync, _guest.Verdict, Tail(_guest));
            Assert.AreEqual(SessionOutcome.Desync.ToString(), DuelReport.ValueOf(_host.Report.LinesOf("result")[0], "folded"));
            Assert.AreEqual(0, _host.MatchesDone + _guest.MatchesDone, "어긋난 판을 끝난 판으로 셌다");
            Assert.AreNotEqual(0, (int)DuelVerdict.Desync);
        }

        [UnityTest]
        public IEnumerator Guest_OfAnotherDeviceClass_IsTurnedAway_AndTheHostKeepsWaiting()
        {
            yield return Meet(1, ShortMeetSeconds, true);
            yield return RunUntil(() => _host.IsDone && _guest.IsDone, "거절과 기다림의 끝");

            Assert.AreEqual(DuelVerdict.TurnedAway, _guest.Verdict, Tail(_guest));
            StringAssert.Contains(RoomEnd.DeviceClass.ToString(), _guest.Report.LinesOf("verdict")[0]);
            Assert.AreEqual(DuelVerdict.NoPeer, _host.Verdict, Tail(_host));
            Assert.AreEqual(1, _host.Report.LinesOf("turnedAway").Count, Tail(_host));
            StringAssert.Contains(RoomEnd.DeviceClass.ToString(), _host.Report.LinesOf("turnedAway")[0]);
            Assert.AreEqual(0, _host.MatchesDone + _guest.MatchesDone);
        }

        private static HeroFursAsset Furs => Resources.FindObjectsOfTypeAll<HeroFursAsset>()[0];
        private static FeelSettingsAsset Feel => Resources.FindObjectsOfTypeAll<FeelSettingsAsset>()[0];

        // 방장 (씬) 이 방을 열 때까지 돌리고, 그 코드로 손님 (화면 없음) 을 만든다. 손님의 지문은 방장이 잰 것이다 (같은 빌드, 같은 기기).
        private IEnumerator Meet(int matches, double meetSeconds, bool isAnotherClass, Action<SimConfig> spoil = null)
        {
            yield return BootToTitle();
            _steps = 0;
            _scene = new SceneBoard(1);
            _host = new DuelPeer(DuelArgs.For(DuelRole.Host, matches, RoomSeed, 0.0, meetSeconds), _scene, new LoopbackRoomService(), new DuelReport());
            yield return RunUntil(() => _host.Code != null, "방장의 방");

            RoomIdentity identity = _scene.Identity;
            if (isAnotherClass) identity = new RoomIdentity(identity.SimPrint, identity.FloatClass ^ 1u, identity.Build);
            DuelArgs args = DuelArgs.For(DuelRole.Guest, matches, 0u, 0.0, meetSeconds);
            args.Port = int.Parse(_host.Code);
            MatchRunner match = Match;
            _bare = new BareBoard(_scene.Limits, identity, () =>
            {
                SimConfig config = match.BuildOnlineConfig(Menu);
                spoil?.Invoke(config);
                return config;
            }, Feel);
            _guest = new DuelPeer(args, _bare, new LoopbackRoomService(), new DuelReport());
        }

        // 두 기기를 가상의 시계로 걷게 한다. 씬이 열리기를 기다리는 동안은 프레임마다 쉬고, 둘 다 경기 중이면 몰아서 걷는다.
        private IEnumerator RunUntil(Func<bool> isDone, string what)
        {
            int sinceYield = 0;
            for (int i = 0; !isDone(); i++)
            {
                Assert.Less(i, MaxSteps, "기다리다 넘었다: " + what + " (" + Describe() + ")");
                _steps++;
                StopSounds();
                _guest?.Update(Now + GuestClockOffset, Tick);
                _host?.Update(Now, Tick);
                bool isBusy = (_host == null || _host.Phase == DuelPhase.Playing || _host.IsDone) && (_guest == null || _guest.Phase == DuelPhase.Playing || _guest.IsDone);
                if (isBusy && ++sinceYield < StepsPerYield) continue;
                sinceYield = 0;
                yield return null;
            }
        }

        private static void StopSounds()
        {
            if (Services.TryGet(out SoundPlayer player)) player.StopAllSounds();
        }

        private string Describe()
        {
            return "걸음 " + _steps + ", 방장 " + (_host == null ? "-" : _host.Phase + " " + _host.MatchesDone) + ", 손님 " + (_guest == null ? "-" : _guest.Phase + " " + _guest.MatchesDone);
        }

        private static string Tail(DuelPeer peer)
        {
            return string.Join("\n", peer.Report.Lines);
        }
    }
}
