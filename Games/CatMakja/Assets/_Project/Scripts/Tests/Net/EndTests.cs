using System.IO;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 턴의 끝 (M2 §3.1, S3a 리뷰 심각 1): 끝만 갈리는 어긋남도 접힌다. 한 기기만 턴이 끝나는 조건이 다르다 (해시에 들지 않는 값):
    /// 그 전의 확정 해시는 모두 같고, 배포 값 (HashEvery 10) 에서는 끝 프레임이 견주는 프레임이 아닐 수 있다.
    /// 어느 쪽이 먼저 끝나든 모든 기기가 유한한 시간 안에 같은 까닭으로 접고, 아무도 그 턴을 끝난 것으로 보지 않는다.
    /// </summary>
    public sealed class EndTests
    {
        private const int Goal = 200;
        private const int LaterGoal = 250;
        private const int EarlierGoal = 30;
        private const int DeployHashEvery = 10;

        // 어느 확정 세계가 처음 끝난 뒤 모두가 접기까지: 왕복 몇 번이면 된다
        private const double FoldWithinSeconds = 2.0;

        private static NetBed PlayToy(uint seed, int devices, int oddDevice, int oddGoal, int window, int delay, int hashEvery)
        {
            BedOptions o = Beds.Toy(seed, devices, window, delay);
            o.MaxSeconds = 60.0;
            o.Factory = i => new ToySimFactory { Goal = i == oddDevice ? oddGoal : Goal, LimitTicks = 600 };
            o.Tune = (t, _) =>
            {
                t.Window = window;
                t.HashEvery = hashEvery;
            };
            if (window == 0) o.WithLinks(FakeLinkProfile.Lossy(0.008, 0.002, 0.0));
            return Run(o);
        }

        private static NetBed Run(BedOptions o)
        {
            var bed = new NetBed(o);
            double firstDoneAt = -1.0;
            double allEndedAt = -1.0;
            bed.Updated = (b, d) =>
            {
                if (firstDoneAt < 0.0 && d.Session.Confirmed != null && d.Session.Confirmed.IsDone) firstDoneAt = b.Now;
                if (allEndedAt < 0.0 && b.AllEnded) allEndedAt = b.Now;
            };

            // 교착이면 판이 던진다 (제한 시간)
            bed.Run();
            bed.Verify();

            Assert.GreaterOrEqual(firstDoneAt, 0.0, bed.Dump());
            Assert.Less(allEndedAt - firstDoneAt, FoldWithinSeconds, "끝이 갈린 것을 알아채는 데 너무 오래 걸렸다\n" + bed.Dump());
            return bed;
        }

        private static void AssertEveryoneFoldedAtTheEnd(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, "한 기기라도 끝이 다르면 아무도 이 턴을 끝난 것으로 보지 않는다\n" + bed.Dump());

                // 끝 프레임이 마침 견주는 프레임이면 해시가 먼저 잡는다. 어느 쪽이든 기한 (마지막 그물) 까지 가지 않는다.
                Assert.AreNotEqual(DesyncCause.Stalled, d.Session.Desync.Cause, bed.Dump());
                Assert.AreNotEqual(DesyncCause.None, d.Session.Desync.Cause, bed.Dump());
            }
        }

        [Test]
        public void GuestEndsLater_AtTheDeployHashInterval_EveryoneFolds(
            [Values(2, 3)] int devices, [Values(0, 8)] int window, [Values(1u, 2u, 3u, 4u, 5u)] uint seed)
        {
            NetBed bed = PlayToy(400 + seed, devices, devices - 1, LaterGoal, window, 2, DeployHashEvery);

            AssertEveryoneFoldedAtTheEnd(bed);
            Assert.AreEqual(devices - 1, bed.Host.Session.Desync.Peer, "방장이 끝이 다른 손님을 짚는다");
        }

        [Test]
        public void GuestEndsFirst_AtTheDeployHashInterval_EveryoneFolds(
            [Values(2, 3)] int devices, [Values(0, 8)] int window, [Values(0, 2)] int delay, [Values(1u, 2u, 3u)] uint seed)
        {
            NetBed bed = PlayToy(420 + seed, devices, devices - 1, EarlierGoal, window, delay, DeployHashEvery);

            AssertEveryoneFoldedAtTheEnd(bed);
            Assert.AreEqual(devices - 1, bed.Host.Session.Desync.Peer);
        }

        [Test]
        public void HostEndsApart_AtTheDeployHashInterval_EveryoneFolds([Values(EarlierGoal, LaterGoal)] int hostGoal, [Values(0, 8)] int window)
        {
            NetBed bed = PlayToy(440, 3, 0, hostGoal, window, 2, DeployHashEvery);

            AssertEveryoneFoldedAtTheEnd(bed);
        }

        [Test]
        public void EndsApart_WithHashesEveryFrame_StillFoldsAsAnEnd()
        {
            // 프레임마다 견줘도 끝 프레임의 상태 (끝났다는 값) 가 처음 다른 것이다
            NetBed bed = PlayToy(450, 3, 2, LaterGoal, 8, 2, 1);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void RealSim_OneDeviceHasAnotherTimeLimit_EveryoneFolds([Values(2, 3)] int devices, [Values(0, 8)] int window, [Values(false, true)] bool guestEndsFirst)
        {
            // 진짜 시뮬: 한 손님만 밸런스 값 하나 (턴의 제한 시간) 가 다르다. 프레임 0 해시는 같고 (시작 상태에 들지 않는다) 끝만 갈린다.
            const float Limit = 6f;
            const float Apart = 0.05f;
            string text = File.ReadAllText(RealBed.StartValuesPath);
            BedOptions o = Beds.Toy(460, devices, window, 2);
            o.MaxSeconds = 90.0;
            RealBed.Apply(o, 460, text, Limit);
            o.Challenge = null;
            int odd = devices - 1;
            float oddLimit = guestEndsFirst ? Limit - Apart : Limit + Apart;
            o.Factory = i => new NetStepFactory(RealBed.Config(text, i == odd ? oddLimit : Limit), RealBed.Feel());
            o.Tune = (t, _) =>
            {
                t.Window = window;
                t.HashEvery = DeployHashEvery;
            };
            if (window == 0) o.WithLinks(FakeLinkProfile.Lossy(0.008, 0.002, 0.0));

            NetBed bed = Run(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void SameEnd_AtTheDeployHashInterval_FinishesWithTheHostsRecord([Values(2, 3, 4)] int devices, [Values(0, 8)] int window)
        {
            // 끝 알림 (HostEnd) 이 정상인 턴을 접지 않는다
            NetBed bed = PlayToy(470, devices, -1, Goal, window, 2, DeployHashEvery);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(bed.Host.Session.Result.Ticks, d.Session.Result.Ticks);
            }
        }

        [Test]
        public void GuestStaysAliveButStopsFeedingInputs_TheHostFoldsOnTheDeadline()
        {
            // 마지막 그물: 링크는 살아 있는데 (묶음은 온다) 확정 세계가 나아가지 못한다. 손님이 받은 끝을 올리지 않아 방장이 그 자리의 입력을 영영 기다린다.
            const double StallFold = 6.0;
            const double Grace = 1.5;
            BedOptions o = Beds.Toy(480, 3);
            o.MaxSeconds = 60.0;
            o.Factory = _ => new ToySimFactory { Goal = 1000000, LimitTicks = 100000 };
            o.Tune = (t, _) =>
            {
                t.StallFoldSeconds = StallFold;
                t.GraceSeconds = Grace;
            };
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 120, "프레임이 흐른다");
            double stuckAt = bed.Now;

            // 기기 2 는 살아 있다는 묶음 (빈 입력 묶음) 만 보낸다: 제 세션은 더 돌지 않는다
            bed.Devices[2].IsDead = true;
            var bytes = new byte[128];
            bed.Updated = (b, d) =>
            {
                if (d.Index != 1) return;
                NetWriterEmptyBundle(b, bytes);
            };
            bed.Run();

            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(DesyncCause.Stalled, bed.Host.Session.Desync.Cause);
            Assert.AreEqual(2, bed.Host.Session.Desync.Peer, "기다리던 자리의 주인을 짚는다");
            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 1), "남은 손님도 방장의 말로 접는다");
            Assert.AreEqual(DesyncCause.Stalled, bed.Devices[1].Session.Desync.Cause);
            Assert.Greater(bed.Now - stuckAt, StallFold, "기한 전에는 접지 않는다");
            Assert.Less(bed.Now - stuckAt, StallFold + Grace + 2.0);
        }

        [Test]
        public void SlowButMovingGuest_IsNotFoldedByTheDeadline()
        {
            // 진전이 있는 동안은 기한이 돌지 않는다: 먼 손님 때문에 턴이 기한보다 훨씬 오래 걸려도 끝까지 간다
            const double StallFold = 6.0;
            BedOptions o = Beds.Toy(490, 3);
            o.MaxSeconds = 300.0;
            o.Links[2] = FakeLinkProfile.Lossy(0.4, 0.02, 0.05);
            o.Tune = (t, _) =>
            {
                t.StallFoldSeconds = StallFold;
                t.GraceSeconds = 3.0;
            };

            NetBed bed = Beds.Play(o);

            Assert.Greater(bed.Now, StallFold * 2.0, "턴이 기한보다 오래 걸려야 시험이 된다\n" + bed.Dump());
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void GuestFarBehindButMoving_IsWaitedForAfterTheHostEnds()
        {
            // 자리 없는 기기 (쉬는 사람) 는 아무도 붙잡지 않아 한참 뒤처질 수 있다. 방장의 판이 끝난 뒤에도 그 기기의 프레임이 나아가는 동안은
            // 진전이다: 기한 (진전 없는 시간) 이 그 손님을 접지 않는다. 그래도 끝의 상한 안에는 닿아야 한다.
            const double StallFold = 6.0;
            BedOptions o = Beds.Toy(491, 3);
            o.MaxSeconds = 300.0;
            o.Owners[2] = -1;
            o.Profiles[2] = new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.1 };
            o.Tune = (t, i) =>
            {
                t.StallFoldSeconds = StallFold;
                t.GraceSeconds = 3.0;
                t.EndCapSeconds = 120.0;

                // 30 Hz 에 한 갱신 한 프레임: 반의 빠르기로만 따라온다
                if (i == 2) t.MaxCatchUp = 1;
            };

            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Confirmed != null && bed.Host.Session.Confirmed.IsDone, "방장의 판이 끝난다");
            double hostDone = bed.Now;
            bed.Run();
            bed.Verify();

            Assert.Greater(bed.Now - hostDone, StallFold * 1.5, "뒤처진 손님이 기한보다 오래 걸려야 시험이 된다\n" + bed.Dump());
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void GuestWhoNeverReachesTheEnd_IsFoldedAtTheCap_EvenWhileMoving()
        {
            // 움직이기만 하면 한없이 기다리는 것도 아니다: 방장이 끝난 뒤의 기다림에는 상한이 있다
            const double EndCap = 4.0;
            BedOptions o = Beds.Toy(492, 3);
            o.MaxSeconds = 300.0;
            o.Owners[2] = -1;
            o.Profiles[2] = new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.1 };
            o.Tune = (t, i) =>
            {
                t.StallFoldSeconds = 2.0;
                t.GraceSeconds = 1.0;
                t.EndCapSeconds = EndCap;
                if (i == 2) t.MaxCatchUp = 1;
            };

            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Confirmed != null && bed.Host.Session.Confirmed.IsDone, "방장의 판이 끝난다");
            double hostDone = bed.Now;
            bed.Run();

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(DesyncCause.Stalled, d.Session.Desync.Cause);
            }

            Assert.AreEqual(2, bed.Host.Session.Desync.Peer, "기다리던 손님을 적는다");
            Assert.That(bed.Host.Turn.EndedAt - hostDone, Is.InRange(EndCap, EndCap + 0.1), bed.Dump());
        }

        // 기기 2 인 척, 입력은 싣지 않고 받은 끝도 올리지 않는 묶음을 방장에게 보낸다 (기기 1 의 갱신에 맞춰 60 Hz 로)
        private static void NetWriterEmptyBundle(NetBed bed, byte[] bytes)
        {
            RollbackSession stuck = bed.Devices[2].Session;
            CatGames.Net.NetWriter w = Forged.Unreliable(bytes, MessageKind.Input, bed.Setup.Turn, bed.Devices[2].Clock.Local(bed.Now));
            w.Long(0L);
            w.Int(stuck.Frame);
            w.Byte(0);
            for (int s = 0; s < stuck.Log.SeatCount; s++)
            {
                w.Int(stuck.Log.Known(s));
                w.Int(0);
                w.Byte(0);
            }

            Forged.Send(bed, 2, 0, CatGames.Net.NetDelivery.Unreliable, w.AsSpan());
        }
    }
}
