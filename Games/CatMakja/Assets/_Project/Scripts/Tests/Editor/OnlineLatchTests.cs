using NUnit.Framework;
using CatGames.CatMakja.Match;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 온라인의 보이는 세계는 되감기에 깜빡인다. 가장자리에서 한 번 나는 것 (기 모음 준비, 슬로모션의 소리와 줌) 이 그 깜빡임에 되풀이되지 않게 잡는 두 걸쇠.
    /// </summary>
    public sealed class OnlineLatchTests
    {
        private const int Window = 8;

        [Test]
        public void Edge_ValueFlickersWithinTheHold_TurnsOnOnce()
        {
            var latch = new EdgeLatch();
            int rises = 0;
            bool was = false;

            // 준비됐다가 되감기에 두 프레임 꺼졌다 다시 켜지기를 되풀이한다
            for (int frame = 0; frame < 60; frame++)
            {
                latch.Follow(frame % 5 < 3, frame, Window);
                if (latch.IsOn && !was) rises++;
                was = latch.IsOn;
            }

            Assert.AreEqual(1, rises);
            Assert.IsTrue(latch.IsOn);
        }

        [Test]
        public void Edge_ValueStaysOffForTheHold_TurnsOff_AndTheNextRiseCounts()
        {
            var latch = new EdgeLatch();
            latch.Follow(true, 10, Window);

            latch.Follow(false, 11, Window);
            Assert.IsTrue(latch.IsOn, "막 꺼진 것은 되감기의 깜빡임일 수 있다");
            latch.Follow(false, 11 + Window - 1, Window);
            Assert.IsTrue(latch.IsOn);
            latch.Follow(false, 11 + Window, Window);
            Assert.IsFalse(latch.IsOn, "창만큼 내내 꺼져 있었다");

            latch.Follow(true, 40, Window);
            Assert.IsTrue(latch.IsOn);
        }

        [Test]
        public void Edge_FrameStalls_DoesNotTurnOff()
        {
            var latch = new EdgeLatch();
            latch.Follow(true, 10, Window);

            // 남의 입력을 기다리느라 프레임이 서 있다: 화면 프레임이 아무리 지나도 판은 그 자리다
            for (int i = 0; i < 100; i++) latch.Follow(false, 11, Window);

            Assert.IsTrue(latch.IsOn);
        }

        [Test]
        public void Slow_ConfirmedToo_EndsWhenThePredictedEnds()
        {
            var latch = new SlowLatch();

            latch.Follow(true, 1, 0, 95, 100, Window);
            Assert.IsTrue(latch.IsOn, "예측이 걸면 바로 켜진다");
            latch.Follow(true, 1, 1, 110, 115, Window);
            Assert.IsTrue(latch.IsOn);
            latch.Follow(false, 1, 1, 140, 145, Window);

            Assert.IsFalse(latch.IsOn, "확정 세계도 걸었던 슬로모션은 예측이 끝낸 때에 끝난다");
        }

        [Test]
        public void Slow_Retracted_StaysOnUntilTheConfirmedPassesTheSpot_ThenOffOnce()
        {
            var latch = new SlowLatch();
            int rises = 0;
            int falls = 0;
            bool was = false;

            // 프레임 100 에 예측이 걸었다가 103 에 되감기가 물렸다. 확정 세계는 3 프레임 뒤를 따라오고 끝내 걸지 않는다.
            for (int frame = 100; frame < 140; frame++)
            {
                bool predicted = frame < 103;
                latch.Follow(predicted, predicted ? 1 : 0, 0, frame - 3, frame, Window);
                if (latch.IsOn && !was) rises++;
                if (!latch.IsOn && was)
                {
                    falls++;
                    Assert.Greater(frame - 3, 100 + Window, "확정 세계가 그 자리를 지나치기 전에 꺼졌다");
                }

                was = latch.IsOn;
            }

            Assert.AreEqual(1, rises);
            Assert.AreEqual(1, falls);
        }

        [Test]
        public void Slow_RetractedThenPredictedAgainAFewFramesOn_IsOneSlow()
        {
            var latch = new SlowLatch();
            int rises = 0;
            bool was = false;

            // 100 에 걸었다 물리고, 고친 입력으로는 104 에 걸린다 (같은 첫 번째 슬로모션). 확정 세계는 108 에 그것을 건다.
            for (int frame = 100; frame < 150; frame++)
            {
                bool predicted = frame < 102 || (frame >= 104 && frame < 140);
                int confirmedFrame = frame - 4;
                latch.Follow(predicted, predicted ? 1 : 0, confirmedFrame >= 104 ? 1 : 0, confirmedFrame, frame, Window);
                if (latch.IsOn && !was) rises++;
                was = latch.IsOn;
            }

            Assert.AreEqual(1, rises, "옮겨 간 슬로모션이 소리를 두 번 냈다");
            Assert.IsFalse(latch.IsOn);
        }

        [Test]
        public void Slow_SecondOfTheTurn_IsItsOwn()
        {
            var latch = new SlowLatch();
            latch.Follow(true, 1, 0, 95, 100, Window);
            latch.Follow(false, 1, 1, 140, 145, Window);
            Assert.IsFalse(latch.IsOn);

            latch.Follow(true, 2, 1, 295, 300, Window);
            Assert.IsTrue(latch.IsOn);
            latch.Follow(false, 2, 1, 300, 305, Window);
            Assert.IsTrue(latch.IsOn, "두 번째가 확정되지 않았는데 첫 번째의 확정을 보고 꺼졌다");
            latch.Follow(false, 2, 2, 340, 345, Window);
            Assert.IsFalse(latch.IsOn);
        }
    }
}
