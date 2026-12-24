using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine.TestTools;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Tests.Net;
using CatGames.Net.TestSupport;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.NetTransport
{
    /// <summary>
    /// 진짜 전송 위의 담금과 잰 값 (M2 §4 S3b). 씨앗으로 정해지는 넓은 일정 (BedOptions.Random) 을 전송의 흉내 지연·손실 위에서 돌리고,
    /// S3a 가 가짜 방에서 잰 표 (ClockTests 의 다섯 링크) 를 실제 60 Hz 로 다시 잰다. 평소에는 몇 판만, CATMAKJA_NET_SOAK=1 이면 수 분이다.
    /// 판 사이에 에디터의 프레임을 넘긴다 (전송이 보낼 때마다 쓰는 프레임 임시 메모리가 한 프레임에 쌓이지 않게).
    /// 잰 숫자는 net-transport-soak.txt, net-transport-tuning.txt 에 남긴다.
    /// </summary>
    public sealed class TransportSoakTests
    {
        // 긴 담금은 실제 시간으로 몇 분 걸린다 (시험 하나의 기본 제한은 3 분이다)
        private const int LongTimeoutMs = 20 * 60 * 1000;
        private const int ToyDaily = 3;
        private const int ToyLong = 40;
        private const int RealDaily = 0;
        private const int RealLong = 6;
        private const int DailyGoal = 150;
        private const int DailyLimitTicks = 240;
        private const double MaxSeconds = 240.0;
        private const double KillChance = 0.25;
        private const int MaxMessages = 5;

        // 표: 실제 60 Hz (배율 1)
        private const int TuningSeedsDaily = 1;
        private const int TuningSeedsLong = 2;
        private const int FakeSeeds = 6;
        private const double NearSeconds = 0.07;
        private const double NearDepthShare = 0.9;

        private TransportWire _wire;

        [TearDown]
        public void TearDown()
        {
            _wire?.Dispose();
            _wire = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        [UnityTest]
        [Timeout(LongTimeoutMs)]
        public IEnumerator WideSchedules_OverTheTransport_NeverDiverge()
        {
            bool isLong = NetNotes.IsLongSoak;
            int toys = isLong ? ToyLong : ToyDaily;
            int reals = isLong ? RealLong : RealDaily;
            string text = File.ReadAllText(RealBed.StartValuesPath);
            var report = new BedReport();
            var fake = new BedReport();
            var stalls = new List<KeyValuePair<double, string>>();
            var outcomes = new int[Enum.GetValues(typeof(SessionOutcome)).Length];
            var failures = new StringBuilder();
            var fakeFailures = new StringBuilder();
            var total = default(TransportStats);
            double bedSeconds = 0.0;
            double realSeconds = 0.0;
            int failed = 0;
            int sessions = 0;
            int kills = 0;
            for (int n = 0; n < toys + reals; n++)
            {
                uint seed = (uint)n + 1u;
                bool isReal = n >= toys;
                BedOptions o = Schedule(seed, isReal, isLong, text, out TransportLinkSim sim, out bool hasKill);
                if (hasKill) kills++;

                // 같은 일정을 가짜 방에서도 돌려 견준다 (가상 시계라 곧 끝난다)
                var fakeBed = new NetBed(Schedule(seed, isReal, isLong, text, out _, out _));
                try
                {
                    fakeBed.Run();
                    fakeBed.Verify();
                }
                catch (BedException e)
                {
                    // 가짜 방의 일은 S3a 의 담금이 본다. 여기서는 견줄 수 없었다는 것만 적는다.
                    fakeFailures.Append("가짜 방 씨앗 ").Append(seed).Append(": ").Append(e.Message.Split('\n')[0]).Append('\n');
                }

                fake.Add(fakeBed);

                _wire = new TransportWire(sim, TransportBeds.DailyScale, TransportBeds.DisconnectTimeoutMs);
                NetBed bed = null;
                try
                {
                    bed = new NetBed(o, _wire);
                    bed.Run();
                    bed.Verify();
                    string desync = TransportBeds.FindDesync(bed);
                    if (desync != null) throw new BedException("어긋남이 잡혔다: " + desync);
                    foreach (BedDevice d in bed.Devices)
                    {
                        foreach (BedTurn t in d.Turns)
                        {
                            outcomes[(int)t.Session.Outcome]++;
                            sessions++;
                        }
                    }

                    report.Add(bed);
                    Add(ref total, _wire.ReadStats());
                    bedSeconds += bed.Now * bed.Devices.Length;
                    NoteLongestStall(stalls, seed, isReal, hasKill, bed, fakeBed);
                }
                catch (Exception e) when (e is BedException || e is InvalidOperationException || e is ArgumentException)
                {
                    failed++;
                    if (failed <= MaxMessages)
                    {
                        failures.Append(isReal ? "진짜 " : "장난감 ").Append("씨앗 ").Append(seed).Append(": ").Append(e.Message).Append('\n').Append(bed?.Dump()).Append('\n');
                    }
                }

                realSeconds += _wire.RealSeconds;
                _wire.Dispose();
                _wire = null;
                yield return null;
            }

            var notes = new StringBuilder();
            notes.Append("진짜 전송 (루프백, 배율 ").Append(TransportBeds.DailyScale.ToString("F0")).Append("): 장난감 ").Append(toys).Append(" 판, 진짜 시뮬 ").Append(reals);
            notes.Append(" 판, 손님이 나간 판 ").Append(kills).Append(", 실패 ").Append(failed).Append(", 실제 ").Append(realSeconds.ToString("F0")).Append(" 초\n결과:");
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (outcomes[i] > 0) notes.Append(' ').Append((SessionOutcome)i).Append('=').Append(outcomes[i]);
            }

            notes.Append('\n').Append(TransportBeds.Describe(report, total, 1, bedSeconds, null));
            notes.Append("[같은 일정, 가짜 방]\n").Append(fake).Append(fakeFailures);
            stalls.Sort((x, y) => y.Key.CompareTo(x.Key));
            notes.Append("가장 길게 멈춘 판 (진짜 전송):\n");
            for (int i = 0; i < stalls.Count && i < MaxMessages; i++)
            {
                notes.Append("  ").Append(stalls[i].Value).Append('\n');
            }

            NetNotes.Write("transport-soak", notes.ToString());
            Assert.AreEqual(0, failed, failures.ToString());
            Assert.Greater(outcomes[(int)SessionOutcome.Finished], sessions / 2, "끝까지 간 세션이 너무 적다\n" + notes);
            Assert.Greater(report.Rollbacks, toys + reals, "되감기가 거의 없다: 일정이 예측을 시험하지 못한다\n" + notes);
        }

        [UnityTest]
        [Timeout(LongTimeoutMs)]
        public IEnumerator DefaultTuning_AtSixtyHertz_IsMeasuredBesideTheFakeRoom()
        {
            // ClockTests.DefaultTuning_OnTypicalLinks 의 다섯 링크 그대로 (기기, 한쪽 지연, 흔들림, 손실). 평소에는 첫 링크의 짧은 턴 하나만 잰다.
            bool isLong = NetNotes.IsLongSoak;
            var tuning = new RollbackTuning();
            object[][] cases =
            {
                new object[] { 2, 0.020, 0.005, 0.01 },
                new object[] { 2, 0.050, 0.015, 0.02 },
                new object[] { 2, 0.100, 0.030, 0.05 },
                new object[] { 4, 0.030, 0.010, 0.02 },
                new object[] { 4, 0.060, 0.020, 0.03 },
            };
            var notes = new StringBuilder();
            int count = isLong ? cases.Length : 1;
            int seeds = isLong ? TuningSeedsLong : TuningSeedsDaily;
            for (int c = 0; c < count; c++)
            {
                int devices = (int)cases[c][0];
                double delay = (double)cases[c][1];
                double jitter = (double)cases[c][2];
                double loss = (double)cases[c][3];
                double farthest = devices > 2 ? 2.0 * (delay + (jitter * 0.5)) : delay + (jitter * 0.5);
                int d = tuning.DelayFor(farthest);

                // 가짜 방: 같은 차림, 가상 시계
                var fake = new BedReport();
                for (uint seed = 1; seed <= FakeSeeds; seed++)
                {
                    BedOptions o = Options(seed, devices, tuning.Window, d, isLong);
                    o.WithLinks(FakeLinkProfile.Lossy(delay, jitter, loss));
                    fake.Add(Beds.Play(o));
                }

                // 진짜 전송: 실제 60 Hz, 드라이버마다 보내는 묶음에 같은 지연·흔들림·손실
                var real = new BedReport();
                var total = default(TransportStats);
                double bedSeconds = 0.0;
                int stalls = 0;
                double stalled = 0.0;
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    var sim = new TransportLinkSim
                    {
                        DelayMs = (int)Math.Round(delay * 1000.0),
                        JitterMs = (int)Math.Round(jitter * 1000.0),
                        DropPercent = (int)Math.Round(loss * 100.0),
                        Seed = 300u + seed,
                    };
                    _wire = new TransportWire(sim, 1.0, TransportBeds.DisconnectTimeoutMs);
                    NetBed bed = TransportBeds.Play(Options(seed, devices, tuning.Window, d, isLong), _wire);
                    Assert.IsNull(TransportBeds.FindDesync(bed), bed.Dump());
                    foreach (BedDevice device in bed.Devices)
                    {
                        Assert.AreEqual(SessionOutcome.Finished, device.Session.Outcome, bed.Dump());
                    }

                    real.Add(bed);
                    Add(ref total, _wire.ReadStats());
                    bedSeconds += bed.Now * devices;
                    stalls += _wire.Stalls;
                    stalled += _wire.StalledSeconds;
                    _wire.Dispose();
                    _wire = null;
                    yield return null;
                }

                notes.Append("기기 ").Append(devices).Append(", 한쪽 지연 ").Append((delay * 1000.0).ToString("F0")).Append(" ± ").Append((jitter * 1000.0).ToString("F0"));
                notes.Append(" ms, 손실 ").Append((loss * 100.0).ToString("F0")).Append(" %, D ").Append(d).Append(", W ").Append(tuning.Window).Append('\n');
                notes.Append("[가짜 방, ").Append(FakeSeeds).Append(" 판]\n").Append(fake);
                notes.Append("[진짜 전송, 실제 60 Hz, ").Append(seeds).Append(" 판, 멎어서 뺀 것 ").Append(stalls).Append(" 번 ").Append(stalled.ToString("F2")).Append(" 초]\n");
                notes.Append(TransportBeds.Describe(real, total, 1, bedSeconds, null)).Append('\n');
                NetNotes.Write("transport-tuning", notes.ToString());
                if (farthest > NearSeconds) continue;
                Assert.GreaterOrEqual(real.DepthWithin(5), NearDepthShare, "가까운 링크에서 되감기가 깊다\n" + notes);
            }
        }

        // 씨앗으로 정해지는 일정 하나: 넓은 일정에 전송의 흉내 (가짜 방의 링크 사정을 실제 밀리초로 옮긴 것) 와, 넷 중 하나는 턴 중에 나가는 손님.
        private static BedOptions Schedule(uint seed, bool isReal, bool isLong, string configText, out TransportLinkSim sim, out bool hasKill)
        {
            BedOptions o = BedOptions.Random(seed, false);
            o.MaxSeconds = MaxSeconds;
            if (isReal)
            {
                RealBed.Apply(o, seed, configText, 0f);
                o.CheckPredictionEvery = 4;
            }
            else if (!isLong)
            {
                o.Factory = _ => new ToySimFactory { Goal = DailyGoal, LimitTicks = DailyLimitTicks };
            }

            FakeLinkProfile link = o.Links[1];
            sim = new TransportLinkSim
            {
                DelayMs = (int)Math.Round(link.Delay * 1000.0 / TransportBeds.DailyScale),
                JitterMs = (int)Math.Round(link.Jitter * 1000.0 / TransportBeds.DailyScale),
                DropPercent = (int)Math.Round(link.Loss * 100.0),
                DuplicatePercent = (int)Math.Round(link.Duplicate * 100.0),
                Seed = seed + 1000u,
            };
            var r = new FakeRandom(seed ^ 0x7A11u);
            hasKill = r.Chance(KillChance);
            if (hasKill)
            {
                int who = 1 + r.Below(o.Devices - 1);
                bool notify = r.Chance(0.5);
                o.At(r.Range(1.5, 5.0), b => b.Kill(who, notify));
            }

            return o;
        }

        private static void NoteLongestStall(List<KeyValuePair<double, string>> stalls, uint seed, bool isReal, bool hasKill, NetBed bed, NetBed fakeBed)
        {
            double longest = 0.0;
            double fakeLongest = 0.0;
            int at = -1;
            foreach (BedDevice d in bed.Devices)
            {
                foreach (BedTurn t in d.Turns)
                {
                    if (t.Session.Stats.LongestStall <= longest) continue;
                    longest = t.Session.Stats.LongestStall;
                    at = d.Index;
                }
            }

            foreach (BedDevice d in fakeBed.Devices)
            {
                foreach (BedTurn t in d.Turns)
                {
                    fakeLongest = Math.Max(fakeLongest, t.Session.Stats.LongestStall);
                }
            }

            int window = bed.Devices[0].Tuning.Window;
            stalls.Add(new KeyValuePair<double, string>(longest, (isReal ? "진짜 시뮬 " : "장난감 ") + "씨앗 " + seed + ": 기기 " + at + " 가 " + longest.ToString("F2")
                + " 초 (같은 일정의 가짜 방은 " + fakeLongest.ToString("F2") + " 초), 기기 " + bed.Devices.Length + " 대, 방장의 창 " + window + ", D " + bed.Setup.Delay
                + (hasKill ? ", 손님이 나감" : string.Empty)));
        }

        private static BedOptions Options(uint seed, int devices, int window, int delay, bool isLong)
        {
            BedOptions o = isLong ? Beds.Toy(410 + seed, devices, window, delay) : TransportBeds.ShortToy(410 + seed, devices, delay);
            o.CheckPredictionEvery = 5;
            o.Tune = (t, _) => t.HashEvery = 10;
            return o;
        }

        private static void Add(ref TransportStats sum, TransportStats s)
        {
            sum.PacketsSent += s.PacketsSent;
            sum.BytesSent += s.BytesSent;
            sum.PacketsReceived += s.PacketsReceived;
            sum.BytesReceived += s.BytesReceived;
            sum.MessagesSent += s.MessagesSent;
            sum.PayloadSent += s.PayloadSent;
            sum.Busy += s.Busy;
        }
    }
}
