using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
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
        public void RestingHost_RunsTheTurnItDoesNotPlay_AndEveryoneSeesTheSameWorld([Values(false, true)] bool isLossy)
        {
            // 2:2 에서 방장의 짝이 달리는 턴 (M2 S7a): 방장은 판에 없고 손님 셋이 세 자리에 앉는다. 방장은 진실을 쥔 채 구경한다.
            BedOptions o = Beds.Toy(43, 4);
            o.SeatCount = 3;
            o.Owners[0] = 2;
            o.Owners[1] = 1;
            o.Owners[2] = 3;
            o.Owners[3] = -1;
            if (isLossy) o.WithLinks(FakeLinkProfile.Lossy(0.06, 0.02, 0.05));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(-1, bed.Host.Session.MySeat, "방장은 앉지 않았다");
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, i), "기기 " + i + "\n" + bed.Dump());
                Assert.AreEqual(bed.Host.Sink.Hashes.Count, bed.Devices[i].Sink.Hashes.Count, "기기 " + i);
            }

            Assert.AreEqual(0, bed.Devices[2].Session.MySeat);
            Assert.AreEqual(2, bed.Devices[3].Session.MySeat);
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
            var session = new RollbackSession(new NetLink(net.AddPeer()), new ToySimFactory(), new RollbackTuning(), null);

            session.Update(1.0, default);

            Assert.AreEqual(SessionPhase.Idle, session.Phase);
            Assert.IsNull(session.Setup);
        }

        [Test]
        public void Session_IsForOneTurnOnly()
        {
            var net = new FakeNet(1);
            var session = new RollbackSession(new NetLink(net.AddPeer()), new ToySimFactory(), new RollbackTuning(), null);
            session.Host(Beds.Toy(1, 1).BuildSetup(), new int[0], 0, 0.0);

            Assert.Throws<System.InvalidOperationException>(() => session.Host(Beds.Toy(1, 1).BuildSetup(), new int[0], 0, 0.0));
        }

        [Test]
        public void SeatOwnerMissingFromTheGuestList_StartsAsAi_InsteadOfWaitingForever([Values(0, 8)] int window)
        {
            // 방의 명단이 한 박자 늦었다: 차림에는 기기 2 가 앉아 있는데 방장이 넘긴 손님 목록에는 없다. 아무도 그 자리의 입력을 내지 않는다.
            BedOptions o = Beds.Toy(81, 3, window);
            o.MaxSeconds = 60.0;
            o.HostGuests = new[] { 1 };
            o.TurnOffsets[2] = 1;

            var bed = new NetBed(o);
            bed.RunUntil(() => Beds.Outcome(bed, 0) != SessionOutcome.None && Beds.Outcome(bed, 1) != SessionOutcome.None, "방장과 남은 손님이 턴을 끝낸다");
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.AreEqual(o.Delay, bed.Host.Session.Log.AiFrom(2), "주인 없는 자리는 처음부터 AI 다");
            Assert.AreEqual(o.Delay, bed.Devices[1].Session.Log.AiFrom(2), "손님도 같은 프레임부터 AI 로 안다");
        }

        [Test]
        public void Host_RefusesAGuestListItCannotUse()
        {
            TurnSetup setup = Beds.Toy(1, 3).BuildSetup();
            var net = new FakeNet(1);
            var link = new NetLink(net.AddPeer());

            Assert.Throws<System.ArgumentOutOfRangeException>(() => Fresh(link).Host(setup, new[] { 1, 1 }, 2, 0.0), "같은 손님이 두 번");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Fresh(link).Host(setup, new[] { 0 }, 1, 0.0), "방장 자신");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Fresh(link).Host(setup, new[] { NetLimits.MaxPeers }, 1, 0.0), "범위 밖의 번호");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Fresh(link).Host(setup, new[] { 1 }, 2, 0.0), "목록보다 긴 수");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Fresh(link).Host(setup, null, 1, 0.0));
            Assert.DoesNotThrow(() => Fresh(link).Host(setup, null, 0, 0.0), "손님 없이 여는 것은 된다 (자리는 AI 가 맡는다)");
        }

        [Test]
        public void Host_CopiesTheSetup_SoLaterEditsDoNotReachTheTurn()
        {
            BedOptions o = Beds.Toy(82, 2);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 30, "프레임이 흐른다");
            uint seedBefore = bed.Host.Session.Setup.Seed;

            // 방이 다음 턴을 차리느라 같은 객체를 고쳐 쓴다
            bed.Setup.Seed = 12345u;
            bed.Setup.Turn = o.Turn + 1;
            bed.Setup.SetSeat(1, TurnSetup.NoOwner, 0, 0, ItemKind.None);

            bed.Run();
            bed.Verify();

            Assert.AreEqual(seedBefore, bed.Host.Session.Setup.Seed);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
        }

        [Test]
        public void NonsenseTuning_IsReadAsTheNearestUsableValue()
        {
            // 0 이하의 값이 0 으로 나누기나 "한 프레임도 못 만든다" 로 이어지지 않는다
            BedOptions o = Beds.Toy(83, 3);
            o.Tune = (t, i) =>
            {
                t.MaxCatchUp = i == 0 ? 0 : -3;
                t.HashEvery = i == 1 ? 0 : -1;
                t.MaxRunFrames = i == 2 ? 0 : 100000;
                t.LogFrames = i - 1;
                t.MaxLeadFrames = -1;
                t.StallFoldSeconds = -1.0;
                t.EndCapSeconds = 0.0;
            };

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void StampedInput_IsTheHandOfThatUpdate_AtThatFramePlusDelay([Values(0, 1, 3)] int delay, [Values(0, 8)] int window)
        {
            // 판이 갱신마다 견준다 (NetBed.CheckStamps): 세션의 기록을 다시 쓰는 신탁은 기록에 무엇이 적히는가의 실수를 못 본다
            BedOptions o = Beds.Toy(84, 3, window, delay);
            o.WithLinks(FakeLinkProfile.Lossy(window == 0 ? 0.008 : 0.05, 0.01, 0.03));
            o.Profiles[1] = new FakeDeviceProfile { Hz = 120.0, StartSkew = 0.11 };
            o.Profiles[2] = new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.05, PeriodJitter = 0.3, HiccupChance = 0.01, HiccupMin = 0.05, HiccupMax = 0.3 };

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.Greater(d.Turn.StampsChecked, 100, "기기 " + d.Index + " 의 찍힌 프레임을 손과 견줬어야 한다");
                Assert.AreEqual(d.Session.Log.Known(d.Session.MySeat) - delay, d.Turn.StampsChecked, "찍힌 프레임을 하나도 빼놓지 않고 봤다");
            }
        }

        private static RollbackSession Fresh(NetLink link)
        {
            return new RollbackSession(link, new ToySimFactory(), new RollbackTuning(), null);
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
