using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// "멈추면 대상" 의 기다림 (M11b S15): 멈춰 서서 다른 제안이 없는 시간만 세고, 걷기·다른 제안이 처음으로 돌리고, 누르는 동안은 흐르지 않고,
    /// 일을 한 뒤의 빈 누름만 처음으로 돌린다.
    /// </summary>
    public sealed class CompanionWaitTests
    {
        private const float Wait = 0.5f;

        // 2 의 거듭제곱이라 더해도 오차가 없다: 네 번이면 꼭 0.5 초다.
        private const float Step = 0.125f;
        private const int StepsToReady = 4;

        [Test]
        public void Advance_StandingWithNothing_ReadyExactlyAfterWait()
        {
            var wait = new CompanionWait();
            Assert.IsFalse(wait.IsReady, "처음부터 다 기다렸다");
            Idle(wait, StepsToReady - 1);
            Assert.IsFalse(wait.IsReady, "다 차기 전에 올라왔다");
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady, "다 찼는데 올라오지 않았다");
            Idle(wait, StepsToReady);
            Assert.IsTrue(wait.IsReady, "가만히 서 있는데 내려갔다");
        }

        [Test]
        public void Advance_Walking_DropsAtOnceAndStartsOver()
        {
            var wait = Ready();
            wait.Advance(false, false, false, Step, Wait);
            Assert.IsFalse(wait.IsReady, "걷는데 그대로다");
            Idle(wait, StepsToReady - 1);
            Assert.IsFalse(wait.IsReady, "걸은 뒤 처음부터 세지 않았다");
            wait.Advance(false, false, false, Step, Wait);
            Idle(wait, StepsToReady - 1);
            Assert.IsFalse(wait.IsReady, "짧게 끊어 걷는 동안 쉰 시간이 쌓였다");
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady);
        }

        [Test]
        public void Advance_OtherOffer_DropsAtOnceAndStartsOver()
        {
            var wait = Ready();
            wait.Advance(true, true, false, Step, Wait);
            Assert.IsFalse(wait.IsReady, "다른 제안이 생겼는데 그대로다");
            Idle(wait, StepsToReady - 1);
            Assert.IsFalse(wait.IsReady, "다른 제안이 사라진 뒤 처음부터 세지 않았다");
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady);
        }

        [Test]
        public void Advance_Held_DoesNotPassTimeButKeepsWhatIsReady()
        {
            var wait = new CompanionWait();
            Idle(wait, StepsToReady - 1);
            for (int i = 0; i < StepsToReady; i++)
            {
                wait.Advance(true, false, true, Step, Wait);
            }

            Assert.IsFalse(wait.IsReady, "누르고 있는 동안 올라왔다");
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady, "뗀 뒤 남은 만큼만 더 기다린다");
            wait.Advance(true, false, true, Step, Wait);
            Assert.IsTrue(wait.IsReady, "올라온 것을 누르는 동안 내려갔다");
        }

        [Test]
        public void NotePress_EmptyAfterWork_StartsOver_WithoutWork_DoesNot()
        {
            // 일을 한 뒤의 연달아 누르기: 누를 때마다 처음부터다.
            var wait = new CompanionWait();
            wait.NotePress(true);
            Idle(wait, StepsToReady - 1);
            wait.NotePress(false);
            Idle(wait, StepsToReady - 1);
            Assert.IsFalse(wait.IsReady, "일을 한 뒤의 빈 누름이 기다림을 돌리지 않았다");
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady);

            // 다 기다린 뒤의 누름(동반의 일)은 내리지 않는다.
            wait.NotePress(false);
            Assert.IsTrue(wait.IsReady, "동반을 누르자 내려갔다");

            // 다른 일을 하면 내려간다.
            wait.NotePress(true);
            Assert.IsFalse(wait.IsReady, "다른 일을 했는데 그대로다");

            // 걸으면 "일을 한 자리" 가 풀린다: 막 멈춘 자리의 서두르는 빈 누름은 기다림을 돌리지 않는다.
            wait.Advance(false, false, false, Step, Wait);
            Idle(wait, StepsToReady - 1);
            wait.NotePress(false);
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady, "일 없이 멈춘 자리의 빈 누름이 기다림을 돌렸다");
        }

        [Test]
        public void Restart_ForgetsTimeAndWork()
        {
            var wait = Ready();
            wait.NotePress(true);
            wait.Restart();
            Idle(wait, StepsToReady - 1);
            wait.NotePress(false);
            Assert.IsFalse(wait.IsReady);
            Idle(wait, 1);
            Assert.IsTrue(wait.IsReady, "잠금이 풀린 뒤에도 일을 한 자리로 남았다");
        }

        [Test]
        public void EveryFrame_DoesNotAllocate()
        {
            var wait = new CompanionWait();
            TestDelegate frame = () =>
            {
                wait.NotePress(false);
                wait.Advance(true, false, false, Step, Wait);
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private static CompanionWait Ready()
        {
            var wait = new CompanionWait();
            Idle(wait, StepsToReady);
            Assert.IsTrue(wait.IsReady, "전제: 다 기다렸다");
            return wait;
        }

        private static void Idle(CompanionWait wait, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                wait.Advance(true, false, false, Step, Wait);
            }
        }
    }
}
