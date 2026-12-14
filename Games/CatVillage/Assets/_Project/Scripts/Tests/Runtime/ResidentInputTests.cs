using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 마우스로 대사 창의 실제 입력 경로(포인터 누름 -> 창의 화면 전체 버튼)를 검증한다. 월드는 누름을 받지 않는다 (M10d).
    /// 화면 좌표는 누르기 직전에 구한다. 포인터 기기는 이 마우스 하나다.
    /// </summary>
    public sealed class ResidentInputTests : SceneTestBase
    {
        private const string MouseDeviceName = "TestMouse";

        // 대사 창이 떠 있는 동안 눌러 보는 핫바의 칸 (호미).
        private const int ClickedSlotIndex = 0;

        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _mouse = InputSystem.AddDevice<Mouse>(MouseDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Click_OnHotbarWhileDialogueOpen_DoesNotSelectSlot()
        {
            yield return LoadGame();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");
            yield return null;

            // 칸은 펼친 판에만 있다 (M10c S5). 창 밑의 펼친 칸을 누른다.
            ExpandHotbar();
            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(ClickedSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "핫바 자리를 클릭해 대화 흐름이 끝남");

            // 창의 화면 전체 버튼이 핫바 위에 그려져 탭을 가로챈다. 핫바를 잠그는 코드는 없다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "대사 창이 떠 있는데 핫바 칸이 골라졌다");
            Assert.IsFalse(DialoguePanel.IsOpen, "핫바 자리를 클릭했는데 대사 창이 열려 있다");
        }
    }
}
