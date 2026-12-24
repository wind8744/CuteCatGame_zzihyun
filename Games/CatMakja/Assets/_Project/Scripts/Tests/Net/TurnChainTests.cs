using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 한 채널 위의 잇단 턴 (M2 §3.6, S3a 리뷰 심각 2). 링크는 방이 사는 동안 살고 세션은 턴마다 새로 붙는다:
    /// 앞 턴의 세션이 다음 턴의 차림을 삼키지 않고, 방장이 늦게 열어도 손님이 방장을 잃지 않고, 턴 중에도 방의 메시지와 들어옴·나감이 방에 닿는다.
    /// </summary>
    public sealed class TurnChainTests
    {
        private const int Turns = 3;

        private static BedOptions Chain(uint seed, int devices, double hostGap, double guestGap)
        {
            BedOptions o = Beds.Toy(seed, devices);
            o.Turns = Turns;
            o.MaxSeconds = 240.0;
            o.Factory = _ => new ToySimFactory { Goal = 200, LimitTicks = 300 };
            o.OpenGaps[0] = hostGap;
            for (int i = 1; i < BedOptions.MaxDevices; i++)
            {
                o.OpenGaps[i] = guestGap;
            }

            return o;
        }

        private static void AssertEveryTurnFinishedTogether(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(Turns, d.Turns.Count, "기기 " + d.Index + " 가 모든 턴에 있지 않았다\n" + bed.Dump());
                foreach (BedTurn t in d.Turns)
                {
                    Assert.AreEqual(SessionOutcome.Finished, t.Session.Outcome, "기기 " + d.Index + " 턴 " + t.Number + "\n" + bed.Dump());
                    for (int seat = 0; seat < t.Session.Log.SeatCount; seat++)
                    {
                        Assert.AreEqual(InputLog.NoTakeOver, t.Session.Log.AiFrom(seat), "기기 " + d.Index + " 턴 " + t.Number + " 의 자리 " + seat + " 를 AI 가 넘겨받았다");
                    }
                }
            }
        }

        [Test]
        public void ThreeTurnsOnOneChannel_EveryoneFinishesEveryTurn(
            [Values(2, 3)] int devices, [Values(0.0, 0.5, 5.0)] double hostGap, [Values(0.0, 0.5, 4.0)] double guestGap)
        {
            // 방장이 곧바로 열거나 (손님의 앞 세션이 아직 살아 있다) 하이라이트만큼 늦게 열고 (유예보다 길다), 손님도 곧바로 또는 늦게 기다린다
            NetBed bed = Beds.Play(Chain(500, devices, hostGap, guestGap));

            AssertEveryTurnFinishedTogether(bed);
        }

        [Test]
        public void ThreeTurnsOnOneChannel_OnABadLink_EveryoneFinishesEveryTurn([Values(1u, 2u, 3u, 4u)] uint seed)
        {
            BedOptions o = Chain(510 + seed, 3, 0.0, 0.0);
            o.WithLinks(FakeLinkProfile.Lossy(0.08, 0.03, 0.1));
            o.Profiles[2] = new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.2, PeriodJitter = 0.3 };

            NetBed bed = Beds.Play(o);

            AssertEveryTurnFinishedTogether(bed);
        }

        [Test]
        public void HostOpensTheNextTurnAtOnce_GuestsStillInTheOldTurn_DoNotLoseTheHost()
        {
            // 리뷰의 재현: 방장이 턴을 끝내자마자 다음 턴을 연다. 손님의 앞 턴 세션은 아직 결과를 기다리는 중이다.
            BedOptions o = Chain(520, 3, 0.0, 1.0);

            NetBed bed = Beds.Play(o);

            AssertEveryTurnFinishedTogether(bed);
            Assert.Greater(bed.Devices[1].Link.Stats.HeldDelivered, 0, "다음 턴의 차림을 링크가 들고 있다가 넘겼어야 한다");
        }

        [Test]
        public void GuestFrozenAcrossTheBoundary_ComesBackIntoTheNextTurn()
        {
            // 손님 하나가 제 턴의 끝을 알린 뒤 2.5 초 멎는다 (유예 안). 돌아와 앞 턴의 결과와 다음 턴의 차림을 차례대로 받는다.
            BedOptions o = Chain(530, 3, 0.0, 0.0);
            var bed = new NetBed(o);
            bool hasFrozen = false;
            bed.Updated = (b, d) =>
            {
                if (hasFrozen || d.Index != 2 || d.Session.Confirmed == null || !d.Session.Confirmed.IsDone) return;
                hasFrozen = true;
                d.Clock.Freeze(2.5);
            };

            bed.Run();
            bed.Verify();

            Assert.IsTrue(hasFrozen);
            AssertEveryTurnFinishedTogether(bed);
        }

        [Test]
        public void GuestTooLateForTheBarrier_HearsItWasReplaced_NotThatTheHostIsLost()
        {
            // 손님이 장벽의 기한보다 늦게 턴에 온다. 차림을 받지 못한 채 빠졌어도 읽을 수 있는 말을 듣고, 그다음 턴에는 다시 낀다.
            BedOptions o = Chain(540, 3, 0.0, 0.0);
            o.Turns = 3;
            var bed = new NetBed(o);
            bool hasSlept = false;
            bed.Updated = (b, d) =>
            {
                // 턴 0 을 마친 직후에 한 번, 장벽의 기한 (6 초) 보다 길게 다음 턴을 미룬다
                if (hasSlept || d.Index != 2 || d.Turn.Number != 0 || d.Session.Phase != SessionPhase.Ended) return;
                hasSlept = true;
                b.Options.OpenGaps[2] = 7.5;
            };
            bed.RunUntil(() => bed.Devices[2].Turn.Number == 1, "늦은 손님이 턴 1 에 온다");
            bed.Options.OpenGaps[2] = 0.0;

            bed.Run();
            bed.Verify();

            BedTurn late = bed.Devices[2].TurnAt(1);
            Assert.AreEqual(SessionOutcome.Replaced, late.Session.Outcome, bed.Dump());
            Assert.AreEqual(o.Delay, bed.Host.TurnAt(1).Session.Log.AiFrom(2), "제때 오지 못한 자리는 처음부터 AI 다");
            Assert.AreEqual(SessionOutcome.Finished, bed.Host.TurnAt(1).Session.Outcome);
            Assert.AreEqual(SessionOutcome.Finished, bed.Devices[1].TurnAt(1).Session.Outcome);
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.Finished, d.TurnAt(2).Session.Outcome, "빠졌던 손님도 다음 턴에는 함께한다\n" + bed.Dump());
                Assert.AreEqual(InputLog.NoTakeOver, d.TurnAt(2).Session.Log.AiFrom(2));
            }
        }

        [Test]
        public void HostNeverOpensTheTurn_GuestGivesUpAfterTheOpenWait_NotBefore()
        {
            // 링크는 살아 있는데 방장이 이 턴을 열지 않는다. 유예 (3 초) 로는 끊지 않고, 기다림의 상한에서 끝낸다 (세션은 유한한 시간에 끝난다).
            const double OpenWait = 12.0;
            BedOptions o = Beds.Toy(550, 2);
            o.TurnOffsets[1] = 1;
            o.Tune = (t, _) => t.OpenWaitSeconds = OpenWait;
            var bed = new NetBed(o);

            bed.RunUntil(OpenWait - 1.0);
            Assert.AreEqual(SessionPhase.Barrier, bed.Devices[1].Session.Phase, "방장의 링크가 살아 있는 동안은 기다린다\n" + bed.Dump());
            bed.Run();

            Assert.AreEqual(SessionOutcome.HostLost, Beds.Outcome(bed, 1), bed.Dump());
            Assert.Less(bed.Devices[1].Turn.EndedAt, OpenWait + 1.0);
        }

        [Test]
        public void RoomMessagesAndLeaves_ReachTheRoom_WhileATurnRuns()
        {
            const int Emote = 7;
            BedOptions o = Beds.Toy(560, 3);
            o.At(2.0, b =>
            {
                // 턴이 도는 중에 방의 말이 오간다 (이모트, 준비 같은 것. 진짜 방은 S6)
                NetLink guest = b.Devices[1].Link;
                NetWriter up = guest.BeginRoom(Emote);
                up.Byte(41);
                Assert.IsTrue(guest.SendRoom(0, up));
                NetLink host = b.Devices[0].Link;
                NetWriter down = host.BeginRoom(Emote + 1);
                down.Byte(42);
                Assert.IsTrue(host.SendRoom(2, down));
            });
            o.At(3.0, b => b.Kill(2, true));
            var bed = new NetBed(o);

            bed.RunUntil(2.0);
            Assert.AreEqual(SessionPhase.Running, bed.Host.Session.Phase, "턴이 도는 중이어야 시험이 된다");
            bed.Run();
            bed.Verify();

            CollectionAssert.AreEqual(new[] { 1, 2 }, bed.Host.Room.Joined);
            CollectionAssert.AreEqual(new[] { 0 }, bed.Devices[1].Room.Joined);
            Assert.AreEqual(1, bed.Host.Room.Messages.Count, "손님의 방 메시지가 방장의 방에 닿는다");
            CollectionAssert.AreEqual(new[] { 1, Emote, 41 }, bed.Host.Room.Messages[0]);
            Assert.AreEqual(1, bed.Devices[2].Room.Messages.Count, "방장의 방 메시지가 손님의 방에 닿는다");
            CollectionAssert.AreEqual(new[] { 0, Emote + 1, 42 }, bed.Devices[2].Room.Messages[0]);
            CollectionAssert.AreEqual(new[] { 2 }, bed.Host.Room.Left, "턴 중의 나감이 방에 닿는다");
            Assert.AreEqual(NetLeaveReason.TimedOut, bed.Host.Room.LeftReasons[0]);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.AreNotEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(2), "세션도 같은 나감을 듣는다");
        }

        [Test]
        public void GuestLeaves_WithTheReliableWindowFull_TheHostStillHearsItAtOnce()
        {
            // 나간다는 말은 세션이 끝난 뒤에 간다. 창이 차 있어도 링크가 다시 보내, 방장이 유예 (3 초) 를 기다리지 않고 자리를 넘겨받는다.
            const double LeaveAt = 2.0;
            BedOptions o = Beds.Toy(570, 3);
            o.At(LeaveAt, b => b.Devices[1].Session.Leave());
            var bed = new NetBed(o);
            bed.Net.ReliableWindow = 1;
            double takenAt = -1.0;
            bed.Updated = (b, d) =>
            {
                if (takenAt < 0.0 && d.Index == 0 && d.Session.Log != null && d.Session.Setup != null && d.Session.Log.AiFrom(1) != InputLog.NoTakeOver) takenAt = b.Now;
            };

            bed.Run();
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Left, Beds.Outcome(bed, 1), bed.Dump());
            Assert.GreaterOrEqual(takenAt, LeaveAt);
            Assert.Less(takenAt, LeaveAt + 1.0, "나간다는 말을 듣고 곧바로 넘겨받는다 (침묵을 기다리지 않는다)");
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2));
        }

        [Test]
        public void TurnNumbers_WrapAt256_AcrossTheChain()
        {
            BedOptions o = Chain(580, 2, 0.2, 0.2);
            o.Turn = TurnSetup.MaxTurn - 1;

            NetBed bed = Beds.Play(o);

            AssertEveryTurnFinishedTogether(bed);
            Assert.AreEqual(0, bed.Setups[2].Turn, "255 다음은 0 이다");
        }
    }
}
