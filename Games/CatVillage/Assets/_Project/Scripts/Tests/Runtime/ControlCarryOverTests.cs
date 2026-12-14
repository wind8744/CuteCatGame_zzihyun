using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 탭 걷기가 주제라 S5 에서 탭 길과 함께 지운 시험(분류 B)이 지키던 성질 가운데 두 엄지 조작에도 뜻이 있는 것을 새 조작으로 옮겼다 (M10d S4a).
    /// 아래 괄호 안의 이름은 지운 옛 시험이다.
    /// 옮긴 곳은 분류표(Docs/CatVillage/milestones/M10d-test-migration.md)의 "새 시험" 칸에 있다.
    /// - UI 위에서 시작한 손가락은 걷지 않는다 (TapInputTests·HoldWalkInputTests·FarmTouchTests 의 "UI 위 누름은 걷지 않는다").
    /// - 걷는 엄지를 둔 채 다른 손가락으로 핫바를 고른다 (FarmTouchTests 의 두 손가락 시험들).
    /// - 창을 연 누름을 떼는 것이 그 창의 답이 되지 않는다 (TouchInputTests.Touch_HeldWhileConfirmOpens_ReleaseOnYesDoesNotAnswer).
    /// - 누른 채 반복이 가방이 차면 그친다 (FarmTouchTests.Drag_BagFillsMidway_ClearsReservations).
    /// - 걷는 중에는 먹지 않고 (M10d R1), 멈춘 뒤 누르면 한 번만 먹는다.
    /// </summary>
    public sealed class ControlCarryOverTests : SteerTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string CatnipCropId = "Catnip";
        private const string CatnipItemId = "Catnip";
        private const int CatnipDays = 2;
        private const int FullStack = 99;
        private const int RoomForTwo = 2;
        private const int RowLength = 6;
        private const int TwoDishes = 2;
        private const int ActionTouchFinger = 2;
        private const int HotbarFinger = 3;
        private const int TapFrames = 2;
        private const float WatchSeconds = 0.3f;
        private const float HoldSeconds = 0.25f;

        // 농장 흙 아래 줄의 풀밭 (오른쪽으로 열려 있다).
        private static readonly Vector2Int BelowSoil = new Vector2Int(4, 9);

        // 흙 가운데 줄과 그 왼쪽 풀밭 (RepeatHoldTests 와 같은 줄).
        private static readonly Vector2Int RowStart = new Vector2Int(5, 11);
        private static readonly Vector2Int RowStand = new Vector2Int(4, 11);

        // 집: 침대 (1, 5) 바로 아래 칸.
        private static readonly Vector2Int BedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator Stick_HudButtonsOutsideZoneAndFingerOnButton_DoesNotWalk()
        {
            yield return LoadGameWithFarm(false, FarmRegionId, BelowSoil, PlayModeTestHelpers.FarmJson(0), null);
            yield return null;

            // 배치: 켜진 HUD 버튼(접힌 핫바, 펼친 핫바)은 조이스틱 구역과 겹치지 않는다. 겹치면 그 버튼에 댄 손가락의 몫이 조이스틱과 다툰다.
            AssertNoButtonOverlapsStickZone("접힌 핫바");
            ExpandHotbar();
            yield return null;
            AssertNoButtonOverlapsStickZone("펼친 핫바");
            Hotbar.Collapse();
            yield return null;

            // 입력: 핫바 버튼에 댄 손가락을 끌어도 걷지 않고 그 버튼이 받는다.
            Vector2 before = BodyPosition;
            yield return TouchStickAt(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()), Vector2.left);
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            ReleaseTouchStick();
            yield return null;
            yield return null;

            Assert.Less((BodyPosition - before).magnitude, StillTolerance, "핫바 버튼 위에서 시작한 손가락으로 걸었다");
        }

        [UnityTest]
        public IEnumerator Hotbar_SecondFingerWhileStickHeld_SelectsAndKeepsWalking()
        {
            yield return LoadGameWithFarm(false, FarmRegionId, BelowSoil, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "조이스틱으로 걷기 시작");

            // 다른 손가락으로 핫바를 펴고 첫 칸을 고른다.
            yield return TapWithThirdFinger(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return PlayModeTestHelpers.WaitUntil(() => Hotbar.IsExpanded, "걷는 동안 핫바가 펴짐");
            float beforeSlotX = BodyPosition.x;
            yield return TapWithThirdFinger(PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(0)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == 0, "걷는 동안 첫 칸을 고름");

            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);
            Assert.Greater(BodyPosition.x - beforeSlotX, WalkedCells, "핫바를 고르는 동안 걷기가 끊겼다");
            Assert.IsTrue(Mover.IsMoving, "핫바를 고른 뒤에도 쥔 조이스틱으로 걷는다");
            ReleaseTouchStick();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActionButton_HeldWhenSleepConfirmOpens_ReleaseDoesNotAnswer()
        {
            yield return LoadHome(false, BedSide, null);
            StandFacing(BedSide, Vector2Int.up);
            yield return TouchActionButtonDown();
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "동작 버튼으로 침대를 눌러 확인 창이 뜸");

            ReleaseActionButtonTouch();
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);

            Assert.IsTrue(SleepConfirm.IsOpen, "창을 연 손가락을 떼는 것이 창의 답이 됐다");
            Assert.IsFalse(SummaryPanel.IsOpen, "창을 연 손가락을 떼어 잠들었다");
            Assert.AreEqual(SeededDay, Cycle.Day, "날이 넘어갔다");
        }

        [UnityTest]
        public IEnumerator HoldAct_HarvestRowUntilBagFills_StopsAndKeepsWalking()
        {
            var plots = new string[RowLength];
            for (int i = 0; i < RowLength; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(FarmRegionId, RowStart.x + i, RowStart.y, CatnipCropId, CatnipDays, 0);
            }

            string bag = PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection, PlayModeTestHelpers.SlotJson(CatnipItemId, FullStack - RoomForTwo));
            yield return LoadWild(
                false, FarmRegionId, RowStand, SeededDay, SeededMinute, bag, "farm", PlayModeTestHelpers.FarmJson(0, plots));
            StandFacing(RowStand, Vector2Int.right);
            yield return null;
            Assert.AreEqual(ActionKind.Harvest, Player.Offer.Kind, "전제: 앞 칸은 다 자란 작물");

            HoldAct();
            HoldStick(Vector2.right);
            int lastX = RowStart.x + RowLength - 1;
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x >= lastX, "누른 채 줄 끝까지 걸음 (가방이 차도 걷기는 이어진다)");
            ReleaseStick();
            ReleaseAct();
            yield return null;

            Assert.AreEqual(FullStack, Bag.CountOf(CatnipItemId), "가방이 찰 때까지 거뒀다");
            Assert.IsFalse(Player.IsRepeating, "가방이 찬 뒤에도 반복이 이어졌다");
            for (int i = 0; i < RowLength; i++)
            {
                var cell = new Vector2Int(RowStart.x + i, RowStart.y);
                bool harvested = !(Farm.TryGetPlot(FarmRegionId, cell, out FarmPlot plot) && plot.HasCrop);
                Assert.AreEqual(i < RoomForTwo, harvested, "앞 두 칸만 거두고 나머지는 그대로다: " + cell);
            }
        }

        [UnityTest]
        public IEnumerator HoldAct_WhileWalkingWithDish_DoesNotEatUntilStopped()
        {
            // 걷는 동안은 먹기를 제안하지 않는다 (M10d R1): 지나가며 누른 버튼이 비싼 요리를 먹지 않게. 멈춘 뒤의 누름은 먹고, 쥔 채 두어도 한 번이다.
            string bag = PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, TwoDishes));
            yield return LoadWild(false, FarmRegionId, BelowSoil, SeededDay, SeededMinute, bag);
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "스틱으로 걷기 시작");

            Assert.AreNotEqual(ActionKind.Eat, Player.Offer.Kind, "걷는 중에 먹기가 제안됐다");
            HoldAct();
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);
            Assert.IsFalse(Cooking.IsFed, "걷는 중에 누른 버튼으로 먹었다");
            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "걷는 중에 요리가 줄었다");
            ReleaseAct();
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Eat, "멈추자 먹기가 제안됨");

            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Cooking.IsFed, "멈춘 뒤 누른 버튼으로 먹음");
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);
            ReleaseAct();
            yield return null;
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "누른 채 둔 버튼이 한 번 넘게 먹었다");
        }

        // 켜진 HUD 버튼 가운데 조이스틱 구역과 겹치는 것이 없다.
        private static void AssertNoButtonOverlapsStickZone(string when)
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Rect zone = ScreenRectOf((RectTransform)hud.Find(StickZoneName));
            Selectable[] buttons = hud.GetComponentsInChildren<Selectable>(false);
            Assert.Greater(buttons.Length, 0, "전제: 켜진 HUD 버튼이 있다");
            for (int i = 0; i < buttons.Length; i++)
            {
                Rect area = ScreenRectOf((RectTransform)buttons[i].transform);
                Assert.IsFalse(area.Overlaps(zone), when + ": HUD 버튼이 조이스틱 구역과 겹친다: " + buttons[i].name + " " + area + " / " + zone);
            }
        }

        private static Rect ScreenRectOf(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // 셋째 손가락으로 그 점을 두 프레임 눌렀다 뗀다.
        private IEnumerator TapWithThirdFinger(Vector2 point)
        {
            PlayModeTestHelpers.QueueTouch(ControlTouch, HotbarFinger, TouchPhase.Began, point);
            for (int i = 0; i < TapFrames; i++)
            {
                yield return null;
            }

            PlayModeTestHelpers.QueueTouch(ControlTouch, HotbarFinger, TouchPhase.Ended, point);
            for (int i = 0; i < TapFrames; i++)
            {
                yield return null;
            }
        }

        // 동작 버튼에 손가락을 대고 떼지 않는다 (ReleaseActionButtonTouch 로 뗀다).
        private IEnumerator TouchActionButtonDown()
        {
            yield return null;
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionTouchFinger, TouchPhase.Began, ActionButtonPoint());
            yield return null;
        }

        private void ReleaseActionButtonTouch()
        {
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionTouchFinger, TouchPhase.Ended, ActionButtonPoint());
        }

        private static Vector2 ActionButtonPoint()
        {
            var button = (RectTransform)GameObject.Find(HudCanvasName).transform.Find(ActionButtonName);
            return RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
        }
    }
}
