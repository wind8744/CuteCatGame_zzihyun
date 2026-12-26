using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>링크의 시계 재기 (M2 검토 1.2, 5.2): 우리 묶음에 실은 시각만으로 왕복 시간과 두 시계의 차를 잰다.</summary>
    public sealed class PeerClockTests
    {
        private const double Skew = 5321.25;
        private const double Tolerance = 0.0005;

        // 한 번 주고받기가 끝난 뒤에 다음 것을 보낸다
        private const double RoundSeconds = 0.25;

        // a 와 b 가 delay 초의 링크로 묶음을 주고받는다. b 의 시계는 a 보다 Skew 초 앞선다. 가는 길에만 lateBy 가 더해진다.
        private static void Exchange(PeerClock a, PeerClock b, double delay, int rounds, System.Func<int, double> lateBy, double hold = 0.004)
        {
            var bytes = new byte[PeerClock.HeaderBytes];
            double t = 100.0;
            for (int i = 0; i < rounds; i++)
            {
                var w = new NetWriter(bytes);
                a.WriteHeader(ref w, t);
                double arrive = t + delay + lateBy(i);
                var r = new NetReader(bytes, w.Length);
                b.ReadHeader(ref r, arrive + Skew);

                var back = new NetWriter(bytes);
                b.WriteHeader(ref back, arrive + hold + Skew);
                var r2 = new NetReader(bytes, back.Length);
                a.ReadHeader(ref r2, arrive + hold + delay);
                t += RoundSeconds;
            }
        }

        [Test]
        public void SteadyLink_GivesRoundTripAndOffset()
        {
            var a = new PeerClock();
            var b = new PeerClock();

            Exchange(a, b, 0.040, 10, _ => 0.0);

            Assert.AreEqual(0.080, a.Rtt, Tolerance, "쥐고 있던 시간은 왕복에서 뺀다");
            Assert.AreEqual(Skew, a.Offset, Tolerance);
            Assert.AreEqual(100.0, a.ToLocal(100.0 + Skew), Tolerance);
            Assert.AreEqual(-Skew, b.Offset, Tolerance, "반대쪽은 부호만 다르다");
        }

        [Test]
        public void Jitter_OnlyMakesSamplesLater_SoTheFastestSampleWins()
        {
            var a = new PeerClock();
            var b = new PeerClock();
            var random = new FakeRandom(7);

            Exchange(a, b, 0.030, 30, i => i % 5 == 0 ? 0.0 : random.Range(0.0, 0.050));

            Assert.AreEqual(0.060, a.Rtt, Tolerance);
            Assert.AreEqual(Skew, a.Offset, Tolerance, "흔들린 표본에 끌려가지 않는다");
        }

        [Test]
        public void ForgedEcho_FromTheFuture_IsNotTakenAsTheBestSample()
        {
            // 상대가 되돌려 준 "내가 보낸 시각" 이 지금보다 뒤다: 왕복이 음수다. 0 으로 고쳐 쓰면 그 하나가 가장 좋은 표본이 되어 시계의 차를 틀어 놓는다.
            var a = new PeerClock();
            var b = new PeerClock();
            Exchange(a, b, 0.040, 10, _ => 0.0);
            var bytes = new byte[PeerClock.HeaderBytes];
            var w = new NetWriter(bytes);
            w.Long((long)((200.0 + Skew + 999.0) * 1e6));
            w.Long((long)(5000.0 * 1e6));
            w.Int(0);
            var r = new NetReader(bytes, w.Length);

            a.ReadHeader(ref r, 200.0);

            Assert.AreEqual(1, a.Rejected);
            Assert.AreEqual(0.080, a.Rtt, Tolerance, "지어낸 값에 끌려가지 않는다");
            Assert.AreEqual(Skew, a.Offset, Tolerance);
        }

        [Test]
        public void NegativeRoundTrip_EmptiesTheSamples_ButTheClockStaysMeasured()
        {
            // 표본을 비우고 다시 재는 동안에도 "잰 적이 있다" 는 그대로다: 방장이 그 틈에 지연을 못 쟀다며 시리즈를 버리지 않는다 (S7c)
            var a = new PeerClock();
            var b = new PeerClock();
            Assert.IsFalse(a.IsMeasured);
            Exchange(a, b, 0.040, 10, _ => 0.0);
            Assert.IsTrue(a.IsMeasured);
            var bytes = new byte[PeerClock.HeaderBytes];
            var w = new NetWriter(bytes);
            w.Long((long)((200.0 + Skew + 999.0) * 1e6));
            w.Long((long)(5000.0 * 1e6));
            w.Int(0);
            var r = new NetReader(bytes, w.Length);

            a.ReadHeader(ref r, 200.0);

            Assert.AreEqual(0, a.Samples, "전제: 표본을 비웠다");
            Assert.IsTrue(a.IsMeasured, "잰 적은 있다: 그동안은 앞의 값을 쓴다");
            Assert.AreEqual(0.080, a.Rtt, Tolerance);

            a.Reset();
            Assert.IsFalse(a.IsMeasured, "번호를 물려받은 새 기기의 시계는 처음부터 잰다");
        }

        [Test]
        public void AbsurdlyLongRoundTrip_IsNotASample()
        {
            var a = new PeerClock();
            var bytes = new byte[PeerClock.HeaderBytes];
            var w = new NetWriter(bytes);
            w.Long(1L);
            w.Long(1L);
            w.Int(0);
            var r = new NetReader(bytes, w.Length);

            a.ReadHeader(ref r, 5000.0);

            Assert.AreEqual(0, a.Samples);
            Assert.AreEqual(1, a.Rejected);
        }

        [Test]
        public void NoSample_UntilThePeerEchoesMySend()
        {
            var a = new PeerClock();
            var b = new PeerClock();
            var bytes = new byte[PeerClock.HeaderBytes];
            var w = new NetWriter(bytes);
            a.WriteHeader(ref w, 10.0);
            var r = new NetReader(bytes, w.Length);

            bool isNewest = b.ReadHeader(ref r, 10.5);

            Assert.IsTrue(isNewest);
            Assert.AreEqual(0, b.Samples, "상대가 내 묶음을 받았다는 표시가 아직 없다");
        }

        [Test]
        public void ReadHeader_TellsAnOldPacketFromTheNewest()
        {
            var a = new PeerClock();
            var b = new PeerClock();
            var first = new byte[PeerClock.HeaderBytes];
            var second = new byte[PeerClock.HeaderBytes];
            var w1 = new NetWriter(first);
            a.WriteHeader(ref w1, 10.0);
            var w2 = new NetWriter(second);
            a.WriteHeader(ref w2, 10.1);

            var r2 = new NetReader(second, PeerClock.HeaderBytes);
            var r1 = new NetReader(first, PeerClock.HeaderBytes);

            Assert.IsTrue(b.ReadHeader(ref r2, 20.0));
            Assert.IsFalse(b.ReadHeader(ref r1, 20.01), "순서가 바뀌어 온 옛 묶음이다");
        }

        [Test]
        public void ReadHeader_OnATruncatedPacket_IsRejected()
        {
            var b = new PeerClock();
            var r = new NetReader(new byte[PeerClock.HeaderBytes], PeerClock.HeaderBytes - 1);

            Assert.IsFalse(b.ReadHeader(ref r, 1.0));
            Assert.IsTrue(r.IsBroken);
            Assert.AreEqual(0, b.Samples);
        }
    }
}
