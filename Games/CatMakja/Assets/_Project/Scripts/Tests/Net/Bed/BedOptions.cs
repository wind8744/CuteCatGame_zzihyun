using System;
using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판 하나의 차림: 기기 몇 대, 누가 어느 자리에 앉는가, 링크와 기기의 사정, 세션의 수치, 중간에 벌어질 일.</summary>
    internal sealed class BedOptions
    {
        public const int MaxDevices = 4;
        private const int MinRunFrames = 12;
        private const int MinCatchUp = 4;

        public uint Seed { get; set; } = 1;

        /// <summary>기기의 수 (방장 포함). 기기의 번호가 채널의 번호다: 0 이 방장.</summary>
        public int Devices { get; set; } = 2;
        public int SeatCount { get; set; } = 2;

        /// <summary>자리마다 앉은 기기 (−1 이면 AI).</summary>
        public int[] Owners { get; } = { 0, 1, -1, -1 };
        public int Delay { get; set; } = 2;
        public int Turn { get; set; } = 3;
        public int Course { get; set; }

        /// <summary>기기마다 기다리는 턴 번호에 더하는 값 (0 이 아니면 그 손님은 다른 턴에 있다).</summary>
        public int[] TurnOffsets { get; } = new int[MaxDevices];

        /// <summary>자리마다의 성격과 수준의 번호 (사람 자리에서는 넘겨받는 두뇌의 것).</summary>
        public int[] Personas { get; } = new int[TurnSetup.MaxSeats];
        public int[] Levels { get; } = new int[TurnSetup.MaxSeats];
        public ItemKind[] Items { get; } = new ItemKind[TurnSetup.MaxSeats];
        public TurnRecord? Challenge { get; set; }

        /// <summary>한 채널 위에서 잇달아 도는 턴의 수. 링크는 그대로고 턴마다 세션을 새로 만든다.</summary>
        public int Turns { get; set; } = 1;

        /// <summary>기기마다: 제 세션이 끝난 뒤 다음 턴을 열기 (방장) 나 기다리기 (손님) 까지의 틈 (초).</summary>
        public double[] OpenGaps { get; } = new double[MaxDevices];

        /// <summary>방장이 턴을 열 때 넘기는 손님 목록. null 이면 링크가 이어져 있다고 아는 손님 모두.</summary>
        public int[] HostGuests { get; set; }

        /// <summary>기기마다의 세션 수치를 만진다 (창, 해시 간격, 늘 다시 돌기).</summary>
        public Action<RollbackTuning, int> Tune { get; set; }

        /// <summary>기기마다의 링크 수치를 만진다.</summary>
        public Action<LinkTuning, int> TuneLink { get; set; }

        /// <summary>기기마다의 시뮬 공장.</summary>
        public Func<int, INetSimFactory> Factory { get; set; } = _ => new ToySimFactory();
        public FakeLinkProfile[] Links { get; } = new FakeLinkProfile[MaxDevices];
        public FakeDeviceProfile[] Profiles { get; } = new FakeDeviceProfile[MaxDevices];

        /// <summary>가상 시각으로 이만큼 지나도 끝나지 않으면 교착으로 본다.</summary>
        public double MaxSeconds { get; set; } = 120.0;

        /// <summary>예측 세계의 검산 (확정 세계를 복사해 다시 돈 것과 같은가) 을 몇 갱신마다 하는가. 0 이면 하지 않는다.</summary>
        public int CheckPredictionEvery { get; set; } = 1;

        /// <summary>받은 입력이 적힌 것과 다른지 보지 않는다 (일부러 엉뚱한 바이트를 넣는 시험).</summary>
        public bool AllowsConflicts { get; set; }

        /// <summary>정한 때에 벌어질 일 (가상 시각, 할 일).</summary>
        public List<KeyValuePair<double, Action<NetBed>>> Chaos { get; } = new List<KeyValuePair<double, Action<NetBed>>>();

        public BedOptions()
        {
            for (int i = 0; i < MaxDevices; i++)
            {
                Links[i] = FakeLinkProfile.Perfect;
                Profiles[i] = FakeDeviceProfile.Steady;
            }
        }

        public void At(double seconds, Action<NetBed> act)
        {
            Chaos.Add(new KeyValuePair<double, Action<NetBed>>(seconds, act));
        }

        /// <summary>모든 링크를 같은 사정으로.</summary>
        public BedOptions WithLinks(FakeLinkProfile profile)
        {
            for (int i = 0; i < MaxDevices; i++)
            {
                Links[i] = profile;
            }

            return this;
        }

        public TurnSetup BuildSetup(int number = 0)
        {
            var setup = new TurnSetup
            {
                Turn = (Turn + number) & TurnSetup.MaxTurn,
                Seed = (Seed * 2654435761u) + 17u + ((uint)number * 7919u),
                Delay = Delay,
                SeatCount = SeatCount,
                Course = Course,
            };
            if (Challenge.HasValue)
            {
                setup.HasChallenge = true;
                setup.Challenge = Challenge.Value;
            }

            for (int s = 0; s < SeatCount; s++)
            {
                setup.SetSeat(s, Owners[s] < Devices ? Owners[s] : TurnSetup.NoOwner, Personas[s], Levels[s], Items[s]);
            }

            return setup;
        }

        /// <summary>
        /// 씨앗으로 정해지는 넓은 일정 하나: 기기 2–4 대, 쉬는 기기, AI 자리, 30/60/120 Hz, 들쭉날쭉한 주기와 걸림, 시작 어긋남,
        /// 지연·흔들림·손실·중복·순서 바뀜, 창 0–12, 지연 0–3, 두 가지 다시 돌기. harsh 면 끊김과 죽음과 긴 자리 비움도 넣는다.
        /// </summary>
        public static BedOptions Random(uint seed, bool harsh)
        {
            var r = new FakeRandom(seed ^ 0xA5A5u);
            // 좁은 창에 먼 링크가 걸리면 맞게 가도 느리다. 교착만 가려내면 되니 제한 시간은 넉넉히 둔다.
            var o = new BedOptions { Seed = seed, Devices = 2 + r.Below(3), MaxSeconds = 900.0 };
            o.SeatCount = 2 + r.Below(3);
            o.Delay = r.Below(4);
            o.Turn = r.Below(256);
            int window = r.Chance(0.15) ? 0 : (r.Chance(0.6) ? 8 : 1 + r.Below(12));
            bool always = r.Chance(0.3);
            int hashEvery = r.Chance(0.7) ? 1 : 1 + r.Below(10);

            // 시뮬이 모르는 수치는 기기마다 달라도 판이 같아야 한다. 따로 뽑는다 (앞의 일정이 씨앗마다 그대로다).
            // 넷 중 하나는 기기마다 창, 다시 돌기, 묶음의 길이, 따라잡기가 다르고, 절반은 입력 기록을 작게 잡아 턴 중에 늘린다.
            var each = new FakeRandom(seed ^ 0x5EEDu);
            bool varies = each.Chance(0.25);
            var windows = new int[MaxDevices];
            var always2 = new bool[MaxDevices];
            var logFrames = new int[MaxDevices];
            var maxRun = new int[MaxDevices];
            var catchUp = new int[MaxDevices];
            int narrowest = window;
            for (int i = 0; i < MaxDevices; i++)
            {
                windows[i] = varies && each.Chance(0.6) ? (each.Chance(0.15) ? 0 : 1 + each.Below(12)) : window;
                always2[i] = varies ? each.Chance(0.3) : always;
                logFrames[i] = each.Chance(0.5) ? 6000 : 1 + each.Below(400);

                // 묶음의 길이와 따라잡기는 30 Hz 기기도 60 프레임을 따라갈 만큼은 둔다: 그보다 작으면 판이 같아도 한없이 느려지는 다른 문제다 (느린 손님, 리뷰 보통 3)
                maxRun[i] = varies ? MinRunFrames + each.Below(49) : 40;
                catchUp[i] = varies ? MinCatchUp + each.Below(13) : 8;
                if (windows[i] < narrowest) narrowest = windows[i];
            }

            o.Tune = (t, i) =>
            {
                t.Window = windows[i];
                t.AlwaysResimulate = always2[i];
                t.HashEvery = hashEvery;
                t.LogFrames = logFrames[i];
                t.MaxRunFrames = maxRun[i];
                t.MaxCatchUp = catchUp[i];
            };

            // 넷 중 하나는 같은 채널에서 턴을 둘 잇는다 (턴 사이의 틈도 기기마다 다르다)
            if (each.Chance(0.25))
            {
                o.Turns = 2;
                for (int i = 0; i < MaxDevices; i++)
                {
                    o.OpenGaps[i] = each.Chance(0.5) ? 0.0 : each.Range(0.0, 1.5);
                }
            }

            window = narrowest;

            // 기기를 자리에 흩는다. 자리가 모자라면 쉬는 기기가, 남으면 AI 자리가 생긴다. 가끔은 방장도 쉰다.
            var order = new int[o.SeatCount];
            for (int s = 0; s < order.Length; s++)
            {
                order[s] = s;
            }

            for (int s = order.Length - 1; s > 0; s--)
            {
                int k = r.Below(s + 1);
                int swap = order[s];
                order[s] = order[k];
                order[k] = swap;
            }

            for (int s = 0; s < TurnSetup.MaxSeats; s++)
            {
                o.Owners[s] = -1;
            }

            int next = r.Chance(0.15) ? 1 : 0;
            for (int i = 0; i < order.Length && next < o.Devices; i++)
            {
                if (!r.Chance(0.2)) o.Owners[order[i]] = next++;
            }

            double[] rates = { 30.0, 60.0, 60.0, 120.0 };
            for (int i = 0; i < o.Devices; i++)
            {
                o.Links[i] = new FakeLinkProfile
                {
                    Delay = r.Range(0.003, harsh ? 0.18 : 0.09),
                    Jitter = r.Chance(0.3) ? 0.0 : r.Range(0.0, 0.06),
                    Loss = r.Chance(0.3) ? 0.0 : r.Range(0.0, harsh ? 0.25 : 0.1),
                    Duplicate = r.Chance(0.5) ? 0.0 : r.Range(0.0, 0.08),
                    Reorder = r.Chance(0.5) ? 0.0 : r.Range(0.0, 0.15),
                    ReorderDelay = r.Range(0.01, 0.08),
                    Resend = r.Range(0.05, 0.25),
                };
                o.Profiles[i] = new FakeDeviceProfile
                {
                    StartSkew = r.Range(0.0, 0.3),
                    Hz = rates[r.Below(rates.Length)],
                    PeriodJitter = r.Chance(0.4) ? 0.0 : r.Range(0.0, 0.4),
                    HiccupChance = r.Chance(0.5) ? 0.0 : r.Range(0.0, 0.01),
                    HiccupMin = 0.05,
                    HiccupMax = 0.8,
                    AwayChance = harsh && r.Chance(0.3) ? r.Range(0.0, 0.0015) : 0.0,
                    AwayMin = 1.0,
                    AwayMax = 5.0,
                };
            }

            if (window < 3)
            {
                // 락스텝과 좁은 창은 왕복 한 번에 프레임 하나꼴로 간다. 가까운 링크에서만 본다 (먼 링크에서는 맞게 가도 턴이 몇 분 걸린다).
                for (int i = 0; i < o.Devices; i++)
                {
                    FakeLinkProfile near = o.Links[i];
                    near.Delay = Math.Min(near.Delay, 0.02);
                    near.Jitter = Math.Min(near.Jitter, 0.015);
                    near.ReorderDelay = Math.Min(near.ReorderDelay, 0.02);
                    o.Links[i] = near;
                }
            }

            if (!harsh) return o;
            int events = r.Below(3);
            for (int i = 0; i < events; i++)
            {
                double at = r.Range(0.5, 9.0);
                int who = r.Below(o.Devices);
                int kind = r.Below(6);
                double span = r.Chance(0.5) ? r.Range(0.2, 2.5) : r.Range(3.5, 6.0);
                bool forever = r.Chance(0.3);
                if (kind == 0) o.At(at, b => b.Kill(who, true));
                else if (kind == 1) o.At(at, b => b.Kill(who, false));
                else if (kind == 2 && who != 0) o.At(at, b => b.Net.Block(who, 0, forever ? FakeNet.Forever : b.Net.Now + span));
                else if (kind == 3 && who != 0) o.At(at, b => b.Net.Block(0, who, forever ? FakeNet.Forever : b.Net.Now + span));
                else if (kind == 4 && who != 0) o.At(at, b => b.Net.BlockBoth(who, forever ? FakeNet.Forever : b.Net.Now + span));
                else o.At(at, b => b.Devices[who].Clock.Freeze(span));
            }

            return o;
        }
    }
}
