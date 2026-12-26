using NUnit.Framework;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 해시 어긋남 (M2 §3.1, 검토 1.7): 탐지하고, 적고, 접는다. 상태를 보내 고치지 않는다.
    /// 한 기기의 시뮬을 일부러 한 비트 틀어 놓고, 모든 기기가 같은 프레임을 짚으며 끝나는지 본다.
    /// </summary>
    public sealed class DesyncTests
    {
        private const int GlitchFrame = 150;

        private static NetBed Play(int glitchDevice, int hashEvery, uint seed = 301)
        {
            BedOptions o = Beds.Toy(seed, 3);
            o.Factory = i => new ToySimFactory { GlitchFrame = i == glitchDevice ? GlitchFrame : -1 };
            o.Tune = (t, _) => t.HashEvery = hashEvery;
            var bed = new NetBed(o);
            bed.Run();
            return bed;
        }

        [Test]
        public void GuestDiverges_IsCaughtAtTheFirstFrameAfter_AndEveryoneFolds()
        {
            NetBed bed = Play(1, 1);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(GlitchFrame + 1, d.Session.Desync.Frame, "프레임 " + GlitchFrame + " 을 지난 뒤의 상태가 처음 다르다");
            }

            DesyncInfo info = bed.Host.Session.Desync;
            Assert.AreEqual(1, info.Peer);
            Assert.AreNotEqual(info.Mine, info.Theirs);
            Assert.AreEqual(info.Theirs, bed.Devices[1].Session.Desync.Mine, "어긋난 손님은 방장이 받은 제 해시를 안다");
            Assert.AreEqual(info.Mine, bed.Devices[1].Session.Desync.Theirs);
            Assert.AreEqual(1, bed.Devices[2].Session.Desync.Peer, "다른 손님도 누가 어긋났는지 안다");
        }

        [Test]
        public void SparseHashes_CatchItAtTheNextHashedFrame()
        {
            NetBed bed = Play(2, 10);

            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(GlitchFrame + 10, bed.Host.Session.Desync.Frame);
            Assert.AreEqual(2, bed.Host.Session.Desync.Peer);
            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 1));
            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 2));
        }

        [Test]
        public void DevicesTunedToDifferentHashPeriods_StillCompareOnTheHostsPeriod()
        {
            // 개발 빌드의 방장 (프레임마다) 과 배포 빌드의 손님 (10 프레임마다) 이 만났다. 간격을 방장이 차림에 실어 주지 않으면 같은 프레임의
            // 해시가 만나지 않아 주기 검사가 통째로 건너뛰어진다 (S7c): 어긋남을 턴이 끝나서야 안다.
            BedOptions o = Beds.Toy(303, 3);
            o.Factory = i => new ToySimFactory { GlitchFrame = i == 2 ? GlitchFrame : -1 };
            o.Tune = (t, i) => t.HashEvery = i == 0 ? 1 : (i == 1 ? 10 : 7);
            var bed = new NetBed(o);
            bed.Run();

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(GlitchFrame + 1, d.Session.Desync.Frame, "방장의 간격 (프레임마다) 으로 견준다");
                Assert.AreEqual(1, d.Session.Setup.HashEvery);
            }

            Assert.AreEqual(2, bed.Host.Session.Desync.Peer);
        }

        [Test]
        public void HostDiverges_EveryoneFolds()
        {
            NetBed bed = Play(0, 1);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Desync, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(GlitchFrame + 1, d.Session.Desync.Frame);
            }
        }

        [Test]
        public void DivergenceThePeriodicHashesMiss_IsCaughtAtTheEndOfTheTurn()
        {
            // 해시 간격이 턴보다 길다: 끝 프레임의 해시가 마지막 그물이다
            NetBed bed = Play(1, 100000);

            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 1));
            Assert.AreEqual(SessionOutcome.Desync, Beds.Outcome(bed, 2));
            Assert.Greater(bed.Host.Session.Desync.Frame, GlitchFrame);
        }

        [Test]
        public void HealthyTurn_ChecksHashes_AndFindsNothing()
        {
            NetBed bed = Play(-1, 1);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.Greater(bed.Host.Session.Stats.HashesChecked, bed.Host.Session.Confirmed.Frame, "두 손님의 해시를 프레임마다 견줬어야 한다");
        }
    }
}
