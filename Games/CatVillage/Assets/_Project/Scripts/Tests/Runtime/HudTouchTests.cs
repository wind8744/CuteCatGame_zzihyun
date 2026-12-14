using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// HUD 의 창과 핫바를 가상 손가락의 실제 입력 경로로 누른다. 월드는 누름을 받지 않는다 (M10d): UI 의 누름은 그 UI 의 일만 하고 고양이를 움직이지 않는다.
    /// M10d S5 에서 지운 TouchInputTests·FarmTouchTests 가운데 UI 를 보던 시험을 옮겼다.
    /// </summary>
    public sealed class HudTouchTests : SceneTestBase
    {
        private const string HoeItemId = "Hoe";

        // 새 게임의 가방에서 호미가 든 칸.
        private const int HoeSlotIndex = 0;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        private const float PositionTolerance = 0.01f;

        [UnityTest]
        public IEnumerator Touch_OnHotbarSlot_SelectsSlotAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");
            Assert.AreEqual(HoeItemId, Bag.GetItemId(HoeSlotIndex), "전제: 호미는 칸 0 에 있다");

            ExpandHotbar();
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(HoeSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == HoeSlotIndex, "터치한 칸이 골라짐");

            // 같은 손가락이 조이스틱이 되면 고양이가 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 누름을 막았는지 알 수 없다");
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "터치 한 번에 칸이 한 번만 눌려야 한다");
            Assert.IsTrue(Hotbar.IsSelected(HoeSlotIndex), "핫바에 선택 표시가 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바 칸을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(startPosition.x, Player.transform.position.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(startPosition.y, Player.transform.position.y, PositionTolerance, "y 좌표");
        }

        [UnityTest]
        public IEnumerator Touch_OnSummaryOverBlackScreen_ClosesSummary()
        {
            yield return LoadGame();
            ScreenFader screenFader = Object.FindAnyObjectByType<ScreenFader>();
            Assert.IsNotNull(screenFader, "게임 씬에 ScreenFader 가 없다");
            CanvasGroup fader = screenFader.GetComponent<CanvasGroup>();

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            // 패널이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;
            Assert.AreEqual(1f, fader.alpha, "전제: 정산은 검은 화면 위에 뜬다");
            Assert.IsTrue(fader.blocksRaycasts, "전제: 페이더가 레이캐스트를 받는 상태다");

            Button button = FindButton(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.TouchAt(
                ControlTouch, RectTransformUtility.WorldToScreenPoint(null, button.transform.position));

            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 터치해 닫은 뒤 흐름이 끝남");
            Assert.IsFalse(SummaryPanel.IsOpen);
            Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
            Assert.AreEqual(0f, fader.alpha, "검은 화면에 갇혔다");
        }

        private static Button FindButton(Component root, string buttonName)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name == buttonName)
                {
                    return buttons[i];
                }
            }

            Assert.Fail("버튼이 없다: " + buttonName);
            return null;
        }
    }
}
