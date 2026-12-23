using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 키보드로 하는 창과 HUD (M10d S6b, 설계 2.9). UI 모듈의 move/submit 을 뺐으므로(S0) 창의 키는 HudKeys 가 맡는다.
    /// - 창: 스페이스·엔터 = 기본 버튼, Esc = 닫기(닫기만 있는 창) 또는 둘째 버튼, F = 주기. 창이 막 열린 동안(막)과, 창이 열리기 전부터 누른 키로는 하지 않는다.
    /// - 창 없을 때: 1–9·0 = 핫바 칸, Q·E = 앞뒤 칸, I = 가방 펼치기, M = 지도, Esc = 펼친 가방 접기 또는 설정.
    /// - 조작이 잠긴 동안(창·흐름) 화면 조이스틱과 동작 버튼은 숨고 손가락을 놓는다 (ControlsLockChanged).
    /// - 키 표시: 키보드를 쓰면 뭉치에 글쇠 이름이 보이고, 화면을 누르면 숨는다.
    /// </summary>
    public sealed class HudKeysTests : SceneTestBase
    {
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const int CarriedCount = 3;
        private const int FirstDay = 1;
        private const int WakeMinute = 360;

        // 키를 누른 채로 두는 프레임 (액션이 눌림을 읽는다).
        private const int PressFrames = 2;

        private readonly Vector2Int _start = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Escape_OnCloseOnlyWindow_ClosesItAfterGuard()
        {
            yield return LoadGame();
            yield return OpenShop();
            yield return PressKey(Key.Escape);
            Assert.IsTrue(Shop.IsOpen, "막이 걷히기 전의 Esc 로 가게 창이 닫혔다");

            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Esc 로 가게 창이 닫힘");
            Assert.IsFalse(Shop.IsOpen);
        }

        [UnityTest]
        public IEnumerator Space_HeldFromBeforeDialogue_AnswersOnlyAfterPressedAgain()
        {
            yield return LoadGame();
            HoldKeys(Key.Space);
            yield return null;
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 열렸다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(GuardSeconds() * 2f);
            Assert.IsFalse(Object.FindAnyObjectByType<HudKeys>().IsWindowArmed, "누른 채인 스페이스가 떼어지기 전에 창이 키를 받는다");
            Assert.IsTrue(DialoguePanel.IsOpen, "창이 열리기 전부터 누른 스페이스로 대사 창이 닫혔다");

            HoldKeys();
            yield return null;
            yield return PressKey(Key.Space);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "스페이스로 대사 창이 닫힘");
            Assert.IsFalse(DialoguePanel.IsOpen);
        }

        [UnityTest]
        public IEnumerator Enter_OnSleepConfirmAndSummary_SleepsThenDismisses()
        {
            yield return LoadGame();
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "엔터로 잠들어 정산이 열림");

            yield return WaitForKeyGuard();
            yield return PressKey(Key.Space);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "스페이스로 정산이 닫힘");
            Assert.IsFalse(SummaryPanel.IsOpen);
        }

        [UnityTest]
        public IEnumerator Escape_OnSleepConfirm_StaysAwake()
        {
            yield return LoadGame();
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Esc 로 잠 확인 창이 닫힘");
            Assert.IsFalse(SleepConfirm.IsOpen);
            Assert.IsFalse(SummaryPanel.IsOpen, "Esc 로 잠들었다");
        }

        [UnityTest]
        public IEnumerator F_InDialogueWithGift_Gives()
        {
            yield return LoadWithBag();
            SelectItem(PumpkinItemId);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "전제: 주기 버튼이 있다");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.F);
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.CountOf(PumpkinItemId) == CarriedCount - 1, "F 로 호박을 건넴");
            Assert.IsTrue(DialoguePanel.IsOpen, "주기 뒤에 대사 창은 고마움을 말하며 열려 있다");
            yield return PressKey(Key.Space);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "스페이스로 대사 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator HotbarKeys_WithoutWindow_PickStepAndExpand()
        {
            yield return LoadWithBag();
            yield return PressKey(Key.Digit2);
            Assert.AreEqual(1, Hotbar.SelectedIndex, "2 로 둘째 칸을 고르지 않았다");
            Assert.AreEqual(1, Bag.SelectedIndex, "2 로 가방의 둘째 칸을 들지 않았다");

            yield return PressKey(Key.E);
            Assert.AreEqual(2, Bag.SelectedIndex, "E 로 다음 칸을 들지 않았다");
            yield return PressKey(Key.Q);
            yield return PressKey(Key.Q);
            Assert.AreEqual(0, Bag.SelectedIndex, "Q 로 앞 칸을 들지 않았다");

            using (var presses = new EventLog<ButtonPressed>())
            {
                yield return PressKey(Key.I);
                Assert.IsTrue(Hotbar.IsExpanded, "I 로 가방이 펼쳐지지 않았다");
                Assert.AreEqual(1, presses.Count, "손가락으로 펼칠 때 나는 톡이 I 에는 없다");
            }

            yield return PressKey(Key.Escape);
            Assert.IsFalse(Hotbar.IsExpanded, "Esc 로 펼친 가방이 접히지 않았다");
            Assert.IsFalse(Settings().IsOpen, "가방을 접는 Esc 로 설정도 열렸다");
        }

        [UnityTest]
        public IEnumerator NumberKeys_PressedWhileAnotherHeld_EachKeyPicksItsSlot()
        {
            // 숫자 키는 키마다 판정한다 (M10d R1): 1 을 누른 채 3 을 누르면 셋째 칸, 그대로 2 를 더 누르면 둘째 칸.
            yield return LoadWithBag();
            HoldKeys(Key.Digit1);
            yield return null;
            yield return null;
            Assert.AreEqual(0, Bag.SelectedIndex, "1 로 첫 칸을 들지 않았다");

            HoldKeys(Key.Digit1, Key.Digit3);
            yield return null;
            yield return null;
            Assert.AreEqual(2, Bag.SelectedIndex, "1 을 누른 채 누른 3 이 셋째 칸을 들지 않았다");

            HoldKeys(Key.Digit1, Key.Digit3, Key.Digit2);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Bag.SelectedIndex, "두 키를 누른 채 누른 2 가 둘째 칸을 들지 않았다");

            // 키를 떼는 것은 고르기가 아니다.
            HoldKeys(Key.Digit3);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Bag.SelectedIndex, "키를 뗀 것이 칸을 바꿨다");
            HoldKeys();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapAndSettingsKeys_WithoutWindow_OpenThemAndEscapeCloses()
        {
            yield return LoadGame();
            yield return PressKey(Key.M);
            Assert.IsTrue(Map().IsOpen, "M 으로 지도가 열리지 않았다");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !Map().IsOpen && !Cycle.IsBusy, "Esc 로 지도가 닫힘");

            yield return PressKey(Key.Escape);
            Assert.IsTrue(Settings().IsOpen, "창이 없을 때 Esc 로 설정이 열리지 않았다");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !Settings().IsOpen && !Cycle.IsBusy, "Esc 로 설정이 닫힘");
        }

        [UnityTest]
        public IEnumerator HotbarKeys_WhileWindowOpen_DoNothing()
        {
            yield return LoadWithBag();
            int before = Bag.SelectedIndex;
            yield return OpenShop();
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Digit3);
            yield return PressKey(Key.I);
            yield return PressKey(Key.M);
            Assert.AreEqual(before, Bag.SelectedIndex, "창이 열린 동안 숫자 키로 든 것이 바뀌었다");
            Assert.IsFalse(Hotbar.IsExpanded, "창이 열린 동안 I 로 가방이 펼쳐졌다");
            Assert.IsFalse(Map().IsOpen, "창이 열린 동안 M 으로 지도가 열렸다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Window_WhileStickAndActionHeld_HidesThemAndReleasesFingers()
        {
            yield return LoadGame();
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            ActionPadButton action = Object.FindAnyObjectByType<ActionPadButton>();
            var actionGroup = action.GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, actionGroup.alpha, "전제: 동작 버튼이 보인다");

            yield return TouchStick(Vector2.right);
            yield return OpenShop();
            Assert.IsTrue(stick.IsLocked, "창이 열렸는데 조이스틱이 잠기지 않았다");
            Assert.IsTrue(action.IsLocked, "창이 열렸는데 동작 버튼이 잠기지 않았다");
            Assert.AreEqual(0f, actionGroup.alpha, "창이 열린 동안 동작 버튼이 보인다");
            Assert.IsFalse(actionGroup.blocksRaycasts, "창이 열린 동안 동작 버튼이 누름을 받는다");
            Assert.IsFalse(stick.IsHeld, "창이 열렸는데 조이스틱이 손가락을 놓지 않았다");

            ReleaseTouchStick();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();
            yield return null;
            Assert.IsFalse(stick.IsLocked, "창이 닫혔는데 조이스틱이 잠겨 있다");
            Assert.AreEqual(1f, actionGroup.alpha, "창이 닫혔는데 동작 버튼이 숨어 있다");
            Assert.IsTrue(actionGroup.blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator KeyHints_AfterKeyboard_ShowAndHideOnTouch()
        {
            yield return LoadGame();
            KeyHints hints = Object.FindAnyObjectByType<KeyHints>();
            Assert.IsNotNull(hints, "HUD 에 KeyHints 가 없다");
            Assert.IsFalse(hints.IsShown, "처음부터 키 표시가 보인다");

            yield return PressKey(Key.LeftShift);
            Assert.IsTrue(hints.IsShown, "키보드를 눌렀는데 키 표시가 보이지 않는다");

            PlayModeTestHelpers.QueueTouch(ControlTouch, 1, UnityEngine.InputSystem.TouchPhase.Began, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return null;
            yield return null;
            PlayModeTestHelpers.QueueTouch(ControlTouch, 1, UnityEngine.InputSystem.TouchPhase.Ended, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return null;
            Assert.IsFalse(hints.IsShown, "화면을 눌렀는데 키 표시가 남았다");
        }

        private IEnumerator LoadWithBag()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCount));
            return LoadGameWithResidents(false, FirstDay, WakeMinute, PlayModeTestHelpers.VillageRegionId, _start, bag, null);
        }

        private static float GuardSeconds()
        {
            return PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.GameSettings>().WindowTapGuardSeconds;
        }

        // 떠 있는 창이 키를 받을 때까지 (막는 시간이 지나고 키가 떼어짐) 기다린다. 사람의 다음 키가 막 뜬 창보다 늦게 오는 것과 같다.
        private static IEnumerator WaitForKeyGuard()
        {
            HudKeys keys = Object.FindAnyObjectByType<HudKeys>();
            Assert.IsNotNull(keys, "HUD 에 HudKeys 가 없다");
            yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
        }

        // 가상 키보드에서 그 키를 눌렀다 뗀다.
        private IEnumerator PressKey(Key key)
        {
            HoldKeys(key);
            for (int i = 0; i < PressFrames; i++)
            {
                yield return null;
            }

            HoldKeys();
            yield return null;
        }

        private static MapPanel Map()
        {
            MapPanel map = Object.FindAnyObjectByType<MapPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(map, "지도 창이 없다");
            return map;
        }

        private static SettingsPanel Settings()
        {
            SettingsPanel settings = Object.FindAnyObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(settings, "설정 창이 없다");
            return settings;
        }
    }
}
