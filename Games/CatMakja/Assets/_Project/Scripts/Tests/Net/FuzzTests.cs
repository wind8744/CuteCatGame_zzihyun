using System;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 남이 보낸 값 (M2 §3.6, S3a 리뷰 보통 1, 사소 1·2·3): 모양이 맞는 메시지의 몸만 흔든다 (머리, 시각 머리, 턴은 제대로 쓴다).
    /// 무작위 바이트는 몸의 값까지 거의 닿지 못한다. 어느 방향이든 세션은 던지지 않고, 모든 세션이 유한한 시간 안에 끝난다.
    /// </summary>
    public sealed class FuzzTests
    {
        private const int DailyTurns = 150;
        private const int LongTurns = 3000;
        private const int ForgedPerTurn = 8;

        private readonly MessageKind[] _fromHost =
        {
            MessageKind.Input, MessageKind.Input, MessageKind.Input, MessageKind.SeatToAi, MessageKind.SeatToAi, MessageKind.TurnResult, MessageKind.HostEnd,
            MessageKind.StartAt, MessageKind.TurnStart, MessageKind.Desync, MessageKind.Abort, MessageKind.Probe,
        };

        private readonly MessageKind[] _fromGuest =
        {
            MessageKind.Input, MessageKind.Input, MessageKind.Input, MessageKind.Input, MessageKind.TurnEnd, MessageKind.Ready, MessageKind.Mismatch, MessageKind.Probe,
        };

        [Test]
        public void ShapedGarbage_NeverThrows_AndEverySessionEnds([Values(false, true)] bool fromHost)
        {
            int turns = NetNotes.IsLongSoak ? LongTurns : DailyTurns;
            var bytes = new byte[1200];
            var outcomes = new int[Enum.GetValues(typeof(SessionOutcome)).Length];
            for (uint seed = 1; seed <= turns; seed++)
            {
                var r = new FakeRandom((seed * 2654435761u) + (fromHost ? 7u : 3u));
                int devices = 2 + r.Below(3);
                BedOptions o = Beds.Toy(7000 + seed, devices, r.Chance(0.2) ? 0 : 8, r.Below(4));
                o.WithLinks(FakeLinkProfile.Lossy(0.02, 0.005, 0.01));
                o.AllowsConflicts = true;
                o.CheckPredictionEvery = 0;
                o.MaxSeconds = 150.0;
                int hashEvery = r.Chance(0.5) ? 1 : 10;
                int logFrames = r.Chance(0.5) ? 6000 : 16 + r.Below(200);
                o.Tune = (t, _) =>
                {
                    t.HashEvery = hashEvery;
                    t.LogFrames = logFrames;
                };
                var bed = new NetBed(o);
                int attackAfter = r.Below(240);

                // 절반의 턴은 턴을 접을 까닭이 없는 값만 흔든다 (받은 끝, 프레임, 시각): 접히지 않고 끝까지 가야 뒤의 메시지도 흔들린다
                bool isGentle = r.Chance(0.5);
                int sent = 0;
                try
                {
                    bed.Updated = (b, d) =>
                    {
                        if (d.Index != 0 || sent >= ForgedPerTurn || d.Updates < attackAfter || !r.Chance(0.2)) return;
                        sent++;
                        int attacker = fromHost ? 0 : 1 + r.Below(devices - 1);
                        int victim = fromHost ? 1 + r.Below(devices - 1) : 0;
                        MessageKind[] kinds = fromHost ? _fromHost : _fromGuest;
                        MessageKind kind = isGentle ? MessageKind.Input : kinds[r.Below(kinds.Length)];
                        bool isUnreliable = kind == MessageKind.Input || kind == MessageKind.Probe;
                        int length = Forge(ref r, bytes, kind, b, attacker, isGentle);
                        Forged.Send(b, attacker, victim, isUnreliable ? NetDelivery.Unreliable : NetDelivery.Reliable, new ReadOnlySpan<byte>(bytes, 0, length));
                    };

                    // 끝나지 않으면 판이 던진다 (제한 시간)
                    bed.Run();
                }
                catch (Exception e)
                {
                    Assert.Fail("씨앗 " + seed + " (" + (fromHost ? "방장 → 손님" : "손님 → 방장") + "): " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace + "\n" + bed.Dump());
                }

                foreach (BedDevice d in bed.Devices)
                {
                    outcomes[(int)d.Session.Outcome]++;
                }
            }

            var notes = new System.Text.StringBuilder();
            notes.Append(fromHost ? "방장 → 손님" : "손님 → 방장").Append(", ").Append(turns).Append(" 턴, 턴마다 흔든 메시지 ").Append(ForgedPerTurn).Append(" 개. 세션의 끝:");
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (outcomes[i] > 0) notes.Append(' ').Append((SessionOutcome)i).Append('=').Append(outcomes[i]);
            }

            NetNotes.Write("fuzz-" + (fromHost ? "host" : "guest"), notes.ToString());

            // 흔든 값이 몸까지 닿았다는 표시: 접힌 턴이 있다 (제 입력을 지어낸 손님, 엉뚱한 끝). 아무것도 끝나지 않은 채 남지 않았다.
            Assert.AreEqual(0, outcomes[(int)SessionOutcome.None]);
            Assert.Greater(outcomes[(int)SessionOutcome.Desync], 0, notes.ToString());
            Assert.Greater(outcomes[(int)SessionOutcome.Finished], 0, notes.ToString());
        }

        [Test]
        public void ForgedKnown_FarBeyondTheLog_DoesNotThrow([Values(false, true)] bool fromHost, [Values(1000000, int.MaxValue, -1, int.MinValue)] int known)
        {
            // 리뷰의 재현: 잘 짜인 입력 묶음인데 "여기까지 받았다" 만 터무니없다. 그 값이 다음 묶음의 시작이 되어 갱신마다 던졌다.
            BedOptions o = Beds.Toy(900, 3);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 60, "프레임이 흐른다");
            var bytes = new byte[256];
            int from = fromHost ? 0 : 1;
            NetWriter w = Forged.Unreliable(bytes, MessageKind.Input, o.Turn, bed.Devices[from].Clock.Local(bed.Now));
            w.Long(0L);
            w.Int(0);
            w.Byte(0);
            for (int seat = 0; seat < 3; seat++)
            {
                w.Int(known);
                w.Int(0);
                w.Byte(0);
            }

            Forged.Send(bed, from, fromHost ? 1 : 0, NetDelivery.Unreliable, w.AsSpan());

            bed.Run();
            bed.Verify();

            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, "받은 끝을 부풀려 봐야 덜 받을 뿐이다\n" + bed.Dump());
            }
        }

        [Test]
        public void SmallLog_GrowsDuringTheTurn_WithoutThrowing([Values(1, 16, 84, 300)] int logFrames, [Values(2, 3, 4)] int devices)
        {
            // 위조 없이도 났다: 상대의 "받은 끝" 이 내 기록의 처음 크기를 넘는 순간
            for (uint seed = 1; seed <= 6; seed++)
            {
                BedOptions o = Beds.Toy(1000 + seed, devices);
                o.WithLinks(FakeLinkProfile.Lossy(0.06, 0.02, 0.08));
                o.Tune = (t, i) => t.LogFrames = i == 0 ? logFrames : logFrames * (1 + i);

                NetBed bed = Beds.Play(o);

                foreach (BedDevice d in bed.Devices)
                {
                    Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
                }
            }
        }

        [Test]
        public void InputsFarAhead_AreAcceptedOnlyUpToTheLead()
        {
            // 손님이 제 자리의 입력을 한참 앞 프레임까지 미리 보낸다. 방장의 받은 끝이 지금 프레임 + D + 여유를 넘지 않는다.
            const int Lead = 60;
            BedOptions o = Beds.Toy(77, 2);
            o.AllowsConflicts = true;
            o.CheckPredictionEvery = 0;
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 60, "프레임이 흐른다");
            RollbackSession host = bed.Host.Session;
            int worst = int.MinValue;
            bed.Updated = (b, d) =>
            {
                if (d.Index == 0 && host.Phase == SessionPhase.Running) worst = Math.Max(worst, host.Log.Known(1) - (host.Frame + o.Delay));
            };
            var bytes = new byte[1200];
            for (int n = 0; n < 200 && host.Phase == SessionPhase.Running; n++)
            {
                int known = host.Log.Known(1);
                NetWriter w = Forged.Unreliable(bytes, MessageKind.Input, o.Turn, bed.Devices[1].Clock.Local(bed.Now));
                w.Long(0L);
                w.Int(0);
                w.Byte(0);
                for (int seat = 0; seat < 2; seat++)
                {
                    int count = seat == 1 ? byte.MaxValue : 0;
                    w.Int(0);
                    w.Int(known);
                    w.Byte(count);
                    for (int i = 0; i < count * PackedInput.Bytes; i++)
                    {
                        w.Byte(0);
                    }
                }

                Forged.Send(bed, 1, 0, NetDelivery.Unreliable, w.AsSpan());
                bed.Tick();
                bed.Tick();
            }

            bed.Run();

            Assert.LessOrEqual(worst, Lead, "방장의 받은 끝이 지금 프레임 + D 에서 여유를 넘어 달아났다");
            Assert.Greater(host.Stats.InputsDeferred, 0, "먼 앞의 입력을 세고 미뤘어야 한다");
            Assert.IsTrue(bed.AllEnded, bed.Dump());
        }

        [Test]
        public void AbsurdTakeOverFrame_DoesNotHangTheGuest([Values(int.MaxValue, 1000000, -5)] int from)
        {
            // 방장이 "그 자리는 F 부터 AI" 의 F 를 터무니없이 보낸다. 손님은 던지지 않고 유한한 시간 안에 끝난다.
            BedOptions o = Beds.Toy(905, 3);
            o.MaxSeconds = 90.0;
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 60, "프레임이 흐른다");
            var bytes = new byte[64];
            NetWriter w = Forged.Reliable(bytes, MessageKind.SeatToAi, o.Turn);
            w.Byte(2);
            w.Int(from);
            w.Int(0);
            w.Byte(0);
            Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());

            bed.Run();

            Assert.IsTrue(bed.AllEnded, bed.Dump());
        }

        [Test]
        public void TakeOverTail_LongerThanItsFrame_IsRefused()
        {
            // F 는 꼬리의 끝이다. F 를 넘겨 실은 꼬리는 그 자리의 입력을 F 뒤까지 박아 넣으려는 것이다.
            BedOptions o = Beds.Toy(906, 3);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Devices[1].Session.Frame > 60, "프레임이 흐른다");
            RollbackSession guest = bed.Devices[1].Session;
            int known = guest.Log.Known(2);
            int brokenBefore = guest.Stats.Broken;
            var bytes = new byte[128];
            NetWriter w = Forged.Reliable(bytes, MessageKind.SeatToAi, o.Turn);
            w.Byte(2);
            w.Int(known + 2);
            w.Int(known);
            w.Byte(10);
            for (int i = 0; i < 10 * PackedInput.Bytes; i++)
            {
                w.Byte(9);
            }

            Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());
            bed.RunUntil(() => guest.Stats.Broken > brokenBefore, "손님이 규약 밖의 넘겨받기를 센다");

            Assert.AreEqual(InputLog.NoTakeOver, guest.Log.AiFrom(2), "받아들이지 않는다");
            bed.Run();
            bed.Verify();
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1), bed.Dump());
        }

        [Test]
        public void TakeOverFrame_BeforeWhatIAlreadyHold_IsRefused()
        {
            // 그 자리의 입력은 방장을 거쳐서만 왔다: 내가 받은 끝보다 앞선 F 는 정직한 방장이 낼 수 없다. 받아들이면 이미 확정한 프레임을 되감아야 한다.
            BedOptions o = Beds.Toy(907, 3);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Devices[1].Session.Confirmed != null && bed.Devices[1].Session.Confirmed.Frame > 60, "확정 프레임이 흐른다");
            RollbackSession guest = bed.Devices[1].Session;
            int brokenBefore = guest.Stats.Broken;
            var bytes = new byte[128];
            NetWriter w = Forged.Reliable(bytes, MessageKind.SeatToAi, o.Turn);
            w.Byte(2);
            w.Int(10);
            w.Int(10);
            w.Byte(0);

            Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());
            bed.RunUntil(() => guest.Stats.Broken > brokenBefore, "손님이 규약 밖의 넘겨받기를 센다");

            Assert.AreEqual(InputLog.NoTakeOver, guest.Log.AiFrom(2), "받아들이지 않는다");
            bed.Run();
            bed.Verify();
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1), bed.Dump());
        }

        [Test]
        public void AbortForASetupMismatch_WhileRunning_IsIgnored()
        {
            // "차림이 달라 시작하지 않는다" 는 걷기 전에만 뜻이 있다. 걷는 중에 온 것은 규약 밖이다.
            BedOptions o = Beds.Toy(907, 2);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Devices[1].Session.Frame > 60, "프레임이 흐른다");
            var bytes = new byte[8];
            NetWriter w = Forged.Reliable(bytes, MessageKind.Abort, o.Turn);
            w.Byte((int)SessionOutcome.SetupMismatch);
            Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());
            w = Forged.Reliable(bytes, MessageKind.Abort, o.Turn);
            w.Byte(200);
            Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());

            bed.Run();
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1), bed.Dump());
            Assert.AreEqual(2, bed.Devices[1].Session.Stats.Broken);
        }

        [Test]
        public void SetupOutOfRange_IsRefusedByBothSides([Values(6, 200)] int item)
        {
            var setup = new TurnSetup { Turn = 1, Seed = 5u, Delay = 2, SeatCount = 2 };
            setup.SetSeat(0, 0, 0, 0, ItemKind.None);
            setup.SetSeat(1, 1, 0, 0, (ItemKind)item);
            var bytes = new byte[128];
            var w = new NetWriter(bytes);
            setup.Write(ref w);
            var r = new NetReader(bytes, w.Length);

            Assert.IsFalse(setup.IsValid(), "소품 번호가 범위 밖이다");
            Assert.IsFalse(new TurnSetup().Read(ref r), "받는 쪽도 읽지 않는다");

            setup.SetSeat(1, NetLimits.MaxPeers, 0, 0, ItemKind.None);
            Assert.IsFalse(setup.IsValid(), "자리 주인의 번호가 채널의 한도 밖이다");
            setup.SetSeat(1, NetLimits.MaxPeers - 1, 0, 0, ItemKind.Vacuum);
            Assert.IsTrue(setup.IsValid());
        }

        private static int Wild(ref FakeRandom r, int around)
        {
            switch (r.Below(8))
            {
                case 0: return int.MaxValue;
                case 1: return int.MinValue;
                case 2: return -1;
                case 3: return 0;
                case 4: return around + r.Below(5) - 2;
                case 5: return around + 1000 + r.Below(100000);
                case 6: return (int)r.NextUInt();
                default: return around;
            }
        }

        // 제대로 된 머리 + 흔든 몸
        private static int Forge(ref FakeRandom r, byte[] bytes, MessageKind kind, NetBed bed, int attacker, bool isGentle)
        {
            const double Huge = 1e12;
            RollbackSession any = bed.Host.Session;
            TurnSetup setup = bed.Setup;
            int frame = any.Frame;
            bool isUnreliable = kind == MessageKind.Input || kind == MessageKind.Probe;
            NetWriter w;
            if (isUnreliable)
            {
                // 시각 머리도 흔든다 (보낸 시각, 되돌려 주는 시각, 쥐고 있던 시간)
                w = new NetWriter(bytes);
                w.Byte(Wire.Head(Wire.MatchLayer, (int)kind));
                w.Long(r.Chance(0.5) ? (long)(bed.Devices[attacker].Clock.Local(bed.Now) * 1e6) : (long)(r.Range(-1.0, 1.0) * Huge));
                w.Long(r.Chance(0.5) ? 0L : (long)(r.Range(-1.0, 1.0) * Huge));
                w.Int(Wild(ref r, 1000));
                w.Byte(setup.Turn);
            }
            else
            {
                w = Forged.Reliable(bytes, kind, setup.Turn);
            }

            switch (kind)
            {
                case MessageKind.Input:
                    w.Long(r.Chance(0.5) || isGentle ? 0L : (long)(r.Range(-1.0, 1.0) * Huge * 1000.0));
                    w.Int(Wild(ref r, frame));
                    int reports = isGentle ? 0 : r.Below(9);
                    w.Byte(reports);
                    for (int i = 0; i < reports; i++)
                    {
                        w.Int(Wild(ref r, frame));
                        w.UInt(r.NextUInt());
                    }

                    for (int s = 0; s < setup.SeatCount; s++)
                    {
                        if (!setup.IsInputSeat(s)) continue;
                        int count = r.Chance(0.5) || isGentle ? 0 : r.Below(40);
                        w.Int(Wild(ref r, frame));
                        w.Int(Wild(ref r, frame));
                        w.Byte(count);
                        for (int i = 0; i < count * PackedInput.Bytes; i++)
                        {
                            w.Byte(r.Below(256));
                        }
                    }

                    break;
                case MessageKind.SeatToAi:
                {
                    int count = r.Chance(0.5) ? 0 : r.Below(60);
                    w.Byte(r.Chance(0.8) ? r.Below(setup.SeatCount) : r.Below(256));
                    w.Int(Wild(ref r, frame));
                    w.Int(Wild(ref r, frame));
                    w.Byte(count);
                    for (int i = 0; i < count * PackedInput.Bytes; i++)
                    {
                        w.Byte(r.Below(256));
                    }

                    break;
                }

                case MessageKind.TurnEnd:
                case MessageKind.TurnResult:
                    w.Int(Wild(ref r, frame));
                    w.UInt(r.NextUInt());
                    w.Bool(r.Chance(0.5));
                    w.Int(Wild(ref r, frame));
                    w.Int((int)r.NextUInt());
                    break;
                case MessageKind.HostEnd:
                    w.Int(Wild(ref r, frame));
                    w.UInt(r.NextUInt());
                    break;
                case MessageKind.Mismatch:
                    w.Int(Wild(ref r, frame));
                    w.UInt(r.NextUInt());
                    w.Byte(r.Below(256));
                    break;
                case MessageKind.Ready:
                    w.Bool(r.Chance(0.5));
                    w.UInt(r.NextUInt());
                    break;
                case MessageKind.StartAt:
                    w.Long(r.Chance(0.3) ? long.MaxValue : (r.Chance(0.5) ? long.MinValue : (long)(r.Range(0.0, 1.0) * Huge * 1000.0)));
                    break;
                case MessageKind.TurnStart:
                    for (int i = 0; i < 40; i++)
                    {
                        w.Byte(r.Below(256));
                    }

                    break;
                case MessageKind.Desync:
                    w.Int(Wild(ref r, frame));
                    w.UInt(r.NextUInt());
                    w.UInt(r.NextUInt());
                    w.Byte(r.Below(256));
                    w.Byte(r.Below(256));
                    break;
                case MessageKind.Abort:
                    w.Byte(r.Below(256));
                    break;
            }

            return w.Length;
        }
    }
}
