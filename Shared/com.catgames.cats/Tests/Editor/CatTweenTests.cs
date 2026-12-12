using UnityEngine;
using NUnit.Framework;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>CatTween 의 계산을 에셋 없이 확인한다. 트윈은 발바닥을 중심으로 그림만 움직이고, 세기 0 은 쉬는 자세다.</summary>
    public sealed class CatTweenTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Evaluate_NoTween_IsRest()
        {
            var motion = new CatStateMotion(CatAnimState.Idle, CatPose.Stand);

            AssertRest(CatTween.Evaluate(motion, 1.234f, 1f));
        }

        [Test]
        public void Evaluate_ZeroEnvelope_IsRestEvenWithEveryTween()
        {
            var motion = new CatStateMotion(
                CatAnimState.Hurt, CatPose.Sad, hopHeight: 0.2f, hopsPerSecond: 3f, squash: 0.1f, lift: 0.3f, stretch: 0.1f,
                breath: 0.05f, breathsPerSecond: 1f, swayDegrees: 5f, swaysPerSecond: 1f, shake: 0.1f, shakesPerSecond: 10f);

            AssertRest(CatTween.Evaluate(motion, 0.37f, 0f));
        }

        [Test]
        public void Evaluate_Hop_NeverGoesBelowFeetAndPeaksAtHalfHop()
        {
            var motion = new CatStateMotion(CatAnimState.Walk, CatPose.Walk, hopHeight: 0.1f, hopsPerSecond: 4f, squash: 0.06f);

            for (int i = 0; i <= 100; i++)
            {
                float time = i * 0.01f;
                Assert.GreaterOrEqual(CatTween.Evaluate(motion, time, 1f).Offset.y, 0f, "발바닥 아래로 내려갔다: " + time);
            }

            // 한 번 튀는 데 1/4 초다. 그 가운데가 가장 높고, 처음과 끝은 발이 닿는다.
            Assert.AreEqual(0.1f, CatTween.Evaluate(motion, 0.125f, 1f).Offset.y, Tolerance);
            Assert.AreEqual(0f, CatTween.Evaluate(motion, 0.25f, 1f).Offset.y, Tolerance);
        }

        [Test]
        public void Evaluate_HopContact_SquashesAndWidens()
        {
            var motion = new CatStateMotion(CatAnimState.Walk, CatPose.Walk, hopHeight: 0.1f, hopsPerSecond: 4f, squash: 0.06f);

            CatTweenFrame contact = CatTween.Evaluate(motion, 0f, 1f);
            CatTweenFrame peak = CatTween.Evaluate(motion, 0.125f, 1f);

            Assert.AreEqual(1f - 0.06f, contact.Scale.y, Tolerance, "닿는 순간에 squash 만큼 눌린다");
            Assert.Greater(contact.Scale.x, 1f, "눌리면 옆으로 퍼진다");
            Assert.AreEqual(1f, peak.Scale.y, Tolerance, "공중에서는 눌리지 않는다");
        }

        [Test]
        public void Evaluate_LiftAndStretch_AreHeldConstant()
        {
            var motion = new CatStateMotion(CatAnimState.Jump, CatPose.Happy, lift: 0.3f, stretch: 0.08f);

            for (int i = 0; i < 10; i++)
            {
                CatTweenFrame frame = CatTween.Evaluate(motion, i * 0.13f, 1f);
                Assert.AreEqual(0.3f, frame.Offset.y, Tolerance);
                Assert.AreEqual(1.08f, frame.Scale.y, Tolerance);
                Assert.Less(frame.Scale.x, 1f, "세로로 늘이면 가로가 준다");
            }
        }

        [Test]
        public void Evaluate_SwayAndShake_OscillateAroundRest()
        {
            var motion = new CatStateMotion(
                CatAnimState.Hurt, CatPose.Sad, swayDegrees: 4f, swaysPerSecond: 1f, shake: 0.05f, shakesPerSecond: 1f);

            Assert.AreEqual(4f, CatTween.Evaluate(motion, 0.25f, 1f).Angle, Tolerance);
            Assert.AreEqual(-4f, CatTween.Evaluate(motion, 0.75f, 1f).Angle, Tolerance);
            Assert.AreEqual(0.05f, CatTween.Evaluate(motion, 0.25f, 1f).Offset.x, Tolerance);
            Assert.AreEqual(0f, CatTween.Evaluate(motion, 0.5f, 1f).Offset.x, Tolerance);
        }

        [Test]
        public void Evaluate_HalfEnvelope_HalvesOffsets()
        {
            var motion = new CatStateMotion(CatAnimState.Jump, CatPose.Happy, lift: 0.3f);

            Assert.AreEqual(0.15f, CatTween.Evaluate(motion, 0f, 0.5f).Offset.y, Tolerance);
        }

        private static void AssertRest(CatTweenFrame frame)
        {
            Assert.AreEqual(0f, frame.Offset.x, Tolerance, "자리 x");
            Assert.AreEqual(0f, frame.Offset.y, Tolerance, "자리 y");
            Assert.AreEqual(1f, frame.Scale.x, Tolerance, "크기 x");
            Assert.AreEqual(1f, frame.Scale.y, Tolerance, "크기 y");
            Assert.AreEqual(0f, frame.Angle, Tolerance, "회전");
        }
    }
}
