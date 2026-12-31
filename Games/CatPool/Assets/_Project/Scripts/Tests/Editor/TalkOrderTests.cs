using NUnit.Framework;
using CatGames.CatPool.Proto;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>말로 치는 창구가 알아듣는 말 (M1 S3).</summary>
    public sealed class TalkOrderTests
    {
        [Test]
        public void Parse_AShot_ReadsEveryNumber()
        {
            TalkOrder order = TalkOrder.Parse("공 3, 구멍 2, 세기 45\n");

            Assert.IsTrue(order.IsUnderstood);
            Assert.AreEqual(3, order.BallNumber);
            Assert.AreEqual(2, order.PocketNumber);
            Assert.AreEqual(45.0, order.PowerPercent);
        }

        [Test]
        public void Parse_UsualWords_AreUnderstood([Values("판 9", "판 12 씨앗 4", "공 3 구멍 2", "공 1 세기 40", "각도 -35.5 세기 60", "자리 4", "보기 자리 4", "그림", "단추 다음 시각", "끝")] string text)
        {
            Assert.IsTrue(TalkOrder.Parse(text).IsUnderstood);
        }

        [Test]
        public void Parse_AnythingElse_IsNot([Values("", "공", "공 셋", "구멍 2", "세기 40", "공 3 세기 0", "공 3 세기 101", "공 3 자리 4", "공 3 각도 20", "공 3 큐 2", "도와줘", "단추")] string text)
        {
            Assert.IsFalse(TalkOrder.Parse(text).IsUnderstood);
        }
    }
}
