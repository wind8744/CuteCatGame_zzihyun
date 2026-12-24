using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 Game 씬의 조작: 누른 프레임의 시동, 왼손 배치, 일시정지의 길, 앱을 떠났을 때, Enter 확인, 기기 설정 (M1 S3).</summary>
    public sealed class MatchControlTests : GameSceneTestBase
    {
        private const string KeyboardName = "MakjaTestKeyboard";
        private const int EchoFrames = 8;

        private Keyboard _keyboard;

        [SetUp]
        public void AddKeyboard()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(_keyboard);
        }

        [UnityTest]
        public IEnumerator Shove_FingerDown_WindsUpOnTheSameFrameAndOnlyOnce()
        {
            yield return OpenRun();
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            int starts = 0;
            Match.SimEventRaised += e => starts += e.Type == SimEventType.ShoveStart && e.Actor == Director.PlayerCat ? 1 : 0;
            Assert.AreEqual(CatState.Free, me.State, "전제: 아직 밀치지 않았다");

            Touch(1, TouchPhase.Began, CenterOf(ShoveButton));
            yield return null;

            Assert.AreEqual(CatState.Windup, me.State, "손가락이 온 프레임에 시동이 걸린다");
            for (int i = 0; i < EchoFrames; i++) yield return null;
            Touch(1, TouchPhase.Ended, CenterOf(ShoveButton));
            yield return WaitUntil(() => me.State == CatState.Free && me.Cooldown > 0f, "밀치기의 끝");
            yield return WaitUntil(() => me.Cooldown <= 0f, "쿨다운의 끝");
            Assert.AreEqual(1, starts, "한 번 누른 것은 한 번이다");
        }

        [UnityTest]
        public IEnumerator Controls_LeftHandChosen_SwapSidesAndStillWork()
        {
            Services.Get<DeviceSettings>().SetLeftHanded(true);
            yield return OpenRun();
            float middle = Screen.width * 0.5f;
            Assert.Greater(CenterOf(StickZone).x, middle, "스틱이 오른쪽");
            Assert.Less(CenterOf(ShoveButton).x, middle, "밀치기가 왼쪽");
            Assert.Greater(CenterOf(HudCanvas + "/StickHint").x, middle, "스틱의 안내 고리도 오른쪽");
            Assert.Less(CenterOf(HudCanvas + "/ShoveArt").x, middle, "밀치기의 그림도 왼쪽");
            Assert.Greater(CenterOf(PauseButton).x, middle, "위의 단추는 그대로다");

            float startY = Director.World.Runner.Y;
            Vector2 stick = CenterOf(StickZone);
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, stick + Vector2.up * Screen.height * 0.1f);
            yield return WaitUntil(() => Director.World.Runner.Y > startY + 0.5f, "오른쪽 스틱으로 달리기");
            Touch(2, TouchPhase.Began, CenterOf(ShoveButton));
            yield return null;
            Assert.AreEqual(CatState.Windup, Director.World.GetCat(Director.PlayerCat).State, "왼쪽 단추로 밀치기");
        }

        [UnityTest]
        public IEnumerator Pause_ResumeRestartAndTitle_AllWorkByTouch()
        {
            yield return OpenRun();
            yield return Tap(PauseButton);
            Assert.IsTrue(Match.IsPaused);
            int ticks = Director.World.ClockTicks;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(ticks, Director.World.ClockTicks, "멈춘 동안 시계가 서 있다");

            yield return Tap(ResumeButton);
            Assert.IsFalse(Match.IsPaused);
            Assert.Greater(Match.ResumeSecondsLeft, 0f, "바로 이어지지 않고 센다");
            Assert.AreEqual(1f, Find(HudCanvas + "/Middle/Count").GetComponent<CanvasGroup>().alpha, "숫자가 보인다");
            Assert.IsFalse(IsShown(ResumeButton), "창이 사라진다");
            yield return WaitUntil(() => Director.World.ClockTicks > ticks, "이어 하기");

            yield return Tap(PauseButton);
            yield return Tap(RestartButton);
            yield return Tap(ConfirmRestartButton);
            Assert.IsFalse(Match.IsPaused);
            Assert.AreEqual(MatchStage.Sweep, Director.Stage);
            Assert.IsFalse(IsShown(RestartButton), "창이 사라진다");

            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
        }

        /// <summary>하던 경기를 버리는 것은 모두 한 번 묻는다: 다시 하기, 나가기, R 키. 돌아가기와 Enter 는 아무것도 버리지 않는다.</summary>
        [UnityTest]
        public IEnumerator Pause_LeavingOrRestarting_AsksFirst_AndGoingBackKeepsTheMatch()
        {
            yield return OpenRun();
            MatchDirector director = Director;
            int ticks = director.World.ClockTicks;
            foreach (string button in new[] { RestartButton, PauseToTitleButton })
            {
                yield return Tap(PauseButton);
                yield return Tap(button);
                Assert.IsTrue(IsShown(ConfirmCard), button + " 이 묻지 않는다");
                Assert.IsFalse(IsShown(ResumeButton), "묻는 동안 뒤의 창이 남아 있다");
                Assert.AreEqual(button == RestartButton, IsShown(ConfirmRestartButton));
                Assert.AreEqual(button != RestartButton, IsShown(ConfirmLeaveButton));
                yield return Tap(ConfirmBackButton);
                Assert.IsTrue(Match.IsPaused, "돌아가면 멈춘 그대로다");
                Assert.IsTrue(IsShown(ResumeButton));
                yield return Tap(ResumeButton);
                yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
            }

            yield return Press(Key.R);
            Assert.IsTrue(IsShown(ConfirmRestartButton), "R 이 경기를 바로 버린다");
            Assert.IsTrue(Match.IsPaused);
            yield return Press(Key.Enter);
            Assert.IsFalse(IsShown(ConfirmCard), "Enter 는 돌아가기다");
            yield return Press(Key.Escape);
            Assert.IsFalse(Match.IsPaused);
            Assert.AreSame(director, Director);
            Assert.AreEqual(MatchStage.Run, Director.Stage);
            Assert.GreaterOrEqual(Director.World.ClockTicks, ticks, "하던 경기가 그대로다");
        }

        [UnityTest]
        public IEnumerator Pause_EscapePressedTwice_StopsAndCounts()
        {
            yield return OpenRun();
            yield return Press(Key.Escape);
            Assert.IsTrue(Match.IsPaused);
            yield return Press(Key.Escape);
            Assert.IsFalse(Match.IsPaused);
            Assert.Greater(Match.ResumeSecondsLeft, 0f);
        }

        [UnityTest]
        public IEnumerator Leaving_DuringMatch_PausesAndHeldControlsAreLetGo()
        {
            yield return OpenRun();
            Vector2 stick = CenterOf(StickZone);
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, stick + Vector2.up * Screen.height * 0.1f);
            yield return WaitUntil(() => Gamepad.current.leftStick.ReadValue().y > 0.5f, "스틱을 쥠");

            Object.FindAnyObjectByType<GameSession>().PauseForLeaving();
            yield return null;
            yield return null;

            Assert.IsTrue(Match.IsPaused);
            Find(ResumeButton);
            Assert.AreEqual(0f, Gamepad.current.leftStick.ReadValue().y, "멈추면 쥔 것을 놓는다");
        }

        [UnityTest]
        public IEnumerator Leaving_OnResult_DoesNotPause()
        {
            yield return OpenRun();
            yield return PlayToResult();
            Object.FindAnyObjectByType<GameSession>().PauseForLeaving();
            yield return null;
            Assert.IsFalse(Match.IsPaused);
            Assert.IsFalse(IsShown(ResumeButton));
        }

        [UnityTest]
        public IEnumerator Result_EnterPressed_StartsAgain()
        {
            yield return OpenRun();
            yield return PlayToResult();
            yield return Press(Key.Enter);
            Assert.AreEqual(MatchStage.Sweep, Director.Stage);
        }

        [UnityTest]
        public IEnumerator Settings_ShakeAndAim_ReachTheMatch()
        {
            yield return OpenRun();
            MatchCamera camera = Object.FindAnyObjectByType<MatchCamera>();
            Assert.IsFalse(camera.IsShakeReduced);
            Assert.IsTrue(Match.IsAimAssistOn);

            var settings = Services.Get<DeviceSettings>();
            settings.SetReduceShake(true);
            settings.SetAimAssist(false);
            yield return null;
            yield return null;

            Assert.IsTrue(camera.IsShakeReduced);
            Assert.IsFalse(Match.IsAimAssistOn);
        }

        [UnityTest]
        public IEnumerator Haptics_MyShove_PlaysOnlyWhenVibrationIsOn()
        {
            yield return OpenRun();
            var played = new RecordingHaptics();
            MatchHaptics haptics = Object.FindAnyObjectByType<MatchHaptics>();
            typeof(MatchHaptics).GetField("_haptics", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(
                haptics, new PacedHaptics(played, Services.Get<DeviceSettings>(), 0.12f));
            CatBody me = Director.World.GetCat(Director.PlayerCat);

            yield return Tap(ShoveButton);
            yield return WaitUntil(() => me.Cooldown > 0f, "첫 밀치기");
            CollectionAssert.Contains(played.Kinds, HapticKind.Light, "돌진이 손에 온다");

            Services.Get<DeviceSettings>().SetVibration(false);
            yield return WaitUntil(() => me.State == CatState.Free && me.Cooldown <= 0f, "쿨다운의 끝");
            played.Kinds.Clear();
            yield return Tap(ShoveButton);
            yield return WaitUntil(() => me.Cooldown > 0f, "둘째 밀치기");
            CollectionAssert.IsEmpty(played.Kinds, "진동을 끄면 울리지 않는다");
        }

        private IEnumerator OpenRun()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
        }

        private IEnumerator Press(Key key)
        {
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }
    }
}
