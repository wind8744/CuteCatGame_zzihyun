using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 출하 상자가 씨앗이나 가구를 팔기 전의 확인을 순수 로직으로 본다 (M10f S1 나): 첫 누름은 묻기만 하고, 시간 안의 같은 묶음의 누름이 판다.
    /// 칸·아이템·수가 달라지거나 시간이 지나면 다시 묻고, 연타는 아무리 이어져도 답이 되지 않는다.
    /// </summary>
    public sealed class ShipConfirmTests
    {
        private const string CatnipSeedsId = "CatnipSeeds";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const int Slot = 2;
        private const int Count = 6;

        // 확인이 살아 있는 시간, 연타로 보는 틈, 첫 누름의 시각 (초).
        private const float HoldSeconds = 3f;
        private const float MinGapSeconds = 0.4f;
        private const float FirstTime = 10f;
        private const float WithinHold = FirstTime + 2.9f;
        private const float AtHoldEnd = FirstTime + HoldSeconds;
        private const float MashSeconds = 0.15f;

        private ShipConfirm _confirm;

        [SetUp]
        public void CreateConfirm()
        {
            _confirm = new ShipConfirm();
        }

        [Test]
        public void Press_Twice_AsksThenConfirms()
        {
            Assert.IsFalse(_confirm.IsAsked);
            Assert.AreEqual(ShipConfirmResult.Asked, Press(FirstTime));
            Assert.IsTrue(_confirm.IsPending(Slot, CatnipSeedsId, Count, WithinHold));
            Assert.AreEqual(ShipConfirmResult.Confirmed, Press(WithinHold));
            Assert.IsFalse(_confirm.IsAsked, "팔고도 물음이 남았다");
            Assert.AreEqual(ShipConfirmResult.Asked, Press(WithinHold + 1f), "다음 묶음을 묻지 않고 팔았다");
        }

        [Test]
        public void Press_AfterHold_AsksAgain()
        {
            Press(FirstTime);
            Assert.IsFalse(_confirm.IsPending(Slot, CatnipSeedsId, Count, AtHoldEnd));
            Assert.AreEqual(ShipConfirmResult.Asked, Press(AtHoldEnd));
            Assert.AreEqual(ShipConfirmResult.Confirmed, Press(AtHoldEnd + 1f), "다시 물은 뒤의 시간은 새로 센다");
        }

        [TestCase(Slot + 1, CatnipSeedsId, Count)]
        [TestCase(Slot, CarrotSeedsId, Count)]
        [TestCase(Slot, CatnipSeedsId, Count - 1)]
        public void Press_AnotherStack_AsksForThatOne(int slot, string itemId, int count)
        {
            Press(FirstTime);
            Assert.IsFalse(_confirm.IsPending(slot, itemId, count, FirstTime + 1f));
            Assert.AreEqual(ShipConfirmResult.Asked, _confirm.Press(slot, itemId, count, FirstTime + 1f, HoldSeconds, MinGapSeconds));
            Assert.AreEqual(ShipConfirmResult.Confirmed, _confirm.Press(slot, itemId, count, FirstTime + 2f, HoldSeconds, MinGapSeconds));
        }

        [Test]
        public void Press_Mashing_NeverConfirms()
        {
            Assert.AreEqual(ShipConfirmResult.Asked, Press(FirstTime));
            float now = FirstTime;
            for (int i = 0; i < 40; i++)
            {
                now += MashSeconds;
                Assert.AreEqual(ShipConfirmResult.Ignored, Press(now), "연타의 " + i + " 번째가 받아들여졌다");
            }

            // 손을 뗐다가 다시 누른다. 물은 지 오래라 답이 아니라 새 물음이다.
            Assert.AreEqual(ShipConfirmResult.Asked, Press(now + 1f));
        }

        [Test]
        public void NotePress_SwallowsTheMashThatFollows()
        {
            // 수확물을 넣은 누름에 바로 이어진 누름이 씨앗을 묻지 않는다.
            _confirm.NotePress(FirstTime);
            Assert.AreEqual(ShipConfirmResult.Ignored, Press(FirstTime + MashSeconds));
            Assert.IsFalse(_confirm.IsAsked);
            Assert.AreEqual(ShipConfirmResult.Asked, Press(FirstTime + 1f));
        }

        [Test]
        public void Clear_ForgetsTheQuestion()
        {
            Press(FirstTime);
            _confirm.Clear();
            Assert.IsFalse(_confirm.IsAsked);
            Assert.AreEqual(ShipConfirmResult.Asked, Press(FirstTime + 1f));
        }

        private ShipConfirmResult Press(float now)
        {
            return _confirm.Press(Slot, CatnipSeedsId, Count, now, HoldSeconds, MinGapSeconds);
        }
    }
}
