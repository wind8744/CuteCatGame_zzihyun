using System;
using System.Collections.Generic;
using System.Text;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 가짜 방 위의 기기 여러 대 (M2 검토 5.3): 가짜 채널 × 가짜 기기 시계 × 세션. 가상 시계로 기기를 하나씩 갱신하고,
    /// 갱신마다 계약의 불변식을 본다. 깨지면 BedException 을 던진다. 턴이 끝나면 Verify 가 신탁 (입력 기록을 그대로 다시 돈 것) 과 견준다.
    /// </summary>
    internal sealed class NetBed
    {
        private const double FramesPerSecond = 60.0;

        private readonly PackedInput[] _inputs = new PackedInput[TurnSetup.MaxSeats];
        private int _chaosAt;

        public NetBed(BedOptions options)
        {
            Options = options;
            Net = new FakeNet(options.Seed * 7919u + 3u);
            Setup = options.BuildSetup();
            Devices = new BedDevice[options.Devices];
            options.Chaos.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < options.Devices; i++)
            {
                var tuning = new RollbackTuning { HashEvery = 1 };
                options.Tune?.Invoke(tuning, i);
                FakeNetChannel channel = Net.AddPeer();
                if (i > 0) Net.SetProfile(i, options.Links[i]);
                var clock = new FakeDeviceClock(options.Seed * 31u + (uint)i, options.Profiles[i]);
                var hand = new ScriptedHand(options.Seed * 131u + (uint)i, Setup.SeatOf(i) == 0) { IsQuiet = true };
                Devices[i] = new BedDevice(i, channel, clock, options.Factory(i), tuning, hand);
            }
        }

        public BedOptions Options { get; }
        public FakeNet Net { get; }
        public TurnSetup Setup { get; }
        public BedDevice[] Devices { get; }
        public BedDevice Host => Devices[0];
        public double Now => Net.Now;

        /// <summary>갱신마다 부른다 (시험이 끼워 넣는 검사).</summary>
        public Action<NetBed, BedDevice> Updated { get; set; }

        public bool AllEnded
        {
            get
            {
                foreach (BedDevice d in Devices)
                {
                    if (!d.IsDead && d.Session.Phase != SessionPhase.Ended) return false;
                }

                return true;
            }
        }

        /// <summary>그 기기의 프로세스가 죽는다. notify 면 전송이 알아채 남은 쪽에 알린다.</summary>
        public void Kill(int device, bool notify)
        {
            Devices[device].IsDead = true;
            Net.Kill(device, notify);
        }

        /// <summary>살아 있는 기기가 모두 끝날 때까지 돈다. 제한 시간을 넘기면 교착이다.</summary>
        public void Run()
        {
            while (Tick())
            {
            }

            if (!AllEnded) throw new BedException("제한 시간 안에 끝나지 않았다 (교착)\n" + Dump());

            // 남은 말 (끝 기록) 이 마저 가게 조금 더 돌린다
            double until = Net.Now + 1.0;
            while (Net.Now < until && TickOne())
            {
            }
        }

        /// <summary>가상 시각이 그때가 될 때까지 돈다.</summary>
        public void RunUntil(double time)
        {
            while (NextTime() < time && TickOne())
            {
            }

            Net.AdvanceTo(time);
        }

        /// <summary>조건이 설 때까지 돈다. 제한 시간을 넘기면 던진다.</summary>
        public void RunUntil(Func<bool> condition, string what)
        {
            while (!condition())
            {
                if (Net.Now > Options.MaxSeconds || !TickOne()) throw new BedException("기다리던 일이 일어나지 않았다: " + what + "\n" + Dump());
            }
        }

        /// <summary>기기 하나를 한 번 갱신한다. 모두 끝났거나 제한 시간을 넘겼으면 거짓.</summary>
        public bool Tick()
        {
            if (AllEnded || Net.Now > Options.MaxSeconds) return false;
            return TickOne();
        }

        private double NextTime()
        {
            BedDevice next = Next();
            return next == null ? double.PositiveInfinity : next.Clock.NextUpdate;
        }

        private BedDevice Next()
        {
            BedDevice next = null;
            foreach (BedDevice d in Devices)
            {
                if (!d.IsDead && (next == null || d.Clock.NextUpdate < next.Clock.NextUpdate)) next = d;
            }

            return next;
        }

        private bool TickOne()
        {
            BedDevice d = Next();
            if (d == null) return false;
            Net.AdvanceTo(d.Clock.NextUpdate);
            while (_chaosAt < Options.Chaos.Count && Options.Chaos[_chaosAt].Key <= Net.Now)
            {
                Options.Chaos[_chaosAt++].Value(this);
            }

            // 벌어진 일이 이 기기를 죽였거나 얼렸을 수 있다
            if (d.IsDead || d.Clock.NextUpdate > Net.Now) return true;
            double local = d.Clock.Local(Net.Now);
            RollbackSession s = d.Session;
            if (!d.HasStarted)
            {
                d.HasStarted = true;
                if (d.Index == 0)
                {
                    var guests = new int[Devices.Length - 1];
                    for (int i = 1; i < Devices.Length; i++)
                    {
                        guests[i - 1] = i;
                    }

                    s.Host(Setup, guests, guests.Length, local);
                }
                else
                {
                    s.Join((Setup.Turn + Options.TurnOffsets[d.Index]) & 0xFF, local);
                }
            }

            bool wasRunning = s.Phase == SessionPhase.Running;
            int seat = wasRunning ? s.MySeat : -1;
            int knownBefore = seat >= 0 ? s.Log.Known(seat) : 0;
            int packetsBefore = s.Stats.PacketsSent;
            d.Hand.IsQuiet = !wasRunning || seat < 0 || s.Confirmed.IsDone;
            PackedInput input = d.Hand.Sample(Net.Now);
            if (input.ItemPress && !d.HasPendingPress)
            {
                d.HasPendingPress = true;
                d.PressesIssued++;
            }

            s.Update(local, input);
            d.Updates++;
            if (seat >= 0)
            {
                for (int f = knownBefore; f < s.Log.Known(seat); f++)
                {
                    if (!s.Log.Get(seat, f).ItemPress) continue;
                    d.PressesStamped++;
                    d.HasPendingPress = false;
                }
            }

            // 걷든 멈추든 갱신마다 보낸다 (혼자 끝내는 손님만 빼고)
            if (d.Index != 0 && wasRunning && s.Phase == SessionPhase.Running && !s.IsSolo && s.Stats.PacketsSent == packetsBefore)
            {
                throw new BedException("기기 " + d.Index + " 가 갱신에서 아무것도 보내지 않았다 (프레임 " + s.Frame + ")");
            }

            Check(d);
            TraceClock(d);
            Updated?.Invoke(this, d);
            d.Clock.Advance();
            return true;
        }

        // 갱신마다 보는 불변식: C ≤ P ≤ C + W, 예측 세계 = 확정 세계를 복사해 다시 돈 것, 받은 입력이 적힌 것과 다르지 않다
        private void Check(BedDevice d)
        {
            RollbackSession s = d.Session;
            if (s.Setup == null || s.Confirmed == null) return;
            INetSim c = s.Confirmed;
            INetSim p = s.Predicted;
            int window = d.Tuning.Window;
            if (c.Frame > p.Frame || p.Frame > c.Frame + window || p.Frame != s.Frame)
            {
                throw new BedException("기기 " + d.Index + ": C ≤ P ≤ C + W 가 깨졌다 (C " + c.Frame + ", P " + p.Frame + ", 프레임 " + s.Frame + ", W " + window + ")");
            }

            if (c.Frame != d.Sink.Hashes.Count) throw new BedException("기기 " + d.Index + ": 확정 프레임의 알림이 빠졌다");
            if (s.Log.Conflicts != 0 && !Options.AllowsConflicts) throw new BedException("기기 " + d.Index + ": 이미 받은 프레임의 입력이 다르게 왔다");

            // 예측 세계는 프레임이 흐르는 동안만 맞춘다 (메시지로 끝난 갱신과 확정 세계가 끝난 뒤에는 손대지 않는다)
            if (s.Phase != SessionPhase.Running || c.IsDone) return;
            if (Options.CheckPredictionEvery <= 0 || d.Updates % Options.CheckPredictionEvery != 0) return;
            if (d.Scratch == null) d.Scratch = d.Factory.Create(s.Setup);
            d.Scratch.CopyFrom(c);
            Replay(d.Scratch, s.Log, s.Frame, true);
            if (d.Scratch.Hash() != p.Hash())
            {
                throw new BedException("기기 " + d.Index + ": 예측 세계가 확정 세계를 복사해 다시 돈 것과 다르다 (C " + c.Frame + ", P " + p.Frame + ")");
            }
        }

        // sim 을 기록의 입력으로 until 프레임까지 보낸다. predict 면 없는 입력을 예측으로 채운다.
        private void Replay(INetSim sim, InputLog log, int until, bool predict)
        {
            while (sim.Frame < until)
            {
                int frame = sim.Frame;
                int hands = log.HandMask(frame);
                for (int seat = 0; seat < log.SeatCount; seat++)
                {
                    if ((hands & (1 << seat)) != 0) _inputs[seat] = predict ? log.Predict(seat, frame) : log.Get(seat, frame);
                }

                sim.Advance(_inputs, hands, log.TakeOverMask(frame));
            }
        }

        private void TraceClock(BedDevice d)
        {
            BedDevice h = Host;
            if (d.Index == 0 || h.IsDead || d.Session.IsSolo) return;
            if (d.Session.Phase != SessionPhase.Running || h.Session.Phase != SessionPhase.Running) return;
            if (d.Session.Confirmed.IsDone || h.Session.Confirmed.IsDone) return;
            double mine = d.Session.Epoch - d.Clock.Offset;
            double theirs = h.Session.Epoch - h.Clock.Offset;
            if (Net.Now < theirs) return;
            double frames = Math.Abs(mine - theirs) * FramesPerSecond;
            d.ClockSamples++;
            if (frames <= 1.0) d.ClockWithinOne++;
            else d.ClockLastBadAt = Net.Now;
            if (frames > d.ClockWorst) d.ClockWorst = frames;
        }

        /// <summary>
        /// 턴이 끝난 뒤의 검사. 기기마다: 확정 세계의 프레임마다의 해시와 사건이 입력 기록을 그대로 다시 돈 것 (신탁) 과 같다,
        /// 느낌 흐름 = 확정 사건 (한 번씩) + 물린 것, 누름이 사라지지 않았다. 기기 사이: 끝까지 함께한 손님은 방장과 프레임마다 같고 판정이 방장의 값이다.
        /// </summary>
        public void Verify()
        {
            foreach (BedDevice d in Devices)
            {
                RollbackSession s = d.Session;
                if (s.Setup == null || s.Confirmed == null) continue;
                VerifyOracle(d);
                VerifyEvents(d);
                if (s.Log.Conflicts != 0) throw new BedException("기기 " + d.Index + ": 입력이 바뀌어 왔다");
                int owed = d.HasPendingPress ? 1 : 0;
                if (d.PressesStamped != d.PressesIssued - owed)
                {
                    throw new BedException("기기 " + d.Index + ": 누름이 사라졌다 (낸 것 " + d.PressesIssued + ", 찍힌 것 " + d.PressesStamped + ")");
                }
            }

            BedDevice h = Host;
            foreach (BedDevice d in Devices)
            {
                if (d.Index == 0 || d.Session.Setup == null || h.Session.Confirmed == null) continue;
                SessionOutcome outcome = d.Session.Outcome;
                if (d.Session.IsSolo || outcome == SessionOutcome.Desync) continue;

                // 함께한 프레임은 방장과 같다
                int shared = Math.Min(d.Sink.Hashes.Count, h.Sink.Hashes.Count);

                // 방장이 넘겨받은 자리의 손님은 거기까지만 함께했다: 방장에 닿지 못한 제 입력으로 더 간 프레임은 버려진 것이다
                int seat = Setup.SeatOf(d.Index);
                if (seat >= 0 && h.Session.Log.AiFrom(seat) < shared) shared = h.Session.Log.AiFrom(seat);
                for (int f = 0; f < shared; f++)
                {
                    if (d.Sink.Hashes[f] != h.Sink.Hashes[f]) throw new BedException("기기 " + d.Index + " 의 확정 세계가 프레임 " + f + " 뒤에 방장과 다르다");
                }

                if (outcome != SessionOutcome.Finished) continue;
                if (h.Session.Outcome != SessionOutcome.Finished) throw new BedException("손님은 끝났다는데 방장은 아니다: " + h.Session.Outcome);
                if (d.Sink.Hashes.Count != h.Sink.Hashes.Count) throw new BedException("기기 " + d.Index + " 의 끝 프레임이 방장과 다르다");
                TurnRecord mine = d.Session.Result;
                TurnRecord theirs = h.Session.Result;
                if (mine.Finished != theirs.Finished || mine.Ticks != theirs.Ticks || !mine.Progress.Equals(theirs.Progress))
                {
                    throw new BedException("기기 " + d.Index + " 의 판정 기록이 방장의 값이 아니다");
                }

                VerifySameLog(d, h, d.Sink.Hashes.Count);
            }
        }

        private void VerifyOracle(BedDevice d)
        {
            RollbackSession s = d.Session;
            INetSim oracle = d.Factory.Create(s.Setup);
            int at = 0;
            for (int f = 0; f < d.Sink.Hashes.Count; f++)
            {
                Replay(oracle, s.Log, f + 1, false);
                for (int i = 0; i < oracle.EventCount; i++)
                {
                    SimEvent e = oracle.GetEvent(i);
                    if (at >= d.Sink.Confirmed.Count) throw new BedException("기기 " + d.Index + ": 확정 사건이 빠졌다 (프레임 " + f + ", " + e.Type + ")");
                    Stamped got = d.Sink.Confirmed[at++];
                    if (got.Frame != f || got.Tick != oracle.Tick || got.Event.Type != e.Type || got.Event.Actor != e.Actor || got.Event.Target != e.Target
                        || !got.Event.Value.Equals(e.Value) || got.Event.Flags != e.Flags)
                    {
                        throw new BedException("기기 " + d.Index + ": 확정 사건이 신탁과 다르다 (프레임 " + f + ": " + got + ")");
                    }
                }

                if (oracle.Hash() != d.Sink.Hashes[f])
                {
                    throw new BedException("기기 " + d.Index + ": 확정 세계가 입력 기록을 다시 돈 것과 프레임 " + f + " 뒤에 다르다");
                }
            }

            if (at != d.Sink.Confirmed.Count) throw new BedException("기기 " + d.Index + ": 확정 사건이 신탁보다 많다");
        }

        private static void VerifyEvents(BedDevice d)
        {
            var balance = new Dictionary<int, int>();
            var feltVerdicts = new List<Stamped>();
            var realVerdicts = new List<Stamped>();
            foreach (Stamped e in d.Sink.Felt)
            {
                if (EventLedger.IsVerdict(e.Event.Type)) feltVerdicts.Add(e);
                else Add(balance, e.Key, 1);
            }

            foreach (Stamped e in d.Sink.Confirmed)
            {
                if (EventLedger.IsVerdict(e.Event.Type)) realVerdicts.Add(e);
                else Add(balance, e.Key, -1);
            }

            foreach (Stamped e in d.Sink.Retracted)
            {
                if (EventLedger.IsVerdict(e.Event.Type)) throw new BedException("기기 " + d.Index + ": 판정의 사건을 물렸다: " + e);
                Add(balance, e.Key, -1);
            }

            // 판정은 확정된 것만, 그대로 난다
            if (feltVerdicts.Count != realVerdicts.Count) throw new BedException("기기 " + d.Index + ": 판정의 사건이 확정과 다르게 났다");
            for (int i = 0; i < feltVerdicts.Count; i++)
            {
                if (feltVerdicts[i].Frame != realVerdicts[i].Frame || feltVerdicts[i].Key != realVerdicts[i].Key)
                {
                    throw new BedException("기기 " + d.Index + ": 판정의 사건이 확정과 다르게 났다: " + feltVerdicts[i]);
                }
            }

            // 턴이 확정으로 끝났으면: 느낀 것 = 확정된 것 (빠짐없이 한 번) + 물린 것. 중간에 끝났으면 아직 가려지지 않은 것이 남는다.
            SessionOutcome outcome = d.Session.Outcome;
            bool isSettled = outcome == SessionOutcome.Finished || outcome == SessionOutcome.FinishedAlone;
            foreach (KeyValuePair<int, int> pair in balance)
            {
                if (pair.Value < 0 || (isSettled && pair.Value != 0))
                {
                    throw new BedException("기기 " + d.Index + ": 느낌 흐름이 맞지 않는다 (열쇠 " + pair.Key.ToString("X") + ", 차 " + pair.Value + ")");
                }
            }
        }

        private static void Add(Dictionary<int, int> balance, int key, int by)
        {
            balance.TryGetValue(key, out int value);
            balance[key] = value + by;
        }

        private static void VerifySameLog(BedDevice d, BedDevice h, int frames)
        {
            InputLog a = d.Session.Log;
            InputLog b = h.Session.Log;
            if (a.InputMask != b.InputMask) throw new BedException("입력 자리가 다르다");
            for (int seat = 0; seat < a.SeatCount; seat++)
            {
                if (!a.IsInputSeat(seat)) continue;
                int until = Math.Min(frames, Math.Min(a.AiFrom(seat), b.AiFrom(seat)));
                if (a.AiFrom(seat) < frames || b.AiFrom(seat) < frames)
                {
                    if (a.AiFrom(seat) != b.AiFrom(seat)) throw new BedException("자리 " + seat + " 를 넘겨받은 프레임이 기기 " + d.Index + " 와 방장에서 다르다");
                }

                for (int f = 0; f < until; f++)
                {
                    if (!a.Get(seat, f).Equals(b.Get(seat, f))) throw new BedException("자리 " + seat + " 의 프레임 " + f + " 입력이 기기 " + d.Index + " 와 방장에서 다르다");
                }
            }
        }

        /// <summary>기기마다의 상태 (실패했을 때 붙인다).</summary>
        public string Dump()
        {
            var text = new StringBuilder();
            text.Append("씨앗 ").Append(Options.Seed).Append(", 가상 시각 ").Append(Net.Now.ToString("F3")).Append(", D ").Append(Setup.Delay).Append('\n');
            foreach (BedDevice d in Devices)
            {
                RollbackSession s = d.Session;
                text.Append("  기기 ").Append(d.Index).Append(d.IsDead ? " (죽음)" : string.Empty).Append(": ").Append(s.Phase).Append('/').Append(s.Outcome);
                text.Append(" 자리 ").Append(s.MySeat).Append(" 프레임 ").Append(s.Frame);
                if (s.Confirmed != null)
                {
                    text.Append(" C ").Append(s.Confirmed.Frame).Append(s.Confirmed.IsDone ? " (끝)" : string.Empty).Append(" 기다림 ").Append(s.WaitingMask);
                    text.Append(" 받은 끝");
                    for (int seat = 0; seat < s.Log.SeatCount; seat++)
                    {
                        text.Append(' ').Append(s.Log.IsInputSeat(seat) ? s.Log.Known(seat).ToString() : "-");
                        if (s.Log.AiFrom(seat) != InputLog.NoTakeOver) text.Append("(AI ").Append(s.Log.AiFrom(seat)).Append(')');
                    }
                }

                text.Append(s.IsSolo ? " 혼자" : string.Empty).Append(" W ").Append(d.Tuning.Window).Append('\n');
            }

            return text.ToString();
        }
    }
}
