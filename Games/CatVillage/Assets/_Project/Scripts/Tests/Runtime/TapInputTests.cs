using System.Collections;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 실제 입력 경로(포인터 누름 -> 입력 액션 -> 화면 좌표 변환 -> 길찾기)를 검증한다.
    /// 가상 마우스를 추가하고 입력 시스템에 상태 이벤트를 직접 넣는다.
    /// </summary>
    public sealed class TapInputTests
    {
        private const float TestTimeScale = 8f;
        private const float ArriveTolerance = 0.01f;
        private const string StartSpawnId = "Start";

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

            yield return PlayModeTestHelpers.WaitUntil(() => mover.IsMoving, "탭한 뒤 이동 시작");
            yield return PlayModeTestHelpers.WaitUntil(() => !mover.IsMoving, "탭한 칸에 도착");

            Assert.AreEqual(target.x, player.transform.position.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(target.y, player.transform.position.y, ArriveTolerance, "y 좌표");
        }
    }
}
