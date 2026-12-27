using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>첫 만남의 한 줄의 차례 (M10f S6): 한 번에 하나, 작은 번호 먼저, 읽은 뒤의 틈, 못 읽으면 다시.</summary>
    public sealed class GuideLineQueueTests
    {
        private const float Gap = 20f;
        private const int All = -1;

        private GuideLineQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _queue = new GuideLineQueue(Gap);
        }

        [Test]
        public void TryGive_ManyWaiting_GivesOneAtATimeFromTheTop()
        {
            _queue.Want(5);
            _queue.Want(2);
            AssertGives(2);
            Assert.IsFalse(_queue.TryGive(All, 0, out _), "하나가 나가 있는데 또 나갔다");
            _queue.NoteRead(2);
            _queue.Advance(Gap);
            AssertGives(5);
        }

        [Test]
        public void NoteRead_NextWaitsForTheGap()
        {
            _queue.Want(0);
            _queue.Want(1);
            AssertGives(0);
            _queue.NoteRead(0);
            Assert.IsFalse(_queue.IsWanted(0), "읽은 줄이 남았다");
            _queue.Advance(Gap - 1f);
            Assert.IsFalse(_queue.TryGive(All, 0, out _), "이르다");
            _queue.Advance(1f);
            AssertGives(1);
        }

        [Test]
        public void Urgent_DoesNotWaitForTheGap_ButStartsItAgain()
        {
            _queue.Want(0);
            AssertGives(0);
            _queue.NoteRead(0);
            _queue.Want(1);
            _queue.Want(3);
            Assert.IsTrue(_queue.TryGive(All, GuideLineQueue.Bit(3), out int row));
            Assert.AreEqual(3, row);
            _queue.NoteRead(3);
            Assert.IsFalse(_queue.TryGive(All, GuideLineQueue.Bit(3), out _));
            _queue.Advance(Gap);
            AssertGives(1);
        }

        [Test]
        public void TakeBack_ComesAgainWithoutAGap()
        {
            _queue.Want(3);
            AssertGives(3);
            Assert.IsTrue(_queue.TakeBack());
            Assert.IsFalse(_queue.TakeBack(), "거둘 것이 없다");
            AssertGives(3);
        }

        [Test]
        public void TryGive_NotAllowed_WaitsInLine()
        {
            _queue.Want(1);
            _queue.Want(4);
            Assert.IsTrue(_queue.TryGive(GuideLineQueue.Bit(4), 0, out int row));
            Assert.AreEqual(4, row);
            _queue.TakeBack();
            Assert.IsFalse(_queue.TryGive(0, 0, out _));
            AssertGives(1);
        }

        [Test]
        public void Drop_TellsWhetherItWasGiven()
        {
            _queue.Want(1);
            _queue.Want(2);
            AssertGives(1);
            Assert.IsFalse(_queue.Drop(2));
            Assert.IsTrue(_queue.Drop(1));
            Assert.AreEqual(GuideLineQueue.NoRow, _queue.Given);
            Assert.IsFalse(_queue.TryGive(All, 0, out _));
        }

        [Test]
        public void Clear_ForgetsTheGapToo()
        {
            _queue.Want(1);
            AssertGives(1);
            _queue.NoteRead(1);
            Assert.IsFalse(_queue.Clear());
            _queue.Want(1);
            AssertGives(1);
            Assert.IsTrue(_queue.Clear());
            Assert.IsFalse(_queue.IsWanted(1));
        }

        [Test]
        public void Rows_LastFits_BeyondThrows()
        {
            _queue.Want(GuideLineQueue.MaxRows - 1);
            AssertGives(GuideLineQueue.MaxRows - 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => _queue.Want(GuideLineQueue.MaxRows));
            Assert.Throws<ArgumentOutOfRangeException>(() => _queue.Want(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GuideLineQueue(float.NaN));
        }

        [Test]
        public void Frame_DoesNotAllocate()
        {
            TestDelegate frame = () =>
            {
                _queue.Want(7);
                _queue.Advance(0.1f);
                _queue.TryGive(All, 0, out _);
                _queue.TakeBack();
                _queue.Drop(7);
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private void AssertGives(int expected)
        {
            Assert.IsTrue(_queue.TryGive(All, 0, out int row));
            Assert.AreEqual(expected, row);
            Assert.AreEqual(expected, _queue.Given);
        }
    }
}
