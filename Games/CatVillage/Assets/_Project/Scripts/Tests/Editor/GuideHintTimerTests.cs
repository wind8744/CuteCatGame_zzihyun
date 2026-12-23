using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>늦은 힌트의 시계 (M10f S4). 시간은 전부 넣어 준 가짜 시간이다.</summary>
    public sealed class GuideHintTimerTests
    {
        private const float IdleSeconds = 20f;
        private const float RefusalSeconds = 6f;
        private const float LongFrame = 0.5f;
        private const float Step = 0.25f;

        private GuideHintTimer _timer;

        [SetUp]
        public void CreateTimer()
        {
            _timer = new GuideHintTimer(IdleSeconds, 3, RefusalSeconds, LongFrame);
        }

        [Test]
        public void Idle_GivesAfterTwentySeconds_ThenTwiceAsLate()
        {
            Assert.AreEqual(IdleSeconds, SecondsToHint());
            Assert.AreEqual(IdleSeconds * 2f, SecondsToHint());
            Assert.AreEqual(IdleSeconds * 4f, SecondsToHint());
        }

        [Test]
        public void Progress_ForgetsTheWaitButKeepsTheInterval()
        {
            Assert.IsFalse(Pass(IdleSeconds - Step));
            _timer.Progress();
            Assert.AreEqual(0f, _timer.IdleSeconds);
            Assert.AreEqual(IdleSeconds, SecondsToHint());
            _timer.Progress();
            Assert.AreEqual(IdleSeconds * 2f, SecondsToHint(), "일 하나마다 다시 재촉한다");
        }

        [Test]
        public void Restart_NewGoal_StartsOver()
        {
            SecondsToHint();
            SecondsToHint();
            _timer.Restart();
            Assert.AreEqual(IdleSeconds, SecondsToHint());
        }

        [Test]
        public void ThreeRefusalsWithinSixSeconds_GiveAtOnce()
        {
            Pass(1f);
            _timer.Refuse();
            _timer.Refuse();
            Assert.IsFalse(_timer.Advance(Step), "두 번으로는 이르다");
            _timer.Refuse();
            Assert.IsTrue(_timer.Advance(Step));
        }

        [Test]
        public void RefusalsSpreadOut_DoNotCount()
        {
            for (int i = 0; i < 5; i++)
            {
                _timer.Refuse();
                Assert.IsFalse(Pass(3.5f), "띄엄띄엄 누른 것이다: " + i);
            }
        }

        [Test]
        public void RefusalsRightAfterAHint_AreQuiet()
        {
            RefuseThreeTimes();
            Assert.IsTrue(_timer.Advance(Step));
            RefuseThreeTimes();
            Assert.IsFalse(_timer.Advance(Step), "같은 말을 누를 때마다 되풀이한다");
            Pass(IdleSeconds);
            RefuseThreeTimes();
            Assert.IsTrue(_timer.Advance(Step));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(0.51f)]
        [TestCase(600f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void LongOrBrokenFrame_IsThrownAway(float seconds)
        {
            Pass(1f);
            Assert.IsFalse(_timer.Advance(seconds));
            Assert.AreEqual(1f, _timer.IdleSeconds);
        }

        [Test]
        public void Constructor_NoRefusals_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GuideHintTimer(IdleSeconds, 0, RefusalSeconds, LongFrame));
        }

        [Test]
        public void Frame_DoesNotAllocate()
        {
            TestDelegate frame = () =>
            {
                _timer.Refuse();
                _timer.Advance(Step);
                _timer.Progress();
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private void RefuseThreeTimes()
        {
            for (int i = 0; i < 3; i++)
            {
                _timer.Refuse();
            }
        }

        private bool Pass(float seconds)
        {
            bool isGiven = false;
            for (float passed = 0f; passed < seconds; passed += Step)
            {
                isGiven |= _timer.Advance(Step);
            }

            return isGiven;
        }

        private float SecondsToHint()
        {
            for (float passed = Step; passed < 1000f; passed += Step)
            {
                if (_timer.Advance(Step))
                {
                    return passed;
                }
            }

            Assert.Fail("힌트가 나오지 않는다");
            return 0f;
        }
    }
}
