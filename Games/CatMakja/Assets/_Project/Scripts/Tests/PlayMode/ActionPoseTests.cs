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
    /// <summary>
    /// Game 씬의 몸싸움 자세: 옆으로 달리는 두 장, 밀치는 그림(옆, 위), 모으는 동안 보는 쪽, 눈물 고인 시무룩.
    /// 돌진은 그림을 늘이지 않고, 표준 자세의 걷기와 시무룩 그림은 경기에 나오지 않고, 내 고양이만 흰 받침을 깐다.
    /// </summary>
    public sealed class ActionPoseTests : GameSceneTestBase
    {
        private const int SettleFrames = 30;
        private const int HoldFrames = 20;
        private const int WatchFrames = 60;
        private const int MatchFrames = 60 * 120;
        private const string BackingName = "Backing";

        // 출렁임(CatMoveAsset.BounceMax 0.22)까지가 몸이 늘어나는 끝이다. 돌진의 늘이기(0.22, 모으면 0.34)가 그 위에 더해지던 것을 없앴다.
        private const float MaxStretch = 1.24f;

        private MatchRunner _match;
        private PaintedMatchView _view;

        private CatView Me => _view.GetCat(Director.PlayerCat);

        private CatBody MyCat => Director.World.GetCat(Director.PlayerCat);

        [UnityTest]
        public IEnumerator Side_RunsOnTwoPictures_StretchedInTheAirAndGatheredOnTheGround()
        {
            yield return OpenRun();
            Walk(1f, 0f, SettleFrames);
            int changes = 0;
            CatActionPose last = CatActionPose.None;
            for (int i = 0; i < WatchFrames; i++)
            {
                // 담에 닿기 전에 돌아선다
                Walk(MyCat.X > 2f ? -1f : MyCat.X < -2f ? 1f : Me.Animator.IsFacingLeft ? -1f : 1f, 0f, 1);
                CatAnimator body = Me.Animator;
                CatActionPose pose = body.ActionPose;
                Assert.IsTrue(body.IsShowingAction, "옆으로 달리는데 옆모습이 아니다");
                Assert.AreEqual(Me.StepPhase < 0.5f ? CatActionPose.RunSideA : CatActionPose.RunSideB, pose, "뻗은 그림은 떠 있을 때, 모은 그림은 디딜 때다");
                Assert.AreEqual(body.IsFacingLeft, body.Renderer.flipX, "옆모습은 오른쪽을 보는 그림이다");
                if (last != CatActionPose.None && last != pose) changes++;
                last = pose;
            }

            Assert.Greater(changes, 2, "뛸 때마다 두 장이 바뀐다");
        }

        [UnityTest]
        public IEnumerator Charge_LooksWhereItAims_AndTheShoveKeepsThatSide()
        {
            yield return OpenRun();
            Quiet();

            // 옆을 보고 서서 모은다: 몸을 모은 옆모습
            Walk(1f, 0f, SettleFrames);
            Hold(0f, 0f, HoldFrames);
            Assert.AreEqual(CatState.Charge, MyCat.State, "전제: 모으는 중이다");
            Assert.AreEqual(CatActionPose.RunSideB, Me.Animator.ActionPose, "옆을 겨누면 옆모습으로 모은다");
            Assert.IsFalse(Me.Animator.IsFacingLeft, "겨눈 쪽을 본다");
            Assert.AreEqual(CatActionPose.ShoveSide, Release(), "옆으로 밀치는 그림이 아니다");
            Assert.IsFalse(Me.Animator.IsFacingLeft, "친 쪽을 본 채로 남는다");

            // 헛친 뒤의 빈틈은 눈물 고인 얼굴이다
            Assert.AreEqual(CatState.Recover, MyCat.State, "전제: 헛쳤다");
            Assert.AreEqual(CatActionPose.Tearful, Me.Animator.ActionPose);
            Walk(0f, 0f, SettleFrames);

            // 위를 겨누면 등을 보인 채 모으고, 등을 보인 채 친다
            Walk(0f, 1f, SettleFrames);
            Hold(0f, 1f, HoldFrames);
            Assert.AreEqual(CatState.Charge, MyCat.State, "전제: 모으는 중이다");
            Assert.IsTrue(Me.Animator.IsShowingRunBack, "위를 겨누면 등을 보인다");
            Assert.AreEqual(CatActionPose.ShoveBack, Release(), "위로 밀치는 그림이 아니다");
            Walk(0f, 0f, SettleFrames);

            // 아래를 겨누고 서서 모으면 앞을 보고 선 그림이다 (화면 아래가 나아갈 쪽이다)
            Walk(0f, -1f, SettleFrames);
            Hold(0f, 0f, HoldFrames);
            Assert.AreEqual(CatState.Charge, MyCat.State, "전제: 모으는 중이다");
            Assert.IsFalse(Me.Animator.IsShowingAction || Me.Animator.IsShowingRunBack, "아래를 겨누면 얼굴이 보인다");
            Assert.AreEqual(CatActionPose.ShoveSide, Release(), "아래로는 옆모습이 내리꽂는다");
        }

        [UnityTest]
        public IEnumerator WholeMatch_NoOldPictures_NoStretch_FlagOnTheCrown_AndOnlyMyCatHasTheBacking()
        {
            yield return OpenRun();
            int shoved = 0;
            int sad = 0;
            int hidden = 0;
            for (int frame = 0; frame < MatchFrames && Director.Stage != MatchStage.Result; frame++)
            {
                _match.Advance(Frame, ScriptedPlayer.Think(Director));
                IMatchScene scene = Director.Stage == MatchStage.Replay ? Director.Replay : (IMatchScene)Director;
                World world = scene.World;
                for (int i = 0; i < world.CatCount; i++)
                {
                    CatBody cat = world.GetCat(i);
                    CatView view = _view.GetCat(i);
                    CatAnimator body = view.Animator;
                    string where = cat.Spec.Name + " " + cat.State + " " + world.ClockSeconds + " s";
                    string picture = body.Renderer.sprite.name;
                    Assert.IsFalse(picture.EndsWith("_Walk") || picture.EndsWith("_Sad"), "옛 그림이 나왔다: " + picture + " " + where);
                    if (body.ActionPose == CatActionPose.Tearful) sad++;

                    SpriteRenderer backing = Backing(view);
                    Assert.AreEqual(i == scene.PlayerCat && body.Renderer.enabled, backing.enabled, "받침은 내 고양이만 깐다: " + where);
                    if (backing.enabled)
                    {
                        Assert.AreEqual(body.Renderer.flipX, backing.flipX, where);
                        Assert.AreEqual(body.Renderer.sortingOrder - 1, backing.sortingOrder, "받침은 몸 바로 밑이다: " + where);
                        Assert.IsTrue(backing.sprite.name.EndsWith(picture.Substring(picture.IndexOf('_', "SPR_CatHero_".Length))), backing.sprite.name + " ≠ " + picture);
                    }

                    if (view.ArrowCovers(Face(scene, i))) hidden++;
                    if (world.Phase == TurnPhase.Done || Director.Stage == MatchStage.Replay) continue;
                    if (cat.State == CatState.Lunge)
                    {
                        shoved++;
                        Assert.IsTrue(body.ActionPose == CatActionPose.ShoveSide || body.ActionPose == CatActionPose.ShoveBack, "밀치는 그림이 아니다: " + where);
                        Vector3 scale = body.Renderer.transform.lossyScale;
                        Assert.LessOrEqual(Mathf.Max(Mathf.Abs(scale.x), scale.y), MaxStretch, "돌진하는 그림이 늘어났다: " + where);
                    }

                    if (!view.Flag.enabled || !body.IsShowingAction) continue;
                    CatActionSet set = ActionsOf(body);
                    Vector2 crown = set.GetCrown(body.ActionPose);
                    if (body.Renderer.flipX) crown.x = -crown.x;
                    Vector2 onView = view.transform.InverseTransformPoint(body.Renderer.transform.TransformPoint(crown));
                    Vector3 foot = view.Flag.transform.localPosition;
                    Assert.That(onView.y - foot.y, Is.InRange(-0.04f, 0.16f), "깃대는 정수리에 꽂힌다: " + where);
                    Assert.AreEqual(onView.x, foot.x, 0.05f, "깃대는 귀 사이에 꽂힌다: " + where);
                }
            }

            Assert.AreEqual(MatchStage.Result, Director.Stage, "경기가 끝나지 않았다");
            Assert.Greater(shoved, 0, "전제: 밀친 적이 있다");
            Assert.Greater(sad, 0, "전제: 시무룩한 적이 있다");
            Assert.Greater(hidden, 0, "전제: 화살이 남의 얼굴에 얹힐 뻔한 적이 있다");
        }

        [UnityTest]
        public IEnumerator Arrow_OverAnotherFace_FadesAwayAndComesBack()
        {
            yield return OpenRun();
            Quiet();
            SpriteRenderer arrow = Arrow(Me);
            Assert.AreEqual(1f, arrow.color.a, 0.01f, "전제: 떨어져 있으면 화살이 보인다");

            // 상대를 내 화살의 자리에 세운다 (내 머리 바로 위)
            CatBody other = Director.World.GetCat(Director.PlayerCat == 0 ? 1 : 0);
            Vector2 face = _view.GetCat(other.Index).FacePoint();
            Vector2 offset = face - new Vector2(other.X, other.Y);
            Vector3 tip = arrow.transform.position;
            other.X = tip.x - offset.x;
            other.Y = tip.y - offset.y;
            Walk(0f, 0f, SettleFrames);
            Assert.Less(arrow.color.a, 0.05f, "남의 얼굴에 얹힌 화살은 거둔다");
            Assert.IsTrue(Backing(Me).enabled, "그동안에는 흰 받침이 내 고양이를 알린다");

            other.Y += 6f;
            Walk(0f, 0f, SettleFrames);
            Assert.AreEqual(1f, arrow.color.a, 0.01f, "비키면 다시 보인다");
        }

        private Vector2 Face(IMatchScene scene, int mine)
        {
            // 내 화살이 덮은 남의 얼굴 하나. 없으면 화살이 닿지 않는 먼 곳을 준다.
            for (int i = 0; i < scene.World.CatCount; i++)
            {
                if (i != mine && _view.GetCat(mine).ArrowCovers(_view.GetCat(i).FacePoint())) return _view.GetCat(i).FacePoint();
            }

            return new Vector2(float.MaxValue, float.MaxValue);
        }

        private static SpriteRenderer Backing(CatView view)
        {
            return view.Animator.Renderer.transform.Find(BackingName).GetComponent<SpriteRenderer>();
        }

        private static SpriteRenderer Arrow(CatView view)
        {
            return view.transform.Find("Arrow").GetComponent<SpriteRenderer>();
        }

        private static CatActionSet ActionsOf(CatAnimator body)
        {
            foreach (CatLookAsset look in Resources.FindObjectsOfTypeAll<CatLookAsset>())
            {
                if (look.Actions.GetSprite(body.ActionPose) == body.Renderer.sprite) return look.Actions;
            }

            Assert.Fail("몸싸움 자세 그림이 아니다: " + body.Renderer.sprite.name);
            return null;
        }

        // 상대에게 맞거나 오이에 놀라면 모으지 못하므로 상대를 재워 둔다
        private static void Quiet()
        {
            for (int i = 0; i < Director.World.CatCount; i++)
            {
                if (i == Director.PlayerCat) continue;
                CatBody other = Director.World.GetCat(i);
                other.State = CatState.Dizzy;
                other.StateTicks = MatchFrames;
            }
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

        private void Hold(float x, float y, int frames)
        {
            for (int i = 0; i < frames; i++) _match.Advance(Frame, new SimInput { MoveX = x, MoveY = y, Shove = true });
        }

        // 단추를 놓고 돌진이 끝날 때까지 본다. 돌진하는 동안의 그림을 준다 (늘어나지도 않아야 한다).
        private CatActionPose Release()
        {
            CatActionPose shown = CatActionPose.None;
            for (int i = 0; i < SettleFrames; i++)
            {
                Walk(0f, 0f, 1);
                if (MyCat.State != CatState.Lunge)
                {
                    if (shown != CatActionPose.None) return shown;
                    continue;
                }

                shown = Me.Animator.ActionPose;
                if (shown == CatActionPose.ShoveBack) Assert.IsFalse(Me.Animator.Renderer.flipX, "뒷모습은 뒤집지 않는다");
                Vector3 scale = Me.Animator.Renderer.transform.lossyScale;
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(scale.x), scale.y), MaxStretch, "모아 친 돌진의 그림이 늘어났다");
            }

            Assert.Fail("돌진하지 않았다: " + MyCat.State);
            return shown;
        }
    }
}
