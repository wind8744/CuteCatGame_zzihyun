using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using CatGames.UI;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>이상한 손: 연달아 누르기, 같은 때 두 단추, 화면이 바뀌는 동안의 누름, 쥔 채 멈추기와 떠나기, 손가락 셋 (M1 §4). 무작위로 누르는 것은 RandomTouchTests 가 한다.</summary>
    public sealed class OddHandsTests : GameSceneTestBase
    {
        private const int ManyTaps = 6;

        [UnityTest]
        public IEnumerator Start_TappedManyTimes_OpensOneMatch()
        {
            yield return BootToTitle();
            yield return Tap(MapPickerButton);
            int loads = 0;
            void OnSceneLoaded(string scene) => loads++;
            Services.Get<ISceneFlow>().SceneLoaded += OnSceneLoaded;
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            yield return Hammer(CenterOf(FreeCard + "/StartButton"));
            yield return WaitForScene(SceneNames.Game);
            for (int i = 0; i < 20; i++) yield return null;
            Services.Get<ISceneFlow>().SceneLoaded -= OnSceneLoaded;

            Assert.AreEqual(1, loads);
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
        }

        [UnityTest]
        public IEnumerator StartAndBack_PressedTogether_EndUpInOnePlace()
        {
            yield return BootToTitle();
            yield return Tap(MapPickerButton);
            yield return TapTogether(FreeCard + "/StartButton", FreeCard + "/BackButton");
            yield return WaitUntil(() => !Services.Get<ISceneFlow>().IsLoading, "씬 로드의 끝");
            for (int i = 0; i < 60; i++) yield return null;

            bool isInMatch = Services.Get<ISceneFlow>().CurrentScene == SceneNames.Game;
            Assert.AreNotEqual(isInMatch, IsShown(TitleMenu), "경기도 메뉴도 아니거나 둘 다다");
            if (isInMatch) Assert.IsNotNull(Director);
        }

        [UnityTest]
        public IEnumerator Result_RematchTappedManyTimes_BeginsOnce()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return FinishMatch();
            int begins = 0;
            void OnBegan() => begins++;
            Match.MatchBegan += OnBegan;
            yield return Hammer(CenterOf(RematchButton));
            for (int i = 0; i < 20; i++) yield return null;

            Assert.AreEqual(1, begins);
            Assert.IsFalse(Match.IsPaused);
            Assert.IsFalse(IsShown(ResultButtons));
        }

        [UnityTest]
        public IEnumerator Result_RematchAndTitle_PressedTogether_LeavesCleanly()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return FinishMatch();
            yield return TapTogether(RematchButton, ToTitleButton);

            // 먼저 닿은 쪽이 이긴다. 다시 하기가 이기면 결과가 사라져 다른 쪽은 듣지 않는다.
            yield return WaitUntil(() => !Services.Get<ISceneFlow>().IsLoading, "씬 로드의 끝");
            for (int i = 0; i < 60; i++) yield return null;
            if (Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title) Find(FreeCard);
            else
            {
                Assert.IsFalse(IsShown(ResultButtons));
                yield return SkipTo(MatchStage.Run);
            }
        }

        [UnityTest]
        public IEnumerator Reward_TakenManyTimes_LeavesOnce()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCanvas + "/Card/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Services.Get<EventBus>().Publish(new RewardShown(ItemKind.Box));
            yield return null;
            string take = RewardCanvas + "/Content/Card/TakeButton";
            yield return WaitUntil(() => IsShown(take), "받는 카드");
            for (int i = 0; i < 60; i++) yield return null;
            yield return DoubleTap(CenterOf(take));
            yield return WaitForScene(SceneNames.Title);
            Find(BracketCanvas + "/Card");
        }

        [UnityTest]
        public IEnumerator Leave_ConfirmAndBack_PressedTogether_LeavesOrStays_NeverStuck()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return TapTogether(ConfirmBackButton, ConfirmLeaveButton);
            yield return WaitUntil(() => !Services.Get<ISceneFlow>().IsLoading, "씬 로드의 끝");
            for (int i = 0; i < 60; i++) yield return null;
            if (Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title) Find(FreeCard);
            else
            {
                Assert.IsTrue(Match.IsPaused);
                yield return Tap(ResumeButton);
                yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
            }
        }

        /// <summary>물음을 띄우는 단추와 확인 단추는 자리가 겹친다. 두 번 두드려도 하던 경기를 버리지 않는다.</summary>
        [UnityTest]
        public IEnumerator PauseButtons_DoubleTapped_NeverThrowTheMatchAway([Values(RestartButton, PauseToTitleButton)] string button)
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            int begins = 0;
            void OnBegan() => begins++;
            Match.MatchBegan += OnBegan;
            yield return WaitUntil(() => Find(button).GetComponentInParent<PopIn>().transform.localScale == Vector3.one, "창이 서기");
            yield return DoubleTap(CenterOf(button));
            for (int i = 0; i < 30; i++) yield return null;

            Assert.AreEqual(0, begins, "묻지 않고 다시 시작했다");
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            Assert.IsTrue(Match.IsPaused);
        }

        /// <summary>메뉴의 시작을 두 번 두드려도 대진표가 떠 있다: 둘째 손이 그 자리의 시작 단추를 누르지 않는다.</summary>
        [UnityTest]
        public IEnumerator MenuStart_DoubleTapped_StopsAtTheBracket()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            yield return BootToTitle();
            yield return WaitUntil(IsSettled, "타이틀이 자리 잡기");
            yield return DoubleTap(CenterOf(StartButton));
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(SceneNames.Title, Services.Get<ISceneFlow>().CurrentScene);
            Find(BracketCanvas + "/Card");
        }

        [UnityTest]
        public IEnumerator PauseAndShove_PressedTogether_HoldsNothing()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return TapTogether(PauseButton, ShoveButton);
            yield return null;
            Assert.IsTrue(Match.IsPaused);
            AssertNothingHeld();
            yield return Tap(ResumeButton);
            yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
            AssertNothingHeld();
        }

        /// <summary>쥔 채 멈추면 놓는다. 이어 한 뒤에도 그 손가락은 떼었다 다시 대야 듣는다: 멈춘 동안 옮긴 손이 갑자기 달리게 하지 않는다.</summary>
        [UnityTest]
        public IEnumerator Stick_HeldWhilePausing_LetsGo_AndWorksAgainAfterTouchingAgain([Values(false, true)] bool leavesApp)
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
            yield return WaitUntil(() => Gamepad.current.leftStick.ReadValue().y > 0.5f, "스틱을 쥠");

            if (leavesApp)
            {
                LeaveApp();
                ReturnToApp();
                yield return null;
                yield return null;
            }
            else
            {
                Touch(3, TouchPhase.Began, CenterOf(PauseButton));
                yield return null;
                yield return null;
                Touch(3, TouchPhase.Ended, CenterOf(PauseButton));
                yield return null;
                yield return null;
            }

            Assert.IsTrue(Match.IsPaused);
            AssertNothingHeld();
            Touch(3, TouchPhase.Began, CenterOf(ResumeButton));
            yield return null;
            yield return null;
            Touch(3, TouchPhase.Ended, CenterOf(ResumeButton));
            yield return WaitUntil(() => !Match.IsPaused && Match.ResumeSecondsLeft <= 0f, "이어 하기");
            Touch(1, TouchPhase.Moved, up + Vector2.right * 5f);
            yield return null;
            yield return null;
            AssertNothingHeld();

            Touch(1, TouchPhase.Ended, up);
            Touch(2, TouchPhase.Ended, CenterOf(ShoveButton));
            yield return null;
            Touch(4, TouchPhase.Began, stick);
            yield return null;
            Touch(4, TouchPhase.Moved, up);
            yield return WaitUntil(() => Gamepad.current.leftStick.ReadValue().y > 0.5f, "다시 쥠");
            Touch(4, TouchPhase.Ended, up);
            yield return null;
            yield return null;
            AssertNothingHeld();
        }

        [UnityTest]
        public IEnumerator ThirdFinger_OnTheStick_NeitherStealsNorReleases()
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
            yield return WaitUntil(() => Gamepad.current.leftStick.ReadValue().y > 0.5f, "스틱을 쥠");

            Vector2 other = stick - Vector2.one * 30f;
            Touch(3, TouchPhase.Began, other);
            yield return null;
            Touch(3, TouchPhase.Moved, other - Vector2.up * Screen.height * 0.1f);
            yield return null;
            yield return null;
            Assert.Greater(Gamepad.current.leftStick.ReadValue().y, 0.5f, "셋째 손가락이 스틱을 빼앗았다");
            Touch(3, TouchPhase.Ended, other);
            yield return null;
            yield return null;
            Assert.Greater(Gamepad.current.leftStick.ReadValue().y, 0.5f, "셋째 손가락이 스틱을 놓게 했다");
            Assert.IsTrue(Object.FindAnyObjectByType<TouchStick>().IsHeld);

            Touch(1, TouchPhase.Ended, up);
            Touch(2, TouchPhase.Ended, CenterOf(ShoveButton));
            yield return null;
            yield return null;
            AssertNothingHeld();
        }

        /// <summary>경기를 읽는 동안 미리 대고 민 손가락: 씬이 열린 자리가 아니라 처음 닿은 자리가 스틱의 가운데다.</summary>
        [UnityTest]
        public IEnumerator Stick_HeldWhileTheMatchLoads_TiltsFromWhereItFirstTouched()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Vector2 stick = CenterOf(StickZone);
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);

            yield return WaitUntil(IsSettled, "타이틀이 자리 잡기");
            Vector2 start = CenterOf(FreeCard + "/StartButton");
            Touch(1, TouchPhase.Began, start);
            yield return null;
            yield return null;
            Touch(1, TouchPhase.Ended, start);
            Touch(2, TouchPhase.Began, stick);
            yield return null;
            Vector2 up = stick + Vector2.up * Screen.height * 0.1f;
            Touch(2, TouchPhase.Moved, up);
            yield return WaitForScene(SceneNames.Game);

            // 쥔 손가락은 조금씩 떤다: 움직임이 와야 새 씬의 화면이 그 손가락을 안다
            for (int i = 0; i < 6; i++)
            {
                Touch(2, TouchPhase.Moved, up + Vector2.right * (i % 2));
                yield return null;
            }

            yield return SkipTo(MatchStage.Run);
            Assert.Greater(Gamepad.current.leftStick.ReadValue().y, 0.5f, "미리 민 손이 듣지 않는다");
            Touch(2, TouchPhase.Ended, up);
            yield return null;
            yield return null;
            AssertNothingHeld();
        }

        private static void AssertNothingHeld()
        {
            Assert.AreEqual(Vector2.zero, Gamepad.current.leftStick.ReadValue(), "스틱이 쥔 채로 남았다");
            foreach (TouchButton button in Object.FindObjectsByType<TouchButton>(FindObjectsInactive.Include)) Assert.IsFalse(button.IsPressed, button.name + " 이 눌린 채로 남았다");
            Assert.IsFalse(Object.FindAnyObjectByType<TouchStick>().IsHeld, "스틱이 손가락을 쥐고 있다");
        }

        // 사람의 빠른 두 번 (사이가 0.12초)
        private IEnumerator DoubleTap(Vector2 point)
        {
            Touch(10, TouchPhase.Began, point);
            yield return null;
            Touch(10, TouchPhase.Ended, point);
            yield return new WaitForSecondsRealtime(0.12f);
            Touch(11, TouchPhase.Began, point);
            yield return null;
            Touch(11, TouchPhase.Ended, point);
            yield return null;
        }

        // 한 프레임에 한 번씩 눌렀다 뗀다
        private IEnumerator Hammer(Vector2 point)
        {
            for (int i = 0; i < ManyTaps; i++)
            {
                Touch(10 + i, TouchPhase.Began, point);
                yield return null;
                Touch(10 + i, TouchPhase.Ended, point);
                yield return null;
            }
        }

        private IEnumerator TapTogether(string first, string second)
        {
            for (int i = 0; i < 30; i++) yield return null;
            Vector2 a = CenterOf(first);
            Vector2 b = CenterOf(second);
            Touch(21, TouchPhase.Began, a);
            Touch(22, TouchPhase.Began, b);
            yield return null;
            yield return null;
            Touch(21, TouchPhase.Ended, a);
            Touch(22, TouchPhase.Ended, b);
            yield return null;
            yield return null;
        }
    }
}
