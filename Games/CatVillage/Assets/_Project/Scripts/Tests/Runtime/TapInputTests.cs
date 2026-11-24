using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 실제 입력 경로(포인터 누름 -> 입력 액션 -> 화면 좌표 변환 -> 길찾기)를 검증한다.
    /// 가상 마우스를 추가하고 입력 시스템에 상태 이벤트를 직접 넣는다.
    /// </summary>
    public sealed class TapInputTests : SceneTestBase
    {
        private const float TestTimeScale = 8f;
        private const float ArriveTolerance = 0.01f;
        private const string StartSpawnId = "Start";
        private const string BlockerName = "TestBlocker";

        // "움직이지 않는다"를 볼 때 기다리는 실제 시간. 배속 8 에서 세 칸을 걷는 데 0.1초가 걸리지 않는다.
        private const float NoMoveSeconds = 0.3f;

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

            _mouse = InputSystem.AddDevice<Mouse>("TestMouse");
            Time.timeScale = TestTimeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;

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
        public IEnumerator Tap_OnWalkableCell_WalksPlayerToThatCell()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return null;

            WorldController world = Object.FindAnyObjectByType<WorldController>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(world);
            Assert.IsNotNull(player);
            CatMover mover = player.GetComponent<CatMover>();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);

            Region region = world.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(StartSpawnId, out Vector3 spawn));
            Vector2Int targetCell = region.WorldToCell(spawn) + new Vector2Int(0, 3);
            Assert.IsTrue(region.WalkGrid.IsWalkable(targetCell), "테스트 대상 칸이 막혀 있다");
            Vector3 target = region.CellToWorld(targetCell);
            Vector3 screenPoint = camera.WorldToScreenPoint(target);
            var pointer = new Vector2(screenPoint.x, screenPoint.y);

            // 포인터를 옮긴 뒤 누르고, 다음 프레임에 뗀다.
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer });

            // 걷기의 시작(IsMoving)이 아니라 결과로 기다린다. 배속 8 에서는 느린 프레임 하나에 세 칸을 다 걸어 시작을 놓칠 수 있다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => !mover.IsMoving
                      && Mathf.Abs(player.transform.position.x - target.x) < ArriveTolerance
                      && Mathf.Abs(player.transform.position.y - target.y) < ArriveTolerance,
                "탭한 칸에 도착");

            Assert.AreEqual(target.x, player.transform.position.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(target.y, player.transform.position.y, ArriveTolerance, "y 좌표");
        }

        [UnityTest]
        public IEnumerator Tap_OnUiRaycastTarget_DoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector2 pointer = ScreenPointOfWalkableCell();
            Vector3 startPosition = Player.transform.position;

            // 입력 잠금과 무관하게, 화면을 덮은 UI 가 월드 탭을 막는지만 떼어 본다.
            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsNotNull(hud, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            var blocker = new GameObject(BlockerName, typeof(RectTransform), typeof(Image));
            var blockerRect = (RectTransform)blocker.transform;
            blockerRect.SetParent(hud.transform, false);
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().raycastTarget = true;
            yield return null;
            yield return null;

            yield return ClickAt(pointer);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 UI 가 막았는지 알 수 없다");
            Assert.IsFalse(Mover.IsMoving, "UI 위를 탭했는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);

            // 가리던 UI 를 치우면 같은 탭이 고양이를 걷게 한다. 걷기의 시작이 아니라 위치가 달라진 것으로 기다린다.
            Object.Destroy(blocker);
            yield return null;
            yield return null;

            yield return ClickAt(pointer);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector3.Distance(Player.transform.position, startPosition) > ArriveTolerance,
                "UI 를 치운 뒤 탭한 쪽으로 움직임");
        }

        [UnityTest]
        public IEnumerator Tap_WhileConfirmOpen_DoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector2 pointer = ScreenPointOfWalkableCell();
            Vector3 startPosition = Player.transform.position;

            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            yield return ClickAt(pointer);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);

            Assert.IsFalse(Mover.IsMoving, "확인 패널이 떠 있는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
            Assert.IsTrue(SleepConfirm.IsOpen, "월드를 탭했는데 확인 패널이 닫혔다");

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !SleepConfirm.IsOpen, "No 를 눌러 패널이 닫힘");
        }

        // 기존 테스트와 같은 순서: 포인터를 옮긴 뒤 누르고, 두 프레임 뒤에 뗀다.
        private IEnumerator ClickAt(Vector2 pointer)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = pointer });
        }

        // 시작 지점에서 위로 세 칸 떨어진, 걸을 수 있는 칸의 화면 좌표.
        private Vector2 ScreenPointOfWalkableCell()
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(StartSpawnId, out Vector3 spawn));
            Vector2Int targetCell = region.WorldToCell(spawn) + new Vector2Int(0, 3);
            Assert.IsTrue(region.WalkGrid.IsWalkable(targetCell), "테스트 대상 칸이 막혀 있다");
            Vector3 screenPoint = camera.WorldToScreenPoint(region.CellToWorld(targetCell));
            return new Vector2(screenPoint.x, screenPoint.y);
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, ArriveTolerance, "y 좌표");
        }
    }
}
