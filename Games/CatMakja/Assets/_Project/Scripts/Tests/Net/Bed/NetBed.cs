using System;
using System.Collections.Generic;
using System.Text;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 가짜 방 위의 기기 여러 대 (M2 검토 5.3): 가짜 채널 × 가짜 기기 시계 × 세션. 가상 시계로 기기를 하나씩 갱신하고,
    /// 갱신마다 계약의 불변식을 본다. 깨지면 BedException 을 던진다. 턴이 끝나면 Verify 가 신탁 (입력 기록을 그대로 다시 돈 것) 과 견준다.
    /// 기기마다 링크 하나가 판이 사는 동안 살고, 턴마다 세션을 새로 만든다 (BedOptions.Turns). 진짜 주인처럼 갱신마다
    /// 링크의 Pump → 세션의 Update → 링크의 Flush 를 부른다.
    /// </summary>
    internal sealed class NetBed
    {
        private const double FramesPerSecond = 60.0;

        private readonly PackedInput[] _inputs = new PackedInput[TurnSetup.MaxSeats];
        private int _chaosAt;

        public NetBed(BedOptions options)
            : this(options, new FakeWire(options.Seed * 7919u + 3u))
        {
        }

        /// <summary>wire 가 채널을 내주고 판의 시계를 움직인다 (진짜 전송 위의 판은 실제 시간으로 돈다).</summary>
        public NetBed(BedOptions options, IBedWire wire)
        {
            Options = options;
            Wire = wire;
            Net = (wire as FakeWire)?.Net;
            Setups = new TurnSetup[options.Turns];
            for (int k = 0; k < Setups.Length; k++)
            {
                Setups[k] = options.BuildSetup(k);
            }

            Devices = new BedDevice[options.Devices];
            options.Chaos.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < options.Devices; i++)
            {
                var tuning = new RollbackTuning { HashEvery = 1 };
                options.Tune?.Invoke(tuning, i);
                INetChannel channel = wire.Open(i, options.Links[i]);
                var clock = new FakeDeviceClock(options.Seed * 31u + (uint)i, options.Profiles[i]);
                var hand = new ScriptedHand(options.Seed * 131u + (uint)i, Setup.SeatOf(i) == 0) { IsQuiet = true };
                var linkTuning = new LinkTuning();
                options.TuneLink?.Invoke(linkTuning, i);
                Devices[i] = new BedDevice(i, channel, clock, options.Factory(i), tuning, linkTuning, hand);
                Devices[i].BeginTurn(0, Setups[0]);
            }
        }

        public BedOptions Options { get; }
        public IBedWire Wire { get; }

        /// <summary>가짜 방 (진짜 전송 위의 판에서는 null).</summary>
        public FakeNet Net { get; }
        /// <summary>턴마다의 차림. Setup 은 첫 턴의 것이다.</summary>
        public TurnSetup[] Setups { get; }
        public TurnSetup Setup => Setups[0];
        public BedDevice[] Devices { get; }
        public BedDevice Host => Devices[0];
        public double Now => Wire.Now;

        /// <summary>갱신마다 부른다 (시험이 끼워 넣는 검사).</summary>
        public Action<NetBed, BedDevice> Updated { get; set; }

        public bool AllEnded
        {
            get
            {
                foreach (BedDevice d in Devices)
                {
                    if (!d.IsDead && (d.Turn.Number < Setups.Length - 1 || d.Session.Phase != SessionPhase.Ended)) return false;
                }

                return true;
            }
        }

        /// <summary>그 기기의 프로세스가 죽는다. notify 면 전송이 알아채 남은 쪽에 알린다.</summary>
        public void Kill(int device, bool notify)
        {
            Devices[device].IsDead = true;
            Wire.Kill(device, notify);
        }

        /// <summary>살아 있는 기기가 모두 끝날 때까지 돈다. 제한 시간을 넘기면 교착이다.</summary>
        public void Run()
        {
            while (Tick())
            {
            }

            if (!AllEnded) throw new BedException("제한 시간 안에 끝나지 않았다 (교착)\n" + Dump());

            // 남은 말 (끝 기록) 이 마저 가게 조금 더 돌린다
            double until = Wire.Now + 1.0;
            while (Wire.Now < until && TickOne())
            {
            }
        }

        /// <summary>가상 시각이 그때가 될 때까지 돈다.</summary>
        public void RunUntil(double time)
        {
            while (NextTime() < time && TickOne())
            {
            }

            Wire.AdvanceTo(time);
        }

        /// <summary>조건이 설 때까지 돈다. 제한 시간을 넘기면 던진다.</summary>
        public void RunUntil(Func<bool> condition, string what)
        {
            while (!condition())
            {
                if (Wire.Now > Options.MaxSeconds || !TickOne()) throw new BedException("기다리던 일이 일어나지 않았다: " + what + "\n" + Dump());
            }
        }

        /// <summary>기기 하나를 한 번 갱신한다. 모두 끝났거나 제한 시간을 넘겼으면 거짓.</summary>
        public bool Tick()
        {
            if (AllEnded || Wire.Now > Options.MaxSeconds) return false;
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
            Wire.AdvanceTo(d.Clock.NextUpdate);
            while (_chaosAt < Options.Chaos.Count && Options.Chaos[_chaosAt].Key <= Wire.Now)
            {
                Options.Chaos[_chaosAt++].Value(this);
            }

            // 벌어진 일이 이 기기를 죽였거나 얼렸을 수 있다
            if (d.IsDead || d.Clock.NextUpdate > Wire.Now) return true;
            double local = d.Clock.Local(Wire.Now);

            // 진짜 주인의 차례: 받고 (Pump) → 턴을 돌리고 → 보낸다 (Flush)
            d.Link.Pump(local);
            BedTurn turn = d.Turn;
            if (turn.Session.Phase == SessionPhase.Ended)
            {
                if (turn.EndedAt < 0.0) turn.EndedAt = Wire.Now;
                if (turn.Number < Setups.Length - 1 && Wire.Now >= turn.EndedAt + Options.OpenGaps[d.Index])
                {
                    turn = d.BeginTurn(turn.Number + 1, Setups[turn.Number + 1]);
                }
            }

            RollbackSession s = turn.Session;
            if (!turn.HasStarted)
            {
                turn.HasStarted = true;
                if (d.Index == 0)
                {
                    int[] guests = Options.HostGuests;
                    int count = guests == null ? 0 : guests.Length;
                    if (guests == null)
                    {
                        guests = new int[Devices.Length - 1];
                        for (int i = 1; i < Devices.Length; i++)
                        {
                            if (d.Link.IsConnected(i)) guests[count++] = i;
                        }
                    }

                    s.Host(turn.Setup, guests, count, local);
                }
                else
                {
                    s.Join((turn.Setup.Turn + Options.TurnOffsets[d.Index]) & TurnSetup.MaxTurn, local);
                }
            }

            bool wasRunning = s.Phase == SessionPhase.Running;
            int seat = wasRunning ? s.MySeat : -1;
            int handSeat = s.Setup != null ? s.MySeat : -1;
            int frameBefore = s.Frame;
            int stampedBefore = handSeat >= 0 ? s.Log.Known(handSeat) : 0;
            int knownBefore = seat >= 0 ? stampedBefore : 0;
            int packetsBefore = s.Stats.PacketsSent;
            d.Hand.IsQuiet = !wasRunning || seat < 0 || s.Confirmed.IsDone;
            PackedInput input = d.Hand.Sample(Wire.Now);
            if (input.ItemPress && !turn.HasPendingPress)
            {
                turn.HasPendingPress = true;
                turn.PressesIssued++;
            }

            s.Update(local, input);
            d.Link.Flush();
            bool wasShoving = turn.WasShoving;
            turn.WasShoving = input.Shove;
            d.Updates++;
            if (handSeat >= 0 && (wasRunning || s.Phase == SessionPhase.Running)) CheckStamps(d, turn, handSeat, frameBefore, stampedBefore, input, wasShoving);
            if (seat >= 0)
            {
                for (int f = knownBefore; f < s.Log.Known(seat); f++)
                {
                    if (!s.Log.Get(seat, f).ItemPress) continue;
                    turn.PressesStamped++;
                    turn.HasPendingPress = false;
                }
            }

            // 걷든 멈추든 갱신마다 보낸다 (혼자 끝내는 손님만 빼고)
            if (d.Index != 0 && wasRunning && s.Phase == SessionPhase.Running && !s.IsSolo && s.Stats.PacketsSent == packetsBefore)
            {
                throw new BedException("기기 " + d.Index + " 가 갱신에서 아무것도 보내지 않았다 (프레임 " + s.Frame + ")");
            }

            if (s.Phase == SessionPhase.Ended && turn.EndedAt < 0.0) turn.EndedAt = Wire.Now;
            Check(d);
            TraceClock(d);
            Updated?.Invoke(this, d);
            d.Clock.Advance();
            return true;
        }

        // 찍힌 입력은 "그때의 손, 그때의 프레임 + D" 다. 세션의 기록을 다시 쓰는 신탁은 기록에 무엇이 적히는가의 실수를 못 보니,
        // 판이 손의 값과 갱신 전의 프레임을 따로 쥐고 견준다.
        private void CheckStamps(BedDevice d, BedTurn turn, int seat, int frameBefore, int knownBefore, PackedInput input, bool wasShoving)
        {
            RollbackSession s = turn.Session;

            // 프레임을 못 만든 갱신의 누름은 다음에 찍히는 프레임에 든다: 소품 단추와 밀치기를 막 누른 순간. 쥐고 있음은 찍히는 갱신의 값 그대로다
            // (그사이에 뗐으면 뗀 것이다: 오프라인과 같은 손맛). 한 갱신에 여러 프레임을 만들면 누름은 첫 프레임에만 든다.
            if (input.ItemPress) turn.CarryBits |= PackedInput.ItemPressBit;
            if (input.Shove && !wasShoving) turn.CarryBits |= PackedInput.ShoveBit;
            if (s.Log.AiFrom(seat) != InputLog.NoTakeOver) return;
            int delay = s.Setup.Delay;
            int knownAfter = s.Log.Known(seat);
            for (int f = knownBefore; f < knownAfter; f++)
            {
                int bits = f == knownBefore ? input.Bits | turn.CarryBits : input.Bits & ~PackedInput.ItemPressBit;
                PackedInput got = s.Log.Get(seat, f);
                turn.StampsChecked++;
                if (f < frameBefore + delay || f > s.Frame + delay)
                {
                    throw new BedException("기기 " + d.Index + ": 프레임 " + f + " 에 찍혔는데 그 갱신의 프레임은 " + frameBefore + " → " + s.Frame + ", D 는 " + delay + " 다");
                }

                if (got.X != input.X || got.Y != input.Y || got.Bits != bits)
                {
                    throw new BedException("기기 " + d.Index + ": 프레임 " + f + " 에 찍힌 값 (" + got.X + ", " + got.Y + ", " + got.Bits + ") 이 그 갱신의 손 ("
                        + input.X + ", " + input.Y + ", " + bits + ") 과 다르다");
                }
            }

            if (knownAfter > knownBefore) turn.CarryBits = 0;

            // 찍힌 끝은 프레임 + D 이거나 (만든 프레임까지) 그보다 하나 앞이다 (창이 차서 아직 못 만든 프레임의 것)
            if (s.Phase == SessionPhase.Running && !s.Confirmed.IsDone && knownAfter != s.Frame + delay && knownAfter != s.Frame + delay + 1)
            {
                throw new BedException("기기 " + d.Index + ": 찍힌 끝 " + knownAfter + " 이 프레임 " + s.Frame + " + D " + delay + " (또는 하나 앞) 이 아니다");
            }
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
            BedTurn turn = d.Turn;
            if (turn.Scratch == null) turn.Scratch = d.Factory.Create(s.Setup);
            turn.Scratch.CopyFrom(c);
            Replay(turn.Scratch, s.Log, s.Frame, true);
            if (turn.Scratch.Hash() != p.Hash())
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
            if (Wire.Now < theirs) return;
            double frames = Math.Abs(mine - theirs) * FramesPerSecond;
            d.ClockSamples++;
            if (frames <= 1.0) d.ClockWithinOne++;
            else d.ClockLastBadAt = Wire.Now;
            if (frames > d.ClockWorst) d.ClockWorst = frames;
        }

        /// <summary>
        /// 턴이 끝난 뒤의 검사. 기기마다: 확정 세계의 프레임마다의 해시와 사건이 입력 기록을 그대로 다시 돈 것 (신탁) 과 같다,
        /// 느낌 흐름 = 확정 사건 (한 번씩) + 물린 것, 누름이 사라지지 않았다. 기기 사이: 끝까지 함께한 손님은 방장과 프레임마다 같고 판정이 방장의 값이다.
        /// </summary>
        public void Verify()
        {
            for (int k = 0; k < Setups.Length; k++)
            {
                VerifyTurn(k);
            }
        }

        private void VerifyTurn(int number)
        {
            foreach (BedDevice d in Devices)
            {
                BedTurn t = d.TurnAt(number);
                if (t == null || t.Session.Setup == null || t.Session.Confirmed == null) continue;
                VerifyOracle(d, t);
                VerifyEvents(d, t);
                if (t.Session.Log.Conflicts != 0) throw new BedException("기기 " + d.Index + ": 입력이 바뀌어 왔다");
                int owed = t.HasPendingPress ? 1 : 0;
                if (t.PressesStamped != t.PressesIssued - owed)
                {
                    throw new BedException("기기 " + d.Index + ": 누름이 사라졌다 (낸 것 " + t.PressesIssued + ", 찍힌 것 " + t.PressesStamped + ")");
                }
            }

            BedTurn h = Host.TurnAt(number);
            foreach (BedDevice d in Devices)
            {
                BedTurn t = d.TurnAt(number);
                if (d.Index == 0 || t == null || h == null || t.Session.Setup == null || h.Session.Confirmed == null) continue;
                SessionOutcome outcome = t.Session.Outcome;
                if (t.Session.IsSolo || outcome == SessionOutcome.Desync) continue;

                // 함께한 프레임은 방장과 같다
                int shared = Math.Min(t.Sink.Hashes.Count, h.Sink.Hashes.Count);

                // 방장이 넘겨받은 자리의 손님은 거기까지만 함께했다: 방장에 닿지 못한 제 입력으로 더 간 프레임은 버려진 것이다
                int seat = Setups[number].SeatOf(d.Index);
                if (seat >= 0 && h.Session.Log.AiFrom(seat) < shared) shared = h.Session.Log.AiFrom(seat);
                for (int f = 0; f < shared; f++)
                {
                    if (t.Sink.Hashes[f] != h.Sink.Hashes[f]) throw new BedException("기기 " + d.Index + " 의 확정 세계가 프레임 " + f + " 뒤에 방장과 다르다");
                }

                if (outcome != SessionOutcome.Finished) continue;
                if (h.Session.Outcome != SessionOutcome.Finished) throw new BedException("손님은 끝났다는데 방장은 아니다: " + h.Session.Outcome);
                if (t.Sink.Hashes.Count != h.Sink.Hashes.Count) throw new BedException("기기 " + d.Index + " 의 끝 프레임이 방장과 다르다");
                TurnRecord mine = t.Session.Result;
                TurnRecord theirs = h.Session.Result;
                if (mine.Finished != theirs.Finished || mine.Ticks != theirs.Ticks || !mine.Progress.Equals(theirs.Progress))
                {
                    throw new BedException("기기 " + d.Index + " 의 판정 기록이 방장의 값이 아니다");
                }

                VerifySameLog(d, t, h, t.Sink.Hashes.Count);
            }
        }

        private void VerifyOracle(BedDevice d, BedTurn t)
        {
            RollbackSession s = t.Session;
            INetSim oracle = d.Factory.Create(s.Setup);
            int at = 0;
            for (int f = 0; f < t.Sink.Hashes.Count; f++)
            {
                Replay(oracle, s.Log, f + 1, false);
                for (int i = 0; i < oracle.EventCount; i++)
                {
                    SimEvent e = oracle.GetEvent(i);
                    if (at >= t.Sink.Confirmed.Count) throw new BedException("기기 " + d.Index + ": 확정 사건이 빠졌다 (프레임 " + f + ", " + e.Type + ")");
                    Stamped got = t.Sink.Confirmed[at++];
                    if (got.Frame != f || got.Tick != oracle.Tick || got.Event.Type != e.Type || got.Event.Actor != e.Actor || got.Event.Target != e.Target
                        || !got.Event.Value.Equals(e.Value) || got.Event.Flags != e.Flags)
                    {
                        throw new BedException("기기 " + d.Index + ": 확정 사건이 신탁과 다르다 (프레임 " + f + ": " + got + ")");
                    }
                }

                if (oracle.Hash() != t.Sink.Hashes[f])
                {
                    throw new BedException("기기 " + d.Index + ": 확정 세계가 입력 기록을 다시 돈 것과 프레임 " + f + " 뒤에 다르다");
                }
            }

            if (at != t.Sink.Confirmed.Count) throw new BedException("기기 " + d.Index + ": 확정 사건이 신탁보다 많다");
        }

        private static void VerifyEvents(BedDevice d, BedTurn t)
        {
            var balance = new Dictionary<int, int>();
            var feltVerdicts = new List<Stamped>();
            var realVerdicts = new List<Stamped>();
            foreach (Stamped e in t.Sink.Felt)
            {
                if (EventLedger.IsVerdict(e.Event.Type)) feltVerdicts.Add(e);
                else Add(balance, e.Key, 1);
            }

            foreach (Stamped e in t.Sink.Confirmed)
            {
                if (EventLedger.IsVerdict(e.Event.Type)) realVerdicts.Add(e);
                else Add(balance, e.Key, -1);
            }

            foreach (Stamped e in t.Sink.Retracted)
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
            SessionOutcome outcome = t.Session.Outcome;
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

        private static void VerifySameLog(BedDevice d, BedTurn t, BedTurn h, int frames)
        {
            InputLog a = t.Session.Log;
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
            text.Append("씨앗 ").Append(Options.Seed).Append(", 가상 시각 ").Append(Wire.Now.ToString("F3")).Append(", D ").Append(Setup.Delay).Append('\n');
            if (Host.Session.Outcome == SessionOutcome.Desync)
            {
                DesyncInfo info = Host.Session.Desync;
                text.Append("  방장이 접은 까닭 ").Append(info.Cause).Append(", 기기 ").Append(info.Peer).Append(", 프레임 ").Append(info.Frame).Append('\n');
            }

            foreach (BedDevice d in Devices)
            {
                RollbackSession s = d.Session;
                text.Append("  기기 ").Append(d.Index).Append(d.IsDead ? " (죽음)" : string.Empty).Append(" 턴 ").Append(d.Turn.Number).Append(": ").Append(s.Phase).Append('/').Append(s.Outcome);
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
