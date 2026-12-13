using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 마우스로 주민과 대사 창의 실제 입력 경로(포인터 누름 -> UI 판정 -> 창의 버튼 또는 월드 탭 -> 걸어가서 대화)를 검증한다.
    /// 화면 좌표는 누르기 직전에 구한다. 포인터 기기는 이 마우스 하나다.
    /// </summary>
    public sealed class ResidentInputTests : SceneTestBase
    {
        private const string ClockName = "Clock";
        private const string SlotNamePrefix = "Slot";
        private const string MouseDeviceName = "TestMouse";

        // 대사 창이 떠 있는 동안 눌러 보는 핫바의 칸 (호미).
        private const int ClickedSlotIndex = 0;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        // Village 의 스폰 Start 와, 거기서 보면 시계·핫바·안내에 걸리지 않는 풀밭 (대사 창이 뜨면 창의 판 안이다).
        private readonly Vector2Int _start = new Vector2Int(7, 12);
        private readonly Vector2Int _grass = new Vector2Int(4, 14);

        // Mochi 의 아침 칸과, 거기서 세 칸 오른쪽, 길에서 처음 닿는 칸.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _farFromMochi = new Vector2Int(11, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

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
        public IEnumerator Click_OnResident_WalksIntoReachAndOpensDialogue()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_farFromMochi);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");
            Assert.IsFalse(DialoguePanel.IsOpen, "전제: 대사 창은 닫힌 채로 시작한다");

            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _mochiMorning);
            AssertOutsideHud(point);

            yield return PlayModeTestHelpers.ClickAt(_mouse, point);

            // 창은 탭한 프레임에 뜨고 (M10c S2), 고양이는 창 뒤에서 주민 옆까지 걸어온다.
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "주민을 클릭해 대사 창이 뜸");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 주민 옆에 도착함");
            Assert.IsTrue(DialoguePanel.IsOpen, "걷는 동안 대사 창이 닫혔다");
            Assert.AreEqual(_rightOfMochi, PlayerCell, "주민 옆 칸에 서야 한다 (주민의 칸이 아니다)");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId));

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Click_WhileDialogueOpen_ClosesItWithoutMovingCat()
        {
            yield return LoadGame();
            Assert.AreEqual(_start, PlayerCell, "전제: 고양이가 시작 지점에 있다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_grass), "전제: 눌러 볼 칸은 걸을 수 있다");

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            // 대사 창은 아무 데나 누르면 닫힌다. 화면 전체의 버튼이 받는다.
            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _grass);
            Assert.IsTrue(new Rect(0f, 0f, Screen.width, Screen.height).Contains(point), "전제: 눌러 볼 칸이 화면 안에 있다: " + point);
            yield return PlayModeTestHelpers.ClickAt(_mouse, point);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "화면을 클릭해 대화 흐름이 끝남");
            Assert.IsFalse(DialoguePanel.IsOpen, "화면을 클릭했는데 대사 창이 열려 있다");

            // 닫는 클릭이 월드로도 새면 입력이 풀린 고양이가 그 칸으로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(_start, PlayerCell, "창을 닫은 클릭이 월드로 새어 고양이가 자리를 떴다");
            Assert.IsFalse(Mover.IsMoving, "창을 닫은 클릭이 월드로 새어 고양이가 걷는다");
        }

        [UnityTest]
        public IEnumerator Click_OnHotbarWhileDialogueOpen_DoesNotSelectSlot()
        {
            yield return LoadGame();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");
            yield return null;

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(FindSlot(ClickedSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "핫바 자리를 클릭해 대화 흐름이 끝남");

            // 창의 화면 전체 버튼이 핫바 위에 그려져 탭을 가로챈다. 핫바를 잠그는 코드는 없다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "대사 창이 떠 있는데 핫바 칸이 골라졌다");
            Assert.IsFalse(DialoguePanel.IsOpen, "핫바 자리를 클릭했는데 대사 창이 열려 있다");
        }

        // 누를 점이 시계, 핫바, 안내의 사각형 밖이어야 월드 탭으로 간다.
        private static void AssertOutsideHud(Vector2 point)
        {
            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsTrue(hud != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            string[] names = { ClockName, HotbarName, NoticeName };
            for (int i = 0; i < names.Length; i++)
            {
                Transform child = hud.transform.Find(names[i]);
                Assert.IsTrue(child != null, HudCanvasName + " 아래에 없다: " + names[i]);
                AssertOutside((RectTransform)child, point);
            }
        }

        private static void AssertOutside(RectTransform rect, Vector2 point)
        {
            Assert.IsFalse(
                RectTransformUtility.RectangleContainsScreenPoint(rect, point, null),
                "전제: 누를 좌표가 " + rect.name + " 의 밖이다");
        }

        // 핫바의 칸. 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform FindSlot(int index)
        {
            string slotName = SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform slot = Hotbar.transform.Find(slotName);
            Assert.IsNotNull(slot, "핫바 아래에 칸이 없다: " + slotName);
            return slot;
        }
    }
}
