using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 주민과 대사 창의 실제 입력 경로를 검증한다. 버튼은 손가락을 뗀 순간에 눌린다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class ResidentTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        // Nabi 의 아침 칸과, 거기서 두 칸 왼쪽, 길에서 처음 닿는 칸.
        private readonly Vector2Int _nabiMorning = new Vector2Int(32, 16);
        private readonly Vector2Int _farFromNabi = new Vector2Int(30, 16);
        private readonly Vector2Int _leftOfNabi = new Vector2Int(31, 16);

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
        public IEnumerator Touch_OnResident_WalksIntoReachAndOpensDialogue()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_farFromNabi);
            Assert.AreEqual(_nabiMorning, ResidentCell(NabiId), "전제: Nabi 가 아침 칸에 있다");

            // M10d S4b (C): 주민 옆에 서서 주민을 보고, 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_nabiMorning), "주민이 동작 버튼의 대상이 되는 자리가 없다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "화면의 동작 버튼을 손가락으로 눌러 대사 창이 뜸");
            Assert.AreEqual(NabiId, DialoguePanel.TitleText);
            Assert.AreEqual(_leftOfNabi, PlayerCell, "주민 옆 칸에 서야 한다 (주민의 칸이 아니다)");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Touch_WhileDialogueOpen_ClosesIt()
        {
            yield return LoadGame();

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            // 창의 판은 탭을 받지 않고 그 뒤의 화면 전체 버튼이 받는다.
            Transform window = DialoguePanel.transform.Find(DialogueWindowName);
            Assert.IsNotNull(window, DialogueName + " 아래에 없다: " + DialogueWindowName);
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(window));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창의 판을 터치해 대화 흐름이 끝남");

            Assert.IsFalse(DialoguePanel.IsOpen, "창의 판을 터치했는데 대사 창이 열려 있다");
        }

        [UnityTest]
        public IEnumerator ActionButton_WhileDialogueOpen_ClosesItWithoutActingOrMovingCat()
        {
            // M10d S5: 대사 창은 화면 어디를 눌러도 닫힌다. 동작 버튼 자리를 눌러도 창이 받아 닫히고, 그 누름은 동작(다시 말걸기)도 걷기도 되지 않는다.
            yield return LoadGame();
            Vector2Int start = PlayerCell;
            int acted = Player.ActCount;

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");
            yield return null;

            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "동작 버튼 자리를 터치해 대화 흐름이 끝남");
            Assert.IsFalse(DialoguePanel.IsOpen, "동작 버튼 자리를 터치했는데 대사 창이 열려 있다");

            // 닫는 누름이 동작 버튼으로도 새면 풀린 입력이 일을 하거나 고양이가 움직인다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.AreEqual(acted, Player.ActCount, "창을 닫은 누름이 동작 버튼으로 새었다");
            Assert.AreEqual(start, PlayerCell, "창을 닫은 누름에 고양이가 자리를 떴다");
            Assert.IsFalse(Mover.IsMoving, "창을 닫은 누름에 고양이가 걷는다");
        }
    }
}
