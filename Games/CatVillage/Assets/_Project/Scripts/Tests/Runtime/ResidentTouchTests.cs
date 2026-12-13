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

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _nabiMorning));

            // 걷기의 시작이 아니라 결과(대사 창이 뜸)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "걸어가서 주민 옆에 도착해 대사 창이 뜸");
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
    }
}
