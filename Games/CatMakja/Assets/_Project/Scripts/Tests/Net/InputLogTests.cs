using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>입력 기록 (M2 §3.1): 이어지는 프레임만 받고, 적힌 것은 바뀌지 않고, 넘겨받기는 번복하지 않는다.</summary>
    public sealed class InputLogTests
    {
        private const int Delay = 2;

        private static InputLog NewLog(int owner2 = TurnSetup.NoOwner)
        {
            var setup = new TurnSetup { SeatCount = 3, Delay = Delay };
            setup.SetSeat(0, 0, 0, 0, ItemKind.None);
            setup.SetSeat(1, 1, 0, 0, ItemKind.None);
            setup.SetSeat(2, owner2, 0, 0, ItemKind.None);
            var log = new InputLog(8);
            log.Begin(setup);
            return log;
        }

        private static byte[] Run(params int[] xs)
        {
            var bytes = new byte[xs.Length * PackedInput.Bytes];
            for (int i = 0; i < xs.Length; i++)
            {
                new PackedInput((sbyte)xs[i], 0, 0).Write(new System.Span<byte>(bytes, i * PackedInput.Bytes, PackedInput.Bytes));
            }

            return bytes;
        }

        [Test]
        public void Begin_ConfirmsTheDelayFramesAsEmpty_ForInputSeatsOnly()
        {
            InputLog log = NewLog();

            Assert.AreEqual(0b011, log.InputMask);
            Assert.AreEqual(Delay, log.Known(0));
            Assert.AreEqual(default(PackedInput), log.Get(0, 1));
            Assert.IsTrue(log.IsConfirmed(Delay - 1));
            Assert.IsFalse(log.IsConfirmed(Delay));
            Assert.AreEqual(0b011, log.WaitingMask(Delay));
            Assert.AreEqual(0b011, log.HandMask(0), "AI 자리는 손이 아니다");
        }

        [Test]
        public void Append_TakesOnlyTheNextFrame()
        {
            InputLog log = NewLog();

            Assert.IsFalse(log.Append(0, Delay + 1, default), "사이가 빈다");
            Assert.IsTrue(log.Append(0, Delay, new PackedInput(5, 0, 0)));
            Assert.IsFalse(log.Append(0, Delay, new PackedInput(9, 0, 0)), "한 번 적힌 프레임은 바뀌지 않는다");
            Assert.AreEqual(5, log.Get(0, Delay).X);
            Assert.IsFalse(log.Append(2, 0, default), "AI 자리에는 적지 않는다");
        }

        [Test]
        public void Accept_IgnoresDuplicatesAndOldRuns_AndRejectsGaps()
        {
            InputLog log = NewLog();

            Assert.AreEqual(3, log.Accept(1, Delay, 3, Run(1, 2, 3)));
            Assert.AreEqual(0, log.Accept(1, Delay, 3, Run(1, 2, 3)), "같은 묶음이 또 왔다");
            Assert.AreEqual(1, log.Accept(1, Delay + 1, 3, Run(2, 3, 4)), "겹치는 묶음은 새 프레임만");
            Assert.AreEqual(0, log.Accept(1, Delay + 6, 1, Run(9)), "사이가 빈 묶음은 버린다");
            Assert.AreEqual(Delay + 4, log.Known(1));
            Assert.AreEqual(0, log.Conflicts);
            Assert.AreEqual(4, log.Get(1, Delay + 3).X);
        }

        [Test]
        public void Accept_CountsAConflict_WhenAKnownFrameComesBackDifferent()
        {
            InputLog log = NewLog();
            log.Accept(1, Delay, 2, Run(1, 2));

            log.Accept(1, Delay, 2, Run(1, 7));

            Assert.AreEqual(1, log.Conflicts);
            Assert.AreEqual(2, log.Get(1, Delay + 1).X, "먼저 적힌 값이 남는다");
        }

        [Test]
        public void Accept_GrowsPastTheFirstCapacity()
        {
            InputLog log = NewLog();
            var xs = new int[40];
            for (int i = 0; i < xs.Length; i++)
            {
                xs[i] = i;
            }

            Assert.AreEqual(40, log.Accept(1, Delay, 40, Run(xs)));
            Assert.AreEqual(39, log.Get(1, Delay + 39).X);
            Assert.AreEqual(0, log.Get(1, 0).X, "늘려도 앞의 것이 남는다");
        }

        [Test]
        public void Predict_RepeatsStickAndHolds_WithoutThePress()
        {
            InputLog log = NewLog();
            log.Append(1, Delay, new PackedInput(30, -40, 3));

            PackedInput predicted = log.Predict(1, Delay + 5);

            Assert.AreEqual(30, predicted.X);
            Assert.IsTrue(predicted.Shove);
            Assert.IsFalse(predicted.ItemPress);
            Assert.AreEqual(new PackedInput(30, -40, 3), log.Predict(1, Delay), "적힌 프레임은 적힌 대로");
        }

        [Test]
        public void SetAiFrom_IsNeverReversed_AndStopsNewInput()
        {
            InputLog log = NewLog();
            log.Accept(1, Delay, 2, Run(1, 2));

            Assert.IsTrue(log.SetAiFrom(1, Delay + 2));
            Assert.IsFalse(log.SetAiFrom(1, Delay + 9), "넘겨받은 프레임은 바뀌지 않는다");
            Assert.AreEqual(0, log.Accept(1, Delay + 2, 2, Run(3, 4)), "넘겨받은 뒤의 입력은 받지 않는다");
            Assert.AreEqual(Delay + 2, log.AiFrom(1));
            Assert.AreEqual(Delay + 2, log.Known(1));
        }

        [Test]
        public void Masks_SwitchAtTheTakeOverFrame()
        {
            InputLog log = NewLog();
            log.Accept(1, Delay, 1, Run(1));
            log.SetAiFrom(1, Delay + 3);

            Assert.AreEqual(0b011, log.HandMask(Delay + 2));
            Assert.AreEqual(0b001, log.HandMask(Delay + 3));
            Assert.AreEqual(0, log.TakeOverMask(Delay + 2));
            Assert.AreEqual(0b010, log.TakeOverMask(Delay + 3));
            Assert.AreEqual(0, log.TakeOverMask(Delay + 4), "준비는 그 프레임 한 번뿐이다");
        }

        [Test]
        public void IsConfirmed_WaitsForInputsBeforeTheTakeOverFrame()
        {
            // 넘겨받는 프레임을 먼저 알고 그 앞의 입력이 아직 오는 중일 수 있다: 그 사이는 확정이 아니다
            InputLog log = NewLog();
            log.Accept(0, Delay, 10, Run(0, 0, 0, 0, 0, 0, 0, 0, 0, 0));
            log.Accept(1, Delay, 1, Run(1));
            log.SetAiFrom(1, Delay + 3);

            Assert.IsTrue(log.IsConfirmed(Delay));
            Assert.IsFalse(log.IsConfirmed(Delay + 1));
            Assert.IsTrue(log.IsConfirmed(Delay + 3), "그 프레임부터는 AI 라 기다릴 입력이 없다");
            log.Accept(1, Delay + 1, 2, Run(2, 3));
            Assert.IsTrue(log.IsConfirmed(Delay + 2));
        }
    }
}
