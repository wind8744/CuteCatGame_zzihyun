using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 Game 씬의 소품: 대진 카드에서 고르기, 단추와 키보드로 쓰기, 남은 횟수, 왼손, 당하기 전에 보이는 자리 (허브 §8, M1 S4).</summary>
    public sealed class ItemPlayTests : GameSceneTestBase
    {
        private const string KeyboardName = "MakjaItemKeyboard";
        private const string Face = ItemButton + "/Face";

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
        public IEnumerator Lineup_TapAnItem_PicksItAndKeepsTheCard()
        {
            yield return OpenLineup();
            yield return WaitUntil(() => Director.CanSkip, "넘길 수 있는 카드");

            yield return Tap(PickButtonPrefix + ItemKind.Cucumber);

            Assert.AreEqual(MatchStage.Lineup, Director.Stage, "고르는 누름은 카드를 넘기지 않는다");
            Assert.AreEqual(ItemKind.Cucumber, Director.PlayerItem);
            Assert.AreEqual(1f, Find(CardsCanvas + "/Lineup/Card/Note_Cucumber").GetComponent<CanvasGroup>().alpha, "고른 것의 풀이가 보인다");
            Assert.AreEqual(0f, Find(CardsCanvas + "/Lineup/Card/Note_Yarn").GetComponent<CanvasGroup>().alpha);

            yield return SkipTo(MatchStage.Run);
            yield return null;
            Assert.AreEqual(2, Director.World.GetCat(Director.PlayerCat).ItemUses);
            Assert.AreEqual("SPR_Icon_Cucumber", Find(Face + "/Icon").GetComponent<Image>().sprite.name, "단추에도 고른 것이 뜬다");
        }

        /// <summary>진 뒤에 대진 카드까지 돌아가지 않고 결과 카드에서 소품을 바꾼다. 카드가 뜬 동안에는 조작의 그림이 카드와 겹치지 않게 사라진다.</summary>
        [UnityTest]
        public IEnumerator Result_SwapChip_ChangesTheItemForTheRematch_AndControlsAreHidden()
        {
            const string chip = ResultButtons + "/ItemSwapButton";
            yield return OpenRun(ItemKind.Box);
            Assert.AreEqual(1f, Find(HudCanvas + "/ShoveArt").GetComponent<CanvasGroup>().alpha, "전제: 경기 중에는 보인다");
            yield return FinishMatch();
            Assert.AreEqual(0f, Find(HudCanvas + "/ShoveArt").GetComponent<CanvasGroup>().alpha, "결과 카드 밑에 밀치기의 그림이 남았다");
            Assert.AreEqual(0f, Find(ItemButton).GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual("SPR_Icon_Box", Find(chip + "/Icon").GetComponent<Image>().sprite.name, "지금 쥔 것이 보인다");

            yield return Tap(chip);
            yield return null;
            Assert.AreEqual(MatchStage.Result, Director.Stage, "바꾸는 누름은 카드를 넘기지 않는다");
            ItemKind picked = Director.PlayerItem;
            Assert.AreNotEqual(ItemKind.Box, picked);
            Assert.AreEqual("SPR_Icon_" + picked, Find(chip + "/Icon").GetComponent<Image>().sprite.name);

            yield return Tap(RematchButton);
            yield return WaitUntil(() => Director.Stage != MatchStage.Result, "다시 하는 판");
            Assert.AreEqual(picked, Director.PlayerItem, "다시 하는 판이 바꾼 소품으로 시작한다");
            yield return SkipTo(MatchStage.Run);
            yield return null;
            Assert.AreEqual(picked, Director.World.GetCat(Director.PlayerCat).Item);
            Assert.AreEqual(1f, Find(HudCanvas + "/ShoveArt").GetComponent<CanvasGroup>().alpha, "경기가 돌면 다시 보인다");
        }

        /// <summary>그 경기에서 가장 컸던 장면의 중계 한 줄이 결과 카드에 다시 실린다. 그 줄이 있으면 늘 같은 한마디는 비킨다.</summary>
        [UnityTest]
        public IEnumerator Result_BiggestLineOfTheMatch_IsQuotedOnTheCard()
        {
            const string card = ResultCanvas + "/Content/Card";
            string recalled = null;
            Action<CommentaryRecalled> onRecalled = message => recalled = message.Text;
            yield return OpenRun(ItemKind.Box);
            Services.Get<EventBus>().Subscribe(onRecalled);
            yield return FinishMatch();
            Services.Get<EventBus>().Unsubscribe(onRecalled);

            Assert.IsFalse(string.IsNullOrEmpty(recalled), "밀치고 넘어지는 경기에는 다시 말할 장면이 있다");
            var quote = Find(card + "/Quote").GetComponent<TMP_Text>();
            Assert.AreEqual(recalled, quote.text);
            quote.ForceMeshUpdate();
            Assert.LessOrEqual(quote.textInfo.lineCount, 2, quote.text);
            foreach (TMP_Text note in Find(card).GetComponentsInChildren<TMP_Text>())
            {
                if (note.name == "Note") Assert.Fail("중계의 한 줄과 늘 같은 한마디가 함께 떴다: " + note.text);
            }
        }

        [UnityTest]
        public IEnumerator Lineup_NumberKey_PicksTheItem()
        {
            yield return OpenLineup();
            yield return Press(Key.Digit5);
            Assert.AreEqual(ItemKind.Vacuum, Director.PlayerItem);
            yield return Press(Key.Digit2);
            Assert.AreEqual(ItemKind.Box, Director.PlayerItem);
        }

        [UnityTest]
        public IEnumerator ItemButton_Tapped_UsesOneAndTurnsOffADot()
        {
            yield return OpenRun(ItemKind.Box);
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            Assert.AreEqual(1f, Dot(0));
            Assert.AreEqual(1f, Dot(1));

            yield return Tap(ItemButton);
            yield return WaitUntil(() => me.Boxed, "상자를 씀");
            yield return null;
            Assert.AreEqual(1, me.ItemUses, "한 번 누르면 하나다");
            Assert.AreEqual(1f, Dot(0));
            Assert.AreEqual(0f, Dot(1), "남은 횟수가 준다");
            Assert.AreEqual(CatState.Free, me.State, "밀치기로 새지 않는다");

            yield return WaitUntil(() => !me.Boxed && me.ItemReady, "다시 쓸 수 있음");
            yield return Tap(ItemButton);
            yield return WaitUntil(() => me.ItemUses == 0, "둘째 상자");
            yield return null;
            Assert.AreEqual(1f, Find(Face + "/Empty").GetComponent<CanvasGroup>().alpha, "다 쓰면 빈 단추다");
        }

        /// <summary>이어 하기를 세는 동안 쥔 소품은 스틱과 밀치기처럼 이어지는 순간 쓰인다. 그 전에 떼면 없던 일이다.</summary>
        [UnityTest]
        public IEnumerator ItemButton_PressedWhileResumeCounts_IsUsedWhenHeldToTheEnd([Values] bool isHeld)
        {
            yield return OpenRun(ItemKind.Box);
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            int uses = me.ItemUses;
            yield return Tap(PauseButton);
            yield return Tap(ResumeButton);
            Assert.Greater(Match.ResumeSecondsLeft, 0f, "전제: 세는 중이다");
            Touch(2, TouchPhase.Began, CenterOf(ItemButton));
            yield return null;
            yield return null;
            if (!isHeld) Touch(2, TouchPhase.Ended, CenterOf(ItemButton));
            yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
            float until = Time.time + 0.4f;
            yield return WaitUntil(() => Time.time >= until, "이어진 뒤");
            if (isHeld) Touch(2, TouchPhase.Ended, CenterOf(ItemButton));
            yield return null;
            Assert.AreEqual(isHeld ? uses - 1 : uses, me.ItemUses);
        }

        /// <summary>시작을 기다리며 쥔 소품도 같다: 쥐고 있으면 땅! 과 함께 하나를 쓰고, 톡 누르고 떼면 없던 일이다.</summary>
        [UnityTest]
        public IEnumerator ItemButton_PressedBeforeTheStart_IsUsedWhenHeldToTheStart(
            [Values(MatchStage.Sweep, MatchStage.Prep)] MatchStage stage, [Values] bool isHeld)
        {
            yield return OpenLineup();
            Match.ChooseItem(ItemKind.Box);
            yield return SkipTo(stage);

            // 대진 카드가 떠 있는 동안 소품 단추는 누름을 받지 않는다 (카드를 넘기는 누름이 단추에 먹히지 않는다). 카드가 걷힌 프레임부터 받는다.
            yield return null;
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            int uses = me.ItemUses;
            Assert.Greater(uses, 0, "전제: 시작하기 전부터 들고 있다");
            Touch(2, TouchPhase.Began, CenterOf(ItemButton));
            yield return null;
            yield return null;
            if (!isHeld) Touch(2, TouchPhase.Ended, CenterOf(ItemButton));
            yield return WaitUntil(() => Director.Stage == MatchStage.Prep, "준비");
            Assert.AreEqual(uses, me.ItemUses, "시작하기 전에 쓰였다");
            yield return WaitUntil(() => Director.Stage == MatchStage.Run, "땅!");
            float until = Time.time + 0.4f;
            yield return WaitUntil(() => Time.time >= until, "시작한 뒤");
            Assert.AreEqual(isHeld ? uses - 1 : uses, me.ItemUses);
            Assert.AreEqual(isHeld, me.Boxed);
            if (isHeld) Touch(2, TouchPhase.Ended, CenterOf(ItemButton));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ItemKey_Pressed_UsesOne()
        {
            yield return OpenRun(ItemKind.Cucumber);
            yield return Press(Key.K);
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            yield return WaitUntil(() => me.ItemUses == 1, "K 로 쓰기");
            yield return WaitUntil(() => HasField(ItemKind.Cucumber), "놓인 오이");
        }

        [UnityTest]
        public IEnumerator ItemButton_LeftHanded_IsOnTheLeftAndWorks()
        {
            Services.Get<DeviceSettings>().SetLeftHanded(true);
            yield return OpenRun(ItemKind.Box);
            Assert.Less(CenterOf(ItemButton).x, Screen.width * 0.5f);
            yield return Tap(ItemButton);
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            yield return WaitUntil(() => me.Boxed, "왼쪽 단추로 쓰기");
        }

        [UnityTest]
        public IEnumerator Danger_OnTheGround_ShowsBeforeItHits()
        {
            yield return OpenRun(ItemKind.Cucumber);
            Match.enabled = false;
            PaintedMatchView view = Object.FindAnyObjectByType<PaintedMatchView>();

            Use(ItemKind.Cucumber);
            AdvanceUntil(() => HasField(ItemKind.Cucumber), default);
            Match.Advance(Frame, default);
            int slot = SlotOf(ItemKind.Cucumber);
            Assert.IsFalse(Director.World.GetFieldItem(slot).Armed, "전제: 아직 듣지 않는다");
            Assert.IsTrue(view.IsItemShown(slot, out bool hasZone, out _));
            Assert.IsTrue(hasZone, "듣기 전부터 자리가 보인다");

            Use(ItemKind.Spring);
            AdvanceUntil(() => HasField(ItemKind.Spring), new SimInput { MoveY = 1f });
            Match.Advance(Frame, default);
            Assert.IsTrue(view.IsItemShown(SlotOf(ItemKind.Spring), out _, out int arrows));
            Assert.Greater(arrows, 2, "발판이 보내는 쪽이 보인다");

            Use(ItemKind.Yarn);
            AdvanceUntil(() => HasField(ItemKind.Yarn), new SimInput { MoveY = 1f });
            Match.Advance(Frame, default);
            Assert.IsTrue(view.IsItemShown(SlotOf(ItemKind.Yarn), out _, out int path));
            Assert.Greater(path, 2, "털실이 굴러갈 길이 보인다");

            AdvanceUntil(() => !HasField(ItemKind.Yarn), default);
            Match.Advance(Frame, default);
        }

        [UnityTest]
        public IEnumerator Worn_BoxAndVacuum_AreDrawnOnTheCatWithTheirFront()
        {
            yield return OpenRun(ItemKind.Box);
            Match.enabled = false;
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            CatView view = Object.FindAnyObjectByType<PaintedMatchView>().GetCat(Director.PlayerCat);
            Assert.IsFalse(view.Prop.enabled);

            Use(ItemKind.Box);
            AdvanceUntil(() => me.Boxed, default);
            Match.Advance(Frame, default);
            Assert.AreEqual("SPR_Box_Worn", view.Prop.sprite.name);
            Assert.IsTrue(view.Prop.enabled && view.Guard.enabled, "상자와 튕겨 내는 정면이 보인다");
            Assert.IsFalse(view.Animator.Renderer.enabled, "고양이는 상자 속이다");

            AdvanceUntil(() => !me.Boxed, default);
            Match.Advance(Frame, default);
            Assert.IsTrue(view.Animator.Renderer.enabled);
            Assert.IsFalse(view.Guard.enabled);

            Use(ItemKind.Vacuum);
            AdvanceUntil(() => me.State == CatState.Ride, default);
            Match.Advance(Frame, default);
            Assert.AreEqual("SPR_Vacuum_Ride", view.Prop.sprite.name);
            Assert.IsTrue(view.Prop.enabled && view.Guard.enabled);
        }

        private static void Use(ItemKind kind)
        {
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            Director.World.GiveItem(Director.PlayerCat, kind, 2);
            AdvanceUntil(() => me.State == CatState.Free && me.ItemReady, default);
            Match.PressItem();
        }

        // 다른 고양이에게 맞으면 안 올 수도 있다: 끝없이 돌지 않는다
        private static void AdvanceUntil(Func<bool> condition, SimInput input)
        {
            const int Patience = 900;
            for (int i = 0; i < Patience && !condition(); i++) Match.Advance(Frame, input);
            Assert.IsTrue(condition(), "기다린 일이 오지 않았다");
        }

        private static bool HasField(ItemKind kind)
        {
            return SlotOf(kind) >= 0;
        }

        private static int SlotOf(ItemKind kind)
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = Director.World.GetFieldItem(i);
                if (item.Active && item.Kind == kind && item.Owner == Director.PlayerCat) return i;
            }

            return -1;
        }

        private static float Dot(int index)
        {
            return Find(Face + "/DotOn" + index).GetComponent<CanvasGroup>().alpha;
        }

        private IEnumerator OpenLineup()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Assert.AreEqual(MatchStage.Lineup, Director.Stage);
        }

        private IEnumerator OpenRun(ItemKind kind)
        {
            yield return OpenLineup();
            Match.ChooseItem(kind);
            yield return SkipTo(MatchStage.Run);
            yield return null;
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
