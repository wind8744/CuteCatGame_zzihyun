using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 의뢰 묶음 하나의 진행(줄마다 낸 수, 낸 재화, 완수한 날)을 Unity 오브젝트 없이 확인한다.
    /// 어느 줄도 필요 수를 넘지 않고, 완수는 한 번이고 되돌아가지 않는다.
    /// </summary>
    public sealed class QuestProgressTests
    {
        private const string FirstId = "A";
        private const string SecondId = "B";
        private const string UnknownId = "C";

        private const int FirstRequired = 10;
        private const int SecondRequired = 5;
        private const int RequiredCoins = 500;

        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        [Test]
        public void Constructor_NullOrMismatchedArrays_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new QuestProgress(null, new[] { 1 }, 0));
            Assert.Throws<ArgumentNullException>(() => new QuestProgress(new[] { FirstId }, null, 0));

            // 길이가 다르거나 id 가 비었거나 겹치면 ArgumentException 그 자체다 (하위 종류가 아니다).
            Assert.Throws<ArgumentException>(() => new QuestProgress(new[] { FirstId, SecondId }, new[] { 1 }, 0));
            Assert.Throws<ArgumentException>(() => new QuestProgress(new[] { FirstId, string.Empty }, new[] { 1, 1 }, 0));
            Assert.Throws<ArgumentException>(() => new QuestProgress(new[] { FirstId, null }, new[] { 1, 1 }, 0));
            Assert.Throws<ArgumentException>(() => new QuestProgress(new[] { FirstId, FirstId }, new[] { 1, 1 }, 0));
        }

        [Test]
        public void Constructor_NegativeRequirement_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new QuestProgress(new[] { FirstId, SecondId }, new[] { FirstRequired, -1 }, RequiredCoins));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new QuestProgress(new[] { FirstId, SecondId }, new[] { FirstRequired, SecondRequired }, -1));
        }

        [Test]
        public void NewProgress_IsEmptyAndNotComplete()
        {
            QuestProgress progress = CreateProgress();

            Assert.AreEqual(2, progress.EntryCount);
            Assert.AreEqual(FirstId, progress.GetItemId(0));
            Assert.AreEqual(SecondId, progress.GetItemId(1));
            Assert.AreEqual(FirstRequired, progress.GetRequired(0));
            Assert.AreEqual(SecondRequired, progress.GetRequired(1));
            Assert.AreEqual(0, progress.GetDelivered(0));
            Assert.AreEqual(0, progress.GetDelivered(1));
            Assert.AreEqual(FirstRequired, progress.GetRemaining(0));
            Assert.AreEqual(SecondRequired, progress.GetRemaining(1));
            Assert.AreEqual(RequiredCoins, progress.RequiredCoins);
            Assert.AreEqual(0, progress.DeliveredCoins);
            Assert.AreEqual(RequiredCoins, progress.RemainingCoins);
            Assert.IsFalse(progress.IsSatisfied);
            Assert.IsFalse(progress.IsComplete);
            Assert.AreEqual(0, progress.CompletedDay);
            Assert.AreEqual(QuestProgress.NotCompleted, progress.CompletedDay);
        }

        [Test]
        public void Deliver_LessThanRemaining_AcceptsAll()
        {
            QuestProgress progress = CreateProgress();

            Assert.AreEqual(4, progress.Deliver(0, 4));

            Assert.AreEqual(4, progress.GetDelivered(0));
            Assert.AreEqual(6, progress.GetRemaining(0));
            Assert.AreEqual(0, progress.GetDelivered(1), "다른 줄");
            Assert.AreEqual(SecondRequired, progress.GetRemaining(1), "다른 줄");
            Assert.AreEqual(0, progress.DeliveredCoins, "재화");
            Assert.AreEqual(RequiredCoins, progress.RemainingCoins, "재화");
        }

        [Test]
        public void Deliver_MoreThanRemaining_AcceptsOnlyRemaining()
        {
            QuestProgress progress = CreateProgress();

            Assert.AreEqual(SecondRequired, progress.Deliver(1, 8));

            Assert.AreEqual(SecondRequired, progress.GetDelivered(1));
            Assert.AreEqual(0, progress.GetRemaining(1));

            // 찬 줄은 더 받지 않는다.
            Assert.AreEqual(0, progress.Deliver(1, 1));
            Assert.AreEqual(SecondRequired, progress.GetDelivered(1));
        }

        [Test]
        public void Deliver_CountLessThanOne_Throws()
        {
            QuestProgress progress = CreateProgress();
            progress.Deliver(0, 4);

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Deliver(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Deliver(0, -1));

            Assert.AreEqual(4, progress.GetDelivered(0));
        }

        [Test]
        public void Deliver_IndexOutOfRange_Throws()
        {
            QuestProgress progress = CreateProgress();

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Deliver(-1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Deliver(2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.GetItemId(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.GetRequired(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.GetDelivered(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.GetRemaining(-1));
        }

        [Test]
        public void DeliverCoins_BeforeTheItems_AcceptsNothing()
        {
            // 재화는 마지막이다 (결정 202). 한 줄이라도 비어 있으면 받지 않는다.
            QuestProgress progress = CreateProgress();
            Assert.AreEqual(0, progress.DeliverCoins(RequiredCoins));
            progress.Deliver(0, FirstRequired);
            progress.Deliver(1, SecondRequired - 1);
            Assert.IsFalse(progress.AreItemsDelivered);
            Assert.AreEqual(0, progress.DeliverCoins(RequiredCoins));
            Assert.AreEqual(0, progress.DeliveredCoins);
            progress.Deliver(1, 1);
            Assert.IsTrue(progress.AreItemsDelivered);
            Assert.AreEqual(RequiredCoins, progress.DeliverCoins(RequiredCoins));
        }

        [Test]
        public void OldSave_CoinsPaidFirst_StaysPaidAndCompletesWithTheItems()
        {
            // 재화를 먼저 받던 때의 저장. 낸 것은 낸 것이다.
            QuestProgress progress = CreateProgress();
            progress.SetDeliveredCoins(RequiredCoins);
            Assert.AreEqual(0, progress.RemainingCoins);
            Assert.IsFalse(progress.IsSatisfied);
            progress.Deliver(0, FirstRequired);
            progress.Deliver(1, SecondRequired);
            Assert.IsTrue(progress.TryComplete(ThirdDay));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);
        }

        [Test]
        public void CountWanted_IsWhatIsStillMissing()
        {
            QuestProgress progress = CreateProgress();
            Assert.AreEqual(FirstRequired, progress.CountWanted(FirstId));
            progress.Deliver(0, 4);
            Assert.AreEqual(FirstRequired - 4, progress.CountWanted(FirstId));
            progress.Deliver(0, FirstRequired);
            Assert.AreEqual(0, progress.CountWanted(FirstId));
            Assert.AreEqual(0, progress.CountWanted(UnknownId));
            Assert.AreEqual(0, progress.CountWanted(null));

            // 필요 수가 나중에 는 저장도 완수했으면 더 바라지 않는다.
            progress.SetCompletedDay(SecondDay);
            Assert.AreEqual(0, progress.CountWanted(SecondId));

            // 동작 버튼이 프레임마다 묻는다.
            TestDelegate measured = () => progress.CountWanted(SecondId);
            measured();
            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void DeliverCoins_OnlyWhenCoveringRemaining_AcceptsAllAtOnce()
        {
            QuestProgress progress = CreateItemsDelivered();

            // 모자라면 한 푼도 나가지 않는다 (나눠 내지 못한다).
            Assert.AreEqual(0, progress.DeliverCoins(300));
            Assert.AreEqual(0, progress.DeliverCoins(RequiredCoins - 1));
            Assert.AreEqual(0, progress.DeliveredCoins);
            Assert.AreEqual(RequiredCoins, progress.RemainingCoins);

            // 넘치면 필요한 만큼만 나간다.
            Assert.AreEqual(RequiredCoins, progress.DeliverCoins(800));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);
            Assert.AreEqual(0, progress.RemainingCoins);

            // 다 낸 뒤에는 더 받지 않는다.
            Assert.AreEqual(0, progress.DeliverCoins(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.DeliverCoins(0));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);

            // 딱 맞으면 전부 나간다.
            QuestProgress exact = CreateItemsDelivered();
            Assert.AreEqual(RequiredCoins, exact.DeliverCoins(RequiredCoins));
            Assert.AreEqual(RequiredCoins, exact.DeliveredCoins);
        }

        [Test]
        public void TryComplete_WhenNotSatisfied_ReturnsFalse()
        {
            QuestProgress progress = CreateProgress();
            progress.Deliver(0, FirstRequired);
            progress.Deliver(1, SecondRequired);

            // 재화가 남았다.
            Assert.IsFalse(progress.IsSatisfied);
            Assert.IsFalse(progress.TryComplete(ThirdDay));

            Assert.AreEqual(0, progress.CompletedDay);
            Assert.IsFalse(progress.IsComplete);
        }

        [Test]
        public void TryComplete_WhenSatisfied_SetsDayOnce()
        {
            QuestProgress progress = CreateSatisfiedProgress();

            Assert.IsTrue(progress.IsSatisfied);
            Assert.IsTrue(progress.TryComplete(ThirdDay));
            Assert.AreEqual(ThirdDay, progress.CompletedDay);
            Assert.IsTrue(progress.IsComplete);

            // 완수는 한 번이다. 날짜가 다시 적히지 않는다.
            Assert.IsFalse(progress.TryComplete(FourthDay));
            Assert.AreEqual(ThirdDay, progress.CompletedDay);
        }

        [Test]
        public void Deliver_AfterComplete_AcceptsNothing()
        {
            QuestProgress progress = CreateProgress();

            // 낸 수가 모자란 채 완수로 읽힌 저장 (필요 수가 나중에 늘었다).
            progress.SetCompletedDay(SecondDay);

            Assert.IsTrue(progress.IsComplete);
            Assert.AreEqual(0, progress.Deliver(0, 1));
            Assert.AreEqual(0, progress.DeliverCoins(RequiredCoins));

            Assert.AreEqual(0, progress.GetDelivered(0));
            Assert.AreEqual(0, progress.DeliveredCoins);
            Assert.AreEqual(SecondDay, progress.CompletedDay);
        }

        [Test]
        public void IndexOf_UnknownOrEmptyId_ReturnsMinusOne()
        {
            QuestProgress progress = CreateProgress();

            Assert.AreEqual(1, progress.IndexOf(SecondId));
            Assert.AreEqual(-1, progress.IndexOf(UnknownId));
            Assert.AreEqual(-1, progress.IndexOf(string.Empty));
            Assert.AreEqual(-1, progress.IndexOf(null));

            // 납품은 가방의 칸마다 이것을 부른다. 재는 람다 자체를 미리 한 번 불러 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
            int found = -1;
            TestDelegate measured = () => { found = progress.IndexOf(SecondId); };
            measured();
            Assert.AreEqual(1, found, "준비: 마지막 줄을 찾아야 한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void IsSatisfied_WithNoRequirements_IsTrue()
        {
            var progress = new QuestProgress(new string[0], new int[0], 0);

            Assert.AreEqual(0, progress.EntryCount);
            Assert.IsTrue(progress.IsSatisfied);
            Assert.IsFalse(progress.IsComplete);
            Assert.IsTrue(progress.TryComplete(1));
            Assert.IsTrue(progress.IsComplete);
        }

        [Test]
        public void TryComplete_DayLessThanOne_Throws()
        {
            QuestProgress progress = CreateSatisfiedProgress();

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.TryComplete(0));

            Assert.IsFalse(progress.IsComplete);
            Assert.AreEqual(0, progress.CompletedDay);
        }

        private static QuestProgress CreateProgress()
        {
            return new QuestProgress(
                new[] { FirstId, SecondId }, new[] { FirstRequired, SecondRequired }, RequiredCoins);
        }

        private static QuestProgress CreateItemsDelivered()
        {
            QuestProgress progress = CreateProgress();
            progress.Deliver(0, FirstRequired);
            progress.Deliver(1, SecondRequired);
            return progress;
        }

        private static QuestProgress CreateSatisfiedProgress()
        {
            QuestProgress progress = CreateItemsDelivered();
            progress.DeliverCoins(RequiredCoins);
            return progress;
        }
    }
}
