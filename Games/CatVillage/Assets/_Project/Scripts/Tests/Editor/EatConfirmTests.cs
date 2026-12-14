using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 비싼 요리의 확인을 순수 로직으로 확인한다: 첫 요청은 먹지 않고 기억하고, 시간 안의 같은 요리의 요청은 먹게 하고,
    /// 시간이 지났거나 다른 요리면 그 요리로 새로 판단한다. 확인이 필요 없는 요리는 바로 먹고 기다리던 것을 지운다.
    /// </summary>
    public sealed class EatConfirmTests
    {
        private const string PuddingId = "Pudding";
        private const string CookieId = "CatnipCookie";
        private const string SkewerId = "FishSkewer";

        // 확인이 살아 있는 시간과 첫 요청의 시각 (초).
        private const float HoldSeconds = 3f;
        private const float FirstTime = 10f;
        private const float WithinHold = FirstTime + 2.9f;
        private const float AtHoldEnd = FirstTime + HoldSeconds;
        private const float AfterHold = FirstTime + 3.5f;

        // 연타를 막는 시간과 그 안·밖의 둘째 요청의 시각 (초).
        private const float MinGapSeconds = 0.4f;
        private const float WithinGap = FirstTime + 0.1f;
        private const float AfterGap = FirstTime + 0.5f;

        [Test]
        public void Request_NoConfirmNeeded_EatsAtOnce()
        {
            var confirm = new EatConfirm();

            Assert.IsTrue(confirm.Request(SkewerId, false, FirstTime, HoldSeconds));

            Assert.AreEqual(string.Empty, confirm.PendingDishId, "확인이 필요 없는 요리가 기다리는 것으로 남았다");
        }

        [Test]
        public void Request_FirstTimeForExpensiveDish_WaitsAndRemembersIt()
        {
            var confirm = new EatConfirm();

            Assert.IsFalse(confirm.Request(PuddingId, true, FirstTime, HoldSeconds));

            Assert.AreEqual(PuddingId, confirm.PendingDishId);
            Assert.IsTrue(confirm.IsPending(PuddingId, FirstTime), "건 순간에 살아 있지 않다");
            Assert.IsTrue(confirm.IsPending(PuddingId, WithinHold), "시간 안인데 살아 있지 않다");
            Assert.IsFalse(confirm.IsPending(CookieId, WithinHold), "다른 요리의 확인이 살아 있다");
        }

        [Test]
        public void Request_SameDishWithinHold_EatsAndClears()
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds);

            Assert.IsTrue(confirm.Request(PuddingId, true, WithinHold, HoldSeconds));

            Assert.AreEqual(string.Empty, confirm.PendingDishId, "먹었는데 기다리는 것이 남았다");

            // 먹은 뒤의 요청은 다시 첫 요청이다.
            Assert.IsFalse(confirm.Request(PuddingId, true, WithinHold, HoldSeconds));
        }

        [TestCase(AtHoldEnd)]
        [TestCase(AfterHold)]
        public void Request_SameDishAfterHold_WaitsAgainFromThatTime(float secondTime)
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds);
            Assert.IsFalse(confirm.IsPending(PuddingId, secondTime), "전제: 시간이 지나 살아 있지 않다");

            Assert.IsFalse(confirm.Request(PuddingId, true, secondTime, HoldSeconds));

            // 늦은 요청이 새 첫 요청이 된다. 그때부터 다시 잰다.
            Assert.AreEqual(PuddingId, confirm.PendingDishId);
            Assert.IsTrue(confirm.Request(PuddingId, true, secondTime + HoldSeconds * 0.5f, HoldSeconds));
        }

        [Test]
        public void Request_OtherExpensiveDish_SwitchesToThatDish()
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds);

            Assert.IsFalse(confirm.Request(CookieId, true, WithinHold, HoldSeconds));

            Assert.AreEqual(CookieId, confirm.PendingDishId);

            // 앞의 요리로 돌아가면 그 요리도 다시 첫 요청이다.
            Assert.IsFalse(confirm.Request(PuddingId, true, WithinHold, HoldSeconds));
            Assert.IsTrue(confirm.Request(PuddingId, true, WithinHold, HoldSeconds));
        }

        [Test]
        public void Request_CheapDishWhileWaiting_EatsAndDropsTheWait()
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds);

            Assert.IsTrue(confirm.Request(SkewerId, false, WithinHold, HoldSeconds));

            Assert.AreEqual(string.Empty, confirm.PendingDishId);
            Assert.IsFalse(confirm.Request(PuddingId, true, WithinHold, HoldSeconds), "다른 것을 먹은 뒤에 앞의 확인이 살아 있다");
        }

        [Test]
        public void Clear_WhileWaiting_NextRequestWaitsAgain()
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds);

            confirm.Clear();

            Assert.AreEqual(string.Empty, confirm.PendingDishId);
            Assert.IsFalse(confirm.IsPending(PuddingId, FirstTime));
            Assert.IsFalse(confirm.Request(PuddingId, true, WithinHold, HoldSeconds));
        }

        [Test]
        public void Request_ZeroHold_NeverConfirms()
        {
            var confirm = new EatConfirm();

            // 살아 있는 시간이 0 이면 같은 시각의 둘째 요청도 늦은 것이다.
            Assert.IsFalse(confirm.Request(PuddingId, true, FirstTime, 0f));
            Assert.IsFalse(confirm.Request(PuddingId, true, FirstTime, 0f));
        }

        [Test]
        public void Request_SameDishWithinMinGap_IsNotTheConfirmAndKeepsWaiting()
        {
            var confirm = new EatConfirm();
            Assert.IsFalse(confirm.Request(PuddingId, true, FirstTime, HoldSeconds, MinGapSeconds));

            // 연타의 둘째 요청은 확인이 아니다. 기다림은 처음 것 그대로다 (시간을 다시 재지 않는다).
            Assert.IsFalse(confirm.Request(PuddingId, true, WithinGap, HoldSeconds, MinGapSeconds), "막는 시간 안의 둘째 요청이 확인이 됐다");
            Assert.IsTrue(confirm.IsPending(PuddingId, WithinHold), "막는 시간 안의 요청이 기다림을 지웠다");

            Assert.IsTrue(confirm.Request(PuddingId, true, AfterGap, HoldSeconds, MinGapSeconds), "막는 시간 뒤의 둘째 요청이 확인이 되지 않았다");
        }

        [Test]
        public void Request_CheapDishWithinMinGap_EatsAtOnce()
        {
            var confirm = new EatConfirm();
            confirm.Request(PuddingId, true, FirstTime, HoldSeconds, MinGapSeconds);

            Assert.IsTrue(confirm.Request(SkewerId, false, WithinGap, HoldSeconds, MinGapSeconds), "확인이 필요 없는 요리는 막지 않는다");
        }
    }
}
