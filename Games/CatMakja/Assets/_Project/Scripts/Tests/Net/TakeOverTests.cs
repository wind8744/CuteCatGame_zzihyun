using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 넘겨받기 (M2 §3.8, 검토 1.5): 나간 자리는 방장이 정한 프레임 F 부터 AI 다. F 는 모든 기기에서 같고, 번복하지 않고,
    /// 다시 돌 때도 같은 프레임에 같은 두뇌가 준비된다 (판이 갱신마다 예측 세계를 검산한다). 방장을 잃은 손님은 혼자 끝낸다.
    /// </summary>
    public sealed class TakeOverTests
    {
        private const double Grace = 3.0;
        private const double When = 2.5;

        private static void AssertTakenOverAlike(NetBed bed, int seat, params int[] witnesses)
        {
            int from = bed.Host.Session.Log.AiFrom(seat);
            Assert.AreNotEqual(InputLog.NoTakeOver, from, "방장이 자리 " + seat + " 를 넘겨받지 않았다\n" + bed.Dump());
            Assert.AreEqual(from, bed.Host.Session.Log.Known(seat), "넘겨받은 뒤에 그 자리의 입력을 더 받았다");
            foreach (int w in witnesses)
            {
                Assert.AreEqual(from, bed.Devices[w].Session.Log.AiFrom(seat), "기기 " + w + " 가 아는 프레임이 방장과 다르다");
            }
        }

        [Test]
        public void GuestDisconnects_SeatGoesToAi_AtOnce_AtTheSameFrameEverywhere()
        {
            BedOptions o = Beds.Toy(101, 3);
            o.At(When, b => b.Kill(2, true));

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 2, 1);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.Less(bed.Host.Session.Stats.LongestStall, 0.5, "전송이 알린 끊김은 유예를 기다리지 않는다");
        }

        [Test]
        public void GuestDiesSilently_SeatGoesToAi_AfterTheGrace()
        {
            BedOptions o = Beds.Toy(102, 3);
            o.At(When, b => b.Kill(2, false));

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 2, 1);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            double stall = bed.Host.Session.Stats.LongestStall;
            Assert.That(stall, Is.InRange(Grace - 0.5, Grace + 0.3), "멈춤은 유예만큼이고 그보다 길지 않다");
        }

        [Test]
        public void TakeOver_AtFrameZero_WhenTheGuestNeverPlayed([Values(0, 2)] int delay)
        {
            // 턴이 시작하자마자 나갔다: F 가 지연 프레임 바로 뒤다
            BedOptions o = Beds.Toy(103, 2, delay: delay);
            o.At(0.0, b => b.Kill(1, true));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(delay, bed.Host.Session.Log.AiFrom(1), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
        }

        [Test]
        public void TakeOver_IsNeverReversed_WhenTheGuestIsHeardAgain([Values(2, 3)] int devices)
        {
            // 손님 → 방장 방향만 유예보다 길게 끊겼다 돌아온다. 손님은 방장의 말을 내내 듣는다. (1:1 과 2:2)
            int lost = devices - 1;
            BedOptions o = Beds.Toy(104, devices);
            o.At(When, b => b.Net.Block(lost, 0, b.Net.Now + Grace + 1.5));

            NetBed bed = Beds.Play(o);

            if (devices > 2) AssertTakenOverAlike(bed, lost, 1);
            else AssertTakenOverAlike(bed, lost);
            Assert.AreEqual(SessionOutcome.Replaced, Beds.Outcome(bed, lost), "살아 있던 손님은 자기가 빠진 것을 안다\n" + bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            if (devices > 2) Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
        }

        [Test]
        public void GuestThatCannotHearTheHost_FinishesAlone_AndTheHostTakesItsSeat([Values(2, 3)] int devices)
        {
            // 방장 → 손님 방향만 죽었다. 손님은 혼자 가기로 한 순간 나간다고 알리고 더 보내지 않는다.
            int lost = devices - 1;
            BedOptions o = Beds.Toy(105, devices);
            o.At(When, b => b.Net.Block(0, lost, FakeNet.Forever));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.FinishedAlone, Beds.Outcome(bed, lost), bed.Dump());
            Assert.IsTrue(bed.Devices[lost].Session.IsSolo);
            if (devices > 2) AssertTakenOverAlike(bed, lost, 1);
            else AssertTakenOverAlike(bed, lost);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            if (devices > 2) Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
        }

        [Test]
        public void GuestOnTheRunnerSeatLeaves_TheBrainRunsOn([Values(true, false)] bool notified)
        {
            // 깃발 고양이 자리 (0) 에 손님이 앉았다. 그 손님이 나가면 대기 두뇌가 이어 달려 턴을 끝낸다.
            BedOptions o = Beds.Toy(115, 3);
            o.Owners[0] = 1;
            o.Owners[1] = 0;
            o.At(When, b => b.Kill(1, notified));

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 0, 2);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2));
            Assert.IsTrue(bed.Host.Session.Confirmed.IsDone);
        }

        [Test]
        public void HostDies_GuestsFinishAlone([Values(true, false)] bool notified)
        {
            BedOptions o = Beds.Toy(106, 3);
            o.At(When, b => b.Kill(0, notified));

            NetBed bed = Beds.Play(o);

            for (int i = 1; i <= 2; i++)
            {
                RollbackSession s = bed.Devices[i].Session;
                Assert.AreEqual(SessionOutcome.FinishedAlone, s.Outcome, bed.Dump());
                Assert.IsTrue(s.Confirmed.IsDone);
                Assert.AreEqual(s.Confirmed.Record.Ticks, s.Result.Ticks, "혼자 끝낸 기록은 이 기기의 것이다");
                Assert.AreEqual(InputLog.NoTakeOver, s.Log.AiFrom(i), "제 자리는 끝까지 제 손이다");
            }
        }

        [Test]
        public void GuestAwayLongerThanTheGrace_IsReplaced()
        {
            BedOptions o = Beds.Toy(107, 2);
            o.At(When, b => b.Devices[1].Clock.Freeze(Grace + 1.5));

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 1);
            Assert.AreEqual(SessionOutcome.Replaced, Beds.Outcome(bed, 1), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
        }

        [Test]
        public void GuestAwayShorterThanTheGrace_ComesBack_AndTheTurnGoesOn()
        {
            BedOptions o = Beds.Toy(108, 2);
            o.At(When, b => b.Devices[1].Clock.Freeze(1.5));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(1), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.That(bed.Host.Session.Stats.LongestStall, Is.InRange(1.0, 1.7), "방장은 손님이 멎은 동안만 기다렸다");
        }

        [Test]
        public void HostAwayLongerThanTheGrace_EveryoneEnds()
        {
            BedOptions o = Beds.Toy(109, 3);
            o.At(When, b => b.Devices[0].Clock.Freeze(Grace + 1.5));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.FinishedAlone, Beds.Outcome(bed, 1), bed.Dump());
            Assert.AreEqual(SessionOutcome.FinishedAlone, Beds.Outcome(bed, 2));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), "돌아온 방장은 남은 자리를 AI 로 채워 턴을 끝낸다");
            Assert.AreNotEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(1));
            Assert.AreNotEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(2));
        }

        [Test]
        public void GuestLeaves_HostTakesTheSeat_WithoutWaiting()
        {
            BedOptions o = Beds.Toy(110, 3);
            o.At(When, b => b.Devices[1].Session.Leave());

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Left, Beds.Outcome(bed, 1));
            AssertTakenOverAlike(bed, 1, 2);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.Less(bed.Host.Session.Stats.LongestStall, 0.5);
        }

        [Test]
        public void HostLeaves_GuestsFinishAlone()
        {
            BedOptions o = Beds.Toy(111, 3);
            o.At(When, b => b.Devices[0].Session.Leave());

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Left, Beds.Outcome(bed, 0));
            Assert.AreEqual(SessionOutcome.FinishedAlone, Beds.Outcome(bed, 1), bed.Dump());
            Assert.AreEqual(SessionOutcome.FinishedAlone, Beds.Outcome(bed, 2));
        }

        [Test]
        public void RestingGuestDies_NothingChangesForThePlayers()
        {
            BedOptions o = Beds.Toy(112, 3);
            o.SeatCount = 2;
            o.Owners[2] = -1;
            o.At(When, b => b.Kill(2, false));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.AreEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(1));
            Assert.AreEqual(0, bed.Host.Session.Stats.Stalls, "앉지 않은 기기를 기다리지 않는다");
        }

        [Test]
        public void BothGuestsLeaveOneAfterAnother_HostFinishesWithAi()
        {
            BedOptions o = Beds.Toy(113, 3);
            o.At(When, b => b.Kill(1, true));
            o.At(When + 0.7, b => b.Kill(2, false));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.Less(bed.Host.Session.Log.AiFrom(1), bed.Host.Session.Log.AiFrom(2));
        }

        [Test]
        public void TakeOverNotice_CarriesTheInputsTheOtherGuestHasNotSeen()
        {
            // 남은 손님 (기기 2) 의 링크가 비신뢰 묶음을 모두 잃는 동안 기기 1 이 나간다. 넘겨받기 알림은 신뢰 채널로 오고,
            // 기기 2 가 아직 못 받은 그 자리의 입력 (꼬리) 을 함께 싣는다: 묶음이 하나도 안 와도 F 앞의 입력을 다 안다.
            BedOptions o = Beds.Toy(117, 3);
            int knownBefore = -1;
            int knownAfter = -1;
            int aiFrom = -1;
            o.At(When - 0.4, b => b.Net.SetProfile(2, new FakeLinkProfile { Delay = 0.02, Loss = 1.0, Resend = 0.02 }));
            o.At(When, b =>
            {
                knownBefore = b.Devices[2].Session.Log.Known(1);
                b.Kill(1, true);
            });
            o.At(When + 0.4, b =>
            {
                knownAfter = b.Devices[2].Session.Log.Known(1);
                aiFrom = b.Devices[2].Session.Log.AiFrom(1);
                b.Net.SetProfile(2, FakeLinkProfile.Perfect);
            });

            NetBed bed = Beds.Play(o);

            Assert.AreNotEqual(InputLog.NoTakeOver, aiFrom, "알림이 닿지 않았다\n" + bed.Dump());
            Assert.Greater(aiFrom, knownBefore + 10, "전제: 기기 2 가 그 자리의 입력을 한참 못 받았다");
            Assert.AreEqual(aiFrom, knownAfter, "묶음 없이도 F 앞의 입력을 다 안다");
            AssertTakenOverAlike(bed, 1, 2);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2));
        }

        [Test]
        public void TwoSeatsLeaveAtTheSameMoment_EachGetsItsOwnFrame([Values(true, false)] bool notified)
        {
            // 네 기기 가운데 둘이 한꺼번에 사라진다. 자리마다 (자리, F) 가 따로이고 남은 손님이 둘 다 같은 값으로 안다.
            BedOptions o = Beds.Toy(116, 4);
            o.WithLinks(FakeLinkProfile.Lossy(0.04, 0.02, 0.05));
            o.At(When, b =>
            {
                b.Kill(1, notified);
                b.Kill(3, notified);
            });

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 1, 2);
            AssertTakenOverAlike(bed, 3, 2);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2));
        }

        [Test]
        public void TakeOver_UnderLossAndDelay_KeepsEveryoneOnTheSameTurn([Values(0, 8)] int window, [Values(false, true)] bool always)
        {
            // 넘겨받는 프레임을 가로질러 되감는다: 판이 갱신마다 예측 세계를 "확정 세계를 복사해 다시 돈 것" 과 견준다
            BedOptions o = Beds.Toy(114, 4, window, window == 0 ? 3 : 1);
            o.WithLinks(window == 0 ? FakeLinkProfile.Lossy(0.01, 0.004, 0.05) : FakeLinkProfile.Lossy(0.06, 0.03, 0.08));
            o.Tune = (t, _) =>
            {
                t.Window = window;
                t.AlwaysResimulate = always;
            };
            o.At(When, b => b.Kill(3, true));
            o.At(When + 1.0, b => b.Net.Block(2, 0, FakeNet.Forever));

            NetBed bed = Beds.Play(o);

            AssertTakenOverAlike(bed, 3, 1);
            AssertTakenOverAlike(bed, 2, 1);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.AreEqual(SessionOutcome.Replaced, Beds.Outcome(bed, 2));
        }
    }
}
