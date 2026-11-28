using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 낚시의 상태 기계(Idle → Waiting → Biting → Idle)를 Unity 없이 확인한다. 흐른 초는 테스트가 직접 넣는다.
    /// </summary>
    public sealed class FishingLineTests
    {
        private const float WaitSeconds = 3f;
        private const float BiteSeconds = 1f;

        // 기다림이 끝나기 조금 전까지 흘리는 초.
        private const float AlmostWaitSeconds = 2.9f;

        // 기다림과 입질을 합친 것보다 훨씬 긴 한 걸음.
        private const float HugeStepSeconds = 1000f;

        // 할당을 잴 때의 긴 기다림과 작은 한 걸음 (재는 동안 단계가 바뀌지 않는다).
        private const float LongWaitSeconds = 100000f;
        private const float SmallStepSeconds = 0.01f;

        [Test]
        public void New_Line_IsIdleWithNoSecondsLeft()
        {
            var line = new FishingLine();

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [Test]
        public void Cast_FromIdle_StartsWaitingWithWaitSeconds()
        {
            var line = new FishingLine();

            Assert.IsTrue(line.Cast(WaitSeconds, BiteSeconds));

            Assert.AreEqual(FishingPhase.Waiting, line.Phase);
            Assert.AreEqual(WaitSeconds, line.SecondsLeft);
        }

        [Test]
        public void Cast_WhileWaiting_ReturnsFalseAndKeepsLine()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsFalse(line.Cast(9f, 9f));

            Assert.AreEqual(FishingPhase.Waiting, line.Phase);
            Assert.AreEqual(WaitSeconds, line.SecondsLeft, "둘째 던지기가 남은 초를 바꿨다");

            // 입질의 길이도 처음 것 그대로다.
            line.Tick(WaitSeconds);
            Assert.AreEqual(BiteSeconds, line.SecondsLeft, "둘째 던지기가 입질의 길이를 바꿨다");
        }

        [TestCase(0f, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(float.NaN, 1f)]
        public void Cast_NonPositiveOrNaNSeconds_Throws(float waitSeconds, float biteSeconds)
        {
            var line = new FishingLine();

            Assert.Throws<ArgumentOutOfRangeException>(() => line.Cast(waitSeconds, biteSeconds));

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [Test]
        public void Tick_BeforeWaitEnds_StaysWaiting()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsFalse(line.Tick(AlmostWaitSeconds));

            Assert.AreEqual(FishingPhase.Waiting, line.Phase);
            Assert.Greater(line.SecondsLeft, 0f);
            Assert.Less(line.SecondsLeft, WaitSeconds);
        }

        [Test]
        public void Tick_WaitEnds_StartsBiteWithFullBiteSeconds()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsTrue(line.Tick(WaitSeconds));

            Assert.AreEqual(FishingPhase.Biting, line.Phase);
            Assert.AreEqual(BiteSeconds, line.SecondsLeft);
        }

        [Test]
        public void Tick_HugeStepWhileWaiting_DoesNotSkipBite()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsTrue(line.Tick(HugeStepSeconds));

            // 넘친 초는 버린다. 느린 프레임 하나가 입질을 통째로 건너뛰면 잡을 틈이 없다.
            Assert.AreEqual(FishingPhase.Biting, line.Phase);
            Assert.AreEqual(BiteSeconds, line.SecondsLeft);
        }

        [Test]
        public void Tick_BiteEnds_ReturnsToIdle()
        {
            FishingLine line = CreateBitingLine();

            Assert.IsTrue(line.Tick(BiteSeconds));

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [Test]
        public void Tick_Idle_ReturnsFalse()
        {
            var line = new FishingLine();

            Assert.IsFalse(line.Tick(WaitSeconds));

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void Tick_ZeroNegativeOrNaN_IsIgnored(float seconds)
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsFalse(line.Tick(seconds));

            Assert.AreEqual(FishingPhase.Waiting, line.Phase);
            Assert.AreEqual(WaitSeconds, line.SecondsLeft);
        }

        [Test]
        public void Pull_Idle_ReturnsFalse()
        {
            var line = new FishingLine();

            Assert.IsFalse(line.Pull());

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
        }

        [Test]
        public void Pull_WhileWaiting_ReturnsFalseAndGoesIdle()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);

            Assert.IsFalse(line.Pull());

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [Test]
        public void Pull_WhileBiting_ReturnsTrueAndGoesIdle()
        {
            FishingLine line = CreateBitingLine();

            Assert.IsTrue(line.Pull());

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);
        }

        [Test]
        public void Clear_WhileBiting_IsIdle()
        {
            FishingLine line = CreateBitingLine();

            line.Clear();

            Assert.AreEqual(FishingPhase.Idle, line.Phase);
            Assert.AreEqual(0f, line.SecondsLeft);

            // 이미 거둔 줄을 다시 거둬도 된다.
            Assert.DoesNotThrow(() => line.Clear());
            Assert.AreEqual(FishingPhase.Idle, line.Phase);

            // 거둔 뒤에는 다시 던질 수 있다.
            Assert.IsTrue(line.Cast(WaitSeconds, BiteSeconds));
        }

        [Test]
        public void Tick_WhileWaiting_DoesNotAllocate()
        {
            var line = new FishingLine();
            line.Cast(LongWaitSeconds, BiteSeconds);

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool changed = true;
            TestDelegate measured = () => { changed = line.Tick(SmallStepSeconds); };
            measured();
            Assert.IsFalse(changed, "준비: 기다리는 중이어야 한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(FishingPhase.Waiting, line.Phase);
        }

        private static FishingLine CreateBitingLine()
        {
            var line = new FishingLine();
            line.Cast(WaitSeconds, BiteSeconds);
            line.Tick(WaitSeconds);
            Assert.AreEqual(FishingPhase.Biting, line.Phase, "준비: 입질 중이어야 한다");
            return line;
        }
    }
}
