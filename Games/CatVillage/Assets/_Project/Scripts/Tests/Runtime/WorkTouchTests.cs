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
    /// 가상 터치스크린으로 일꾼 게시판의 실제 입력 경로를 검증한다: 게시판의 칸을 누르면 걸어가 창이 뜨고, 창의 주민 버튼은 손가락을 뗀 순간에 눌리고,
    /// 창이 떠 있는 동안에는 그 밑의 핫바가 눌리지 않는다. 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class WorkTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 일의 번호 (창의 줄)와 주민의 열.
        private const int WaterJob = 0;
        private const int NabiColumn = 1;

        // UI_Work 아래에서 창의 줄까지의 길 (뒤에 줄 번호가 붙는다)과 줄 안의 버튼의 이름 (뒤에 열 번호가 붙는다).
        private const string RowPath = "Content/Window/Row";
        private const string CellNamePrefix = "Cell";

        private const int ThirdDay = 3;

        // 손가락을 뗀 뒤 결과가 없음을 볼 때 넘기는 프레임 수. 떼는 이벤트는 다음 프레임에 처리된다.
        private const int SettleFrames = 3;

        // 새 게임의 가방에서 고른 칸이 없을 때의 번호와, 테스트가 누르는 핫바의 첫 칸.
        private const int NoSelection = -1;
        private const int FirstHotbarSlot = 0;

        // 집의 일꾼 게시판(막힌 칸), 그 앞에 서는 칸, 문 앞(FromFarm).
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _board = new Vector2Int(4, 6);
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _homeDoor = new Vector2Int(4, 1);

        private Touchscreen _touchscreen;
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

            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_touchscreen != null)
            {
                InputSystem.RemoveDevice(_touchscreen);
                _touchscreen = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Finger_OnBoardCell_WalksAndOpensWindow()
        {
            yield return LoadWork(false, PlayModeTestHelpers.HomeRegionId, _homeDoor, ThirdDay, null, null, null, null);
            Time.timeScale = FastTimeScale;
            StandAt(_homeDoor);
            Region region = World.CurrentRegion;
            Assert.IsFalse(WorkWindow.IsOpen, "전제: 일꾼 창이 닫혀 있다");

            // 그 칸의 화면 좌표에 탭을 받는 UI 가 있으면 손가락이 월드에 닿지 않아 창이 뜨지 않는다 (게시판은 시계 판의 아래다).
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfCell(region, _board));
            yield return PlayModeTestHelpers.WaitUntil(() => WorkWindow.IsOpen, "게시판의 칸을 터치해 걸어가 일꾼 창이 뜸");

            Assert.IsTrue(Cycle.IsBusy, "일꾼 창이 떴는데 흐름이 잠기지 않았다");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_boardFront, PlayerCell, "게시판 바로 아래의 칸에 서야 한다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Finger_OnCellButton_Assigns()
        {
            yield return LoadBoard();
            yield return OpenWorkBoard();

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(CellButton(WaterJob, NabiColumn)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Work.GetWorkerId(WaterJob) == NabiId, "주민의 버튼을 터치해 일을 맡김");

            Assert.IsTrue(WorkWindow.IsOpen, "버튼을 눌렀는데 일꾼 창이 닫혔다");
            Assert.IsTrue(Notice.IsVisible, "맡긴 안내가 뜨지 않았다");
            Assert.AreEqual(HiredText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Finger_OnHotbarWhileOpen_DoesNotSelectAndSelectsAfterClose()
        {
            yield return LoadBoard();
            Assert.AreEqual(NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            yield return OpenWorkBoard();
            yield return null;

            // 핫바의 칸은 창의 밖이고 가림막의 밑이다. 핫바에는 잠금이 없어 가림막이 막아야 한다. 칸은 펼친 판에만 있다.
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(FirstHotbarSlot));
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return WaitFrames(SettleFrames);

            Assert.AreEqual(NoSelection, Bag.SelectedIndex, "일꾼 창이 떠 있는데 핫바의 칸이 골라졌다");
            Assert.IsTrue(WorkWindow.IsOpen, "핫바를 눌렀는데 일꾼 창이 닫혔다");

            yield return CloseWorkBoard();

            // 같은 좌표가 정말 핫바의 칸이다. 창을 닫으면 그 터치가 칸을 고른다 (앞의 단언이 빈 단언이 아니다).
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == FirstHotbarSlot, "창을 닫은 뒤 같은 좌표의 터치가 핫바의 첫 칸을 고름");
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. 재화 100, 시작 가방, 주민 셋 다 문턱의 호감도.
        private IEnumerator LoadBoard()
        {
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, null);
        }

        // 일꾼 창의 그 줄의 그 열의 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform CellButton(int row, int column)
        {
            string path = RowPath + row.ToString(CultureInfo.InvariantCulture)
                + "/" + CellNamePrefix + column.ToString(CultureInfo.InvariantCulture);
            Transform button = WorkWindow.transform.Find(path);
            Assert.IsTrue(button != null, WorkName + " 아래에 버튼이 없다: " + path);
            return button;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
