using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>가상 터치스크린으로 실제 입력 경로를 검증한다. 포인터 기기는 테스트마다 하나만 둔다.</summary>
    public sealed class TouchInputTests : SceneTestBase
    {
        private const int TouchId = 1;
        private const float ArriveTolerance = 0.01f;
        private const string StartSpawnId = "Start";

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        [SetUp]
        public void SetUp()
        {
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touchscreen = InputSystem.AddDevice<Touchscreen>("TestTouchscreen");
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
        public IEnumerator Touch_OnWalkableCell_WalksPlayerToThatCell()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;

            Camera camera = Camera.main;
            Assert.IsNotNull(camera);
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(StartSpawnId, out Vector3 spawn));
            Vector2Int targetCell = region.WorldToCell(spawn) + new Vector2Int(0, 3);
            Assert.IsTrue(region.WalkGrid.IsWalkable(targetCell), "테스트 대상 칸이 막혀 있다");
            Vector3 target = region.CellToWorld(targetCell);
            Vector3 screenPoint = camera.WorldToScreenPoint(target);
            var touchPoint = new Vector2(screenPoint.x, screenPoint.y);

            // 손가락을 대고, 두 프레임 뒤에 뗀다.
            Queue(TouchPhase.Began, touchPoint);
            yield return null;
            yield return null;
            Queue(TouchPhase.Ended, touchPoint);

            // 걷기의 시작(IsMoving)이 아니라 도착으로 기다린다. 배속 8 에서는 느린 프레임 하나에 세 칸을 다 걸어 시작을 놓칠 수 있다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving
                      && Mathf.Abs(Player.transform.position.x - target.x) < ArriveTolerance
                      && Mathf.Abs(Player.transform.position.y - target.y) < ArriveTolerance,
                "터치한 칸에 도착");

            Assert.AreEqual(target.x, Player.transform.position.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(target.y, Player.transform.position.y, ArriveTolerance, "y 좌표");
        }

        [UnityTest]
        public IEnumerator Touch_HeldWhileConfirmOpens_ReleaseOnYesDoesNotAnswer()
        {
            yield return LoadGame();
            Assert.IsTrue(World.WarpTo("Home", "BedSide"));
            yield return null;

            ModalPanel confirm = SleepConfirm;
            Camera camera = Camera.main;
            Vector2 bedPoint = ScreenPointOfBed(camera);

            Queue(TouchPhase.Began, bedPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "손가락을 누른 채 확인 패널이 뜸");

            Button yes = FindButton(confirm, PrimaryButtonName);
            Vector2 yesPoint = RectTransformUtility.WorldToScreenPoint(null, yes.transform.position);
            Queue(TouchPhase.Moved, yesPoint);
            yield return null;
            Queue(TouchPhase.Ended, yesPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.3f);

            Assert.IsTrue(confirm.IsOpen, "월드를 누른 손가락을 Yes 위에서 떼도 눌린 것이 아니다");
            Assert.AreEqual(1, Cycle.Day);

            // 새로 누르고 떼면 눌린다.
            Queue(TouchPhase.Began, yesPoint);
            yield return null;
            yield return null;
            Queue(TouchPhase.Ended, yesPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "Yes 를 새로 탭하면 패널이 닫힘");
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
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            Queue(TouchPhase.Began, point);
            yield return null;
            yield return null;
            Queue(TouchPhase.Ended, point);

            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 탭해 닫은 뒤 흐름이 끝남");
            Assert.IsFalse(SummaryPanel.IsOpen);
            Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
            Assert.AreEqual(0f, fader.alpha, "검은 화면에 갇혔다");
        }

        private void Queue(TouchPhase phase, Vector2 position)
        {
            InputSystem.QueueStateEvent(
                _touchscreen, new TouchState { touchId = TouchId, phase = phase, position = position });
        }

        private Vector2 ScreenPointOfBed(Camera camera)
        {
            Bed bed = World.CurrentRegion.GetComponentInChildren<Bed>();
            Assert.IsNotNull(bed, "Home 에 침대가 없다");
            Vector3 point = camera.WorldToScreenPoint(bed.transform.position);
            return new Vector2(point.x, point.y);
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
