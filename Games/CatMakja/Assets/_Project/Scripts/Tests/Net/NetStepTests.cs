using System;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 넷 스텝 (M2 §3.4, 검토 2.1·2.2): 프레임은 늘 흐르고 세계는 일정이 허락한 프레임에만 걷는다. 히트스톱은 멈춘 프레임 수,
    /// 슬로모션은 걷는 프레임 고르기다. 일정과 모은 누름이 상태라 복사가 멈춘 프레임과 넘겨받는 프레임을 가로지른다.
    /// </summary>
    public sealed class NetStepTests
    {
        private const int Seats = 4;
        private const int HandMask = 0b0011;
        private const int MaxFrames = 60 * 120;
        private const float StopSeconds = 0.1f;
        private const int StopFrames = 6;

        private readonly PackedInput[] _inputs = new PackedInput[TurnSetup.MaxSeats];
        private string _text;

        [SetUp]
        public void SetUp()
        {
            _text = File.ReadAllText(RealBed.StartValuesPath);
        }

        // 자리 0 (깃발 고양이) 과 1 은 손, 2 와 3 은 AI
        private NetStep NewStep(FeelTuning feel = null, uint seed = 77u)
        {
            SimConfig config = RealBed.Config(_text, 0f);
            int hero = Array.FindIndex(config.Personas, p => p.Name == "Hero");
            int normal = Array.FindIndex(config.Levels, l => l.Name == "Normal");
            var setup = new TurnSetup { Turn = 1, Seed = seed, Delay = 2, SeatCount = Seats, Course = 0 };
            for (int i = 0; i < Seats; i++)
            {
                setup.SetSeat(i, i < 2 ? i : TurnSetup.NoOwner, hero, normal, ItemKind.None);
            }

            var step = (NetStep)new NetStepFactory(config, feel ?? RealBed.Feel()).Create(setup);
            Assert.IsNotNull(step, "차림이 맞지 않는다");
            return step;
        }

        // 모든 부딪침이 꼭 6 프레임을 멈추고 슬로모션은 없다
        private static FeelTuning FlatStops()
        {
            FeelTuning f = RealBed.Feel();
            f.HitStopShove = StopSeconds;
            f.HitStopChargeMin = StopSeconds;
            f.HitStopChargeMax = StopSeconds;
            f.HitStopCap = StopSeconds;
            f.HitStopRepeatScale = 1f;
            f.SlowPerTurn = 0;
            return f;
        }

        // 프레임으로 정해지는 손: 깃발 고양이는 앞으로 밀고 나가고 둘 다 가끔 밀친다
        private void Script(int frame)
        {
            _inputs[0] = new PackedInput((sbyte)(((frame / 40) % 3 - 1) * 60), 127, (byte)((frame / 25) % 3 == 0 ? 5 : 4));
            _inputs[1] = new PackedInput((sbyte)(((frame / 30) % 3 - 1) * 90), -40, (byte)((frame / 20) % 2 == 0 ? 1 : 0));
        }

        private void Advance(NetStep step, int handMask = HandMask, int takeOverMask = 0)
        {
            Script(step.Frame);
            step.Advance(_inputs, handMask, takeOverMask);
        }

        private static bool Stops(NetStep step, FeelTuning feel)
        {
            for (int i = 0; i < step.EventCount; i++)
            {
                if (FeelRules.TryHitStop(step.GetEvent(i), step.World.Tuning, feel, false, out float _)) return true;
            }

            return false;
        }

        [Test]
        public void SameInputs_SameStateEveryFrame_AndACopyCarriesOn()
        {
            NetStep a = NewStep();
            NetStep b = NewStep();
            NetStep copy = NewStep();
            Assert.AreEqual(a.Hash(), b.Hash(), "프레임 0");
            int copies = 0;
            while (!a.IsDone && a.Frame < MaxFrames)
            {
                // 멈춘 프레임과 슬로모션 한가운데에서도 옮겨 받는다
                if (a.Frame % 37 == 0 || a.IsStopped || a.IsSlow)
                {
                    copy.CopyFrom(a);
                    copies++;
                }
                else
                {
                    Advance(copy);
                }

                Advance(a);
                Advance(b);
                if (copy.Frame < a.Frame) Advance(copy);
                Assert.AreEqual(a.Hash(), b.Hash(), "프레임 " + a.Frame);
                Assert.AreEqual(a.Hash(), copy.Hash(), "복사한 것, 프레임 " + a.Frame);
            }

            Assert.IsTrue(a.IsDone, "턴이 끝나지 않았다");
            Assert.Greater(copies, 30);
        }

        [Test]
        public void EventsAndTicks_OnlyOnWalkedFrames()
        {
            NetStep step = NewStep();
            int stopped = 0;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                int tick = step.Tick;
                Advance(step);
                if (step.Walked)
                {
                    Assert.AreEqual(tick + 1, step.Tick);
                    continue;
                }

                stopped++;
                Assert.AreEqual(tick, step.Tick, "걷지 않은 프레임에 틱이 갔다");
                Assert.AreEqual(0, step.EventCount, "걷지 않은 프레임에 사건이 남아 있다 (효과음이 프레임마다 난다)");
                Assert.Throws<ArgumentOutOfRangeException>(() => step.GetEvent(0));
            }

            Assert.Greater(stopped, 5, "이 대본에는 멈춘 프레임이 있어야 한다");
            Assert.AreEqual(step.Frame, step.Tick + stopped, "프레임 = 걸은 틱 + 멈춘 프레임");
        }

        [Test]
        public void HitStop_IsAWholeNumberOfStoppedFrames()
        {
            FeelTuning feel = FlatStops();
            NetStep step = NewStep(feel);
            int stops = 0;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                Advance(step);
                Assert.IsTrue(step.Walked, "멈출 까닭이 없는 프레임이 멈췄다 (프레임 " + step.Frame + ")");
                if (step.IsDone || !Stops(step, feel)) continue;
                stops++;
                for (int i = 0; i < StopFrames; i++)
                {
                    Assert.IsTrue(step.IsStopped);
                    Advance(step);
                    Assert.IsFalse(step.Walked, "멈춤이 " + StopFrames + " 프레임보다 짧다 (" + i + ")");
                }

                Assert.IsFalse(step.IsStopped, "멈춤이 " + StopFrames + " 프레임보다 길다");
            }

            Assert.Greater(stops, 2, "이 대본에는 부딪침이 있어야 한다");
        }

        [Test]
        public void RepeatedHitStop_IsHalved_AndTheFirstOfTheTurnIsNot()
        {
            // 0.25 초 (15 프레임) 안에 또 멈추면 반이다. 창은 멈춘 프레임도 센다.
            FeelTuning feel = FlatStops();
            feel.HitStopRepeatScale = 0.5f;
            NetStep step = NewStep(feel);
            int sinceStop = int.MaxValue / 2;
            int full = 0;
            int halved = 0;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                Advance(step);
                sinceStop++;
                if (!step.Walked || step.IsDone || !Stops(step, feel)) continue;
                bool isRepeat = sinceStop < 15;
                int expected = isRepeat ? StopFrames / 2 : StopFrames;
                sinceStop = 0;
                for (int i = 0; i < expected; i++)
                {
                    Advance(step);
                    sinceStop++;
                    Assert.IsFalse(step.Walked, (isRepeat ? "되풀이" : "첫") + " 멈춤이 " + expected + " 프레임보다 짧다");
                }

                Assert.IsFalse(step.IsStopped, (isRepeat ? "되풀이" : "첫") + " 멈춤이 " + expected + " 프레임보다 길다");
                if (isRepeat) halved++;
                else full++;
            }

            Assert.Greater(full, 0, "온전한 멈춤이 없었다");
            Assert.Greater(halved, 0, "이 대본에는 되풀이 멈춤이 있어야 한다");
        }

        [Test]
        public void SlowMotion_WalksItsShareOfFrames_AndRestsBetween()
        {
            // 멈춤은 없고, 깃발 고양이가 올라가기만 하면 결정 장면이다: 슬로모션이 턴 초반에 걸린다
            FeelTuning feel = RealBed.Feel();
            feel.HitStopShove = 0f;
            feel.HitStopChargeMin = 0f;
            feel.HitStopChargeMax = 0f;
            feel.HitStopCap = 0f;
            feel.SlowFinishRange = 100000f;
            feel.SlowClockSeconds = 100000f;
            NetStep step = NewStep(feel);
            int slowFrames = 0;
            int slowWalked = 0;
            int firstEnd = -1;
            int secondStart = -1;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                bool wasSlow = step.IsSlow;
                int used = step.SlowUsed;
                Advance(step);
                if (wasSlow)
                {
                    slowFrames++;
                    if (step.Walked) slowWalked++;
                    if (!step.IsSlow && used == 1) firstEnd = step.Frame;
                }
                else
                {
                    Assert.IsTrue(step.Walked || step.IsDone, "슬로모션 밖에서 걷지 않았다");
                }

                if (step.SlowUsed == 2 && used == 1) secondStart = step.Frame;
            }

            Assert.AreEqual(2, step.SlowUsed, "한 턴에 두 번까지");
            Assert.AreEqual(2 * 36, slowFrames, "0.6 초 = 36 프레임씩");
            Assert.AreEqual(2 * 12, slowWalked, "36 프레임에 0.35 배 = 12 걸음씩");
            Assert.GreaterOrEqual(secondStart - firstEnd, 90, "쉼 1.5 초 = 90 프레임");
        }

        [Test]
        public void PressOnAStoppedFrame_LandsOnTheNextWalk()
        {
            FeelTuning feel = FlatStops();
            NetStep main = NewStep(feel);
            NetStep held = NewStep(feel);
            NetStep late = NewStep(feel);
            NetStep never = NewStep(feel);
            var quiet = new PackedInput(0, 0, 0);
            var press = new PackedInput(0, 0, 1);
            int mattered = 0;
            while (!main.IsDone && main.Frame < MaxFrames)
            {
                Advance(main);
                if (!main.IsStopped || !main.Walked) continue;

                // 방금 멈췄다. 멈춘 첫 프레임에만 누른 판 (held), 다시 걷는 프레임에 누른 판 (late), 누르지 않은 판 (never) 을 견준다.
                // 누름은 쥐고 있지 않던 손이 막 누르는 것이다: 멈추는 프레임에 이미 쥐고 있던 손은 이 시험에서 가만히 둔다.
                bool canPress0 = !_inputs[0].Shove;
                bool canPress1 = !_inputs[1].Shove;
                if (!canPress0 && !canPress1) continue;
                held.CopyFrom(main);
                late.CopyFrom(main);
                never.CopyFrom(main);
                for (int i = 0; i <= StopFrames; i++)
                {
                    bool isWalk = i == StopFrames;
                    _inputs[0] = quiet;
                    _inputs[1] = quiet;
                    never.Advance(_inputs, HandMask, 0);
                    _inputs[0] = i == 0 && canPress0 ? press : quiet;
                    _inputs[1] = i == 0 && canPress1 ? press : quiet;
                    held.Advance(_inputs, HandMask, 0);
                    _inputs[0] = isWalk && canPress0 ? press : quiet;
                    _inputs[1] = isWalk && canPress1 ? press : quiet;
                    late.Advance(_inputs, HandMask, 0);
                    Assert.AreEqual(isWalk, held.Walked);
                    if (!isWalk) Assert.AreNotEqual(never.Hash(), held.Hash(), "모아 둔 누름은 상태다 (복사가 그것을 잃으면 안 된다)");
                }

                // 한 프레임 뒤에 견준다: 걷는 프레임에 쥐고 있었는가의 기억은 두 판이 다른 것이 맞고, 세계가 받은 입력이 같아야 한다
                _inputs[0] = quiet;
                _inputs[1] = quiet;
                never.Advance(_inputs, HandMask, 0);
                held.Advance(_inputs, HandMask, 0);
                late.Advance(_inputs, HandMask, 0);
                Assert.AreEqual(late.Hash(), held.Hash(), "멈춘 프레임의 누름은 다음 걸음에 누른 것과 같다 (프레임 " + main.Frame + ")");

                // 두 고양이가 다 묶여 있으면 (넘어짐, 뒷동작) 눌러도 달라지지 않는다. 누름이 먹는 멈춤만 센다.
                if (late.Hash() != never.Hash()) mattered++;
            }

            Assert.Greater(mattered, 0, "누름이 먹는 멈춤이 한 번도 없었다: 누름이 사라지는지 보지 못했다");
        }

        [Test]
        public void ShoveHeldIntoAStop_AndReleasedDuringIt_IsReleasedOnTheNextWalk()
        {
            // 오프라인의 감독은 누른 순간만 줄 세운다 (MatchDirector.QueuePress): 쥔 채로 멈춤에 들어가 그사이에 뗐으면 다음 틱의 입력은 뗀 것이다.
            // 온라인도 같아야 손맛이 같다 (S3a 리뷰 사소 8). 쥠을 모으면 한 걸음 늦게 뗀 것이 된다.
            FeelTuning feel = FlatStops();
            NetStep main = NewStep(feel);
            NetStep released = NewStep(feel);
            NetStep quietWalk = NewStep(feel);
            NetStep heldWalk = NewStep(feel);
            var quiet = new PackedInput(0, 0, 0);
            var hold = new PackedInput(0, 0, 1);
            int mattered = 0;
            while (!main.IsDone && main.Frame < MaxFrames)
            {
                Advance(main);
                if (!main.IsStopped || !main.Walked) continue;

                // 방금 멈췄다. 그 프레임에 밀치기를 쥐고 있던 손만 본다 (쥐고 있지 않던 손이 멈춘 사이에 누르면 그것은 누름이라 모인다).
                bool held0 = _inputs[0].Shove;
                bool held1 = _inputs[1].Shove;
                if (!held0 && !held1) continue;

                // released: 멈춘 첫 프레임까지 쥐다가 뗀다. quietWalk: 멈추자마자 뗀다. heldWalk: 다시 걷는 프레임까지 쥔다.
                released.CopyFrom(main);
                quietWalk.CopyFrom(main);
                heldWalk.CopyFrom(main);
                for (int i = 0; i <= StopFrames; i++)
                {
                    _inputs[0] = i == 0 && held0 ? hold : quiet;
                    _inputs[1] = i == 0 && held1 ? hold : quiet;
                    released.Advance(_inputs, HandMask, 0);
                    _inputs[0] = quiet;
                    _inputs[1] = quiet;
                    quietWalk.Advance(_inputs, HandMask, 0);
                    _inputs[0] = held0 ? hold : quiet;
                    _inputs[1] = held1 ? hold : quiet;
                    heldWalk.Advance(_inputs, HandMask, 0);
                }

                Assert.AreEqual(quietWalk.Hash(), released.Hash(), "멈춘 사이에 뗀 쥠은 다음 걸음에서 뗀 것이다 (프레임 " + main.Frame + ")");

                // 다음 걸음까지 쥔 판은 한 프레임 뒤에 견준다 (쥠의 기억만 다른 것은 세지 않는다)
                _inputs[0] = quiet;
                _inputs[1] = quiet;
                quietWalk.Advance(_inputs, HandMask, 0);
                heldWalk.Advance(_inputs, HandMask, 0);
                if (heldWalk.Hash() != quietWalk.Hash()) mattered++;
            }

            Assert.Greater(mattered, 0, "쥠이 먹는 멈춤이 한 번도 없었다: 한 걸음 늦게 떼는지 보지 못했다");
        }

        [Test]
        public void FinishedWorld_NeverWalksAgain()
        {
            NetStep step = NewStep();
            while (!step.IsDone && step.Frame < MaxFrames) Advance(step);
            Assert.IsTrue(step.IsDone);
            int frame = step.Frame;
            int tick = step.Tick;
            TurnRecord record = step.Record;

            for (int i = 0; i < 20; i++)
            {
                Advance(step);
                Assert.IsFalse(step.Walked);
                Assert.AreEqual(0, step.EventCount);
            }

            Assert.AreEqual(frame + 20, step.Frame, "프레임 번호는 간다");
            Assert.AreEqual(tick, step.Tick);
            Assert.AreEqual(record.Ticks, step.Record.Ticks);
            Assert.AreEqual(record.Progress, step.Record.Progress);
        }

        [Test]
        public void TakeOver_IsTheSameEverywhere_AndAcrossARollback()
        {
            const int At = 150;
            NetStep a = NewStep();
            NetStep b = NewStep();
            NetStep later = NewStep();
            NetStep replay = NewStep();
            for (int i = 0; i < At; i++)
            {
                Advance(a);
                Advance(b);
                Advance(later);
            }

            // replay 는 넘겨받기 한참 전의 상태에서 다시 돈다 (되감기가 넘겨받는 프레임을 가로지른다)
            NetStep early = NewStep();
            for (int i = 0; i < At - 6; i++) Advance(early);
            replay.CopyFrom(early);
            for (int i = 0; i < 6; i++) Advance(replay);

            Advance(a, 0b0001, 0b0010);
            Advance(b, 0b0001, 0b0010);
            Advance(replay, 0b0001, 0b0010);
            Advance(later);
            Advance(later, 0b0001, 0b0010);
            bool differs = false;
            for (int i = 0; i < 400 && !a.IsDone; i++)
            {
                Advance(a, 0b0001);
                Advance(b, 0b0001);
                Advance(replay, 0b0001);
                if (later.Frame < a.Frame) Advance(later, 0b0001);
                Assert.AreEqual(a.Hash(), b.Hash(), "프레임 " + a.Frame);
                Assert.AreEqual(a.Hash(), replay.Hash(), "다시 돈 것, 프레임 " + a.Frame);
                differs |= a.Hash() != later.Hash();
            }

            Assert.IsTrue(differs, "한 프레임 늦게 넘겨받은 판이 같다: 넘겨받기가 판에 들지 않는다");
        }

        [Test]
        public void DifferentFeelValues_ShowInTheFrameZeroHash_AndRefuseToCopy()
        {
            FeelTuning other = RealBed.Feel();
            other.HitStopShove += 0.01f;
            NetStep mine = NewStep();
            NetStep theirs = NewStep(other);

            Assert.AreNotEqual(mine.Hash(), theirs.Hash(), "느낌 값만 다른 빌드는 프레임 0 에서 걸려야 한다");
            Assert.Throws<InvalidOperationException>(() => mine.CopyFrom(theirs));
            Assert.Throws<InvalidOperationException>(() => mine.CopyFrom(NewStep(null, 78u)), "다른 턴의 상태를 읽어 들였다");
            Assert.AreEqual(NewStep().Hash(), mine.Hash());
        }

        [Test]
        public void Factory_RefusesASetupItsDataDoesNotHave()
        {
            SimConfig config = RealBed.Config(_text, 0f);
            var factory = new NetStepFactory(config, RealBed.Feel());
            var setup = new TurnSetup { Turn = 1, Seed = 1u, Delay = 2, SeatCount = 2, Course = config.Courses.Length };
            setup.SetSeat(0, 0, 0, 0, ItemKind.None);
            setup.SetSeat(1, 1, 0, 0, ItemKind.None);

            Assert.IsNull(factory.Create(setup), "없는 코스");
            setup.Course = 0;
            setup.SetSeat(1, 1, config.Personas.Length, 0, ItemKind.None);
            Assert.IsNull(factory.Create(setup), "없는 성격");
            setup.SetSeat(1, 1, 0, 0, ItemKind.None);
            Assert.IsNotNull(factory.Create(setup));
        }

        [Test]
        public void Rollback_OfAFullWindow_CostsAFractionOfAFrame()
        {
            // 되감기 하나 = 확정 세계를 복사하고 창만큼 (8 프레임) 다시 돈다. 4 대 방의 가장 무거운 턴 (고양이 넷) 으로 잰다.
            const int Window = 8;
            const int Rounds = 300;
            NetStep confirmed = NewStep();
            NetStep predicted = NewStep();
            for (int i = 0; i < 200; i++) Advance(confirmed);
            for (int i = 0; i < 20; i++)
            {
                predicted.CopyFrom(confirmed);
                for (int k = 0; k < Window; k++) Advance(predicted);
            }

            var clock = Stopwatch.StartNew();
            for (int i = 0; i < Rounds; i++)
            {
                predicted.CopyFrom(confirmed);
                for (int k = 0; k < Window; k++) Advance(predicted);
                if (i % 10 == 0) Advance(confirmed);
            }

            double each = clock.Elapsed.TotalMilliseconds / Rounds;
            clock.Restart();
            for (int i = 0; i < Rounds; i++) predicted.CopyFrom(confirmed);
            double copy = clock.Elapsed.TotalMilliseconds / Rounds;
            clock.Restart();
            for (int i = 0; i < Rounds; i++) confirmed.Hash();
            double hash = clock.Elapsed.TotalMilliseconds / Rounds;
            string note = "되감기 하나 (복사 + 8 프레임, 고양이 4): " + each.ToString("F3") + " ms, 복사만 " + copy.ToString("F3") + " ms, 해시 하나 " + hash.ToString("F3")
                + " ms (에디터 Mono. 60 Hz 의 한 프레임은 16.7 ms)\n";
            NetNotes.Write("rollback-cost", note);
            Assert.Less(each, 4.0, "되감기 하나가 프레임의 4 분의 1 을 넘는다");
        }
    }
}
