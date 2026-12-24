using System.Text;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>여러 판의 통계를 모은다 (M2 §4 S3: 되감기 깊이, 멈춤, 창 끝, 시계).</summary>
    internal sealed class BedReport
    {
        private const int MaxDepth = 32;

        private readonly long[] _depths = new long[MaxDepth + 1];

        public int Turns { get; private set; }
        public int Sessions { get; private set; }
        public long Frames { get; private set; }
        public long Updates { get; private set; }
        public long Rollbacks { get; private set; }
        public long Resimulated { get; private set; }
        public int Deepest { get; private set; }
        public long StalledUpdates { get; private set; }
        public long Stalls { get; private set; }
        public double StalledSeconds { get; private set; }
        public double LongestStall { get; private set; }
        public double RunSeconds { get; private set; }
        public long WindowEndUpdates { get; private set; }
        public long ClockSamples { get; private set; }
        public long ClockWithinOne { get; private set; }
        public double ClockWorst { get; private set; }
        public long Snaps { get; private set; }
        public long Packets { get; private set; }
        public long Bytes { get; private set; }
        public long Felt { get; private set; }
        public long Late { get; private set; }
        public long Retracted { get; private set; }
        public int LongestUnacked { get; private set; }

        // 링크: 든 것과 버린 것, 신뢰 줄
        public long Stamps { get; private set; }
        public long LinkPackets { get; private set; }
        public long KeepAlives { get; private set; }
        public long LinkBroken { get; private set; }
        public long Held { get; private set; }
        public long HeldDelivered { get; private set; }
        public long HeldLost { get; private set; }
        public long OffTurn { get; private set; }
        public long Stale { get; private set; }
        public long Retries { get; private set; }
        public long ReliableLost { get; private set; }
        public int LongestQueue { get; private set; }

        public void Add(NetBed bed)
        {
            Turns += bed.Setups.Length;
            foreach (BedDevice d in bed.Devices)
            {
                ClockSamples += d.ClockSamples;
                ClockWithinOne += d.ClockWithinOne;
                if (d.ClockWorst > ClockWorst) ClockWorst = d.ClockWorst;
                LinkStats link = d.Link.Stats;
                LinkPackets += link.PacketsSent;
                KeepAlives += link.KeepAlives;
                LinkBroken += link.Broken + link.Stray;
                Held += link.Held;
                HeldDelivered += link.HeldDelivered;
                HeldLost += link.HeldExpired + link.HeldEvicted;
                OffTurn += link.OffTurnDropped;
                Stale += link.StaleDropped;
                Retries += link.ReliableRetries;
                ReliableLost += link.ReliableDropped + link.ReliableOverflowed;
                if (link.LongestQueue > LongestQueue) LongestQueue = link.LongestQueue;
                foreach (BedTurn turn in d.Turns)
                {
                    SessionStats s = turn.Session.Stats;
                    Sessions++;
                    Stamps += turn.StampsChecked;
                    Frames += s.Frames;
                    Updates += s.Updates;
                    Rollbacks += s.Rollbacks;
                    Resimulated += s.ResimulatedFrames;
                    if (s.DeepestRollback > Deepest) Deepest = s.DeepestRollback;
                    for (int i = 0; i <= MaxDepth; i++)
                    {
                        _depths[i] += s.RollbacksOfDepth(i);
                    }

                    StalledUpdates += s.StalledUpdates;
                    Stalls += s.Stalls;
                    StalledSeconds += s.StalledSeconds;
                    if (s.LongestStall > LongestStall) LongestStall = s.LongestStall;
                    RunSeconds += s.Frames / 60.0;
                    WindowEndUpdates += s.WindowEndUpdates;
                    Snaps += s.ClockSnaps;
                    Packets += s.PacketsSent;
                    Bytes += s.BytesSent;
                    Felt += s.EventsFelt;
                    Late += s.EventsLate;
                    Retracted += s.EventsRetracted;
                    if (s.LongestUnacked > LongestUnacked) LongestUnacked = s.LongestUnacked;
                }
            }
        }

        /// <summary>깊이가 그 이하인 되감기의 몫 (0..1).</summary>
        public double DepthWithin(int depth)
        {
            if (Rollbacks == 0) return 1.0;
            long sum = 0;
            for (int i = 0; i <= depth && i <= MaxDepth; i++)
            {
                sum += _depths[i];
            }

            return sum / (double)Rollbacks;
        }

        public double MeanResimulated => Rollbacks == 0 ? 0.0 : Resimulated / (double)Rollbacks;

        public override string ToString()
        {
            var t = new StringBuilder();
            t.Append("턴 ").Append(Turns).Append(", 세션 ").Append(Sessions).Append(", 프레임 ").Append(Frames).Append(", 갱신 ").Append(Updates).Append('\n');
            t.Append("되감기 ").Append(Rollbacks).Append(" (프레임의 ").Append(Percent(Rollbacks, Frames)).Append("), 깊이 ≤1 ").Append(Percent(DepthWithin(1)));
            t.Append(" ≤2 ").Append(Percent(DepthWithin(2))).Append(" ≤3 ").Append(Percent(DepthWithin(3))).Append(" ≤5 ").Append(Percent(DepthWithin(5)));
            t.Append(" ≤8 ").Append(Percent(DepthWithin(8))).Append(", 가장 깊은 것 ").Append(Deepest).Append(", 한 번에 다시 돈 프레임 평균 ").Append(MeanResimulated.ToString("F2")).Append('\n');
            t.Append("멈춤 ").Append(Stalls).Append(" 번, 멈춘 시간 ").Append(StalledSeconds.ToString("F2")).Append(" 초 (흐른 시간의 ").Append(Percent(StalledSeconds / (RunSeconds + StalledSeconds + 1e-9)));
            t.Append("), 가장 긴 멈춤 ").Append(LongestStall.ToString("F3")).Append(" 초, 프레임을 못 만든 갱신 ").Append(Percent(StalledUpdates, Updates)).Append('\n');
            t.Append("창 끝에 붙은 갱신 ").Append(Percent(WindowEndUpdates, Updates)).Append('\n');
            t.Append("시계: 방장과 ±1 프레임 안 ").Append(Percent(ClockWithinOne, ClockSamples)).Append(", 가장 큰 차 ").Append(ClockWorst.ToString("F1")).Append(" 프레임, 한꺼번에 맞춤 ").Append(Snaps).Append('\n');
            t.Append("묶음 ").Append(Packets).Append(" 개, 평균 ").Append(Packets == 0 ? "0" : (Bytes / (double)Packets).ToString("F0")).Append(" 바이트, 확인 못 받은 입력 최대 ").Append(LongestUnacked).Append(" 프레임\n");
            t.Append("링크: 전송에 넘긴 묶음 ").Append(LinkPackets).Append(" (빈 묶음 ").Append(KeepAlives).Append("), 읽지 못한 것 ").Append(LinkBroken);
            t.Append(", 든 것 ").Append(Held).Append(" (넘긴 것 ").Append(HeldDelivered).Append(", 잃은 것 ").Append(HeldLost).Append("), 다른 턴이라 버린 비신뢰 ").Append(OffTurn);
            t.Append(", 끝난 턴의 늦은 것 ").Append(Stale).Append(", 신뢰 줄 다시 보냄 ").Append(Retries).Append(" 잃음 ").Append(ReliableLost).Append(" 가장 긴 줄 ").Append(LongestQueue).Append('\n');
            t.Append("손과 견준 찍힌 프레임 ").Append(Stamps).Append('\n');
            t.Append("사건: 느낌 ").Append(Felt).Append(", 예측에 없어 늦게 난 것 ").Append(Late).Append(", 물린 것 ").Append(Retracted).Append('\n');
            return t.ToString();
        }

        private static string Percent(long part, long whole)
        {
            return Percent(whole == 0 ? 0.0 : part / (double)whole);
        }

        private static string Percent(double share)
        {
            return (share * 100.0).ToString("F2") + " %";
        }
    }
}
