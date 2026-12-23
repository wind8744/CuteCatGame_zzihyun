#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>진짜 입력(가상 터치와 마우스)이 톡과 덮치기가 되는 길 (허브 §5, §6.3, §11).</summary>
    public sealed class HoleInputTests : HoleSceneTestBase
    {
        // 두 번째 홀에서 옆 벽으로 치는 톡: 고양이가 따라잡을 만큼 길다
        private const double LongDegrees = 140.0;
        private const double LongRange = 10.4;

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
            Assert.Less(Play.TimeScale, 0.21f);
            Assert.IsTrue(Play.HasPounceTrack);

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
        public IEnumerator Buttons_AndKeys_ChangeHoleAndSetting()
        {
            yield return LoadHole(1);
            yield return TapButton("NextButton");
            Assert.AreEqual(2, Game.HoleNumber);
            yield return TapButton("PreviousButton");
            yield return TapButton("PreviousButton");
            Assert.AreEqual(36, Game.HoleNumber);
            yield return TapButton("SlowButton");
            Assert.IsFalse(Play.IsAutoSlowOn);
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState(Key.RightArrow));
            yield return null;
            yield return null;
            Assert.AreEqual(1, Game.HoleNumber);
            Assert.IsFalse(Play.IsAutoSlowOn, "설정은 다음 홀에도 이어진다");
        }

        private IEnumerator MoveMouse(Vector2 offset, bool isDown)
        {
            MouseState state = new MouseState { position = Middle + offset * Runner.PixelsPerMillimeter }.WithButton(MouseButton.Left, isDown);
            InputSystem.QueueStateEvent(Mouse, state);
            yield return null;
        }

        private IEnumerator TapButton(string name)
        {
            GameObject button = GameObject.Find(name);
            Assert.IsNotNull(button, name);
            Vector2 pixel = button.transform.position;
            yield return TouchAt(Second, TouchPhase.Began, pixel);
            yield return TouchAt(Second, TouchPhase.Ended, pixel);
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
