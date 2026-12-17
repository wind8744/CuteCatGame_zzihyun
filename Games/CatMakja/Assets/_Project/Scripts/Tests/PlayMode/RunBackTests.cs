using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>Game 씬에서 위로 달리는 뒷모습: 위로 갈 때만 나오고, 대각선에서 깜빡이지 않고, 걸음마다 발이 바뀌고, 깃발과 근성 칸이 꼬리와 다투지 않는다.</summary>
    public sealed class RunBackTests : GameSceneTestBase
    {
        private const int SettleFrames = 30;
        private const int WatchFrames = 60;
        private const int MatchFrames = 60 * 120;
        private const float MinHoldSeconds = 0.2f;

        // 깃대의 밑이 몸의 그림 위에서 한 프레임에 옆으로 미끄러져도 되는 거리 (u). 두 장의 정수리는 0.12 u 떨어져 있다. 몸이 기우는 것은 빼고 잰다.
        private const float MaxFlagStep = 0.04f;

        private MatchRunner _match;
        private PaintedMatchView _view;

        private CatView Me => _view.GetCat(Director.PlayerCat);

        [UnityTest]
        public IEnumerator Up_ShowsTheBack_AndChangesFeetWithTheStep()
        {
            yield return OpenRun();
            Walk(0f, 1f, SettleFrames);
            int changes = 0;
            Sprite last = null;
            for (int i = 0; i < WatchFrames; i++)
            {
                Walk(0f, 1f, 1);
                if (Director.World.GetCat(Director.PlayerCat).State != CatState.Free) break;
                CatAnimator body = Me.Animator;
                CatRunBackSet set = RunBackOf(body);
                Assert.IsTrue(body.IsShowingRunBack, "위로 가는데 뒷모습이 아니다");
                Assert.IsFalse(body.Renderer.flipX, "뒷모습은 뒤집지 않는다");
                Assert.AreSame(set.GetSprite(Me.StepPhase < 0.5f ? CatRunBackStep.Left : CatRunBackStep.Right), body.Renderer.sprite);
                if (last != null && last != body.Renderer.sprite) changes++;
                last = body.Renderer.sprite;
            }

            Assert.Greater(changes, 2, "걸음마다 발이 바뀐다");
        }

        [UnityTest]
        public IEnumerator SideDownAndStop_ShowTheFace_AndShovingUpKeepsTheBack()
        {
            yield return OpenRun();

            // 걷는 모습만 본다: 상대에게 맞거나 오이에 놀라면 걷지 못하므로 상대를 재워 둔다
            for (int i = 1; i < Director.World.CatCount; i++)
            {
                CatBody other = Director.World.GetCat(i);
                other.State = CatState.Dizzy;
                other.StateTicks = MatchFrames;
            }

            foreach (Vector2 way in new[] { Vector2.right, Vector2.left, new Vector2(0f, -1f), Vector2.zero, new Vector2(1f, 0.3f) })
            {
                Walk(0f, 1f, SettleFrames);
                Assert.IsTrue(Me.Animator.IsShowingRunBack, "전제: 위로 달리던 중이다");
                Walk(way.x, way.y, SettleFrames);
                Assert.IsFalse(Me.Animator.IsShowingRunBack, "이쪽으로 갈 때는 얼굴이 보인다: " + way);
            }

            Walk(0f, 1f, SettleFrames);
            Assert.IsTrue(Me.Animator.IsShowingRunBack, "전제: 위로 달리던 중이다: " + Director.World.Runner.State + " " + Director.World.Runner.Y + " 나 " + Director.World.GetCat(Director.PlayerCat).State);
            Director.QueuePress();
            bool hasShoved = false;
            for (int i = 0; i < SettleFrames; i++)
            {
                Walk(0f, 1f, 1);
                CatState state = Director.World.GetCat(Director.PlayerCat).State;
                if (state != CatState.Lunge) continue;
                hasShoved = true;

                // 위로 밀칠 때는 돌아서지 않는다: 등을 보인 채 앞발을 내민 그림이다 (돌아서면 뒤의 상대를 보고 치는 것처럼 보인다)
                Assert.AreEqual(CatActionPose.ShoveBack, Me.Animator.ActionPose, "위로 밀치는 그림이 아니다");
                Assert.IsFalse(Me.Animator.Renderer.flipX, "뒷모습은 뒤집지 않는다");
            }

            Assert.IsTrue(hasShoved, "전제: 밀쳤다");
        }

        [UnityTest]
        public IEnumerator Diagonal_WobblingThumb_DoesNotFlicker()
        {
            yield return OpenRun();
            Walk(0f, 1f, SettleFrames);

            // 엄지가 위에서 33–47 도 사이로 떨린다: 여유 폭 안이라 한 번도 바뀌지 않는다
            Assert.AreEqual(0, Changes(i => 40f + 7f * Mathf.Sin(i * 0.9f), WatchFrames, out _), "대각선에서 깜빡인다");

            // 여유 폭을 넘나들어도 한 모습이 최소 시간은 간다
            Changes(i => i / 5 % 2 == 0 ? 5f : 75f, WatchFrames * 2, out float shortest);
            Assert.GreaterOrEqual(shortest, MinHoldSeconds - Frame, "모습이 너무 짧게 바뀐다");
        }

        [UnityTest]
        public IEnumerator WholeMatch_FlagAndPips_StayClearOfTheTail()
        {
            yield return OpenRun();
            int[] backs = new int[2];
            float lastX = 0f;
            bool wasBack = false;
            for (int frame = 0; frame < MatchFrames && Director.Stage != MatchStage.Result; frame++)
            {
                _match.Advance(Frame, ScriptedPlayer.Think(Director));
                CatView view = _view.GetCat(World.RunnerIndex);
                World world = Director.World;
                CatBody cat = world.Runner;
                bool isBack = view.Animator.IsShowingRunBack;

                // 걷는 동안과 위를 겨눠 모으는 동안에만 등을 보인다. 맞거나 놀라거나 날아가면 얼굴이 보인다.
                bool mayShowBack = cat.State == CatState.Free || cat.State == CatState.Charge || cat.State == CatState.Windup;
                if (Director.World.Phase == TurnPhase.Run && !mayShowBack) Assert.IsFalse(isBack, "얼굴이 보여야 한다: " + cat.State);
                if (isBack)
                {
                    backs[Director.Half]++;
                    foreach (SpriteRenderer pip in view.Pips.GetComponentsInChildren<SpriteRenderer>())
                    {
                        // 그림의 가장자리(투명한 자리)가 아니라 보이는 꼬리의 끝과 비교한다
                        float tail = TailReach(view);
                        float inner = Mathf.Abs(pip.bounds.center.x - view.transform.position.x) - pip.sprite.bounds.extents.x;
                        Assert.GreaterOrEqual(inner, tail - 0.02f, "근성 칸이 꼬리와 겹친다");
                        Assert.Less(Mathf.Abs(pip.bounds.center.x), 4f, "근성 칸이 화면 밖이다");
                    }

                    CatRunBackStep step = view.StepPhase < 0.5f ? CatRunBackStep.Left : CatRunBackStep.Right;
                    Vector2 crown = view.transform.InverseTransformPoint(
                        view.Animator.Renderer.transform.TransformPoint(RunBackOf(view.Animator).GetCrown(step)));
                    Vector3 foot = view.Flag.transform.localPosition;
                    Assert.That(crown.y - foot.y, Is.InRange(-0.04f, 0.16f), "깃대는 정수리에 꽂힌다");
                    Assert.AreEqual(crown.x, foot.x, 0.2f, "깃대는 귀 사이에 꽂힌다");

                    // 화면에서 움직인 만큼을 잰다: 돌아서느라 몸이 납작한 프레임(가로 0.5 배)에 몸 안의 거리로 재면 두 배로 부푼다
                    Transform drawn = view.Animator.Renderer.transform;
                    float onBody = drawn.InverseTransformPoint(view.Flag.transform.position).x * drawn.lossyScale.x;
                    if (wasBack) Assert.Less(Mathf.Abs(onBody - lastX), MaxFlagStep, "깃발이 걸음마다 덜컥거린다: " + world.ClockSeconds + " s, " + cat.State);
                    lastX = onBody;
                }

                wasBack = isBack;
            }

            Assert.AreEqual(MatchStage.Result, Director.Stage, "경기가 끝나지 않았다");
            Assert.Greater(backs[0], 60, "전제: 전반의 깃발 고양이가 위로 달렸다");
            Assert.Greater(backs[1], 60, "전제: 후반의 깃발 고양이가 위로 달렸다");
        }

        // 위에서 잰 각도(도)로 걷게 하며 모습이 바뀐 수와 가장 짧게 간 시간을 센다
        private int Changes(Func<int, float> angle, int frames, out float shortest)
        {
            int changes = 0;
            shortest = float.MaxValue;
            int since = -1;
            bool last = Me.Animator.IsShowingRunBack;
            for (int i = 0; i < frames; i++)
            {
                float radians = angle(i) * Mathf.Deg2Rad;
                Walk(Mathf.Sin(radians) * (Director.World.GetCat(Director.PlayerCat).X > 0f ? -1f : 1f), Mathf.Cos(radians), 1);
                if (Director.World.GetCat(Director.PlayerCat).State != CatState.Free) break;
                if (Me.Animator.IsShowingRunBack == last) continue;
                last = !last;
                changes++;
                if (since >= 0) shortest = Mathf.Min(shortest, (i - since) * Frame);
                since = i;
            }

            return changes;
        }

        private float TailReach(CatView view)
        {
            foreach (CatLookAsset look in Resources.FindObjectsOfTypeAll<CatLookAsset>())
            {
                if (look.RunBack == RunBackOf(view.Animator)) return look.RunBackReach;
            }

            Assert.Fail("뒷모습의 주인을 찾지 못했다");
            return 0f;
        }

        private static CatRunBackSet RunBackOf(CatAnimator body)
        {
            foreach (CatRunBackSet set in Resources.FindObjectsOfTypeAll<CatRunBackSet>())
            {
                if (set.GetSprite(CatRunBackStep.Left) == body.Renderer.sprite || set.GetSprite(CatRunBackStep.Right) == body.Renderer.sprite) return set;
            }

            Assert.Fail("뒷모습 그림이 아니다: " + body.Renderer.sprite.name);
            return null;
        }

        private IEnumerator OpenRun()
        {
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _view = Object.FindAnyObjectByType<PaintedMatchView>();
            _match.enabled = false;
            _match.Restart();
            while (Director.Stage != MatchStage.Run) _match.Advance(Frame, default);
        }

        private void Walk(float x, float y, int frames)
        {
            for (int i = 0; i < frames; i++) _match.Advance(Frame, new SimInput { MoveX = x, MoveY = y });
        }
    }
}
