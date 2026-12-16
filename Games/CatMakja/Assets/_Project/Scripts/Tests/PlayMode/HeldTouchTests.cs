using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using CatGames.Core.Scenes;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 맥의 한/영 전환이나 하드웨어 키보드 연결은 키보드의 ConfigurationChanged 로 온다. 그때 Input System 은 키보드 바인딩이 든 액션을 다시 묶는다.
    /// 그래도 화면의 스틱과 밀치기를 쥔 손가락이 풀리지 않는지, UI 의 액션에서 키보드를 빼고도 키보드로 시작할 수 있는지 본다.
    /// </summary>
    public sealed class HeldTouchTests : GameSceneTestBase
    {
        private const string KeyboardName = "MakjaTestKeyboard";
        private const int ConfigChanges = 3;
        private const int FramesAfterEach = 8;
        private const float HeldStick = 0.5f;

        private Keyboard _keyboard;
        private PlayerControls _controls;

        [SetUp]
        public void AddKeyboard()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);

            // 경기가 쓰는 것과 같은 조작 (MatchRunner 는 제 것을 밖에 내놓지 않는다)
            _controls = new PlayerControls();
            _controls.Enable();
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            _controls.Disable();
            _controls.Dispose();
            InputSystem.RemoveDevice(_keyboard);
        }

        [UnityTest]
        public IEnumerator HeldStickAndShove_KeyboardConfigurationChanges_StayHeldOnEveryFrame()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            Vector2 stick = CenterOf(StickZone);
            Vector2 up = stick + Vector2.up * Screen.height * 0.1f;
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, up);
            Touch(2, TouchPhase.Began, CenterOf(ShoveButton));
            yield return WaitUntil(() => _controls.Move.y > HeldStick && _controls.ShoveHeld, "스틱과 밀치기를 쥠");

            for (int change = 0; change < ConfigChanges; change++)
            {
                InputSystem.QueueConfigChangeEvent(_keyboard);
                for (int frame = 0; frame < FramesAfterEach; frame++)
                {
                    yield return null;
                    string when = " (변경 " + change + ", 프레임 " + frame + ")";
                    Assert.IsTrue(Gamepad.current.buttonSouth.isPressed, "화면 단추가 풀렸다" + when);
                    Assert.Greater(Gamepad.current.leftStick.ReadValue().y, HeldStick, "화면 스틱이 풀렸다" + when);
                    Assert.IsTrue(_controls.ShoveHeld, "밀치기 액션이 풀렸다" + when);
                    Assert.IsFalse(_controls.ShovePressedThisFrame, "쥔 것이 새로 누른 것이 됐다" + when);
                    Assert.Greater(_controls.Move.y, HeldStick, "이동 액션이 풀렸다" + when);
                }
            }

            Touch(1, TouchPhase.Ended, up);
            Touch(2, TouchPhase.Ended, CenterOf(ShoveButton));
            yield return WaitUntil(() => _controls.Move == Vector2.zero && !_controls.ShoveHeld, "손을 뗌");
        }

        [UnityTest]
        public IEnumerator Title_EnterPressedOnMenuAndBracket_StartsTheRound()
        {
            // UI 의 액션 에셋에 키보드가 없어도 타이틀의 확인 키는 듣는다 (허브 §6.1)
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            yield return BootToTitle();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return WaitUntil(() => IsShown(BracketCanvas), "대진표");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Assert.AreEqual(SceneNames.Title, Services.Get<ISceneFlow>().CurrentScene, "누르고 있는 Enter 가 다음 화면까지 누르지 않는다");
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return WaitForScene(SceneNames.Game);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator HeldShoveKey_KeyboardConfigurationChanges_StaysHeld()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            yield return WaitUntil(() => _controls.ShoveHeld, "밀치기 키를 쥠");

            InputSystem.QueueConfigChangeEvent(_keyboard);
            for (int frame = 0; frame < FramesAfterEach; frame++)
            {
                yield return null;
                Assert.IsTrue(_controls.ShoveHeld, "모아 치던 키가 풀렸다 (프레임 " + frame + ")");
            }

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return WaitUntil(() => !_controls.ShoveHeld, "키를 뗌");
        }
    }
}
