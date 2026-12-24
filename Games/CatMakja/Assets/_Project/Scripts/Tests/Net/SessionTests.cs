using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 롤백 세션의 기본 (M2 §3.1, 계약 M2-review 부록): 창 0 의 지연 락스텝, 예측과 되감기, 두 가지 다시 돌기.
    /// 판 (NetBed) 이 갱신마다 불변식을 보고, 턴 뒤에 신탁 (입력 기록을 그대로 다시 돈 것) 과 견준다.
    /// </summary>
    public sealed class SessionTests
    {
        [Test]
        public void Lockstep_WindowZero_NeverPredicts_AndEveryoneSeesTheSameTurn([Values(2, 3, 4)] int devices)
        {
            BedOptions o = Beds.Toy(11, devices, window: 0, delay: 3);
            o.WithLinks(FakeLinkProfile.Lossy(0.008, 0.002, 0.02));

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(0, d.Session.Stats.Rollbacks, "락스텝은 예측하지 않으니 되감을 것이 없다");
                Assert.AreEqual(0, d.Session.Stats.EventsRetracted, "예측이 없으니 물릴 것도 없다");
                Assert.AreEqual(d.Session.Confirmed.Frame, d.Session.Predicted.Frame);
                Assert.AreEqual(d.Session.Confirmed.Hash(), d.Session.Predicted.Hash());
            }
        }

        [Test]
        public void Rollback_PredictsAndRewinds_AndStillMatchesTheOracle([Values(2, 3, 4)] int devices, [Values(false, true)] bool always)
        {
            BedOptions o = Beds.Toy(21, devices);
            o.WithLinks(FakeLinkProfile.Lossy(0.05, 0.015, 0.03));
            o.Tune = (t, _) => t.AlwaysResimulate = always;

            NetBed bed = Beds.Play(o);

            long rollbacks = 0;
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.LessOrEqual(d.Session.Stats.DeepestRollback, d.Tuning.Window);
                rollbacks += d.Session.Stats.Rollbacks;
            }

            Assert.Greater(rollbacks, 0, "이 링크에서는 예측이 틀리는 프레임이 있어야 한다 (없으면 시험이 되감기를 보지 못한다)");
        }

        [Test]
        public void Result_IsTheHostsRecord_OnEveryDevice()
        {
            NetBed bed = Beds.Play(Beds.Toy(31, 3));

            TurnRecord hosts = bed.Host.Session.Result;
            Assert.AreEqual(bed.Host.Session.Confirmed.Record.Ticks, hosts.Ticks);
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(hosts.Ticks, d.Session.Result.Ticks);
                Assert.AreEqual(hosts.Finished, d.Session.Result.Finished);
                Assert.AreEqual(hosts.Progress, d.Session.Result.Progress);
            }
        }

        [Test]
        public void RestingDevice_WatchesTheSameTurn_WithoutASeat()
        {
            // 1:1 을 세 번째 기기가 구경한다. 앉지 않은 기기도 같은 확정 세계를 본다.
            BedOptions o = Beds.Toy(41, 3);
            o.SeatCount = 2;
            o.Owners[2] = -1;

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(-1, bed.Devices[2].Session.MySeat);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2), bed.Dump());
            Assert.AreEqual(bed.Host.Sink.Hashes.Count, bed.Devices[2].Sink.Hashes.Count);
        }

        [Test]
        public void HostAlone_WithAiSeats_RunsTheTurn()
        {
            BedOptions o = Beds.Toy(51, 1);
            o.SeatCount = 3;

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
        }

        [Test]
        public void MixedFrameRates_AllProduceSixtyFramesASecond()
        {
            // 30, 60, 120 Hz 로 그리는 기기가 한 방에 있다. 프레임은 시계가 만든다: 그리는 빠르기와 상관없다.
            BedOptions o = Beds.Toy(61, 3);
            o.Profiles[0] = new FakeDeviceProfile { Hz = 30.0 };
            o.Profiles[1] = new FakeDeviceProfile { Hz = 60.0, StartSkew = 0.21, PeriodJitter = 0.3 };
            o.Profiles[2] = new FakeDeviceProfile { Hz = 120.0, StartSkew = 0.13 };

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                SessionStats s = d.Session.Stats;
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(0, s.Stalls, "기기 " + d.Index + " 가 멈췄다");
                Assert.AreEqual(0.0, s.DroppedFrames, "기기 " + d.Index);
            }
        }

        [Test]
        public void EveryPress_ReachesTheLog_EvenWhenAnUpdateMakesNoFrame()
        {
            // 120 Hz 기기는 갱신 둘에 프레임 하나꼴이다. 프레임을 만들지 않은 갱신의 누름이 다음 프레임에 든다.
            BedOptions o = Beds.Toy(71, 2);
            o.Profiles[1] = new FakeDeviceProfile { Hz = 120.0 };

            NetBed bed = Beds.Play(o);

            BedDevice fast = bed.Devices[1];
            Assert.Greater(fast.PressesIssued, 3, "손이 단추를 눌렀어야 시험이 된다");
            Assert.GreaterOrEqual(fast.PressesStamped, fast.PressesIssued - 1);
        }

        [Test]
        public void Update_BeforeHostOrJoin_DoesNothing()
        {
            var net = new FakeNet(1);
            var session = new RollbackSession(net.AddPeer(), new ToySimFactory(), new RollbackTuning(), new PeerClocks(), null);

            session.Update(1.0, default);

            Assert.AreEqual(SessionPhase.Idle, session.Phase);
            Assert.IsNull(session.Setup);
        }

        [Test]
        public void Session_IsForOneTurnOnly()
        {
            var net = new FakeNet(1);
            var session = new RollbackSession(net.AddPeer(), new ToySimFactory(), new RollbackTuning(), new PeerClocks(), null);
            session.Host(Beds.Toy(1, 1).BuildSetup(), new int[0], 0, 0.0);

            Assert.Throws<System.InvalidOperationException>(() => session.Host(Beds.Toy(1, 1).BuildSetup(), new int[0], 0, 0.0));
        }

        [Test]
        public void DelayFor_KeepsTheRollbackDepthNearTheTarget()
        {
            var t = new RollbackTuning();

            Assert.AreEqual(1, t.DelayFor(0.010), "가까운 링크는 가장 짧은 지연");
            Assert.AreEqual(1, t.DelayFor(0.050));
            Assert.AreEqual(2, t.DelayFor(0.080), "80 ms 는 5 프레임: 둘은 지연이, 셋은 되감기가 맡는다");
            Assert.AreEqual(3, t.DelayFor(0.250), "지연은 3 프레임을 넘기지 않는다 (내 손의 느낌)");
        }
    }
}
