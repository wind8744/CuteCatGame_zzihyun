using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>입력의 3 바이트 압축 (M2 §3.1): 줄이는 셈은 한 번, 푸는 셈은 어디서나 같다.</summary>
    public sealed class PackedInputTests
    {
        [Test]
        public void Pack_RoundsTheStick_AndKeepsTheButtons()
        {
            var input = new SimInput { MoveX = 0.5f, MoveY = -1f, Shove = true, ItemPress = true, AimAssist = true };
            PackedInput packed = PackedInput.Pack(input);

            Assert.AreEqual(64, packed.X, "0.5 × 127 = 63.5 는 64 로");
            Assert.AreEqual(-127, packed.Y);
            Assert.IsTrue(packed.Shove && packed.ItemPress && packed.AimAssist);
            SimInput back = packed.Unpack();
            Assert.AreEqual(64f / 127f, back.MoveX);
            Assert.AreEqual(-1f, back.MoveY);
            Assert.IsTrue(back.Shove && back.ItemPress && back.AimAssist);
            Assert.IsFalse(back.Item, "사람은 쥔 소품 단추를 쓰지 않는다");
        }

        [Test]
        public void Pack_IsStable_AfterOneRoundTrip()
        {
            // 한 번 줄인 값은 다시 줄여도 같다: 내 시뮬에 넣는 값과 남에게 가는 값이 같다
            for (int x = -127; x <= 127; x++)
            {
                var first = new PackedInput((sbyte)x, (sbyte)-x, 5);
                PackedInput again = PackedInput.Pack(first.Unpack());
                Assert.AreEqual(first, again, x.ToString());
            }
        }

        [Test]
        public void Pack_ClampsOutOfRangeAndNotANumber()
        {
            Assert.AreEqual(127, PackedInput.Pack(new SimInput { MoveX = 3f }).X);
            Assert.AreEqual(-127, PackedInput.Pack(new SimInput { MoveX = float.NegativeInfinity }).X);
            Assert.AreEqual(0, PackedInput.Pack(new SimInput { MoveX = float.NaN }).X);
        }

        [Test]
        public void Predicted_KeepsStickAndHolds_ButDropsThePress()
        {
            var input = new PackedInput(10, -20, 7);
            PackedInput predicted = input.Predicted;

            Assert.AreEqual(10, predicted.X);
            Assert.AreEqual(-20, predicted.Y);
            Assert.IsTrue(predicted.Shove, "쥔 밀치기는 이어진다");
            Assert.IsTrue(predicted.AimAssist);
            Assert.IsFalse(predicted.ItemPress, "누름을 되풀이하면 예측하는 프레임마다 다시 눌린다");
            Assert.AreEqual(predicted, predicted.Predicted);
        }

        [Test]
        public void WriteThenRead_GivesTheSameThreeBytes()
        {
            var bytes = new byte[PackedInput.Bytes];
            var input = new PackedInput(-128 + 1, 127, 6);
            input.Write(bytes);

            Assert.AreEqual(input, PackedInput.Read(bytes));
        }
    }
}
