using NUnit.Framework;
using CatGames.CatPool.Proto;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>옆 당구대의 말로 치는 창구가 알아듣는 말 (M2 S3).</summary>
    public sealed class CaromOrderTests
    {
        [Test]
        public void Parse_AShot_ReadsEveryNumber()
        {
            CaromOrder order = CaromOrder.Parse("공 A, 비낌 -40, 당점 30 -60, 세기 45\n");

            Assert.IsTrue(order.IsUnderstood);
            Assert.AreEqual("A", order.BallName);
            Assert.AreEqual(-40.0, order.AsidePercent);
            Assert.AreEqual(30.0, order.TipX);
            Assert.AreEqual(-60.0, order.TipY);
            Assert.AreEqual(45.0, order.PowerPercent);
        }

        [Test]
        public void Parse_AMatch_ReadsWhoWhatAndHowFar()
        {
            CaromOrder order = CaromOrder.Parse("판 까미 삼구 3 씨앗 7");

            Assert.IsTrue(order.IsUnderstood);
            Assert.AreEqual(2, order.Rival);
            Assert.AreEqual(CaromGame.Three, order.Game);
            Assert.AreEqual(3, order.Step);
            Assert.AreEqual(7, order.SeedNumber);
        }

        [Test]
        public void Parse_UsualWords_AreUnderstood([Values("연습 1", "연습 6", "판 모찌 사구", "판 나비 삼구 2", "공 B", "공 C 세기 30", "각도 -35.5 세기 60", "당점 아래", "당점 가운데 세기 50", "세기 50", "자리 4", "보기 자리 4", "보기 공 A 비낌 -40 세기 75", "그림", "단추 넘기기", "끝")] string text)
        {
            Assert.IsTrue(CaromOrder.Parse(text).IsUnderstood);
        }

        [Test]
        public void Parse_AnythingElse_IsNot([Values("", "공", "공 1", "비낌 20", "공 A 비낌 120", "공 A 각도 20", "세기 0", "세기 101", "당점", "당점 90 90", "당점 50", "연습 7", "연습", "판 레오 사구", "판 모찌", "판 모찌 사구 4", "자리", "공 A 자리 4", "씨앗 3", "도와줘", "단추")] string text)
        {
            Assert.IsFalse(CaromOrder.Parse(text).IsUnderstood);
        }
    }
}
