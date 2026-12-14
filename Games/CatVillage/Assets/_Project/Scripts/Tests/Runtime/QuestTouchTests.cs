using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 게시판의 실제 입력 경로를 검증한다: 게시판의 칸을 누르면 걸어가 창이 뜨고, 창의 Deliver 는 손가락을 뗀 순간에 눌린다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class QuestTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";
        private const string CatnipItemId = "Catnip";

        // 의뢰의 첫 줄(Catnip)과, 필요 수(10)보다 적게 가방에 든 수.
        private const int CatnipEntry = 0;
        private const int SomeCatnip = 4;

        // BOARD: Village 의 게시판. 막힌 칸이다. NEAR: 게시판이 화면에 보이는 길 위의 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _board = new Vector2Int(6, 17);
        private readonly Vector2Int _nearBoard = new Vector2Int(7, 14);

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
        public IEnumerator Finger_OnBoardCell_WalksAndOpensBoard()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_nearBoard);
            Region region = World.CurrentRegion;
            Assert.IsFalse(Board.IsOpen, "전제: 게시판 창이 닫혀 있다");

            // M10d S4b (C): 게시판을 보고, 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_board), "게시판이 동작 버튼의 대상이 되는 자리가 없다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(() => Board.IsOpen, "화면의 동작 버튼을 손가락으로 눌러 게시판 창이 뜸");

            Assert.IsTrue(Cycle.IsBusy, "게시판 창이 떴는데 흐름이 잠기지 않았다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Finger_OnDeliverButton_DeliversAndDoesNotWalk()
        {
            yield return LoadQuest(
                true,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, SomeCatnip)),
                0,
                PlayModeTestHelpers.QuestJson(0, 0, 0, 0, 0, 0));
            yield return OpenBoard();

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(BoardChild(DeliverButtonName).transform));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Quests.GetDelivered(CatnipEntry) == SomeCatnip, "Deliver 를 터치해 가방의 Catnip 을 냄");

            // 터치가 창 밖으로 새어 무언가 걷기를 시작했다면 IsMoving 이 참이다 (월드는 누름을 받지 않지만 회귀를 막는다).
            Assert.IsFalse(Mover.IsMoving, "Deliver 를 누른 터치가 월드로 새어 길이 잡혔다");
            Assert.IsTrue(Board.IsOpen, "Deliver 를 눌렀는데 게시판 창이 닫혔다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "낸 것이 가방에 남아 있다");

            yield return CloseBoard();
        }
    }
}
