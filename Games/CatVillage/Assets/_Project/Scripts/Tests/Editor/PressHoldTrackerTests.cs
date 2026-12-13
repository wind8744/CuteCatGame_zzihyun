using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class PressHoldTrackerTests
    {
        private const float HoldSeconds = 0.35f;
        private const float SlopPixels = 20f;
        private const float StartTime = 10f;
        private const float ShortWait = 0.1f;
        private const float SmallWiggle = 5f;
        private const float LongDrag = 40f;

        private static readonly Vector2 Start = new Vector2(100f, 100f);

        [Test]
        public void Update_QuickStillPress_StaysTap()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);

            Assert.IsFalse(tracker.Update(Start + new Vector2(SmallWiggle, 0f), StartTime + ShortWait, HoldSeconds, SlopPixels));
            Assert.IsTrue(tracker.IsTracking);
            Assert.IsFalse(tracker.IsHolding);
        }

        [Test]
        public void Update_StillPressPastHoldTime_BecomesHold()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);

            Assert.IsTrue(tracker.Update(Start, StartTime + HoldSeconds, HoldSeconds, SlopPixels));
            Assert.IsTrue(tracker.IsHolding);
        }

        [Test]
        public void Update_DragPastSlop_BecomesHoldBeforeHoldTime()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);

            Assert.IsTrue(tracker.Update(Start + new Vector2(0f, LongDrag), StartTime + ShortWait, HoldSeconds, SlopPixels));
        }

        [Test]
        public void Update_ActionPressHeldStill_NeverBecomesHold()
        {
            // 걸어가서 할 일을 누른 손가락은 머물러도 걷기가 아니다 (누른 대상에 가서 한다).
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, false);

            Assert.IsFalse(tracker.Update(Start, StartTime + HoldSeconds * 10f, HoldSeconds, SlopPixels));
        }

        [Test]
        public void Update_ActionPressDragged_BecomesHold()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, false);

            Assert.IsTrue(tracker.Update(Start - new Vector2(LongDrag, 0f), StartTime + ShortWait, HoldSeconds, SlopPixels));
        }

        [Test]
        public void Update_AfterHoldFingerReturnsToStart_StaysHold()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);
            tracker.Update(Start + new Vector2(LongDrag, 0f), StartTime + ShortWait, HoldSeconds, SlopPixels);

            Assert.IsTrue(tracker.Update(Start, StartTime + ShortWait * 2f, HoldSeconds, SlopPixels), "뗄 때까지 걷기다");
        }

        [Test]
        public void ShouldHold_PastThreshold_DoesNotLatchUntilMarked()
        {
            // 손가락이 UI 위에 있으면 부른 쪽이 걷기로 정하지 않는다. 판정만으로는 상태가 바뀌지 않는다.
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);

            Assert.IsTrue(tracker.ShouldHold(Start, StartTime + HoldSeconds, HoldSeconds, SlopPixels));
            Assert.IsFalse(tracker.IsHolding);

            tracker.MarkHolding();
            Assert.IsTrue(tracker.IsHolding);
        }

        [Test]
        public void MarkHolding_WhenNotTracking_DoesNothing()
        {
            var tracker = new PressHoldTracker();

            tracker.MarkHolding();

            Assert.IsFalse(tracker.IsHolding);
        }

        [Test]
        public void End_AfterHold_StopsTrackingAndHolding()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);
            tracker.Update(Start, StartTime + HoldSeconds, HoldSeconds, SlopPixels);

            tracker.End();

            Assert.IsFalse(tracker.IsTracking);
            Assert.IsFalse(tracker.IsHolding);
            Assert.IsFalse(tracker.Update(Start, StartTime + HoldSeconds * 2f, HoldSeconds, SlopPixels), "따라가지 않는 누름은 걷기가 아니다");
        }

        [Test]
        public void Begin_WhileHolding_StartsFreshTap()
        {
            var tracker = new PressHoldTracker();
            tracker.Begin(Start, StartTime, true);
            tracker.Update(Start, StartTime + HoldSeconds, HoldSeconds, SlopPixels);

            float later = StartTime + HoldSeconds * 2f;
            tracker.Begin(Start, later, true);

            Assert.IsFalse(tracker.IsHolding);
            Assert.IsFalse(tracker.Update(Start, later + ShortWait, HoldSeconds, SlopPixels));
        }
    }
}
