#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>진짜 입력(가상 터치와 마우스)이 톡과 덮치기가 되는 길 (허브 §5, §6.3, §11).</summary>
    public sealed class HoleInputTests : HoleSceneTestBase
    {
        // 두 번째 홀에서 옆 벽으로 치는 톡: 고양이가 따라잡을 만큼 길다
        private const double LongDegrees = 140.0;
        private const double LongRange = 10.4;

        // 공이 들어간 뒤 누름을 듣기 시작하고(0.3), 결과 띠는 아직(0.45)인 때 (초)
        private const float AfterDeafTime = 0.36f;
        private const int FramesPerSecond = 60;

        // 취소 거리를 막 넘지만 아직 단추 위인 자리 (mm)
        private static Vector2 OverTheButton => new Vector2(-3.4f, 0f);

        [TearDown]
        public void RestoreFrameRate()
        {
            Time.captureFramerate = 0;
        }

        [UnityTest]
        public IEnumerator Pull_Released_RollsExactlyWhereTheDotsWere()
        {
            yield return LoadHole(2);
            Vector2 pull = PullFor(LongDegrees, LongRange);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.IsTrue(Play.HasShot);
            ShotPreview preview = Play.Preview;
            var dots = new Vector2[preview.VisibleTicks + 1];
            for (int tick = 0; tick < dots.Length; tick++) dots[tick] = new Vector2((float)preview.BallAt(tick).X, (float)preview.BallAt(tick).Y);

            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(1, Play.Session.Strokes);
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Assert.Greater(dots.Length, 60);
            for (int tick = 0; tick < dots.Length; tick++)
            {
                Assert.AreEqual(dots[tick], new Vector2((float)Stroke.BallAt(tick).X, (float)Stroke.BallAt(tick).Y), "틱 " + tick);
            }
        }

        [UnityTest]
        public IEnumerator Pull_BroughtBackUnderThreeMillimeters_IsCanceled()
        {
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -15f));
            Assert.IsTrue(Play.HasShot);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -2.8f));
            Assert.IsFalse(Play.HasShot);
            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -2.8f));

            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.IsFalse(Play.IsHeld);
        }

        [UnityTest]
        public IEnumerator Release_WithASlip_KeepsTheAimBeforeIt()
        {
            yield return LoadHole(1);
            var pull = new Vector2(-6f, -10f);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            ShotInput aimed = Play.Shot;
            yield return new WaitForSecondsRealtime(0.15f);
            yield return Touch(First, TouchPhase.Moved, pull + new Vector2(0.4f, 0f));
            Assert.AreNotEqual(aimed, Play.Shot);
            yield return Touch(First, TouchPhase.Ended, pull + new Vector2(0.4f, 0.2f));

            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.AreEqual(aimed, Play.Shot);
        }

        [UnityTest]
        public IEnumerator SecondFinger_WhileAiming_IsIgnored()
        {
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -12f));
            ShotInput aimed = Play.Shot;
            yield return Touch(Second, TouchPhase.Began, new Vector2(10f, 10f));
            yield return Touch(Second, TouchPhase.Moved, new Vector2(-15f, 5f));
            yield return Touch(Second, TouchPhase.Ended, new Vector2(-15f, 5f));
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.AreEqual(aimed, Play.Shot);

            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -12f));
            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.AreEqual(aimed, Play.Shot);
        }

        [UnityTest]
        public IEnumerator CanceledTouch_WhileAiming_DoesNotTap()
        {
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -12f));
            yield return Touch(First, TouchPhase.Canceled, new Vector2(0f, -12f));

            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.IsFalse(Play.IsHeld);
        }

        [UnityTest]
        public IEnumerator Mouse_PulledAndReleased_Taps()
        {
            yield return LoadHole(1);
            yield return MoveMouse(Vector2.zero, false);
            yield return MoveMouse(Vector2.zero, true);
            yield return MoveMouse(new Vector2(0f, -12f), true);
            Assert.IsTrue(Play.HasShot);
            yield return MoveMouse(new Vector2(0f, -12f), false);

            Assert.AreEqual(1, Play.Session.Strokes);
        }

        [UnityTest]
        public IEnumerator PressEarly_WhenInReach_SlowsDownAndCatchesOnRelease()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.IsTrue(Play.IsPouncing);
            Assert.IsFalse(Play.HasPounceTrack);
            Assert.AreEqual(1f, Play.TimeScale);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return null;
            Assert.AreEqual(0.4f, Play.TimeScale, "누르기만 했다");
            Assert.IsTrue(Play.HasPounceTrack);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            Assert.AreEqual(0.2f, Play.TimeScale, "당기기 시작했다");

            yield return Touch(First, TouchPhase.Moved, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            Assert.IsTrue(Stroke.HasPounced);
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.IsFalse(Play.Session.IsHoled);
        }

        [UnityTest]
        public IEnumerator Restart_WhilePouncing_IsReadyAtOnceAndForgetsTheFinger()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(8f, 0f));
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            float pressed = Time.realtimeSinceStartup;
            yield return TapButton("RestartButton");
            Assert.Less(Time.realtimeSinceStartup - pressed, 0.5f);
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.IsTrue(Play.Session.CanTap);
            Assert.Greater(Play.Trail.Count, 1, "지난번 길이 남는다");

            // 쥐고 있던 손가락은 더 듣지 않는다
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -15f));
            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -15f));
            Assert.AreEqual(0, Play.Session.Strokes);

            yield return Pull(new Vector2(0f, -10f));
            Assert.AreEqual(1, Play.Session.Strokes);
        }

        [UnityTest]
        public IEnumerator RestartButton_PressedShortly_RestartsEvenWithASmallSlip([Values(0f, 2.5f)] float slip)
        {
            yield return LoadHole(1);
            yield return RollOnce();
            Vector2 button = StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-slip, 0f));
            Assert.IsFalse(Play.IsHeld);
            yield return Touch(First, TouchPhase.Ended, new Vector2(-slip, 0f));
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.AreEqual(button, Middle);
        }

        /// <summary>엄지가 쉬던 구석에서 바로 당겼다: 처음 누른 자리에서 당긴 것과 똑같이 나가고, 판은 되돌아가지 않는다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_IsAPullFromWhereItWasPressed()
        {
            var pull = new Vector2(-10f, 9f);
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            ShotInput plain = Play.Shot;
            yield return Touch(First, TouchPhase.Moved, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            yield return RollOnce();

            StartOn("RestartButton");
            var pad = Object.FindAnyObjectByType<AimPad>();
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.IsFalse(pad.IsHeld, "아직 단추다");
            yield return Touch(First, TouchPhase.Moved, new Vector2(-3.2f, 0f));
            Assert.IsTrue(Play.IsAiming);
            Assert.Less(Vector2.Distance(Middle, pad.Origin), 0.01f);
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.AreEqual(plain, Play.Shot);
            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(2, Play.Session.Strokes, "당김이 다시 하기가 되었다");
            Assert.IsTrue(Play.Session.IsRolling);
        }

        /// <summary>넘겨받은 뒤 처음 자리로 돌아와 떼면 당김의 취소다. 단추 위에서 뗐어도 다시 하기가 아니다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_BroughtBack_IsNeitherATapNorARestart()
        {
            yield return LoadHole(1);
            yield return RollOnce();
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-10f, 9f));
            yield return Touch(First, TouchPhase.Moved, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.IsFalse(Play.IsHeld);
        }

        [UnityTest]
        public IEnumerator PullFromTheRestartButton_WhileRolling_IsAPounce()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            Assert.IsTrue(Play.IsPouncing);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            Assert.IsTrue(Stroke.HasPounced);
            Assert.AreEqual(1, Play.Session.Strokes);
        }

        /// <summary>다른 손가락이 겨누는 동안 단추에서 끈 손가락은 그 겨눔을 빼앗지 않는다. 겨누던 손가락이 떨어진 뒤에도 그 누름은 당김이 되지 않는다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_WhileAnotherFingerAims_LeavesTheAimAlone()
        {
            var pull = new Vector2(0f, -12f);
            yield return LoadHole(1);
            Vector2 middle = Middle;
            Vector2 button = PixelOf(GameObject.Find("RestartButton"));
            Vector2 away = button + new Vector2(-12f, 12f) * Runner.PixelsPerMillimeter;
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            ShotInput aimed = Play.Shot;
            yield return TouchAt(Second, TouchPhase.Began, button);
            yield return TouchAt(Second, TouchPhase.Moved, away);
            Assert.AreEqual(aimed, Play.Shot);
            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(1, Play.Session.Strokes);
            yield return TouchAt(Second, TouchPhase.Moved, away + Vector2.up);
            Assert.IsFalse(Play.IsHeld, "덮치기로 바뀌었다");
            yield return TouchAt(Second, TouchPhase.Ended, away);
            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.IsFalse(Stroke.HasPounced);
            Assert.AreEqual(middle, Middle);
        }

        /// <summary>한 프레임에 튕긴 당김이다: 모듈은 떼는 프레임의 움직임을 끌기로 알리지 않는다. 단추 위에서 떼든 밖에서 떼든 톡이다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_FlickedInOneFrame_IsATap([Values(true, false)] bool endsOnTheButton)
        {
            Vector2 flick = endsOnTheButton ? OverTheButton : new Vector2(-10f, 9f);
            yield return LoadHole(1);
            yield return RollOnce();
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, flick);
            Assert.AreEqual(2, Play.Session.Strokes);
            Assert.IsTrue(Play.Session.IsRolling);
            Assert.IsFalse(Play.IsHeld);
        }

        /// <summary>넘길 수 없는 끌기는 당김도 단추도 아니다. 단추 위에서 떼어도 판이 되돌아가지 않고, 겨누던 손가락은 그대로다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_WhileAnotherFingerAims_ReleasedOnTheButton_DoesNothing([Values(false, true)] bool inOneFrame)
        {
            var pull = new Vector2(0f, -12f);
            yield return LoadHole(1);
            yield return RollOnce();
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            ShotInput aimed = Play.Shot;
            Vector2 button = PixelOf(GameObject.Find("RestartButton"));
            Vector2 away = button + OverTheButton * Runner.PixelsPerMillimeter;
            yield return TouchAt(Second, TouchPhase.Began, button);
            if (!inOneFrame) yield return TouchAt(Second, TouchPhase.Moved, away);
            yield return TouchAt(Second, TouchPhase.Ended, away);
            Assert.AreEqual(1, Play.Session.Strokes, "다시 하기가 되었다");
            Assert.IsTrue(Play.IsAiming);
            Assert.AreEqual(aimed, Play.Shot);
            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(2, Play.Session.Strokes);
        }

        /// <summary>단추에 댄 채 멈췄다 이어 하거나 판을 되돌리면 그 손가락은 지난 판의 것이다.</summary>
        [UnityTest]
        public IEnumerator FingerOnTheRestartButton_AcrossAPauseOrARestart_NeitherAimsNorRestarts([Values("pause", "restart")] string how)
        {
            yield return LoadHole(1);
            yield return RollOnce();
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            if (how == "pause")
            {
                yield return TapButton("PauseButton");
                yield return TapButton("ResumeButton");
                Assert.IsFalse(Game.IsPaused, "전제");
            }
            else
            {
                Runner.Restart();
                yield return RollOnce();
            }

            yield return DragWithoutEffect(1);
        }

        [UnityTest]
        public IEnumerator FingerOnTheRestartButton_WhenTheHoleIsLeftForLater_DoesNotAimOnTheNextHole()
        {
            yield return LoadHole(1);
            yield return TapUntilLater();
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return TapButton("LaterButton");
            Assert.AreEqual(2, Game.HoleNumber, "전제");
            yield return DragWithoutEffect(0);
        }

        /// <summary>공이 들어간 뒤 단추에서 당기면 넘기는 도중에 결과 띠가 올라와 단추가 꺼진다. 다음 홀에서는 다른 손가락도 단추에서 당길 수 있다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheRestartButton_AfterTheBallIsIn_LeavesTheButtonFreshOnTheNextHole()
        {
            const int Third = 3;
            var pull = new Vector2(-10f, 9f);
            yield return LoadHole(1);
            var band = Object.FindAnyObjectByType<ResultBand>(FindObjectsInactive.Include);
            GameObject button = GameObject.Find("RestartButton");
            StartOn("RestartButton");

            // 틈이 0.15초라 프레임의 길이를 못 박는다
            Time.captureFramerate = FramesPerSecond;
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            Assert.IsTrue(Play.Session.IsHoled, "전제");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return new WaitForSeconds(AfterDeafTime);
            Assert.IsFalse(band.IsShown, "전제: 띠가 저절로 올라오기 전이다");
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.IsTrue(band.IsShown, "전제: 당김이 띠를 부른다");
            Assert.IsFalse(button.activeInHierarchy, "전제: 단추가 꺼졌다");
            yield return Touch(First, TouchPhase.Ended, pull);
            Game.Open(2);
            yield return null;

            StartOn("RestartButton");
            yield return Touch(Third, TouchPhase.Began, Vector2.zero);
            yield return Touch(Third, TouchPhase.Moved, pull);
            Assert.IsTrue(Play.IsAiming, "단추가 앞 홀의 손가락을 기다린다");
            yield return Touch(Third, TouchPhase.Ended, pull);
            Assert.AreEqual(1, Play.Session.Strokes);
        }

        /// <summary>"나중에" 에서 당기면 내려갔던 글자도 단추와 함께 올라온다.</summary>
        [UnityTest]
        public IEnumerator PullFromTheLaterButton_LiftsItsLabelAgain()
        {
            yield return LoadHole(1);
            yield return TapUntilLater();
            int strokes = Play.Session.Strokes;
            var label = (RectTransform)GameObject.Find("LaterButtonText").transform;
            Vector2 up = label.anchoredPosition;
            StartOn("LaterButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.Less(label.anchoredPosition.y, up.y, "전제: 누르면 내려간다");
            yield return Touch(First, TouchPhase.Moved, new Vector2(10f, 9f));
            Assert.IsTrue(Play.IsAiming, "전제: 당김이 되었다");
            Assert.AreEqual(up, label.anchoredPosition);
            yield return Touch(First, TouchPhase.Ended, new Vector2(10f, 9f));
            Assert.AreEqual(up, label.anchoredPosition);
            Assert.AreEqual(1, Game.HoleNumber, "홀을 건너뛰었다");
            Assert.AreEqual(strokes + 1, Play.Session.Strokes);
        }

        [UnityTest]
        public IEnumerator PullFromTheRestartButton_CanceledOrPaused_DoesNothing([Values("canceled", "paused", "focus")] string how)
        {
            var pull = new Vector2(-10f, 9f);
            yield return LoadHole(1);
            yield return RollOnce();
            StartOn("RestartButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.IsTrue(Play.IsAiming, "전제");
            if (how == "canceled")
            {
                yield return Touch(First, TouchPhase.Canceled, pull);
            }
            else
            {
                if (how == "paused") yield return TapButton("PauseButton");
                else SendFocus(false);
                Assert.IsFalse(Play.IsHeld);
                yield return Touch(First, TouchPhase.Moved, pull * 1.2f);
                yield return Touch(First, TouchPhase.Ended, pull * 1.2f);
                if (how == "paused") yield return TapButton("ResumeButton");
                else SendFocus(true);
            }

            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.IsFalse(Play.IsHeld);
            Assert.IsFalse(Play.Session.IsRolling);

            // 다음 누름은 다시 처음부터 듣는다
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            Assert.AreEqual(0, Play.Session.Strokes);
        }

        [UnityTest]
        public IEnumerator AppGoesBack_WhileRolling_StopsUntilTheNextTouch()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return WaitUntil(() => Stroke.CurrentTick > 5, "구르기");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            SendFocus(false);
            SendFocus(true);
            int tick = Stroke.CurrentTick;
            Assert.IsTrue(Play.IsSuspended);
            Assert.IsFalse(Play.IsHeld);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(tick, Stroke.CurrentTick);

            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.IsFalse(Play.IsPouncing, "다시 여는 누름은 덮치기가 아니다");
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            yield return WaitUntil(() => Stroke.CurrentTick > tick, "이어 구르기");
            Assert.IsFalse(Stroke.HasPounced);
        }

        [UnityTest]
        public IEnumerator AppGoesBack_WhileAiming_DropsTheTap()
        {
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -12f));
            SendFocus(false);
            SendFocus(true);
            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -12f));

            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.IsFalse(Play.IsSuspended);
        }

        [UnityTest]
        public IEnumerator AppGoesBack_WhileRollingAndPouncing_EndsInTheSameState()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            ShotInput shot = Play.Shot;
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            ulong whole = Play.Session.Hash;

            Runner.Restart();
            yield return Pull(PullFor(LongDegrees, LongRange));
            Assert.IsTrue(Play.Shot.Equals(shot), "전제: 같은 톡이다");
            yield return WaitUntil(() => Stroke.CurrentTick > 5, "구르기");
            yield return LeaveAndComeBack();
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            yield return LeaveAndComeBack();
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            Assert.IsFalse(Stroke.HasPounced, "나간 것은 놓은 것이 아니다");
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Assert.AreEqual(whole, Play.Session.Hash);
        }

        [UnityTest]
        public IEnumerator Release_OutsideTheScreen_TapsOnceWhereItWasAimed()
        {
            yield return LoadHole(1);
            var outside = new Vector2(0f, -PhoneHeight);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, outside);
            ShotInput aimed = Play.Shot;
            Assert.Less((Middle + outside * Runner.PixelsPerMillimeter).y, 0f, "전제: 화면 밖이다");
            yield return Touch(First, TouchPhase.Ended, outside);
            Assert.AreEqual(1, Play.Session.Strokes);
            Assert.IsTrue(Play.Shot.Equals(aimed));
        }

        /// <summary>앞 홀이나 이야기의 그림에서부터 대고 있던 손가락은 떼었다 다시 댈 때까지 듣지 않는다.</summary>
        [UnityTest]
        public IEnumerator FingerHeld_AcrossAScreenChange_DoesNothingOnTheNextHole()
        {
            yield return LoadHole(1);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -12f));
            Game.Open(2);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -14f));
            Assert.IsFalse(Play.IsHeld);
            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -14f));
            Assert.AreEqual(0, Play.Session.Strokes);

            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            story.Show(StoryPage.AfterLiving);
            yield return new WaitForSeconds(0.5f);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => !story.isActiveAndEnabled, "저절로 걷히기");
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -14f));
            Assert.IsFalse(Play.IsHeld);
            yield return Touch(First, TouchPhase.Ended, new Vector2(0f, -14f));
            Assert.AreEqual(0, Play.Session.Strokes);

            yield return Pull(new Vector2(0f, -12f));
            Assert.AreEqual(1, Play.Session.Strokes, "새로 댄 손가락은 듣는다");
        }

        /// <summary>가장 센 톡은 어느 기기에서나 손의 22–26 mm 다 (M1 §4). 값은 기기의 1인치 픽셀 수다.</summary>
        [UnityTest]
        public IEnumerator StrongestPull_OnEveryDensity_IsTheSameLengthOfTheHand([Values(264f, 326f, 460f)] float dotsPerInch)
        {
            const float Least = 22f;
            const float Most = 26f;
            yield return LoadHole(1);
            Runner.PixelsPerMillimeter = dotsPerInch / 25.4f;
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -Least));
            Assert.Less(Play.Strength, 1f);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -Most));
            Assert.AreEqual(1f, Play.Strength);
            yield return Touch(First, TouchPhase.Moved, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
        }

        [UnityTest]
        public IEnumerator DevelopmentTools_ChangeHoleAndSetting()
        {
            yield return LoadHole(1);
            yield return TapButton("PauseButton");
            yield return TapButton("SkipButton");
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.IsFalse(Game.IsPaused, "다른 홀을 열면 판이 닫힌다");
            yield return TapButton("PauseButton");
            yield return TapButton("PreviousButton");
            yield return TapButton("PauseButton");
            yield return TapButton("PreviousButton");
            Assert.AreEqual(36, Game.HoleNumber);
            yield return TapButton("PauseButton");
            yield return TapButton("SlowButton");
            Assert.IsFalse(Play.IsAutoSlowOn);
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState(Key.RightArrow));
            yield return WaitUntil(() => Game.HoleNumber == 1, "오른쪽 화살 키");
            Assert.IsFalse(Play.IsAutoSlowOn, "설정은 다음 홀에도 이어진다");
        }

        [UnityTest]
        public IEnumerator DevelopmentTools_InAReleaseBuild_AreGone()
        {
            yield return LoadHole(1);
            Game.HasTools = false;
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState(Key.RightArrow));
            yield return null;
            yield return null;
            Assert.AreEqual(1, Game.HoleNumber);
            yield return TapButton("PauseButton");
            Assert.IsNotNull(GameObject.Find("ResumeButton"));
            Assert.IsNull(GameObject.Find("Tools"));
        }

        [UnityTest]
        public IEnumerator Pause_WhilePouncing_FreezesTheBallAndKeepsThePounce()
        {
            yield return LoadHole(2);
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return TapButton("PauseButton");
            int tick = Stroke.CurrentTick;
            Assert.IsFalse(Play.IsHeld);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);
            yield return Pull(new Vector2(0f, -10f));
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(tick, Stroke.CurrentTick, "멈춘 동안 뒤의 판은 듣지 않는다");
            Assert.IsFalse(Stroke.HasPounced);

            yield return TapButton("ResumeButton");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.IsTrue(Play.IsPouncing, "덮칠 기회가 남아 있다");
        }

        [UnityTest]
        public IEnumerator Bottom_InTheMiddle_IsEmptyAndLetsAPullStartThere()
        {
            yield return LoadHole(1);
            Assert.IsNull(GameObject.Find("PounceLeft"), "단추로 보이던 앞발은 없다");
            Vector2 restart = PixelOf(GameObject.Find("RestartButton"));
            Middle = new Vector2(UnityEngine.Screen.width * 0.5f, restart.y);
            yield return Pull(new Vector2(0f, 12f));
            Assert.AreEqual(1, Play.Session.Strokes);
        }

        // 맥의 한/영 전환이나 하드웨어 키보드 연결은 키보드의 ConfigurationChanged 로 온다. 키보드가 든 액션은 그때 통째로 다시 묶인다.
        [UnityTest]
        public IEnumerator KeyboardConfigurationChanges_WhileAimingAndPouncing_KeepTheFinger()
        {
            yield return LoadHole(2);
            Vector2 pull = PullFor(LongDegrees, LongRange);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            ShotInput aimed = Play.Shot;
            yield return ChangeKeyboard(() => Play.IsAiming && Play.HasShot && Play.Shot.Equals(aimed), "겨누던 손가락");
            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(1, Play.Session.Strokes);

            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            yield return ChangeKeyboard(() => Play.IsPouncing && Play.Pounce.Kind == PounceKind.Bat, "덮치던 손가락");
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            Assert.IsTrue(Stroke.HasPounced);
        }

        // 약하게 한 번 친 판을 만든다: 되돌아가면 0 타가 된다
        private IEnumerator RollOnce()
        {
            HoleReplay.Run(Play.Session, new[] { new StrokeRecord(ShotInput.FromAngle(0.0, 1.2, Play.Field.Tuning), 0, default) });
            yield return null;
            Assert.AreEqual(1, Play.Session.Strokes, "전제");
            Assert.IsTrue(Play.Session.CanTap, "전제");
        }

        // 약하게 거듭 쳐서 "이 홀은 나중에" 가 나오게 한다
        private IEnumerator TapUntilLater()
        {
            var weak = new List<StrokeRecord>();
            for (int i = 0; i < ProgressRules.SkipStrokes; i++) weak.Add(new StrokeRecord(ShotInput.FromAngle(i % 2 * Math.PI, 1.2, Play.Field.Tuning), 0, default));
            HoleReplay.Run(Play.Session, weak);
            yield return null;
            Assert.IsTrue(Game.CanSkip, "전제");
            Assert.IsNotNull(GameObject.Find("LaterButton"), "전제");
        }

        // 이미 단추에 댄 첫 손가락을 끌었다 떼어도 아무 일이 없다
        private IEnumerator DragWithoutEffect(int strokes)
        {
            var pull = new Vector2(-10f, 9f);
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.IsFalse(Play.IsHeld, "지난 판의 손가락이 겨눈다");
            yield return Touch(First, TouchPhase.Moved, OverTheButton);
            yield return Touch(First, TouchPhase.Ended, OverTheButton);
            Assert.AreEqual(strokes, Play.Session.Strokes);
            Assert.IsFalse(Play.Session.IsRolling);

            // 다시 댄 손가락은 듣는다
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            Assert.IsTrue(Play.IsAiming);
            yield return Touch(First, TouchPhase.Ended, pull);
            Assert.AreEqual(strokes + 1, Play.Session.Strokes);
        }

        // 손가락을 처음 대는 자리를 그 단추로 옮긴다
        private Vector2 StartOn(string button)
        {
            Middle = PixelOf(GameObject.Find(button));
            return Middle;
        }

        private IEnumerator ChangeKeyboard(Func<bool> isStillHeld, string what)
        {
            const int Changes = 3;
            const int FramesAfterEach = 8;

            // 공이 서기 전에 다 본다: 시간을 멈춰도 입력은 흐른다
            Time.timeScale = 0f;
            for (int change = 0; change < Changes; change++)
            {
                InputSystem.QueueConfigChangeEvent(Keyboard);
                for (int frame = 0; frame < FramesAfterEach; frame++)
                {
                    yield return null;
                    Assert.IsTrue(isStillHeld(), what + "이 풀렸다 (변경 " + change + ", 프레임 " + frame + ")");
                }
            }

            Time.timeScale = 1f;
        }

        private IEnumerator MoveMouse(Vector2 offset, bool isDown)
        {
            MouseState state = new MouseState { position = Middle + offset * Runner.PixelsPerMillimeter }.WithButton(MouseButton.Left, isDown);
            InputSystem.QueueStateEvent(Mouse, state);
            yield return null;
        }

        // 나갔다 와서 한 번 눌러 이어 굴린다. 나가기 전에 쥐었던 손가락은 이미 떨어져 있다.
        private IEnumerator LeaveAndComeBack()
        {
            int tick = Stroke.CurrentTick;
            SendFocus(false);
            yield return new WaitForSecondsRealtime(0.1f);
            SendFocus(true);
            Assert.AreEqual(tick, Stroke.CurrentTick);
            yield return Touch(Second, TouchPhase.Began, Vector2.zero);
            yield return Touch(Second, TouchPhase.Ended, Vector2.zero);
            Assert.IsFalse(Play.IsSuspended);
        }

        // 배치 모드에는 앱이 뒤로 가는 일이 없다. Unity 가 부르는 메시지를 그대로 보낸다.
        private void SendFocus(bool hasFocus)
        {
            Runner.SendMessage("OnApplicationFocus", hasFocus);
            Object.FindAnyObjectByType<AimPad>().SendMessage("OnApplicationFocus", hasFocus);
        }
    }
}
#endif
