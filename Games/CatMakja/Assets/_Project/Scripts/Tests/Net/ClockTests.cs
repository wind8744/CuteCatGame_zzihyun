using System.Text;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 시계 맞추기와 멈춤 (M2 검토 1.2): 방장은 실시간을 따르고 손님은 방장을 따른다. 걸림 뒤에 ±1 프레임으로 돌아오는 시간,
    /// 멈춤의 길이, 창 끝에 붙어 있는 몫을 잰다. 잰 숫자는 net-clock.txt 에 남긴다.
    /// </summary>
    public sealed class ClockTests
    {
        private const double When = 2.5;

        // 그 기기가 방장과 다시 ±1 프레임 안에 든 때 (벌어진 일로부터의 초). 내내 안에 있었으면 0.
        private static double RecoverySeconds(BedDevice d, double since)
        {
            return d.ClockLastBadAt < since ? 0.0 : d.ClockLastBadAt - since;
        }

        [Test]
        public void CleanLinks_GuestsStayWithinOneFrameOfTheHost()
        {
            NetBed bed = Beds.Play(Beds.Toy(401, 4));

            for (int i = 1; i < 4; i++)
            {
                Assert.AreEqual(bed.Devices[i].ClockSamples, bed.Devices[i].ClockWithinOne, "기기 " + i + ": 가장 큰 차 " + bed.Devices[i].ClockWorst);
                Assert.AreEqual(0, bed.Devices[i].Session.Stats.ClockSnaps);
            }
        }

        [Test]
        public void JitterAndLoss_DoNotShakeTheClock()
        {
            // 흔들림은 표본을 늦는 쪽으로만 틀리게 한다. 가장 빠른 표본을 쓰니 시계는 흔들리지 않는다.
            // (지연을 넉넉히 줘 멈춤이 없게 한다: 멈춤은 방장의 시작 순간을 밀고, 그것은 다른 시험이 본다.)
            BedOptions o = Beds.Toy(402, 2, delay: 3);
            o.WithLinks(new FakeLinkProfile { Delay = 0.06, Jitter = 0.04, Loss = 0.1, Reorder = 0.1, ReorderDelay = 0.03, Duplicate = 0.05, Resend = 0.1 });

            NetBed bed = Beds.Play(o);

            BedDevice d = bed.Devices[1];
            Assert.AreEqual(0, bed.Host.Session.Stats.Stalls, "이 시험은 멈춤이 없는 링크여야 한다\n" + bed.Dump());
            Assert.AreEqual(d.ClockSamples, d.ClockWithinOne, "가장 큰 차 " + d.ClockWorst);
            Assert.LessOrEqual(d.Session.Stats.ClockSnaps, 2, "더 빠른 표본이 와서 한두 번 고쳐 잡는 것까지다");
        }

        [Test]
        public void Hiccups_RecoverToWithinOneFrame_Quickly()
        {
            var notes = new StringBuilder();
            double[] spans = { 0.05, 0.2, 0.5, 0.8 };
            foreach (double span in spans)
            {
                foreach (int who in new[] { 0, 1 })
                {
                    BedOptions o = Beds.Toy(403, 3);
                    o.WithLinks(FakeLinkProfile.Lossy(0.05, 0.01, 0.02));
                    o.At(When, b => b.Devices[who].Clock.Freeze(span));

                    NetBed bed = Beds.Play(o);

                    double worst = 0.0;
                    for (int i = 1; i < 3; i++)
                    {
                        double seconds = RecoverySeconds(bed.Devices[i], When);
                        if (seconds > worst) worst = seconds;
                        Assert.AreEqual(SessionOutcome.Finished, bed.Devices[i].Session.Outcome, bed.Dump());
                    }

                    notes.Append(who == 0 ? "방장" : "손님").Append(" 이 ").Append(span.ToString("F2")).Append(" 초 멎음: ±1 프레임으로 돌아오기까지 ");
                    notes.Append((worst - span < 0.0 ? 0.0 : worst - span).ToString("F3")).Append(" 초 (멎은 시간 뒤), 방장의 가장 긴 멈춤 ");
                    notes.Append(bed.Host.Session.Stats.LongestStall.ToString("F3")).Append(" 초, 버린 프레임 ").Append(bed.Host.Session.Stats.DroppedFrames).Append('\n');
                    Assert.Less(worst, span + 0.5, "걸림 (" + span + " 초, 기기 " + who + ") 뒤에 시계가 돌아오지 않았다");
                    Assert.Less(bed.Host.Session.Stats.LongestStall, span + 0.1, "멈춤이 걸림보다 길다");
                }
            }

            NetNotes.Write("clock", notes.ToString());
        }

        [Test]
        public void HostHiccup_EveryoneLosesTheSameTime()
        {
            // 방장이 0.5 초 멎었다. 따라잡을 수 있는 만큼만 따라잡고 나머지 시간은 버린다: 손님의 시작 순간도 같이 밀린다.
            BedOptions o = Beds.Toy(404, 2);
            o.At(When, b => b.Devices[0].Clock.Freeze(0.5));

            NetBed bed = Beds.Play(o);

            SessionStats host = bed.Host.Session.Stats;
            Assert.That(host.DroppedFrames, Is.InRange(15.0, 30.0), "0.5 초 = 30 프레임에서 따라잡은 만큼을 뺀 것");
            Assert.Greater(bed.Devices[1].Session.Stats.ClockSnaps, 0, "손님은 밀린 시작 순간에 한꺼번에 맞춘다");
        }

        [Test]
        public void LinkOutage_StallsEveryoneForAsLongAsItLasts_ThenResumes()
        {
            BedOptions o = Beds.Toy(405, 3);
            o.At(When, b => b.Net.BlockBoth(1, b.Net.Now + 1.2));

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.That(d.Session.Stats.LongestStall, Is.InRange(0.8, 1.5), "기기 " + d.Index);
            }
        }

        [Test]
        public void EveryoneStalled_OnLossyLinks_ResumesWhenTheOutageEnds()
        {
            // 모든 손님의 링크가 두 방향 다 끊겨 방 전체가 창 끝에서 선다. 풀린 뒤의 링크도 묶음을 15 % 잃는다:
            // 멈춘 기기도 갱신마다 보내니 잃은 묶음을 다음 것이 메운다 (보내기를 걷는 일에 묶으면 여기서 영영 선다).
            BedOptions o = Beds.Toy(410, 4);
            o.WithLinks(new FakeLinkProfile { Delay = 0.04, Jitter = 0.02, Loss = 0.15, Reorder = 0.1, ReorderDelay = 0.03, Resend = 0.1 });
            o.At(When, b =>
            {
                for (int i = 1; i < 4; i++) b.Net.BlockBoth(i, b.Net.Now + 1.0);
            });

            NetBed bed = Beds.Play(o);

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                Assert.That(d.Session.Stats.LongestStall, Is.InRange(0.6, 1.6), "기기 " + d.Index);
            }
        }

        [Test]
        public void OneWayOutage_DoesNotDeadlock([Values(true, false)] bool towardHost)
        {
            // 한 방향만 끊겼다. 멈춘 쪽도 계속 보내니 풀리면 바로 이어진다.
            BedOptions o = Beds.Toy(406, 2);
            o.At(When, b => b.Net.Block(towardHost ? 1 : 0, towardHost ? 0 : 1, b.Net.Now + 1.0));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.Less(bed.Host.Session.Stats.LongestStall, 1.4);
        }

        [Test]
        public void LopsidedLink_RunsSlowerButNeverFreezes([Values(0, 8)] int window, [Values(false, true)] bool isDownSlow)
        {
            // 한 방향만 느리면 왕복의 반으로 잰 시계의 차가 그 차이의 반만큼 틀린다. 내려가는 길이 느리면 손님이 방장보다 뒤에서, 올라가는 길이
            // 느리면 앞에서 걷는다. 뒤진 손님의 입력을 기다리며 방장이 시작 순간을 밀고 손님이 그것을 따라 밀어도, 턴은 느려질 뿐 서지 않는다.
            double extra = window == 0 ? 0.1 : 0.4;
            BedOptions o = Beds.Toy(407, 2, window, 1);
            o.WithLinks(new FakeLinkProfile { Delay = 0.01, DownDelay = isDownSlow ? extra : 0.0, UpDelay = isDownSlow ? 0.0 : extra, Resend = 0.1 });
            o.MaxSeconds = 150.0;

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
        }

        [Test]
        public void GuestClockStoppedWhileAsleep_GuestGoesWhereTheHostIs_WithoutWaitingForItsClock()
        {
            // 손님 기기가 1 초 잠들었는데 그 단조 시계도 함께 섰다 (잠든 동안 가지 않는 시계). 깨어난 손님은 잔 줄 모르고, 재 둔 시계의 차는 1 초 틀렸다:
            // 제 시계만 믿으면 방장보다 60 프레임 뒤라고 여겨 새 표본이 옛것을 다 밀어낼 때까지 (0.5 초쯤) 걷지 않고, 방장은 그동안 더 선다.
            // 손님은 방장이 지난 프레임까지는 시계가 뭐라 하든 간다.
            BedOptions o = Beds.Toy(409, 2);
            o.At(When, b => b.Devices[1].Clock.Sleep(1.0));

            NetBed bed = Beds.Play(o);

            SessionStats host = bed.Host.Session.Stats;
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.That(host.LongestStall, Is.InRange(0.8, 1.15), "방장은 손님이 잔 동안만 선다");
            Assert.Less(host.StalledSeconds, 1.2, "깨어난 뒤에 더 서지 않는다");
        }

        [Test]
        public void DefaultTuning_OnTypicalLinks_RarelyStallsOrHitsTheWindowEnd()
        {
            var notes = new StringBuilder();
            var tuning = new RollbackTuning();
            object[][] cases =
            {
                new object[] { 2, 0.020, 0.005, 0.01 },
                new object[] { 2, 0.050, 0.015, 0.02 },
                new object[] { 2, 0.100, 0.030, 0.05 },
                new object[] { 4, 0.030, 0.010, 0.02 },
                new object[] { 4, 0.060, 0.020, 0.03 },
            };
            foreach (object[] c in cases)
            {
                int devices = (int)c[0];
                double delay = (double)c[1];
                double jitter = (double)c[2];
                double loss = (double)c[3];
                double farthest = devices > 2 ? 2.0 * (delay + (jitter * 0.5)) : delay + (jitter * 0.5);
                var report = new BedReport();
                for (uint seed = 1; seed <= 6; seed++)
                {
                    BedOptions o = Beds.Toy(410 + seed, devices, tuning.Window, tuning.DelayFor(farthest));
                    o.WithLinks(FakeLinkProfile.Lossy(delay, jitter, loss));
                    o.CheckPredictionEvery = 5;
                    o.Tune = (t, _) => t.HashEvery = 10;
                    report.Add(Beds.Play(o));
                }

                notes.Append("기기 ").Append(devices).Append(", 한쪽 지연 ").Append((delay * 1000.0).ToString("F0")).Append(" ± ").Append((jitter * 1000.0).ToString("F0"));
                notes.Append(" ms, 손실 ").Append((loss * 100.0).ToString("F0")).Append(" %, D ").Append(tuning.DelayFor(farthest)).Append(", W ").Append(tuning.Window).Append('\n');
                notes.Append(report).Append('\n');
                bool isNear = farthest <= 0.07;
                Assert.GreaterOrEqual(report.ClockWithinOne, report.ClockSamples * 0.98, notes.ToString());
                if (!isNear) continue;
                Assert.GreaterOrEqual(report.DepthWithin(5), 0.95, "가까운 링크에서 되감기가 깊다\n" + notes);
                Assert.LessOrEqual(report.StalledSeconds, 0.01 * report.RunSeconds, "가까운 링크에서 멈춘다\n" + notes);
                Assert.LessOrEqual(report.WindowEndUpdates, 0.02 * report.Updates, "가까운 링크에서 창 끝에 붙는다\n" + notes);
            }

            NetNotes.Write("tuning", notes.ToString());
        }
    }
}
