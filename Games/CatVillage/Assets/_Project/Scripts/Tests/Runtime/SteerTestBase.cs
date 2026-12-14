using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 조종 걸음(M10d S1) 시험의 부모: 가상 게임패드의 왼쪽 스틱과 가상 키보드로 Move 액션을 민다 (화면 조이스틱도 같은 가상 게임패드에 쓴다).
    /// 기기 이름이 "Test" 로 시작해 SceneTestBase 가 끝에 뗀다. 입력이 포커스와 무관하게 들어가게 하는 설정은 끝에 되돌린다.
    /// </summary>
    public abstract class SteerTestBase : SceneTestBase
    {
        private const string GamepadName = "TestSteerGamepad";
        private const string KeyboardName = "TestSteerKeyboard";

        // 걷는 중인지 볼 때 이만큼(칸)은 움직여야 한다.
        protected const float WalkedCells = 0.3f;

        // 서 있는지 볼 때 허용하는 흔들림 (월드 단위).
        protected const float StillTolerance = 0.0001f;

        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected Gamepad Pad { get; private set; }

        protected Keyboard Keys { get; private set; }

        [SetUp]
        public void SetUpSteerDevices()
        {
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Pad = InputSystem.AddDevice<Gamepad>(GamepadName);
            Keys = InputSystem.AddDevice<Keyboard>(KeyboardName);
        }

        [TearDown]
        public void TearDownSteerDevices()
        {
            if (Pad != null && Pad.added)
            {
                InputSystem.RemoveDevice(Pad);
            }

            if (Keys != null && Keys.added)
            {
                InputSystem.RemoveDevice(Keys);
            }

            Pad = null;
            Keys = null;
            InputSystem.settings.backgroundBehavior = _previousBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        /// <summary>가상 게임패드의 왼쪽 스틱을 그 값으로 민다 (다음 입력 갱신부터).</summary>
        protected void HoldStick(Vector2 value)
        {
            InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = value });
        }

        /// <summary>왼쪽 스틱을 놓는다.</summary>
        protected void ReleaseStick()
        {
            InputSystem.QueueStateEvent(Pad, new GamepadState());
        }

        /// <summary>가상 키보드에서 그 키들만 누른 상태로 둔다. 아무것도 주지 않으면 전부 뗀다.</summary>
        protected void HoldKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(Keys, new KeyboardState(keys));
        }

        /// <summary>몸의 자리 (격자 좌표: 칸 (x, y) 가 [x, x+1) × [y, y+1)).</summary>
        protected Vector2 BodyPosition => World.CurrentRegion.WorldToGrid(Player.transform.position);

        /// <summary>그 칸에서 그 방향으로 cells 칸이 전부 걸을 수 있으면 true.</summary>
        protected bool IsOpenRun(Vector2Int from, Vector2Int direction, int cells)
        {
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            for (int i = 1; i <= cells; i++)
            {
                if (!grid.IsWalkable(from + direction * i))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>그 칸에서 cells 칸이 곧게 열린 첫 방향 (오른쪽, 왼쪽, 위, 아래 순). 없으면 실패한다.</summary>
        protected Vector2Int OpenDirection(Vector2Int from, int cells)
        {
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            for (int i = 0; i < directions.Length; i++)
            {
                if (IsOpenRun(from, directions[i], cells))
                {
                    return directions[i];
                }
            }

            Assert.Fail(from + " 에서 " + cells + " 칸 곧게 열린 방향이 없다");
            return default;
        }

        /// <summary>스틱을 direction 으로 밀고 고양이가 WalkedCells 넘게 걸을 때까지 기다린다 (걷기가 시작됐다는 전제).</summary>
        protected IEnumerator SteerUntilWalking(Vector2Int direction)
        {
            Vector2 start = BodyPosition;
            HoldStick(direction);
            yield return PlayModeTestHelpers.WaitUntil(
                () => (BodyPosition - start).magnitude > WalkedCells, "스틱을 " + direction + " 쪽으로 밀어 걷기 시작함");
        }
    }
}
