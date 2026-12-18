using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.Cats.Tests
{
    /// <summary>
    /// CatAnimator 를 실제 오브젝트로 돌려 본다: 상태의 자세 그림, 트윈이 자식에만 걸림, 한 번만 그리기와 끊기, 털(자세 모음) 바꾸기, 할당 없음.
    /// 그림은 색이 다른 1 픽셀 스프라이트이고 표는 빌더 없이 코드로 넣는다. 만든 것은 TearDown 이 모두 없앤다.
    /// </summary>
    public sealed class CatAnimatorTests
    {
        private const float Tolerance = 0.0001f;
        private const float Frame = 1f / 60f;
        private const float HappySeconds = 1f;

        private readonly List<Object> _owned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object owned in _owned)
            {
                if (owned != null)
                {
                    Object.Destroy(owned);
                }
            }

            _owned.Clear();
        }

        [UnityTest]
        public IEnumerator Awake_DefaultState_IsIdleWithStandSprite()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            Assert.AreEqual(CatAnimState.Idle, animator.State);
            Assert.AreSame(poses.GetSprite(CatPose.Stand), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator SetState_EveryState_ShowsTableSprite()
        {
            CatPoseSet poses = CreatePoses("A");
            CatMotion motion = CreateMotion();
            CatAnimator animator = CreateCat(poses, motion);
            yield return null;

            for (int i = 0; i < CatMotion.StateCount; i++)
            {
                var state = (CatAnimState)i;
                animator.SetState(state);
                animator.Tick(Frame);
                Assert.AreEqual(state, animator.State);
                Assert.AreSame(poses.GetSprite(motion.Get(state).Pose), animator.Renderer.sprite, state.ToString());
            }
        }

        [UnityTest]
        public IEnumerator Tick_Walk_MovesOnlyTheChildAndKeepsItAboveFeet()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            Vector3 root = new Vector3(3f, 4f, 0f);
            animator.transform.position = root;
            yield return null;

            animator.SetState(CatAnimState.Walk);
            bool moved = false;
            for (int i = 0; i < 60; i++)
            {
                animator.Tick(Frame);
                Vector3 body = animator.Renderer.transform.localPosition;
                Assert.GreaterOrEqual(body.y, -Tolerance, "그림이 발바닥 아래로 내려갔다");
                moved |= body.y > Tolerance;
                Assert.AreEqual(root, animator.transform.position, "뿌리(발바닥)가 움직였다");
            }

            Assert.IsTrue(moved, "걷는 동안 그림이 튀지 않았다");
        }

        [UnityTest]
        public IEnumerator PlayOnce_Happy_ReturnsToBaseStateAfterLength()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.PlayOnce(CatAnimState.Happy);
            Assert.AreEqual(CatAnimState.Happy, animator.State);
            Assert.IsTrue(animator.IsPlayingOnce);
            Assert.AreSame(poses.GetSprite(CatPose.Happy), animator.Renderer.sprite);

            // 한 번만 그리는 동안에는 바탕 상태를 바꿔도 그대로다.
            animator.SetState(CatAnimState.Idle);
            animator.Tick(HappySeconds * 0.5f);
            Assert.AreEqual(CatAnimState.Happy, animator.State);

            animator.Tick(HappySeconds);
            Assert.IsFalse(animator.IsPlayingOnce);
            Assert.AreEqual(CatAnimState.Idle, animator.State, "끝나면 마지막에 정한 바탕 상태로 돌아간다");
            Assert.AreSame(poses.GetSprite(CatPose.Stand), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator StopOnce_WhilePlayingOnce_EntersTheLatestBaseStateFromItsStart()
        {
            CatPoseSet poses = CreatePoses("A");
            CatMotion motion = CreateMotion();
            CatAnimator animator = CreateCat(poses, motion);
            yield return null;

            // 아픔은 잦아드는 상태다 (끊은 뒤의 트윈이 제 세기인지도 본다).
            animator.PlayOnce(CatAnimState.Hurt);
            animator.Tick(0.3f);
            animator.SetState(CatAnimState.Walk);
            Assert.AreEqual(CatAnimState.Hurt, animator.State, "전제: 바탕만 바꿔서는 끊기지 않는다");

            Assert.IsTrue(animator.StopOnce(), "끊었다");
            Assert.IsFalse(animator.IsPlayingOnce);
            Assert.AreEqual(CatAnimState.Walk, animator.State, "마지막에 정한 바탕 상태다");
            Assert.AreEqual(CatAnimState.Walk, animator.BaseState);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite, "그 호출 안에서 그림이 바뀐다");
            AssertFrame(CatTween.Evaluate(motion.Get(CatAnimState.Walk), 0f, 1f), animator, "바탕 상태의 처음");

            animator.Tick(Frame);
            AssertFrame(CatTween.Evaluate(motion.Get(CatAnimState.Walk), Frame, 1f), animator, "처음부터, 제 세기로 이어진다");

            // 끊긴 것은 되살아나지 않는다.
            animator.Tick(HappySeconds * 2f);
            Assert.AreEqual(CatAnimState.Walk, animator.State);
            Assert.IsFalse(animator.StopOnce(), "두 번째는 끊을 것이 없다");
        }

        [UnityTest]
        public IEnumerator StopOnce_NotPlayingOnce_ReturnsFalseAndDoesNotRestartTheLoop()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.Tick(0.1f);
            Vector3 lifted = animator.Renderer.transform.localPosition;
            Vector3 squashed = animator.Renderer.transform.localScale;
            Assert.Greater(lifted.y, 0f, "준비: 걷는 중에 떠 있어야 한다");

            Assert.IsFalse(animator.StopOnce());
            Assert.AreEqual(CatAnimState.Walk, animator.State);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite);
            Assert.AreEqual(lifted, animator.Renderer.transform.localPosition, "되풀이하는 트윈이 처음으로 돌아갔다");
            Assert.AreEqual(squashed, animator.Renderer.transform.localScale);

            // 스스로 끝난 뒤에도 끊을 것이 없다.
            animator.PlayOnce(CatAnimState.Happy);
            animator.Tick(HappySeconds * 2f);
            Assert.IsFalse(animator.IsPlayingOnce, "준비: 기쁨이 끝났다");
            animator.Tick(0.1f);
            lifted = animator.Renderer.transform.localPosition;
            Assert.IsFalse(animator.StopOnce());
            Assert.AreEqual(lifted, animator.Renderer.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator StopOnce_BeforeAwake_ReturnsFalseAndAwakeStartsAtTheBaseState()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses, active: false);

            animator.SetState(CatAnimState.Sleep);
            Assert.IsFalse(animator.StopOnce(), "켜지기 전에는 끊을 것이 없다 (던지지 않는다)");
            Assert.IsTrue(animator.Renderer.sprite == null, "켜지기 전에는 그리지 않는다");

            animator.gameObject.SetActive(true);
            yield return null;
            Assert.AreEqual(CatAnimState.Sleep, animator.State);
            Assert.AreSame(poses.GetSprite(CatPose.Sleep), animator.Renderer.sprite);
            Assert.IsFalse(animator.StopOnce());
        }

        [UnityTest]
        public IEnumerator StopOnce_WhileNudging_KeepsTheNudgeOverTheBaseState()
        {
            CatPoseSet poses = CreatePoses("A");
            CatMotion motion = CreateMotion();
            CatAnimator animator = CreateCat(poses, motion);
            yield return null;

            const float Lift = 0.1f;
            const float Degrees = 10f;
            const float Seconds = 0.4f;
            animator.PlayOnce(CatAnimState.Happy);
            animator.Nudge(Lift, Degrees, Seconds);
            animator.Tick(Seconds * 0.25f);

            Assert.IsTrue(animator.StopOnce());
            Assert.IsTrue(animator.IsNudging, "짧은 트윈은 끊기지 않는다");
            Assert.AreEqual(CatAnimState.Idle, animator.State);
            Assert.AreSame(poses.GetSprite(CatPose.Stand), animator.Renderer.sprite);

            // 짧은 트윈의 한가운데: 바탕 상태(가만히, 끊은 뒤 0.1 초)의 트윈 위에 가장 높이 뜨고 가장 크게 기운다.
            animator.Tick(Seconds * 0.25f);
            CatTweenFrame idle = CatTween.Evaluate(motion.Get(CatAnimState.Idle), Seconds * 0.25f, 1f);
            AssertFrame(new CatTweenFrame(idle.Offset + new Vector2(0f, Lift), idle.Scale, idle.Angle + Degrees), animator, "가만히 + 짧은 트윈");

            animator.Tick(Seconds);
            Assert.IsFalse(animator.IsNudging, "제 시간에 끝난다");
            Assert.AreEqual(CatAnimState.Idle, animator.State);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, animator.Renderer.transform.localEulerAngles.z), Tolerance, "기울기는 돌아왔다");
        }

        [UnityTest]
        public IEnumerator StopOnce_WithRunBackOrActionPose_ShowsThemAgainAndKeepsTheFacing()
        {
            CatPoseSet poses = CreatePoses("A");
            CatRunBackSet back = CreateRunBack();
            CatActionSet actions = CreateActions(CatFacing.Right);
            CatAnimator animator = CreateCat(poses);
            yield return null;

            // 뒷모습으로 달리다 기뻐하면 얼굴이 보이고, 끊으면 그 걸음의 뒷모습으로 돌아온다.
            animator.SetRunBack(back);
            animator.SetFacingLeft(true);
            animator.SetState(CatAnimState.Run);
            animator.SetRunBackStep(CatRunBackStep.Right);
            animator.PlayOnce(CatAnimState.Happy);
            Assert.AreSame(poses.GetSprite(CatPose.Happy), animator.Renderer.sprite, "준비: 기뻐할 때는 표준 그림이다");
            Assert.IsTrue(animator.StopOnce());
            Assert.IsTrue(animator.IsShowingRunBack);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Right), animator.Renderer.sprite);
            Assert.IsFalse(animator.Renderer.flipX, "뒷모습은 뒤집지 않는다");

            // 몸싸움 자세는 켠 동안 어느 상태에서나 그 그림이다: 끊어도 그대로다.
            animator.SetActions(actions);
            animator.SetActionPose(CatActionPose.ShoveSide);
            animator.PlayOnce(CatAnimState.Happy);
            Assert.IsTrue(animator.StopOnce());
            Assert.AreEqual(CatActionPose.ShoveSide, animator.ActionPose);
            Assert.AreSame(actions.GetSprite(CatActionPose.ShoveSide), animator.Renderer.sprite);
            Assert.IsTrue(animator.Renderer.flipX, "보던 쪽(왼쪽)을 그대로 본다");
            Assert.IsTrue(animator.IsFacingLeft);
        }

        [UnityTest]
        public IEnumerator StopOnce_PlayingOrNot_DoesNotAllocate()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.SetState(CatAnimState.Walk);
            bool stopped = false;
            bool stoppedAgain = true;
            TestDelegate stopTwice = () =>
            {
                animator.PlayOnce(CatAnimState.Happy);
                animator.Tick(Frame);
                stopped = animator.StopOnce();
                stoppedAgain = animator.StopOnce();
                animator.Tick(Frame);
            };

            // 첫 호출에만 생기는 할당이 섞이지 않게 한 번 미리 부른다.
            stopTwice();
            Assert.That(stopTwice, Is.Not.AllocatingGCMemory());
            Assert.IsTrue(stopped);
            Assert.IsFalse(stoppedAgain);
        }

        [UnityTest]
        public IEnumerator Nudge_WhileWalking_LiftsAndTiltsThenReturnsWithoutChangingPose()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.Tick(Frame);
            Sprite walking = animator.Renderer.sprite;
            const float Lift = 0.1f;
            const float Degrees = 10f;
            const float Seconds = 0.2f;
            animator.Nudge(Lift, Degrees, Seconds);

            // 반을 지나면 가장 높이 뜨고 가장 크게 기운다 (걷기 트윈 위에 더해진다).
            float highest = 0f;
            float tilted = 0f;
            for (float t = 0f; t < Seconds; t += Frame)
            {
                animator.Tick(Frame);
                Assert.AreEqual(CatAnimState.Walk, animator.State, "상태는 그대로다");
                Assert.AreSame(walking, animator.Renderer.sprite, "자세 그림은 그대로다");
                highest = Mathf.Max(highest, animator.Renderer.transform.localPosition.y);
                tilted = Mathf.Max(tilted, Mathf.DeltaAngle(0f, animator.Renderer.transform.localEulerAngles.z));
            }

            Assert.Greater(highest, Lift * 0.9f, "떴다");
            Assert.Greater(tilted, Degrees * 0.9f, "기울었다");
            animator.Tick(Frame);
            Assert.IsFalse(animator.IsNudging, "끝났다");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, animator.Renderer.transform.localEulerAngles.z), Tolerance, "기울기는 돌아왔다");
        }

        [UnityTest]
        public IEnumerator Nudge_ZeroSeconds_ThrowsAndTickDoesNotAllocate()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            Assert.Throws<System.ArgumentOutOfRangeException>(() => animator.Nudge(0.1f, 0f, 0f));
            animator.Nudge(0.1f, 5f, 1f);
            animator.Tick(Frame);
            Assert.That(() =>
            {
                animator.Nudge(0.1f, 5f, 1f);
                animator.Tick(Frame);
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator PlayOnce_LoopOnlyState_Throws()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            Assert.Throws<System.ArgumentException>(() => animator.PlayOnce(CatAnimState.Walk));
        }

        [UnityTest]
        public IEnumerator SetPoses_WhileWalking_SwapsSpriteImmediately()
        {
            CatPoseSet first = CreatePoses("A");
            CatPoseSet second = CreatePoses("B");
            CatAnimator animator = CreateCat(first);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.SetPoses(second);

            Assert.AreSame(second, animator.Poses);
            Assert.AreSame(second.GetSprite(CatPose.Walk), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator SetPoses_BeforeAwake_IsUsedWhenEnabled()
        {
            CatPoseSet second = CreatePoses("B");
            CatAnimator animator = CreateCat(CreatePoses("A"), CreateMotion(), false);
            animator.SetPoses(second);
            animator.SetState(CatAnimState.Sleep);
            animator.gameObject.SetActive(true);
            yield return null;

            Assert.AreEqual(CatAnimState.Sleep, animator.State);
            Assert.AreSame(second.GetSprite(CatPose.Sleep), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator SetFacingLeft_SpriteFacingRight_FlipsOnlyWhenFacingLeft()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            Assert.IsFalse(animator.IsFacingLeft, "처음에는 오른쪽을 본다");
            Assert.IsFalse(animator.Renderer.flipX, "오른쪽을 보는 그림은 그대로 그린다");

            animator.SetFacingLeft(true);
            Assert.IsTrue(animator.IsFacingLeft);
            Assert.IsTrue(animator.Renderer.flipX);
        }

        [UnityTest]
        public IEnumerator SetFacingLeft_SpriteFacingLeft_FlipsWhenFacingRight()
        {
            CatPoseSet poses = CreatePoses("A");
            poses.SetFacing(CatPose.Stand, CatFacing.Left);
            CatAnimator animator = CreateCat(poses);
            yield return null;

            Assert.IsTrue(animator.Renderer.flipX, "왼쪽을 보는 선 자세 그림은 오른쪽을 볼 때 뒤집는다");
            animator.SetFacingLeft(true);
            Assert.IsFalse(animator.Renderer.flipX, "왼쪽을 볼 때는 그대로 그린다");
        }

        [UnityTest]
        public IEnumerator SetState_PoseWithOtherFacing_KeepsLookingTheSameSide()
        {
            // 선 자세는 왼쪽, 걷기는 오른쪽을 보는 그림. 고양이가 보는 쪽은 자세가 바뀌어도 그대로여야 한다.
            CatPoseSet poses = CreatePoses("A");
            poses.SetFacing(CatPose.Stand, CatFacing.Left);
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetFacingLeft(false);
            animator.SetState(CatAnimState.Walk);
            Assert.IsFalse(animator.Renderer.flipX, "오른쪽으로 걸을 때 오른쪽을 보는 그림은 그대로다");
            animator.SetState(CatAnimState.Idle);
            Assert.IsTrue(animator.Renderer.flipX, "오른쪽을 보고 서면 왼쪽을 보는 선 그림을 뒤집는다");

            animator.SetFacingLeft(true);
            Assert.IsFalse(animator.Renderer.flipX);
            animator.PlayOnce(CatAnimState.Happy);
            Assert.IsTrue(animator.Renderer.flipX, "오른쪽을 보는 기쁨 그림을 왼쪽으로 뒤집는다");
            animator.Tick(HappySeconds * 2f);
            Assert.AreEqual(CatAnimState.Idle, animator.State);
            Assert.IsFalse(animator.Renderer.flipX, "돌아온 선 자세도 왼쪽을 본다");
        }

        [UnityTest]
        public IEnumerator SetPoses_OtherFacing_ReappliesFlip()
        {
            CatPoseSet second = CreatePoses("B");
            second.SetFacing(CatPose.Stand, CatFacing.Left);
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            Assert.IsFalse(animator.Renderer.flipX);
            animator.SetPoses(second);
            Assert.IsTrue(animator.Renderer.flipX, "새 모음의 선 그림이 왼쪽을 보면 오른쪽을 볼 때 뒤집는다");
            Assert.IsFalse(animator.IsFacingLeft, "털을 바꿔도 보는 쪽은 그대로다");
        }

        [UnityTest]
        public IEnumerator SetFacingLeft_BeforeAwake_IsUsedWhenEnabled()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"), CreateMotion(), false);
            animator.SetFacingLeft(true);
            animator.gameObject.SetActive(true);
            yield return null;

            Assert.IsTrue(animator.IsFacingLeft);
            Assert.IsTrue(animator.Renderer.flipX);
        }

        [UnityTest]
        public IEnumerator SetFacingLeft_DoesNotAllocate()
        {
            CatPoseSet poses = CreatePoses("A");
            poses.SetFacing(CatPose.Stand, CatFacing.Left);
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetFacingLeft(true);
            Assert.That(() =>
            {
                animator.SetFacingLeft(false);
                animator.SetFacingLeft(true);
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator RunBack_WhileRunning_ShowsEachStepUnflippedThenReturnsToPoses()
        {
            CatPoseSet poses = CreatePoses("A");
            CatRunBackSet back = CreateRunBack();
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetRunBack(back);
            animator.SetState(CatAnimState.Run);
            animator.SetFacingLeft(true);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite, "켜기 전에는 표준 그림이다");

            animator.SetRunBackStep(CatRunBackStep.Left);
            Assert.IsTrue(animator.IsShowingRunBack);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Left), animator.Renderer.sprite);
            Assert.IsFalse(animator.Renderer.flipX, "뒷모습은 왼쪽을 보던 중이어도 뒤집지 않는다");

            animator.SetRunBackStep(CatRunBackStep.Right);
            animator.SetFacingLeft(false);
            animator.SetFacingLeft(true);
            animator.Tick(Frame);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Right), animator.Renderer.sprite);
            Assert.IsFalse(animator.Renderer.flipX);

            animator.SetRunBackStep(CatRunBackStep.None);
            Assert.IsFalse(animator.IsShowingRunBack);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite);
            Assert.IsTrue(animator.Renderer.flipX, "돌아오면 보던 쪽(왼쪽)을 본다");
        }

        [UnityTest]
        public IEnumerator RunBack_StateWithoutWalkPose_ShowsStandardPose()
        {
            CatPoseSet poses = CreatePoses("A");
            CatRunBackSet back = CreateRunBack();
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetRunBack(back);
            animator.SetRunBackStep(CatRunBackStep.Left);
            Assert.IsFalse(animator.IsShowingRunBack, "서 있을 때는 앞을 본다");
            Assert.AreSame(poses.GetSprite(CatPose.Stand), animator.Renderer.sprite);

            animator.SetState(CatAnimState.Walk);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Left), animator.Renderer.sprite);
            animator.PlayOnce(CatAnimState.Happy);
            Assert.AreSame(poses.GetSprite(CatPose.Happy), animator.Renderer.sprite, "기뻐할 때는 얼굴이 보인다");
            animator.Tick(HappySeconds * 2f);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Left), animator.Renderer.sprite, "끝나면 다시 뒷모습이다");
        }

        [UnityTest]
        public IEnumerator RunBack_NoneAssigned_ChangesNothing()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.SetFacingLeft(true);
            animator.SetRunBackStep(CatRunBackStep.Left);
            Assert.IsFalse(animator.IsShowingRunBack);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite);
            Assert.IsTrue(animator.Renderer.flipX);
        }

        [UnityTest]
        public IEnumerator RunBack_IncompleteSetOrUnknownStep_Throws()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            var empty = Own(ScriptableObject.CreateInstance<CatRunBackSet>());
            Assert.IsFalse(empty.IsComplete);
            Assert.Throws<System.ArgumentException>(() => animator.SetRunBack(empty));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => animator.SetRunBackStep((CatRunBackStep)9));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => empty.GetSprite(CatRunBackStep.None));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => empty.GetCrown(CatRunBackStep.None));
        }

        [UnityTest]
        public IEnumerator RunBack_ChangingSteps_DoesNotAllocate()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.SetRunBack(CreateRunBack());
            animator.SetState(CatAnimState.Run);
            animator.SetRunBackStep(CatRunBackStep.Left);
            animator.Tick(Frame);
            Assert.That(() =>
            {
                animator.SetRunBackStep(CatRunBackStep.Right);
                animator.Tick(Frame);
                animator.SetRunBackStep(CatRunBackStep.None);
                animator.Tick(Frame);
                animator.SetRunBackStep(CatRunBackStep.Left);
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Action_EveryPose_ShowsItsSpriteInAnyStateAndReturnsToPoses()
        {
            CatPoseSet poses = CreatePoses("A");
            CatActionSet actions = CreateActions(CatFacing.Right);
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetActions(actions);
            Assert.IsFalse(animator.IsShowingAction, "켜기 전에는 표준 그림이다");
            Assert.AreSame(poses.GetSprite(CatPose.Stand), animator.Renderer.sprite);

            for (CatActionPose pose = CatActionPose.RunSideA; pose <= CatActionPose.Tearful; pose++)
            {
                animator.SetActionPose(pose);
                animator.Tick(Frame);
                Assert.IsTrue(animator.IsShowingAction, pose.ToString());
                Assert.AreEqual(pose, animator.ActionPose);
                Assert.AreSame(actions.GetSprite(pose), animator.Renderer.sprite, pose.ToString());
            }

            // 상태가 바뀌어도 켠 동안은 그 그림이다
            animator.SetState(CatAnimState.Run);
            Assert.AreSame(actions.GetSprite(CatActionPose.Tearful), animator.Renderer.sprite);

            animator.SetActionPose(CatActionPose.None);
            Assert.IsFalse(animator.IsShowingAction);
            Assert.AreEqual(CatActionPose.None, animator.ActionPose);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator Action_FacingLeft_FlipsSideViewsButNeverTheBackView()
        {
            CatActionSet actions = CreateActions(CatFacing.Left);
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.SetActions(actions);
            animator.SetActionPose(CatActionPose.ShoveSide);
            Assert.IsFalse(animator.Renderer.flipX, "옆모습은 오른쪽을 본다");
            animator.SetFacingLeft(true);
            Assert.IsTrue(animator.Renderer.flipX);

            animator.SetActionPose(CatActionPose.RunSideB);
            Assert.IsTrue(animator.Renderer.flipX, "자세가 바뀌어도 보는 쪽은 그대로다");

            animator.SetActionPose(CatActionPose.ShoveBack);
            Assert.IsFalse(animator.Renderer.flipX, "뒷모습은 뒤집으면 무늬의 자리가 바뀐다");

            // 눈물 고인 시무룩은 모음이 정한 쪽(여기서는 왼쪽)을 본다
            animator.SetActionPose(CatActionPose.Tearful);
            Assert.IsFalse(animator.Renderer.flipX);
            animator.SetFacingLeft(false);
            Assert.IsTrue(animator.Renderer.flipX);
        }

        [UnityTest]
        public IEnumerator Action_OverRunBack_WinsThenGivesBack()
        {
            CatRunBackSet back = CreateRunBack();
            CatActionSet actions = CreateActions(CatFacing.Right);
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.SetRunBack(back);
            animator.SetActions(actions);
            animator.SetState(CatAnimState.Run);
            animator.SetRunBackStep(CatRunBackStep.Left);
            animator.SetActionPose(CatActionPose.ShoveBack);
            Assert.IsFalse(animator.IsShowingRunBack);
            Assert.AreSame(actions.GetSprite(CatActionPose.ShoveBack), animator.Renderer.sprite);

            animator.SetActionPose(CatActionPose.None);
            Assert.IsTrue(animator.IsShowingRunBack);
            Assert.AreSame(back.GetSprite(CatRunBackStep.Left), animator.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator Action_NoneAssigned_ChangesNothing()
        {
            CatPoseSet poses = CreatePoses("A");
            CatAnimator animator = CreateCat(poses);
            yield return null;

            animator.SetState(CatAnimState.Walk);
            animator.SetFacingLeft(true);
            animator.SetActionPose(CatActionPose.ShoveSide);
            Assert.IsFalse(animator.IsShowingAction);
            Assert.AreEqual(CatActionPose.None, animator.ActionPose);
            Assert.AreSame(poses.GetSprite(CatPose.Walk), animator.Renderer.sprite);
            Assert.IsTrue(animator.Renderer.flipX);
        }

        [UnityTest]
        public IEnumerator Action_IncompleteSetOrUnknownPose_Throws()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            var empty = Own(ScriptableObject.CreateInstance<CatActionSet>());
            Assert.IsFalse(empty.IsComplete);
            Assert.Throws<System.ArgumentException>(() => animator.SetActions(empty));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => animator.SetActionPose((CatActionPose)9));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => empty.GetSprite(CatActionPose.None));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => empty.GetCrown(CatActionPose.None));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => empty.GetFacing(CatActionPose.None));
        }

        [UnityTest]
        public IEnumerator Action_ChangingPoses_DoesNotAllocate()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.SetActions(CreateActions(CatFacing.Right));
            animator.SetState(CatAnimState.Run);
            animator.SetActionPose(CatActionPose.RunSideA);
            animator.Tick(Frame);
            Assert.That(() =>
            {
                animator.SetActionPose(CatActionPose.RunSideB);
                animator.Tick(Frame);
                animator.SetActionPose(CatActionPose.None);
                animator.Tick(Frame);
                animator.SetActionPose(CatActionPose.RunSideA);
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Disable_MidHop_LeavesChildAtRest()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            animator.PlayOnce(CatAnimState.Happy);
            animator.Tick(0.2f);
            Assert.Greater(animator.Renderer.transform.localPosition.y, 0f, "준비: 떠 있어야 한다");

            animator.enabled = false;
            Assert.AreEqual(Vector3.zero, animator.Renderer.transform.localPosition);
            Assert.AreEqual(Vector3.one, animator.Renderer.transform.localScale);
        }

        [UnityTest]
        public IEnumerator Awake_RendererOnSameObject_LogsErrorAndDisables()
        {
            var root = Own(new GameObject("Cat"));
            root.SetActive(false);
            var renderer = root.AddComponent<SpriteRenderer>();
            var animator = root.AddComponent<CatAnimator>();
            Assign(animator, renderer, CreatePoses("A"), CreateMotion());

            LogAssert.Expect(LogType.Error, new Regex("RendererNotChild"));
            root.SetActive(true);
            yield return null;

            Assert.IsFalse(animator.enabled);
        }

        [UnityTest]
        public IEnumerator TickAndSetState_EveryState_DoNotAllocate()
        {
            CatAnimator animator = CreateCat(CreatePoses("A"));
            yield return null;

            for (int i = 0; i < CatMotion.StateCount; i++)
            {
                var state = (CatAnimState)i;
                animator.SetState(state);

                // 첫 호출에만 생기는 할당이 섞이지 않게 한 번 미리 부른다.
                animator.Tick(Frame);
                animator.SetState(state);
                Assert.That(() =>
                {
                    animator.SetState(state);
                    animator.Tick(Frame);
                }, Is.Not.AllocatingGCMemory(), state.ToString());
            }

            animator.PlayOnce(CatAnimState.Hurt);
            animator.Tick(Frame);
            Assert.That(() => animator.Tick(Frame), Is.Not.AllocatingGCMemory(), "한 번만 그리는 중");
        }

        // 그림(자식)에 걸린 자리, 크기, 기울기가 그 프레임과 같은가.
        private static void AssertFrame(CatTweenFrame expected, CatAnimator animator, string message)
        {
            Transform body = animator.Renderer.transform;
            Assert.AreEqual(expected.Offset.x, body.localPosition.x, Tolerance, message + ": 자리 x");
            Assert.AreEqual(expected.Offset.y, body.localPosition.y, Tolerance, message + ": 자리 y");
            Assert.AreEqual(expected.Scale.x, body.localScale.x, Tolerance, message + ": 크기 x");
            Assert.AreEqual(expected.Scale.y, body.localScale.y, Tolerance, message + ": 크기 y");
            Assert.AreEqual(expected.Angle, Mathf.DeltaAngle(0f, body.localEulerAngles.z), Tolerance, message + ": 기울기");
        }

        // 고양이 뿌리 + 자식 그림. active 가 false 면 꺼진 채로 돌려준다 (Awake 전).
        private CatAnimator CreateCat(CatPoseSet poses, CatMotion motion = null, bool active = true)
        {
            var root = Own(new GameObject("Cat"));
            root.SetActive(false);
            var body = new GameObject("Sprite");
            body.transform.SetParent(root.transform, false);
            var renderer = body.AddComponent<SpriteRenderer>();
            var animator = root.AddComponent<CatAnimator>();
            Assign(animator, renderer, poses, motion ?? CreateMotion());
            root.SetActive(active);
            return animator;
        }

        private static void Assign(CatAnimator animator, SpriteRenderer renderer, CatPoseSet poses, CatMotion motion)
        {
            animator.SetReferences(renderer, poses, motion);
        }

        // 표: 표준과 같은 모양의 작은 표. 기쁨만 길이 HappySeconds 로 한 번 그릴 수 있다.
        private CatMotion CreateMotion()
        {
            var states = new CatStateMotion[CatMotion.StateCount];
            CatPose[] poses =
            {
                CatPose.Stand, CatPose.Walk, CatPose.Walk, CatPose.Happy, CatPose.Happy,
                CatPose.Stand, CatPose.Happy, CatPose.Sad, CatPose.Sleep, CatPose.Sad,
            };
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = new CatStateMotion((CatAnimState)i, poses[i], breath: 0.02f, breathsPerSecond: 0.5f);
            }

            states[(int)CatAnimState.Walk] = new CatStateMotion(
                CatAnimState.Walk, CatPose.Walk, hopHeight: 0.07f, hopsPerSecond: 4f, squash: 0.06f);
            states[(int)CatAnimState.Happy] = new CatStateMotion(
                CatAnimState.Happy, CatPose.Happy, hopHeight: 0.2f, hopsPerSecond: 2.5f, onceSeconds: HappySeconds);
            states[(int)CatAnimState.Hurt] = new CatStateMotion(
                CatAnimState.Hurt, CatPose.Sad, shake: 0.05f, shakesPerSecond: 12f, onceSeconds: 0.4f, fadesOut: true);

            var motion = Own(ScriptableObject.CreateInstance<CatMotion>());
            motion.SetStates(states);
            return motion;
        }

        // 자세마다 다른 스프라이트를 가진 모음.
        private CatPoseSet CreatePoses(string name)
        {
            var poses = Own(ScriptableObject.CreateInstance<CatPoseSet>());
            poses.name = name;
            poses.SetSprites(CreateSprite(), CreateSprite(), CreateSprite(), CreateSprite(), CreateSprite());
            return poses;
        }

        private CatRunBackSet CreateRunBack()
        {
            var back = Own(ScriptableObject.CreateInstance<CatRunBackSet>());
            back.Set(CreateSprite(), CreateSprite(), Vector2.up, Vector2.up);
            return back;
        }

        private CatActionSet CreateActions(CatFacing tearfulFacing)
        {
            var actions = Own(ScriptableObject.CreateInstance<CatActionSet>());
            actions.SetSprites(CreateSprite(), CreateSprite(), CreateSprite(), CreateSprite(), CreateSprite());
            actions.SetTearfulFacing(tearfulFacing);
            return actions;
        }

        private Sprite CreateSprite()
        {
            var texture = Own(new Texture2D(1, 1));
            return Own(Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0f)));
        }

        private T Own<T>(T owned) where T : Object
        {
            _owned.Add(owned);
            return owned;
        }
    }
}
