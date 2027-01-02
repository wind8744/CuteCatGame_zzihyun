#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Settings;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>Game 씬의 판을 손가락으로: 다섯 판을 처음부터 끝까지, 그리고 샷이 되면 안 되는 손가락들 (허브 §5).</summary>
    public sealed class MatchTouchTests : MatchTestBase
    {
        private static readonly Vector2 s_nowhere = new Vector2(585f, 1500f);

        // 막 선 단추는 두세 프레임 뒤부터 눌린다
        private const int SettleFrames = 3;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Match_PlayedByFinger_GoesToTheEnd([Values(9, 10, 11, 12, 1, 2, 3, 4, 5, 6)] int hour)
        {
            yield return OpenMatch(hour, 5);
            PoolBot mind = MindOf(Play);
            int shots = 0;
            while (true)
            {
                yield return WaitForMe();
                if (Play.Stage == PlayStage.Over) break;
                if (Play.Stage == PlayStage.Aim) shots++;
                yield return Decide(mind);
            }

            PoolMatch match = Play.Match;
            // 마지막 샷이 둘을 얻으면 (바로 넣고 앞발도) 다섯을 넘어 끝난다
            Assert.GreaterOrEqual(match.ScoreOf(match.Winner), match.Setup.Rack.Target);
            Assert.Less(match.ScoreOf(1 - match.Winner), match.Setup.Rack.Target);
            Assert.AreEqual(match.ScoreOf(0), Play.ScoreOf(0), "보이는 점수가 규칙의 점수와 다르다");
            Assert.AreEqual(match.ScoreOf(1), Play.ScoreOf(1));
            Assert.AreEqual(shots, Services.Get<ShotLog>().Notes.Count, "샷의 기록이 빠졌다");
            TestContext.WriteLine("샷 " + match.ShotCount + ", 이긴 쪽 " + match.Winner + ", 점수 " + match.ScoreOf(0) + ":" + match.ScoreOf(1));

            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            Assert.AreEqual(1 - match.Winner, Services.Get<NightBook>().First, "진 쪽이 먼저 쳐야 한다");

            // 이겨서 밤이 나아갔으면 "다음 시각" 이 선다 (NightFlowTests 가 따라간다). 아니면 그 자리에서 다시 친다.
            if (GameObject.Find("AgainButton") == null) yield break;
            MatchPlay last = Play;
            for (int i = 0; i < SettleFrames; i++) yield return null;
            yield return TapButton("AgainButton");
            yield return WaitUntil(() => Play != null && Play != last, "다음 판");
            Assert.AreEqual(1 - match.Winner, Play.Match.Shooter, "진 쪽이 먼저 쳐야 한다");
        }

        [UnityTest]
        public IEnumerator Shot_AfterLettingGo_MovesTheBallWithinTwoFrames()
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            Play.BallAt(BallSet.Cue, out double x, out double y);
            yield return Pull(0.5);
            Vector2 end = PullPixel(0.5);
            InputSystem.QueueStateEvent(Screen(), new TouchState { touchId = Thumb, phase = TouchPhase.Ended, position = end });
            int frames = 0;
            bool hasMoved = false;
            while (!hasMoved && frames < 10)
            {
                yield return null;
                frames++;
                Play.BallAt(BallSet.Cue, out double nowX, out double nowY);
                hasMoved = nowX != x || nowY != y;
            }

            TestContext.WriteLine("입력에서 공이 움직이기까지 " + frames + " 프레임");
            Assert.LessOrEqual(frames, 2);
        }

        [UnityTest]
        public IEnumerator Aim_WhilePullingAndOnRelease_StaysExactlyWhereItWas()
        {
            Shake = 1.5f;
            yield return OpenMatch(10);
            yield return WaitForStage(PlayStage.Aim);
            yield return TurnBy(17.0);
            double x = Play.AimX;
            double y = Play.AimY;
            yield return Pull(0.7);
            Assert.AreEqual(x, Play.AimX);
            Assert.AreEqual(y, Play.AimY);
            yield return LetGo(0.7);
            Assert.AreEqual(PlayStage.Roll, Play.Stage);
            Assert.AreEqual(x, Play.AimX);
            Assert.AreEqual(y, Play.AimY);
        }

        [UnityTest]
        public IEnumerator Aim_FingerSlipsAsItLifts_KeepsTheAim()
        {
            yield return OpenMatch(10);
            yield return WaitForStage(PlayStage.Aim);
            Vector2 cue = CuePixel();
            float far = 130f * Layout.PixelsPerPoint;
            yield return Touch(TouchPhase.Began, cue + new Vector2(0f, far));
            yield return Touch(TouchPhase.Moved, cue + new Vector2(far * 0.7f, far * 0.7f));
            yield return Hold(cue + new Vector2(far * 0.7f, far * 0.7f));
            double x = Play.AimX;
            double y = Play.AimY;
            yield return Touch(TouchPhase.Moved, cue + new Vector2(far * 0.7f + 9f, far * 0.7f - 9f));
            Assert.Greater(Math.Abs(DegreesTo(x, y)), 0.1, "미끄러짐이 아무 일도 하지 않으면 이 시험은 뜻이 없다");
            yield return Touch(TouchPhase.Ended, cue + new Vector2(far * 0.7f + 9f, far * 0.7f - 9f));
            Assert.Less(Math.Abs(DegreesTo(x, y)), 1e-6);
        }

        [UnityTest]
        public IEnumerator Band_PushedBackBelowTheCancelMark_DoesNotShoot()
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Pull(0.6);
            yield return Touch(TouchPhase.Moved, PullPixel(0.02));
            yield return Hold(PullPixel(0.02));
            yield return Touch(TouchPhase.Ended, PullPixel(0.02));
            yield return null;
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
            Assert.AreEqual(0, Play.Match.ShotCount);
        }

        [UnityTest]
        public IEnumerator SecondFinger_WhileTheFirstAims_CannotShoot()
        {
            const int Other = 2;
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Touch(TouchPhase.Began, s_nowhere);
            yield return Touch(TouchPhase.Moved, s_nowhere + Vector2.right * 90f);
            double x = Play.AimX;
            yield return Touch(TouchPhase.Began, KnobPixel(), Other);
            yield return Touch(TouchPhase.Moved, PullPixel(0.8), Other);
            yield return Touch(TouchPhase.Ended, PullPixel(0.8), Other);
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
            Assert.AreEqual(x, Play.AimX);
            Assert.AreEqual(0.0, Table.Hand.Power);
            yield return Touch(TouchPhase.Ended, s_nowhere + Vector2.right * 90f);
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
        }

        [UnityTest]
        public IEnumerator CanceledTouch_OrLostFocus_DoesNotShoot([Values] bool isFocus)
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Pull(0.7);
            if (isFocus) UnityEngine.Object.FindAnyObjectByType<TouchPad>().SendMessage("OnApplicationFocus", false);
            yield return Touch(isFocus ? TouchPhase.Ended : TouchPhase.Canceled, PullPixel(0.7));
            yield return null;
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
            Assert.AreEqual(0, Play.Match.ShotCount);
            Assert.IsFalse(Table.Hand.IsPulling);
        }

        [UnityTest]
        public IEnumerator FingerHeldAcrossStages_DoesNothingInTheNextOne()
        {
            // 내가 치고, 구르는 동안 띠 위를 누른 채로 다음 결정까지 간다
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Pull(0.1);
            yield return LetGo(0.1);
            yield return Touch(TouchPhase.Began, KnobPixel());
            yield return WaitForMe();
            PlayStage stage = Play.Stage;
            int shots = Play.Match.ShotCount;
            int seat = Play.Match.SeatOf(0);
            yield return Touch(TouchPhase.Moved, PullPixel(0.8));
            yield return Hold(SeatPixel(5));
            Assert.AreEqual(PoolMatch.NoSeat, Play.HeldSeat);
            yield return Touch(TouchPhase.Ended, SeatPixel(5));
            yield return null;
            Assert.AreEqual(stage, Play.Stage);
            Assert.AreEqual(shots, Play.Match.ShotCount);
            Assert.AreEqual(seat, Play.Match.SeatOf(0));
        }

        [UnityTest]
        public IEnumerator Seat_SlidOffTheHoles_IsNotTaken()
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Pull(0.1);
            yield return LetGo(0.1);
            yield return WaitForStage(PlayStage.Seat);
            yield return Touch(TouchPhase.Began, SeatPixel(5));
            Assert.AreEqual(5, Play.HeldSeat);
            yield return Touch(TouchPhase.Moved, SeatPixel(0));
            Assert.AreEqual(0, Play.HeldSeat, "다른 자리로 미끄러지면 그 자리다");
            yield return Touch(TouchPhase.Moved, s_nowhere);
            Assert.AreEqual(PoolMatch.NoSeat, Play.HeldSeat);
            yield return Touch(TouchPhase.Ended, s_nowhere);
            Assert.AreEqual(PlayStage.Seat, Play.Stage);
            Assert.AreEqual(1, Play.Match.SeatOf(0));
            yield return Sit(4);
            Assert.AreEqual(PlayStage.Seat, Play.Stage, "상대가 앉은 구멍에는 못 앉는다");
            yield return Sit(1);
            Assert.AreEqual(PlayStage.RivalThink, Play.Stage, "지금 자리도 한 번에 고른다");
        }

        [UnityTest]
        public IEnumerator Tap_OnABall_AimsAtItsMiddle_AndOnACat_OnlyLooks()
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            Vector2 ball = BallPixel(3) + new Vector2(20f, -14f);
            yield return Touch(TouchPhase.Began, ball);
            yield return Touch(TouchPhase.Ended, ball);
            BallSet balls = Play.Match.Balls;
            Assert.Less(Math.Abs(DegreesTo(balls.X(3) - balls.X(0), balls.Y(3) - balls.Y(0))), 1e-6);
            double x = Play.AimX;
            yield return Sit(1);
            Assert.AreEqual(x, Play.AimX);
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
        }

        [UnityTest]
        public IEnumerator Mouse_DoesTheSame()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>("PoolTestMouse");
            try
            {
                yield return OpenMatch(9);
                yield return WaitForStage(PlayStage.Aim);
                double x = Play.AimX;
                Vector2 cue = CuePixel();
                yield return Drag(mouse, cue + new Vector2(0f, 400f), cue + new Vector2(300f, 300f));
                Assert.AreNotEqual(x, Play.AimX, "마우스로 겨누지 못한다");
                yield return Drag(mouse, KnobPixel(), PullPixel(0.1));
                Assert.AreEqual(1, Play.Match.ShotCount, "마우스로 치지 못한다");
                yield return WaitForStage(PlayStage.Seat);
                yield return Drag(mouse, SeatPixel(0), SeatPixel(0));
                Assert.AreEqual(0, Play.Match.SeatOf(0), "마우스로 앉지 못한다");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Frames_OfAWholeMatch_AllocateNothing([Values(11, 2, 3, 5, 6)] int hour, [Values(5, 6, 8)] int seed)
        {
            yield return OpenMatch(hour, (ulong)seed);
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            Table.Happened += moment => allocations.LastMoment = moment.Kind;
            yield return WaitForStage(PlayStage.Aim);
            PoolBot mind = MindOf(Play);
            CueCatWarmUp.Once(TablePlan.Of(Play.Setup.Table), Table.Shapes);

            // 첫 샷은 JIT 와 소리의 준비가 섞인다. 둘째 결정부터 잰다.
            yield return Decide(mind);
            yield return WaitForMe();
            allocations.IsOn = true;
            for (int i = 0; i < 12 && Play.Stage != PlayStage.Over; i++)
            {
                yield return Decide(mind);

                // 판이 끝나는 프레임에는 저장과 글이 있다. 구르는 동안과 겨누는 동안만 잰다.
                yield return WaitUntil(() => Play.Match.Phase == MatchPhase.Over || Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat, "내 차례");
                if (Play.Match.Phase == MatchPhase.Over) break;
            }

            allocations.IsOn = false;
            TestContext.WriteLine(allocations.Report);
            Assert.Greater(allocations.Frames, 200);
            Assert.AreEqual(0, allocations.Count, allocations.Report);
            Assert.Greater(allocations.SaveCount, 0, "저장하는 프레임을 가려내지 못했다");

            // 저장은 글을 만들고 파일을 쓰느라 할당한다. 한 번에 드는 것이 판이 길어져도 불어나지 않는지 본다.
            const int MostPerSave = 1200;
            Assert.Less(allocations.SaveCount / allocations.Saves, MostPerSave, allocations.SaveCount + " / " + allocations.Saves);
        }

        [UnityTest]
        public IEnumerator FrameAllocations_WhenAScriptAllocates_CountsIt()
        {
            // 위의 0 이 도구가 눈먼 탓이 아님을 보인다
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            allocations.gameObject.AddComponent<Litterer>();
            allocations.IsOn = true;
            for (int i = 0; i < 10; i++) yield return null;
            allocations.IsOn = false;
            Assert.GreaterOrEqual(allocations.Count, 8, allocations.Report);
        }

        /// <summary>재기 전에 고양이를 뛰게 하는 것 (CueCatWarmUp) 이 되풀이하는 할당을 가리지 않는다: 둘째부터는 0 이다.</summary>
        [UnityTest]
        public IEnumerator CueCat_RunningEveryWayAgain_AllocatesNothing()
        {
            yield return OpenMatch(9);
            var warm = new CueCatWarmUp(TablePlan.Of(Play.Setup.Table), Table.Shapes);
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            warm.Run();
            recorder.enabled = false;
            int first = recorder.sampleBlockCount;
            recorder.enabled = true;
            warm.Run();
            recorder.enabled = false;
            int again = recorder.sampleBlockCount;
            recorder.CollectFromAllThreads();
            warm.Clear();
            TestContext.WriteLine("처음 " + first + ", 둘째 " + again);
            Assert.AreEqual(0, again);
        }

        [UnityTest]
        public IEnumerator FrameAllocations_WhileAnotherThreadAllocates_CountsOnlyOurs()
        {
            // 상대는 다른 스레드에서 생각하며 할당한다. 그것이 우리 프레임의 것으로 새면 위의 0 이 가끔 깨진다.
            const int Frames = 3000;
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            bool isOver = false;
            object kept = null;
            var thought = Task.Run(() =>
            {
                while (!Volatile.Read(ref isOver)) kept = new object();
            });
            allocations.IsOn = true;
            for (int i = 0; i < Frames; i++) yield return null;
            allocations.IsOn = false;
            Volatile.Write(ref isOver, true);
            thought.Wait();
            Assert.IsNotNull(kept);
            Assert.AreEqual(0, allocations.Count, allocations.Report);
        }

        [UnityTest]
        public IEnumerator Layout_OnEveryAspect_FitsAndIsBigEnoughToTouch([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            yield return OpenMatch(10, 5, size.x, size.y);
            PoolTable table = Play.Setup.Table;
            Rect safe = Layout.Safe;
            float board = safe.yMax - TableLayout.BoardHeight * Layout.PixelsPerPoint;
            float slack = Layout.PixelsPerPoint;
            for (int i = 0; i < table.PocketCount; i++)
            {
                // 고양이는 어느 구멍에 앉아도 화면 안이고 칠판과 띠를 넘지 않는다. 가장 키 큰 고양이로 잰다.
                const float CatHeight = TableLookTests.TallestCat;
                Rect window = SeatSpot.Window(table, i, CatHeight);
                Vector2 low = Layout.ToPixel(window.xMin, window.yMin);
                Vector2 high = Layout.ToPixel(window.xMax, window.yMin + CatHeight + SeatSpot.Crane);
                Assert.GreaterOrEqual(low.x, safe.xMin - slack, "구멍 " + i);
                Assert.LessOrEqual(high.x, safe.xMax + slack, "구멍 " + i);
                Assert.GreaterOrEqual(low.y, Layout.BandTop - slack, "구멍 " + i);
                Assert.LessOrEqual(high.y, board + slack, "구멍 " + i);

                // 이웃한 구멍의 한가운데보다 넓게 누를 수 있다
                for (int k = 0; k < i; k++) Assert.Greater((SeatPixel(i) - SeatPixel(k)).magnitude, 44f * Layout.PixelsPerPoint);
            }

            Assert.GreaterOrEqual(Table.Feel.TouchRadius * 2f, 44f);
            Assert.GreaterOrEqual(TableLayout.BandHeight, 44f);
            Assert.GreaterOrEqual(Layout.Band.xMin, safe.xMin);
            Assert.LessOrEqual(Layout.Band.xMax, safe.xMax);
        }

        private sealed class Litterer : MonoBehaviour
        {
            private byte[] _litter;

            private void Update()
            {
                _litter = new byte[64];
            }
        }

        private static Touchscreen Screen() => (Touchscreen)InputSystem.GetDevice("PoolTestTouch");

        private static IEnumerator Drag(Mouse mouse, Vector2 from, Vector2 to)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = from });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = from }.WithButton(MouseButton.Left));
            yield return null;
            const int Steps = 5;
            for (int i = 1; i <= Steps; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.Lerp(from, to, (float)i / Steps) }.WithButton(MouseButton.Left));
                yield return null;
            }

            double until = Time.unscaledTimeAsDouble + 0.09;
            while (Time.unscaledTimeAsDouble < until) yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = to });
            yield return null;
            yield return null;
        }

        /// <summary>자리 고르기: 0.5초 넘게 누른 것은 미리 본 것이다. 짧게 톡 해야 앉는다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Seat_HeldLong_OnlyLooks_AndATapSits([Values("night", "hard", "problem", "duo")] string kind)
        {
            PassTheFirstRun();
            if (kind == "duo")
            {
                yield return OpenDuo(10);
            }
            else if (kind == "problem")
            {
                WinUntil(10);
                yield return OpenGame();
                yield return Press("PlayButton");
            }
            else
            {
                yield return OpenGame();
                Assert.IsTrue(Night.Open(10, 7, kind == "hard"));
            }

            yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat);
            yield return null;
            Assert.AreEqual((kind == "problem", kind == "duo", kind == "hard"), (Play.Problem != null, Play.IsDuo, Table.IsHard), "전제");
            int turn = Play.Turn;
            int before = Play.SeatOf(turn);
            for (int hole = 0; hole < Play.Setup.Table.PocketCount; hole++)
            {
                if (!Play.Match.CanSit(hole)) continue;
                yield return PeekFrom(hole);
                yield return null;
                Assert.AreEqual(PlayStage.Seat, Play.Stage, hole + "번을 보기만 했는데 앉았다");
                Assert.AreEqual(PoolMatch.NoSeat, Play.HeldSeat, "떼면 미리보기가 걷힌다");
                Assert.AreEqual(before, Play.SeatOf(turn));
            }

            int free = 0;
            while (!Play.Match.CanSit(free) || free == before) free++;
            yield return Sit(free);
            Assert.AreNotEqual(PlayStage.Seat, Play.Stage);
            Assert.AreEqual(free, Play.SeatOf(turn));
        }

        /// <summary>당기다가 띠의 위나 아래로 벗어나면 취소되고, 앞발이 흐려지고, 돌아오면 다시 살아난다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Band_PulledAstray_IsCalledOffUntilItComesBack([Values] bool isLeftHanded, [Values] bool isBelow)
        {
            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            var knob = GameObject.Find("BandKnob").GetComponent<SpriteRenderer>();
            Vector2 pulled = PullPixel(0.7);
            float edge = isBelow ? Layout.StrayBottom(60f) : Layout.StrayTop(60f);
            Vector2 inside = new Vector2(pulled.x, edge + (isBelow ? 3f : -3f));
            Vector2 outside = new Vector2(pulled.x, edge + (isBelow ? -3f : 3f));

            yield return Pull(0.7);
            yield return Hold(inside);
            yield return null;
            Assert.IsFalse(Table.Hand.IsCalledOff, "아직 벗어나지 않았다");
            Assert.AreEqual(1f, knob.color.a, 0.01f);
            yield return Hold(outside);
            yield return null;
            Assert.IsTrue(Table.Hand.IsCalledOff);
            Assert.Less(knob.color.a, 0.5f, "안 쳐진다는 것이 보이지 않는다");
            yield return Hold(pulled);
            yield return null;
            Assert.IsFalse(Table.Hand.IsCalledOff, "돌아오면 살아난다");
            Assert.AreEqual(1f, knob.color.a, 0.01f);
            Assert.AreEqual(0.7, Table.Hand.Power, 0.01);

            yield return Hold(outside);
            yield return Touch(TouchPhase.Ended, outside);
            yield return null;
            Assert.AreEqual((PlayStage.Aim, 0), (Play.Stage, Play.Match.ShotCount), "벗어난 데서 놓았는데 쳤다");
            Assert.IsFalse(Table.Hand.IsPulling);

            yield return Pull(0.7);
            yield return Hold(outside);
            yield return Hold(pulled);
            yield return LetGo(0.7);
            Assert.AreEqual(1, Play.Match.ShotCount, "돌아와 놓은 것은 샷이다");
        }

        /// <summary>안전 영역 아래에서 시작한 누름은 폰의 것이다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Band_PressedOnTheHomeBar_IsNotGripped([Values] bool isLeftHanded)
        {
            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            Assert.Greater(Layout.Safe.yMin, 0f, "전제: 홈 막대가 있는 폰");
            var start = new Vector2(KnobPixel().x, Layout.Safe.yMin - 2f);
            yield return Touch(TouchPhase.Began, start);
            yield return Hold(PullPixel(0.8));
            Assert.IsFalse(Table.Hand.IsPulling);
            Assert.AreEqual(0.0, Table.Hand.Power);
            yield return Touch(TouchPhase.Ended, PullPixel(0.8));
            yield return null;
            Assert.AreEqual((PlayStage.Aim, 0), (Play.Stage, Play.Match.ShotCount));

            // 바로 위에서 시작한 것은 띠다
            yield return Touch(TouchPhase.Began, new Vector2(start.x, Layout.Safe.yMin + 2f));
            yield return Hold(PullPixel(0.8));
            Assert.IsTrue(Table.Hand.IsPulling);
            yield return Touch(TouchPhase.Canceled, PullPixel(0.8));
        }
    }
}
#endif
