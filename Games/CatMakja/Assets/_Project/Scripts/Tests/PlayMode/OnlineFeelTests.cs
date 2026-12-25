using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기의 느낌 (M2 S4b): 화면은 예측을 보지만 되감기가 느낌을 되풀이하거나 판정을 앞질러 내지 않는다.
    /// 대본은 두 기기의 손과 채널의 끊김을 시험이 쥐고 만든다. 후반의 넘어야 할 기록선을 출발선 가까이에 두어 (전반을 조금만 달린다) 선 앞의 장면을 바로 만든다.
    /// </summary>
    public sealed class OnlineFeelTests : OnlineTestBase
    {
        private const int Blocker = OnlinePlan.BlockerSeat;
        private const float StepLength = 5f / 60f;
        private const float FirstRunLength = 6f;
        private const int MaxTurnFrames = 60 * 150;
        private const double Blackout = 0.25;

        // 상대가 다 모이기 이만큼 전에 꺾는다: 입력의 지연 (D = 3) 을 지나 놓이는 틱의 한두 틱 앞에 듣고, 내 기기는 아직 모른다
        private const int FlipTicks = 5;

        // 예측이 창 (8 프레임) 보다 짧게 틀리는 끊김: 물리는 슬로모션이 몇 프레임만 켜진다
        private const double ShortBlackout = 0.05;

        private static readonly string[] s_verdictSounds =
        {
            "SFX_Match_Finish", "SFX_Match_TimeUp", "SFX_Match_Win", "SFX_Match_Lose", "SFX_Match_Broken", "SFX_Crowd_Confetti",
        };

        [UnityTest]
        public IEnumerator Press_ShowsTheWindupOnThatFrame_AndTheRealStartIsNotFeltAgain()
        {
            // 왕복 200 ms 면 입력 지연이 3 프레임이다: 미리 보이지 않으면 누름이 굼뜨다
            yield return OpenStanding();
            int me = Online.PlayerCat;
            CatView view = View.GetCat(me);
            Assert.AreEqual(3, Online.Session.Setup.Delay, "전제: 입력 지연");
            Assert.AreNotEqual(CatAnimState.Run, view.Animator.State, "전제: 서 있다");

            // 한 프레임 안에 눌렀다 뗀 탭이다: 쥔 입력은 없다
            Match.PressShove();
            StepOnline(default);

            Assert.IsTrue(Online.IsStarting(me), "누른 프레임에 시동이 보이지 않았다");
            Assert.AreEqual(CatState.Free, Online.World.GetCat(me).State, "전제: 세계의 시동은 아직이다");
            Assert.AreEqual(CatAnimState.Run, view.Animator.State, "누른 프레임의 자세가 시동이 아니다");
            Assert.AreEqual(1, CountFelt(SimEventType.ShoveStart, me));
            Assert.AreEqual(1, CountHeard("SFX_Charge_Build"), "누른 프레임에 시동 소리가 나지 않았다");

            bool wasWound = false;
            bool wasGap = false;
            for (int i = 0; i < 45; i++)
            {
                StepOnline(default);
                CatState state = Online.World.GetCat(me).State;
                wasWound |= state == CatState.Windup || state == CatState.Lunge;

                // 미리 보인 시동과 진짜 시동 사이에 선 자세로 돌아간 프레임이 없다
                wasGap |= !wasWound && view.Animator.State != CatAnimState.Run;
            }

            Assert.IsTrue(wasWound, "탭이 사라졌다: 세계의 고양이가 시동을 걸지 않았다");
            Assert.IsFalse(wasGap, "미리 보인 시동이 진짜 시동 전에 꺼졌다");
            Assert.AreEqual(1, CountRecorded(SimEventType.ShoveStart, me), "확정된 시동이 하나가 아니다");
            Assert.AreEqual(1, CountFelt(SimEventType.ShoveStart, me), "진짜 시동이 같은 느낌을 또 냈다");
            Assert.AreEqual(0, TakenBack.Count, "일어난 일을 물렸다");
            Assert.IsFalse(Online.IsStarting(me));
            AssertNothingFeltTwice();
        }

        [UnityTest]
        public IEnumerator Press_WhenTheShoveCannotStart_ShowsNothing()
        {
            yield return OpenStanding();
            int me = Online.PlayerCat;
            Match.PressShove();
            for (int i = 0; i < 60 && Online.World.GetCat(me).State != CatState.Recover; i++) StepOnline(default);
            Assert.AreEqual(CatState.Recover, Online.World.GetCat(me).State, "전제: 헛친 뒤의 빈틈이다");
            Assert.IsFalse(Online.World.CanStartShove(me));
            Assert.AreEqual(1, CountFelt(SimEventType.ShoveStart, me), "전제: 앞의 밀치기 하나");
            Heard.Clear();

            Match.PressShove();
            StepOnline(default);

            Assert.IsFalse(Online.IsStarting(me), "설 수 없는 누름에 시동이 보였다");
            Assert.AreEqual(1, CountFelt(SimEventType.ShoveStart, me));
            Assert.AreEqual(0, CountHeard("SFX_Charge_Build"));
            for (int i = 0; i < 10; i++) StepOnline(default);
            Assert.AreEqual(1, CountFelt(SimEventType.ShoveStart, me));
            Assert.AreEqual(0, TakenBack.Count);
        }

        [UnityTest]
        public IEnumerator Verdict_PredictedThenTakenBack_IsNotShownUntilTheHostConfirms()
        {
            // 나는 손님이고 전반에 조금만 달린다. 후반에 상대가 그 기록선 바로 앞에서 서는데, 그 입력이 늦어 내 예측 세계는 선을 넘는다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 200, IsHost = false, RunsFirst = true, Item = ItemKind.None, Level = 0 });
            Watch();
            int delay = Bed.Ticket.Plan.Delay;
            int moved = 0;
            int rest = 0;
            bool hasStopped = false;
            float lastY = 0f;
            float stoppedAt = -1f;
            Bed.RemoteHand = remote =>
            {
                if (remote.Half == 0 || remote.Stage != MatchStage.Run) return default;
                World world = remote.World;
                float left = world.Challenge.Progress * world.Course.Length - world.Runner.Y;
                float pace = world.Runner.Y - lastY;
                lastY = world.Runner.Y;
                if (rest > 0)
                {
                    // 다 서고 난 자리: 선을 넘지 않았어야 한다
                    if (--rest == 30) stoppedAt = left;
                    return default;
                }

                // 이미 보낸 입력만큼은 더 간다. 그 뒤에 선을 네 걸음쯤 남기고 선다: 서는 입력부터 내 기기에 닿지 않는다.
                if (!hasStopped && moved > delay + 2 && pace > 0f && left - delay * pace < 5f * pace)
                {
                    hasStopped = true;
                    rest = 45;
                    Bed.Net.Block(Bed.RemoteId, Bed.MyId, Bed.Now + Blackout);
                    TestContext.WriteLine("[flip] 선다: 남은 거리 " + left + " 걸음 " + pace + " 프레임 " + remote.Session.Frame);
                    return default;
                }

                moved++;
                return new SimInput { MoveY = 1f };
            };
            yield return PlayFirstHalfShort(true);
            Assert.Greater(Mathf.Abs(Online.World.GetCat(Blocker).X - Online.World.Runner.X), 2.5f, "전제: 내 고양이는 깃발 고양이의 곁에 있지 않다 (슬로모션이 걸리지 않는다)");
            Heard.Clear();
            int verdicts = Felt.FindAll(e => EventLedger.IsVerdict(e.Type)).Count;
            Assert.AreEqual(verdicts, Recorded.FindAll(e => EventLedger.IsVerdict(e.Type)).Count);
            Assert.Greater(verdicts, 0, "전제: 전반의 판정은 지났다");
            bool endedEarly = false;
            bool wasTakenBack = false;
            PaintedMatchView view = View;

            for (int i = 0; !Online.IsTurnOver; i++)
            {
                Assert.Less(i, MaxTurnFrames, "후반이 끝나지 않는다");
                StepOnline(default);
                if (Online.IsTurnOver) break;
                var predicted = (NetStep)Online.Session.Predicted;
                var confirmed = (NetStep)Online.Session.Confirmed;
                if (hasStopped && rest > 25)
                {
                    World seen = Online.World;
                    TestContext.WriteLine("[flip] 내 기기: 예측 " + predicted.Frame + (predicted.IsDone ? " 끝" : string.Empty) + " 확정 " + confirmed.Frame
                        + " 남은 거리 " + (seen.Challenge.Progress * seen.Course.Length - seen.Runner.Y) + (Online.IsStalled ? " 기다림" : string.Empty));
                }

                endedEarly |= predicted.IsDone && !confirmed.IsDone;
                wasTakenBack |= endedEarly && !predicted.IsDone;

                // 확정되기 전: 판정의 느낌도, 기록도, 소리도, 기뻐하는 그림도 없다 (전반의 판정 하나는 이미 지났다)
                Assert.AreEqual(verdicts, Felt.FindAll(e => EventLedger.IsVerdict(e.Type)).Count, "확정 전에 판정을 느꼈다 (프레임 " + i + ")");
                Assert.AreEqual(verdicts, Recorded.FindAll(e => EventLedger.IsVerdict(e.Type)).Count);
                Assert.AreNotEqual(MatchStage.MatchEnd, Online.Stage);
                foreach (string sound in s_verdictSounds) Assert.AreEqual(0, CountHeard(sound), sound + " (프레임 " + i + ")");
                for (int cat = 0; cat < Online.World.CatCount; cat++)
                {
                    Assert.AreNotEqual(CatAnimState.Happy, view.GetCat(cat).Animator.State, "확정 전에 기뻐한다 (프레임 " + i + ")");
                }

                if (i % 120 == 119) yield return null;
            }

            Assert.Greater(stoppedAt, 0f, "전제: 상대는 선 앞에서 섰다");
            Assert.IsTrue(endedEarly, "전제: 예측 세계가 확정 세계보다 먼저 끝났다");
            Assert.IsTrue(wasTakenBack, "전제: 그 끝이 물렸다");
            Assert.AreEqual(MatchStage.MatchEnd, Online.Stage);
            Assert.AreEqual(1, Felt.FindAll(e => e.Type == SimEventType.Decided).Count, "확정된 판정은 한 번 느낀다");
            Assert.AreEqual(1, Recorded.FindAll(e => e.Type == SimEventType.Decided).Count);
            Assert.IsTrue(Heard.Exists(name => Array.IndexOf(s_verdictSounds, name) >= 0), "확정된 뒤에는 판정의 소리가 난다");
        }

        [UnityTest]
        public IEnumerator Slow_PredictedThenTakenBack_RisesAndFallsOnce()
        {
            // 나는 방장이고 후반에 달린다. 기록선 앞에서 천천히 오르는데 상대가 옆에서 다가오다 선다. 서는 입력이 늦어
            // 내 예측 세계에서는 상대가 곁까지 와서 간발의 장면 (슬로모션) 이 걸리고, 확정 세계에서는 걸리지 않는다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 200, IsHost = true, RunsFirst = false, Item = ItemKind.None, Level = 0 });
            int delay = Bed.Ticket.Plan.Delay;
            int stage = 0;
            bool isRivalPlaced = false;
            bool hasRun = false;
            float lastX = 0f;
            string where = string.Empty;
            Bed.RemoteHand = remote =>
            {
                World world = remote.World;
                if (remote.Stage != MatchStage.Run) return default;
                if (remote.Half == 0)
                {
                    // 전반: 조금만 달리고 선다
                    hasRun |= world.Runner.Y >= FirstRunLength;
                    return hasRun ? default : new SimInput { MoveY = 1f };
                }

                CatBody me = world.GetCat(Blocker);
                CatBody runner = world.Runner;
                float line = world.Challenge.Progress * world.Course.Length;
                float pace = Mathf.Abs(me.X - lastX);
                lastX = me.X;
                float side = runner.X > 0f ? -1f : 1f;
                switch (stage)
                {
                    case 0:
                        // 깃발 고양이의 옆, 간발의 거리 (1.6) 밖에서 기다린다. 입력이 몇 프레임 늦게 들으므로 천천히 다가가 선다.
                        float dx = runner.X + side * 2.6f - me.X;
                        float dy = line - 0.75f - me.Y;
                        isRivalPlaced = Mathf.Abs(dx) < 0.04f && Mathf.Abs(dy) < 0.04f;
                        where = "상대 " + me.X + "," + me.Y + " 가야 할 곳 " + (runner.X + side * 2.6f) + "," + (line - 0.75f) + " " + me.State;
                        return new SimInput { MoveX = Ease(dx), MoveY = Ease(dy) };
                    case 1:
                        // 다가오다 간발의 거리 바로 밖에서 선다. 서는 입력부터 방장에게 닿지 않는다.
                        if (pace <= 0f || Mathf.Abs(me.X - runner.X) - delay * pace >= 1.8f) return new SimInput { MoveX = -side };
                        stage = 2;
                        Bed.Net.Block(Bed.RemoteId, Bed.MyId, Bed.Now + ShortBlackout);
                        TestContext.WriteLine("[slow] 선다: 옆 거리 " + Mathf.Abs(me.X - runner.X) + " 걸음 " + pace);
                        return default;
                    default:
                        return default;
                }
            };
            yield return PlayOnlineUntil(() => Online.Half == 1 && Online.Stage == MatchStage.Run, "후반의 달리기", () => default);
            float goal = Online.World.Challenge.Progress * Online.World.Course.Length;
            Assert.Less(goal, 20f, "전제: 넘어야 할 기록선이 출발선 가까이에 있다");

            // 선의 1.2 아래 (간발의 범위 1.1 밖) 까지 가서 상대가 자리를 잡기를 기다린다
            for (int i = 0; !isRivalPlaced || goal - Online.World.Runner.Y > 1.24f; i++)
            {
                Assert.Less(i, 60 * 20, "자리를 잡지 못했다: 나 " + Online.World.Runner.X + "," + Online.World.Runner.Y + " 선 " + goal + " " + where);
                StepOnline(new SimInput { MoveY = Mathf.Max(0f, Ease(goal - Online.World.Runner.Y - 1.2f)) });
            }

            Assert.Greater(goal - Online.World.Runner.Y, 1.12f, "전제: 아직 간발의 범위 밖이다");

            yield return null;
            var confirmed = (NetStep)Online.Session.Confirmed;
            Assert.AreEqual(0, confirmed.SlowUsed, "전제: 아직 슬로모션이 없었다");
            Watch();
            Heard.Clear();
            Camera camera = Camera.main;
            stage = 1;
            int rawRises = 0;
            int rawFrames = 0;
            int rises = 0;
            int falls = 0;
            int onFrames = 0;
            int turns = 0;
            bool wasRaw = false;
            bool wasOn = false;
            float size = camera.orthographicSize;
            float direction = 0f;
            for (int i = 0; i < 150; i++)
            {
                // 예측 세계에서 간발의 장면이 되려면 깃발 고양이가 오르고 있어야 한다
                StepOnline(new SimInput { MoveY = goal - Online.World.Runner.Y > 0.85f ? 0.2f : 0f });
                bool isRaw = ((NetStep)Online.Session.Predicted).IsSlow;
                bool isOn = Online.IsSlow;
                if (i < 60 && (isRaw != wasRaw || isOn != wasOn || i % 10 == 0))
                {
                    World seen = Online.World;
                    TestContext.WriteLine("[slow] " + i + " 예측 " + (isRaw ? "늦춤" : "보통") + " 화면 " + (isOn ? "늦춤" : "보통") + " 선까지 " + (goal - seen.Runner.Y)
                        + " 상대 옆 " + Mathf.Abs(seen.GetCat(Blocker).X - seen.Runner.X) + " 짝꿍 " + Vector2.Distance(new Vector2(seen.GetCat(2).X, seen.GetCat(2).Y), new Vector2(seen.Runner.X, seen.Runner.Y))
                        + " 확정 " + confirmed.Frame + "/" + ((NetStep)Online.Session.Predicted).Frame + (Online.IsStalled ? " 기다림" : string.Empty));
                }

                if (isRaw && !wasRaw) rawRises++;
                if (isRaw) rawFrames++;
                if (isOn && !wasOn) rises++;
                if (!isOn && wasOn) falls++;
                if (isOn) onFrames++;
                wasRaw = isRaw;
                wasOn = isOn;

                // 카메라의 크기가 가는 쪽이 바뀐 수: 다가갔다 물러나는 한 번뿐이어야 한다
                float change = camera.orthographicSize - size;
                size = camera.orthographicSize;
                if (Mathf.Abs(change) > 1e-5f)
                {
                    if (direction != 0f && Mathf.Sign(change) != direction) turns++;
                    direction = Mathf.Sign(change);
                }
            }

            Assert.AreEqual(2, stage, "전제: 상대가 다가오다 섰다");
            Assert.GreaterOrEqual(rawRises, 1, "전제: 예측 세계가 슬로모션을 걸었다");
            Assert.Less(rawFrames, Bed.Tuning.Window, "전제: 예측 세계의 슬로모션은 켜지자마자 물렸다 (그대로 따르면 음높이와 줌이 튄다)");
            Assert.IsFalse(((NetStep)Online.Session.Predicted).IsSlow, "전제: 그 슬로모션이 물렸다");
            Assert.AreEqual(0, confirmed.SlowUsed, "전제: 확정 세계에는 슬로모션이 없었다");
            Assert.AreEqual(1, rises, "물린 슬로모션이 한 번 켜지지 않았다");
            Assert.AreEqual(1, falls, "물린 슬로모션이 한 번 꺼지지 않았다");
            Assert.GreaterOrEqual(onFrames, Bed.Tuning.Window, "켜지자마자 꺼졌다: 음높이와 줌이 튄다");
            Assert.AreEqual(1, turns, "카메라가 다가갔다 물러나기를 한 번만 하지 않았다");
            Assert.AreEqual(1, CountHeard("SFX_Slow_In"), "슬로모션의 소리가 한 번이 아니다");
        }

        [UnityTest]
        public IEnumerator ChargeReady_WhenAPredictedHitIsTakenBack_IsFeltOnce()
        {
            // 나는 막는 쪽이고 깃발 고양이 (상대) 곁에서 기를 모은다. 상대도 나를 향해 모으다가, 다 모여 저절로 나가기 바로 전에 반대쪽으로 꺾는다.
            // 꺾은 입력이 늦어 내 예측 세계에서는 상대가 나를 치고 (모으던 것이 끊긴다), 조금 뒤 물린다 (다시 모으고 있다): 준비의 가장자리가 두 번 선다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 200, RunsFirst = false, Item = ItemKind.None, Level = 0 });
            Watch();
            int stage = 0;
            Bed.RemoteHand = remote =>
            {
                if (remote.Half != 0 || remote.Stage != MatchStage.Run || stage > 2) return default;
                World world = remote.World;
                CatBody runner = world.Runner;
                CatBody rival = world.GetCat(Blocker);
                var toRival = new Vector2(rival.X - runner.X, rival.Y - runner.Y);
                if (stage == 0 && toRival.magnitude > 1.1f) return default;
                Vector2 aim = toRival.normalized;
                if (stage == 0) stage = 1;
                if (stage == 1 && runner.HoldTime >= world.Tuning.ChargeMaxHold - FlipTicks * SimTuning.Dt) stage = 2;
                if (stage == 1) return new SimInput { MoveX = aim.x, MoveY = aim.y, Shove = true };

                // 놓이는 틱까지 반대쪽을 본다
                if (runner.State == CatState.Windup || runner.State == CatState.Charge) return new SimInput { MoveX = -aim.x, MoveY = -aim.y, Shove = true };
                stage = 3;
                return default;
            };
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Prep, "전반의 준비", () => default);
            Heard.Clear();
            int me = Online.PlayerCat;
            bool holds = false;
            int held = 0;
            int rawRises = 0;
            int rises = 0;
            bool wasRaw = false;
            bool wasOn = false;
            var trace = new System.Text.StringBuilder();
            for (int i = 0; held < 110; i++)
            {
                World world = Online.World;
                CatBody mine = world.GetCat(me);
                CatBody runner = world.Runner;
                Assert.Less(i, 60 * 20, "자리를 잡지 못했다: 나 " + mine.X + "," + mine.Y + " 상대 " + runner.X + "," + runner.Y + " " + runner.State + " 단계 " + stage);

                // 상대의 바로 위에 선다. 상대가 모으기 시작한 것이 보이면 나도 쥔다 (상대가 다 모을 때 나는 준비와 끝 사이다).
                holds |= Online.Stage == MatchStage.Run && (runner.State == CatState.Windup || runner.State == CatState.Charge) && runner.HoldTime >= 0.2f;
                if (holds) held++;
                StepOnline(holds ? new SimInput { Shove = true } : new SimInput { MoveX = Ease(runner.X - mine.X), MoveY = Ease(runner.Y + 1f - mine.Y) });

                mine = Online.World.GetCat(me);
                bool isRaw = mine.State == CatState.Charge && mine.HoldTime >= Online.World.Tuning.ChargeMinHold;
                bool isOn = Online.IsChargeReady;
                if (isRaw && !wasRaw) rawRises++;
                if (isOn && !wasOn) rises++;
                if (holds && (isRaw != wasRaw || isOn != wasOn)) trace.Append(" [").Append(held).Append(' ').Append(mine.State).Append(isRaw ? " 준비" : " -").Append(isOn ? " 화면" : " -").Append(']');
                wasRaw = isRaw;
                wasOn = isOn;
                if (i % 120 == 119) yield return null;
            }

            TestContext.WriteLine("[ready]" + trace);
            Assert.AreEqual(3, stage, "전제: 상대가 모으다 꺾고 놓았다." + trace);
            Assert.GreaterOrEqual(TakenBack.FindAll(e => e.Type == SimEventType.Hit && e.Target == me).Count, 1, "전제: 예측 세계에서 내가 맞았다가 물렸다." + trace);
            Assert.GreaterOrEqual(rawRises, 2, "전제: 예측 세계의 준비가 깜빡였다 (그대로 따르면 소리와 진동이 두 번이다)." + trace);
            Assert.AreEqual(1, rises, "준비의 가장자리가 한 번이 아니다." + trace);
            Assert.AreEqual(1, CountHeard("SFX_Charge_Ready"), "준비의 소리가 한 번이 아니다");
        }

        [UnityTest]
        public IEnumerator Hit_IsDrawnWhereItHappens_WhileCorrectionsAreEasedInBetween()
        {
            // 왕복 200 ms: 되감기가 상대의 자리를 자주 고친다. 그리기는 그 차이를 조금씩 갚아 미끄러지게 하되, 맞는 순간에는 갚던 것을 털어 제자리에 그린다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 200, Jitter = 0.02, Seed = 5u });
            Watch();
            int seen = 0;
            int hits = 0;
            int eased = 0;
            float farthest = 0f;
            for (int i = 0; Online.Stage != MatchStage.Result; i++)
            {
                Assert.Less(i, MaxTurnFrames * 2, "경기가 끝나지 않는다");
                StepOnline(MyHand());
                if (Online.Stage == MatchStage.Run && !Online.IsTurnOver)
                {
                    bool[] isHit = new bool[World.MaxCats];
                    for (; seen < Felt.Count; seen++)
                    {
                        SimEvent e = Felt[seen];
                        if (e.Type != SimEventType.Hit) continue;
                        hits++;
                        foreach (int cat in new[] { e.Actor, e.Target })
                        {
                            isHit[cat] = true;
                            Assert.Less(OffTheStep(cat), 1e-3f, "맞는 순간의 고양이 " + cat + " 가 제자리에 그려지지 않았다 (프레임 " + i + ")");
                        }
                    }

                    for (int cat = 0; cat < Online.World.CatCount; cat++)
                    {
                        float off = OffTheStep(cat);
                        farthest = Mathf.Max(farthest, off);
                        if (!isHit[cat] && off > 0.02f) eased++;
                    }
                }

                seen = Felt.Count;
                if (i % 120 == 119) yield return null;
            }

            Assert.Greater(hits, 5, "전제: 맞은 순간이 여럿 있었다");
            Assert.Greater(eased, 20, "전제: 되감기가 고친 자리를 미끄러지게 그린 프레임이 있었다");
            Assert.LessOrEqual(farthest, 1f, "한 걸음보다 멀리 고친 자리는 잇지 않고 바로 그린다");
            TestContext.WriteLine("[online-draw] 맞은 순간 " + hits + ", 미끄러지게 그린 프레임 " + eased + ", 가장 멀리 벗어난 거리 " + farthest.ToString("0.000"));
        }

        [UnityTest]
        public IEnumerator AlwaysResimulating_FeelsTheSameEvents_AndTheSameEdges()
        {
            var felt = new List<string>[] { new List<string>(), new List<string>() };
            var edges = new List<string>[] { new List<string>(), new List<string>() };
            long resimulated = 0;
            for (int run = 0; run < felt.Length; run++)
            {
                if (run == 1)
                {
                    Match.enabled = true;
                    yield return Tap(RematchButton);
                    yield return WaitForScene(SceneNames.Title);
                }

                // 왕복 120 ms: 예측 세계가 확정 세계를 서너 프레임 앞선다. 늘 다시 돌면 그 프레임들의 사건이 프레임마다 다시 나온다.
                yield return OpenOnline(new OnlineBedOptions { Seed = 33u, RoundTripMs = 120, AlwaysResimulates = run == 1 });
                Watch();
                bool wasReady = false;
                bool wasSlow = false;
                Func<SimInput> hand = () =>
                {
                    // 가끔 길게 쥐어 모아 친다: 기 모음이 준비되는 가장자리가 생긴다
                    SimInput input = ScriptedPlayer.Think(Match.State, out bool isPressing);
                    if (Bed.Frames % 300 < 80) input.Shove = true;
                    else if (isPressing) Match.PressShove();
                    if (Online.IsChargeReady && !wasReady) edges[run == 0 ? 0 : 1].Add("ready " + Bed.Frames);
                    if (Online.IsSlow && !wasSlow) edges[run == 0 ? 0 : 1].Add("slow " + Bed.Frames);
                    wasReady = Online.IsChargeReady;
                    wasSlow = Online.IsSlow;
                    return input;
                };
                int list = run;
                yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Result && Bed.Remote.Stage == MatchStage.Result, "결과", hand);
                foreach (SimEvent e in Felt) felt[list].Add(e.Type + " " + e.Actor + ">" + e.Target);
                AssertNothingFeltTwice();
                if (run == 1) resimulated = Online.Session.Stats.EventsMatched;
                yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            }

            Assert.Greater(resimulated, 100, "전제: 다시 돌며 같은 사건을 여러 번 만났다");
            Assert.Greater(felt[0].Count, 50, "전제: 사건이 여럿 있었다");
            Assert.IsTrue(edges[0].Exists(edge => edge.StartsWith("ready", StringComparison.Ordinal)), "전제: 기 모음이 준비된 적이 있다");
            CollectionAssert.AreEqual(felt[0], felt[1], "늘 다시 도는 판이 다른 느낌을 냈다");
            CollectionAssert.AreEqual(edges[0], edges[1], "늘 다시 도는 판의 가장자리가 다르다");
        }

        // 그려진 자리가 그 고양이의 앞 틱과 지금 틱의 자리를 잇는 선분에서 벗어난 거리: 0 이면 되감기가 고친 것을 갚고 있지 않다
        private static float OffTheStep(int cat)
        {
            World world = Online.World;
            CatSnapshot before = world.Observe(cat, 1);
            var a = new Vector2(before.X, before.Y);
            var b = new Vector2(world.GetCat(cat).X, world.GetCat(cat).Y);
            var drawn = new Vector2(Online.DrawX(cat), Online.DrawY(cat));
            Vector2 along = b - a;
            float t = along.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(drawn - a, along) / along.sqrMagnitude) : 0f;
            return Vector2.Distance(drawn, a + along * t);
        }

        // 입력이 몇 프레임 늦게 듣는 판에서 그 자리에 서는 손: 남은 거리에 느슨하게 비례해 민다 (세게 밀면 지나쳤다 돌아오기를 되풀이한다)
        private static float Ease(float left)
        {
            return Mathf.Clamp(left * 1.5f, -1f, 1f);
        }

        // 왕복 200 ms 의 판에서 나는 막는 쪽이고 둘 다 가만히 서 있다: 내 고양이를 건드리는 것이 없다
        private IEnumerator OpenStanding()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 200, RunsFirst = false, Item = ItemKind.None });
            Bed.RemoteHand = _ => default;
            Watch();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 30, "전반의 달리기", () => default);
            Assert.AreEqual(CatState.Free, Online.World.GetCat(Online.PlayerCat).State, "전제: 서 있다");
            Assert.AreEqual(0, CountFelt(SimEventType.ShoveStart, Online.PlayerCat), "전제: 아직 누른 적이 없다");
            Heard.Clear();
        }

        // 전반에 내가 조금만 달리고 서서 시간을 다 쓴다. 후반의 달리기가 시작할 때까지 간다.
        private IEnumerator PlayFirstHalfShort(bool stepsAside)
        {
            bool hasRun = false;
            yield return PlayOnlineUntil(() => Online.Half == 1 && Online.Stage == MatchStage.Run, "후반의 달리기", () =>
            {
                if (Online.Half == 1 && stepsAside && Online.Stage == MatchStage.Prep)
                {
                    // 후반의 준비 시간: 막는 내 고양이가 옆 벽 쪽으로 비켜 선다
                    World world = Online.World;
                    float side = world.Runner.X > 0f ? -1f : 1f;
                    return new SimInput { MoveX = Ease(world.Runner.X + side * 3f - world.GetCat(Blocker).X) };
                }

                if (Online.Half != 0 || Online.Stage != MatchStage.Run) return default;
                hasRun |= Online.World.Runner.Y >= FirstRunLength;
                return hasRun ? default : new SimInput { MoveY = 1f };
            });
            Assert.Less(Online.World.Challenge.Progress * Online.World.Course.Length, 20f, "전제: 넘어야 할 기록선이 출발선 가까이에 있다");
        }
    }
}
