using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 두 엄지 조작(M10d)으로 시험하는 도우미. 탭 길(TapCell, RequestMoveTo)의 후계다 (M10d S4a, 분류표 Docs/CatVillage/milestones/M10d-test-migration.md).
    /// - 결과를 보는 시험: UseCell(칸) — 닿는 옆 칸에 순간 이동해 그 칸을 보고 동작 버튼 한 번. Act() — 지금 자리에서 동작 버튼 한 번.
    /// - 걷기가 주제인 시험: WalkToCell(칸) — 가상 게임패드의 스틱으로 실제로 걷는다 (포털이면 넘어갈 때까지).
    /// - 입력 장치: HoldStick·ReleaseStick·HoldAct·ReleaseAct·HoldKeys (가상 게임패드·키보드), TouchStick·ReleaseTouchStick·TouchActionButton (가상 손가락으로 화면의 조이스틱·버튼).
    /// 가상 기기는 처음 쓸 때 더하고 이름이 "Test" 로 시작해 끝에 뗀다. 입력이 포커스와 무관하게 들어가게 한 설정도 끝에 되돌린다.
    /// </summary>
    public abstract partial class SceneTestBase
    {
        private const string ControlPadName = "TestControlGamepad";
        private const string ControlKeyboardName = "TestControlKeyboard";
        private const string ControlTouchscreenName = "TestControlTouchscreen";

        // 화면 조이스틱·동작 버튼을 누르는 손가락. 두 손가락이 함께 닿을 수 있다.
        private const int StickFingerId = 1;
        private const int ActionFingerId = 2;

        // 화면 조이스틱을 대는 자리 (화면 비율). 왼쪽 아래 구역 안이다.
        private static readonly Vector2 StickTouchRatio = new Vector2(0.2f, 0.35f);

        // 손가락을 반지름까지 끄는 데 나누는 프레임.
        private const int StickDragFrames = 3;

        // WalkToCell: 길의 칸 가운데를 이만큼(칸) 지나면 다음 칸을 겨눈다. 마지막 칸은 가운데에서 이만큼 안에 들면 선다.
        private const float WaypointPassCells = 0.05f;
        private const float ArriveCells = 0.3f;
        private const float HalfCellOffset = 0.5f;

        private static readonly Vector2Int[] FourSides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private static readonly Vector2Int[] DiagonalSides =
        {
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1),
        };

        private Gamepad _controlPad;
        private Keyboard _controlKeys;
        private Touchscreen _controlTouch;
        private bool _hasControlInputSettings;
        private InputSettings.BackgroundBehavior _savedBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;
        private Vector2 _padStick;
        private bool _padActHeld;
        private Vector2 _touchStickPoint;

        /// <summary>가상 게임패드 (Move = 왼쪽 스틱, Act = 아래 버튼). 처음 부를 때 더한다.</summary>
        protected Gamepad Pad
        {
            get
            {
                if (_controlPad == null || !_controlPad.added)
                {
                    PrepareControlInput();
                    _controlPad = InputSystem.AddDevice<Gamepad>(ControlPadName);
                }

                return _controlPad;
            }
        }

        /// <summary>가상 키보드 (Move = WASD·방향키, Act = 스페이스). 처음 부를 때 더한다.</summary>
        protected Keyboard Keys
        {
            get
            {
                if (_controlKeys == null || !_controlKeys.added)
                {
                    PrepareControlInput();
                    _controlKeys = InputSystem.AddDevice<Keyboard>(ControlKeyboardName);
                }

                return _controlKeys;
            }
        }

        /// <summary>가상 터치스크린 (화면 조이스틱·동작 버튼·핫바를 손가락으로 누를 때). 처음 부를 때 더한다. 손가락 1 은 조이스틱, 2 는 동작 버튼이 쓴다.</summary>
        protected Touchscreen ControlTouch
        {
            get
            {
                if (_controlTouch == null || !_controlTouch.added)
                {
                    PrepareControlInput();
                    _controlTouch = InputSystem.AddDevice<Touchscreen>(ControlTouchscreenName);
                }

                return _controlTouch;
            }
        }

        /// <summary>
        /// 동작 버튼 한 번과 같은 공개 API (Player.Act): 지금 자리와 방향으로 제안을 골라 그 자리에서 한다. 동기라 [정지] 에서도 된다.
        /// 한 일이 있으면 true. 탭 길의 TapSelf 의 후계는 UseOwnCell 이다.
        /// </summary>
        protected bool Act()
        {
            return Player.Act();
        }

        /// <summary>
        /// 고양이를 stand 칸 가운데에 세우고 facing(위·아래·왼쪽·오른쪽) 을 보게 한다. 동기라 [정지] 에서도 된다.
        /// 조종 한 프레임(Player.Steer)으로 방향만 바꾸고 다시 그 칸 가운데에 놓는다. 낚시 중이면 방향은 그대로다 (게임과 같다).
        /// </summary>
        protected void StandFacing(Vector2Int stand, Vector2Int facing)
        {
            StandAt(stand);
            Player.Steer(Vector2.zero);
            Player.Steer(facing);
            Player.Steer(Vector2.zero);
            StandAt(stand);
        }

        /// <summary>
        /// 탭 길의 TapCell 의 후계: 그 칸에 할 일이 보이는 자리에 서서 동작 버튼을 한 번 누른 것과 같다. 동기라 [정지] 에서도 된다.
        /// 서는 자리는 FaceCell 과 같다. 할 일이 보이는 자리가 없으면 하지 않고 false (고양이는 그 옆 칸에 서 있다).
        /// 꺼져 있거나(창·흐름) 전환 중이면 아무것도 바꾸지 않고 false. 낚시 중이면 어느 칸이든 당기기다 (게임과 같다).
        /// </summary>
        protected bool UseCell(Vector2Int cell)
        {
            if (!Player.isActiveAndEnabled || World.IsTransitioning || World.CurrentRegion == null)
            {
                return false;
            }

            // 낚시 중에는 무엇을 보든 당기기다. 자리를 바꾸지 않는다.
            ActionOffer here = Player.PickOffer();
            if (here.Kind == ActionKind.Reel || here.Kind == ActionKind.ReelBite)
            {
                return Player.Act();
            }

            return FaceCell(cell) && Player.Act();
        }

        /// <summary>
        /// 그 칸의 일이 동작 버튼의 제안이 되는 자리에 서서 그쪽을 본다 (누르지는 않는다). 동기라 [정지] 에서도 된다. 찾으면 true.
        /// 고양이가 이미 그 칸의 옆(가로·세로)이나 위, 대각선에 서서 어느 방향으로 그 일이 보이면 움직이지 않는다.
        /// 아니면 지금 칸에서 걸어 닿는 가장 가까운 가로·세로 옆 칸(막혔으면 대각선 칸)에 순간 이동해 그 칸을 본다
        /// (걷기는 수단인 시험의 시간을 줄인다. 걷기가 주제면 WalkToCell). 없으면 false (고양이는 그 옆 칸에 서 있다).
        /// 가상 손가락으로 화면의 동작 버튼을 누르는 시험은 이것 다음에 TouchActionButton 을 부른다.
        /// </summary>
        protected bool FaceCell(Vector2Int cell)
        {
            if (!Player.isActiveAndEnabled || World.IsTransitioning || World.CurrentRegion == null)
            {
                return false;
            }

            Region region = World.CurrentRegion;
            Vector2Int start = PlayerCell;

            // 지금 자리: 그 칸 위나 둘레 여덟 칸이면 그대로 서서(방향만 바꿔) 본다. 이웃 물러서기(주민·시설·애완동물·채집물)는 대각선에서도 보인다.
            Vector2Int toCell = cell - start;
            if (Mathf.Abs(toCell.x) <= 1 && Mathf.Abs(toCell.y) <= 1 && TryFaceOffering(region, start, cell))
            {
                return true;
            }

            // 걸어 닿는 가로·세로 옆 칸을 가까운 순으로 서서 그 칸을 본다 (탭 길이 걸어가던 자리와 같은 뜻).
            List<Vector2Int> stands = FindStandCells(region, start, cell, FourSides);
            for (int i = 0; i < stands.Count; i++)
            {
                Vector2Int stand = stands[i];
                if (TryFaceFrom(region, stand, cell - stand, cell))
                {
                    return true;
                }
            }

            // 가로·세로 옆이 막혔으면 대각선 칸에서 (이웃 물러서기로 보이는 대상, 대각선에서만 닿는 대상).
            List<Vector2Int> diagonals = FindStandCells(region, start, cell, DiagonalSides);
            for (int i = 0; i < diagonals.Count; i++)
            {
                if (TryFaceOffering(region, diagonals[i], cell))
                {
                    return true;
                }
            }

            if (stands.Count > 0)
            {
                StandFacing(stands[0], cell - stands[0]);
            }

            return false;
        }

        /// <summary>
        /// 입력이 잠겨 있다 (창·흐름·전환): 플레이어가 꺼져 있고, 동작 버튼이 아무 일도 하지 않고, 제안도 없다. 탭 길의 "잠긴 동안 RequestMoveTo 가 false" 의 후계.
        /// [정지] 에서도 된다. 스틱으로 걷지 않는 것은 SteerLockTests 가 흐름마다 본다.
        /// </summary>
        protected void AssertInputLocked(string message)
        {
            int acts = Player.ActCount;
            Assert.IsFalse(Player.enabled, message + " (플레이어가 켜져 있다)");
            Assert.IsFalse(Act(), message + " (동작 버튼이 받아들여졌다)");
            Assert.AreEqual(acts, Player.ActCount, message + " (한 일이 늘었다)");
            Assert.IsFalse(Player.PickOffer().HasAction, message + " (제안이 있다)");
        }

        /// <summary>
        /// 탭 길의 TapSelf 의 후계: 고양이 자신이나 선 칸의 일(먹기, 발밑의 수확·채집·주민·애완동물)이 보이는 방향을 찾아 동작 버튼을 한 번 누른 것과 같다.
        /// 자리는 그대로다. 그런 방향이 없으면 하지 않고 false. 꺼져 있거나 전환 중이면 false.
        /// </summary>
        protected bool UseOwnCell()
        {
            if (!Player.isActiveAndEnabled || World.IsTransitioning || World.CurrentRegion == null)
            {
                return false;
            }

            Region region = World.CurrentRegion;
            Vector2Int start = PlayerCell;
            return TryFaceOffering(region, start, start) && Player.Act();
        }

        /// <summary>
        /// 가상 게임패드의 스틱으로 그 칸까지 실제로 걷는다 (시간이 흘러야 한다). 길은 시험 쪽에서 가로·세로 칸으로 찾고, 칸마다 다음 칸 가운데를 겨눠 민다.
        /// 그 칸이 포털이면 들어서서 전환이 끝날 때까지 기다린다 (waitsForTransition 이 false 면 전환이 시작된 프레임에 돌아온다). 닿으면 스틱을 놓는다.
        /// 길이 없거나 제한 시간 안에 닿지 못하면 실패한다.
        /// until 을 주면 그것이 참이 된 프레임에 스틱을 민 채로 돌아온다 (걷는 중을 보는 시험: 탭 길의 RequestMoveTo + "출발 지점에서 벗어남" 의 후계).
        /// </summary>
        protected IEnumerator WalkToCell(Vector2Int cell, bool waitsForTransition = true, Func<bool> until = null)
        {
            Assert.Greater(Time.timeScale, 0f, "WalkToCell 은 시간이 흘러야 걷는다 ([정지] 면 UseCell 이나 StandAt)");
            Region region = World.CurrentRegion;
            Assert.IsNotNull(region, "지역이 없다");
            bool isPortal = region.TryGetPortalAt(cell, out RegionPortal _);
            List<Vector2Int> path = FindCellPath(region, PlayerCell, cell);
            Assert.IsNotNull(path, "걸어 닿는 길이 없다: " + PlayerCell + " → " + cell);

            // 켜진 뒤(창이 닫힌 뒤) 스틱이 한 번 0 이어야 걷는다. 놓은 상태로 한 프레임 둔다.
            ReleaseStick();
            yield return null;

            int next = 1;
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (true)
            {
                if (until != null && until())
                {
                    yield break;
                }

                if (isPortal && (World.IsTransitioning || World.CurrentRegion != region))
                {
                    ReleaseStick();
                    if (!waitsForTransition)
                    {
                        yield break;
                    }

                    yield return PlayModeTestHelpers.WaitUntil(
                        () => !World.IsTransitioning && World.CurrentRegion != region, "포털 " + cell + " 을 지나 전환이 끝남");
                    yield break;
                }

                if (Time.realtimeSinceStartup > deadline)
                {
                    ReleaseStick();
                    Assert.Fail("제한 시간 안에 " + cell + " 에 걸어 닿지 못했다 (지금 " + PlayerCell + ")");
                }

                Vector2 body = region.WorldToGrid(Player.transform.position);
                var target = new Vector2(path[next].x + HalfCellOffset, path[next].y + HalfCellOffset);
                Vector2 toTarget = target - body;
                bool isLast = next == path.Count - 1;
                if (isLast && !isPortal && toTarget.magnitude <= ArriveCells && PlayerCell == cell)
                {
                    ReleaseStick();
                    yield return null;
                    yield break;
                }

                // 이번 칸의 가운데를 길 방향으로 지났으면 다음 칸을 겨눈다 (빠른 배속에서 지나쳐도 되돌아가지 않는다).
                Vector2 along = path[next] - path[next - 1];
                if (!isLast && Vector2.Dot(body - target, along) >= -WaypointPassCells)
                {
                    next++;
                    continue;
                }

                HoldStick(toTarget.sqrMagnitude > 0f ? toTarget.normalized : along);
                yield return null;
            }
        }

        /// <summary>가상 게임패드의 왼쪽 스틱을 그 값으로 민다 (다음 입력 갱신부터). HoldAct 로 누른 버튼은 그대로다.</summary>
        protected void HoldStick(Vector2 value)
        {
            _padStick = value;
            QueuePadState();
        }

        /// <summary>왼쪽 스틱을 놓는다. HoldAct 로 누른 버튼은 그대로다.</summary>
        protected void ReleaseStick()
        {
            _padStick = Vector2.zero;
            QueuePadState();
        }

        /// <summary>가상 게임패드의 동작 버튼(아래 버튼, Act 액션)을 누른 채로 둔다. 스틱은 그대로다 (걸으면서 누르기).</summary>
        protected void HoldAct()
        {
            _padActHeld = true;
            QueuePadState();
        }

        /// <summary>동작 버튼을 뗀다. 스틱은 그대로다.</summary>
        protected void ReleaseAct()
        {
            _padActHeld = false;
            QueuePadState();
        }

        /// <summary>가상 키보드에서 그 키들만 누른 상태로 둔다. 아무것도 주지 않으면 전부 뗀다.</summary>
        protected void HoldKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(Keys, new KeyboardState(keys));
        }

        /// <summary>
        /// 가상 손가락으로 화면 조이스틱 구역(왼쪽 아래)에 대고 direction 쪽으로 반지름만큼 끈다 (몇 프레임에 나눠). ReleaseTouchStick 까지 쥔 채다.
        /// 탭 길과 함께 있는 동안 BindGame 이 끈 조작을 켠다.
        /// </summary>
        protected IEnumerator TouchStick(Vector2 direction)
        {
            yield return TouchStickAt(new Vector2(Screen.width * StickTouchRatio.x, Screen.height * StickTouchRatio.y), direction);
        }

        /// <summary>TouchStick 과 같지만 손가락을 대는 화면 좌표를 준다 (UI 위에서 시작한 손가락이 조이스틱이 되지 않는지 볼 때).</summary>
        protected IEnumerator TouchStickAt(Vector2 origin, Vector2 direction)
        {
            yield return EnsureTwoThumbControls();
            float radiusPixels = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().StickRadius * HudScaleFactor();
            PlayModeTestHelpers.QueueTouch(ControlTouch, StickFingerId, TouchPhase.Began, origin);
            yield return null;
            yield return null;
            for (int step = 1; step <= StickDragFrames; step++)
            {
                PlayModeTestHelpers.QueueTouch(
                    ControlTouch, StickFingerId, TouchPhase.Moved, origin + direction * radiusPixels * step / StickDragFrames);
                yield return null;
            }

            _touchStickPoint = origin + direction * radiusPixels;
        }

        /// <summary>TouchStick 의 손가락을 뗀다 (다음 프레임에 처리된다).</summary>
        protected void ReleaseTouchStick()
        {
            PlayModeTestHelpers.QueueTouch(ControlTouch, StickFingerId, TouchPhase.Ended, _touchStickPoint);
        }

        /// <summary>
        /// 가상 손가락(조이스틱과 다른 손가락)으로 화면의 동작 버튼 가운데를 두 프레임 눌렀다 뗀다. 막 열린 창의 막이 걷힐 때까지 먼저 기다린다.
        /// 탭 길과 함께 있는 동안 BindGame 이 끈 조작을 켠다. 결과는 부른 쪽이 조건으로 기다린다.
        /// </summary>
        protected IEnumerator TouchActionButton()
        {
            yield return EnsureTwoThumbControls();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var button = (RectTransform)hud.Find(ActionButtonName);
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Began, point);
            yield return null;
            yield return null;
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        // 가상 기기를 처음 더하기 전에: 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 가게 하고, 끝에 되돌린다.
        private void PrepareControlInput()
        {
            if (_hasControlInputSettings)
            {
                return;
            }

            InputSettings settings = InputSystem.settings;
            _savedBackgroundBehavior = settings.backgroundBehavior;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _hasControlInputSettings = true;
        }

        // CleanUpIsolatedRun 이 부른다 (기기는 RemoveTestDevices 가 뗀다).
        private void RestoreControlInput()
        {
            _controlPad = null;
            _controlKeys = null;
            _controlTouch = null;
            _padStick = Vector2.zero;
            _padActHeld = false;
            if (!_hasControlInputSettings)
            {
                return;
            }

            InputSystem.settings.backgroundBehavior = _savedBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
            _hasControlInputSettings = false;
        }

        private void QueuePadState()
        {
            var state = new GamepadState { leftStick = _padStick };
            if (_padActHeld)
            {
                state = state.WithButton(GamepadButton.South);
            }

            InputSystem.QueueStateEvent(Pad, state);
        }

        // 꺼 둔 화면 조이스틱·동작 버튼을 켜고, 버튼이 지금 제안을 받도록 한 프레임 넘긴다.
        private static IEnumerator EnsureTwoThumbControls()
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            if (hud.Find(StickZoneName).gameObject.activeSelf && hud.Find(ActionButtonName).gameObject.activeSelf)
            {
                yield break;
            }

            SetTwoThumbControlsActive(true);
            yield return null;
        }

        private static float HudScaleFactor()
        {
            return GameObject.Find(HudCanvasName).GetComponent<Canvas>().scaleFactor;
        }

        // stand 에서 그 칸(옆 칸)을 보고 제안이 그 칸의 일이면 true.
        private bool TryFaceFrom(Region region, Vector2Int stand, Vector2Int facing, Vector2Int cell)
        {
            StandFacing(stand, facing);
            return IsOfferFor(region, Player.PickOffer(), cell);
        }

        // 선 자리(칸 가운데로 다시 세운다)에서 지금 방향부터 네 방향을 돌며 그 칸(선 칸)의 일이 보이는 방향을 찾는다. 찾으면 그 방향을 본 채 true.
        private bool TryFaceOffering(Region region, Vector2Int stand, Vector2Int cell)
        {
            if (IsOfferFor(region, Player.PickOffer(), cell))
            {
                return true;
            }

            for (int i = 0; i < FourSides.Length; i++)
            {
                if (TryFaceFrom(region, stand, FourSides[i], cell))
                {
                    return true;
                }
            }

            return false;
        }

        // 제안이 그 칸의 일인가: 칸이 같거나, 그 칸을 차지한 대상과 같은 대상이거나, 고양이 자신의 일(먹기)을 선 칸에 물었다.
        private bool IsOfferFor(Region region, ActionOffer offer, Vector2Int cell)
        {
            if (!offer.HasAction)
            {
                return false;
            }

            if (offer.Slot == ActionSlot.Self)
            {
                return cell == PlayerCell;
            }

            if (offer.Cell == cell)
            {
                return true;
            }

            return offer.Target != null && region.TryGetInteractableAt(cell, out Interactable target) && target == offer.Target;
        }

        // 그 칸의 sides 쪽 옆 칸 가운데 지금 칸에서 걸어 닿는 것을 걸음 수 순으로 (같으면 sides 순). 포털 칸에는 서지 않는다.
        private static List<Vector2Int> FindStandCells(Region region, Vector2Int start, Vector2Int cell, Vector2Int[] sides)
        {
            Dictionary<Vector2Int, int> steps = WalkSteps(region, start);
            var stands = new List<Vector2Int>();
            for (int i = 0; i < sides.Length; i++)
            {
                Vector2Int stand = cell - sides[i];
                if (stand != cell && steps.ContainsKey(stand) && !region.TryGetPortalAt(stand, out RegionPortal _))
                {
                    stands.Add(stand);
                }
            }

            return stands.OrderBy(stand => steps[stand]).ToList();
        }

        // 지금 칸에서 가로·세로로 걸어 닿는 칸과 걸음 수 (포털 칸은 지나지 않는다).
        private static Dictionary<Vector2Int, int> WalkSteps(Region region, Vector2Int start)
        {
            WalkGrid grid = region.WalkGrid;
            var steps = new Dictionary<Vector2Int, int> { [start] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current != start && region.TryGetPortalAt(current, out RegionPortal _))
                {
                    continue;
                }

                for (int i = 0; i < FourSides.Length; i++)
                {
                    Vector2Int next = current + FourSides[i];
                    if (!steps.ContainsKey(next) && grid.IsWalkable(next))
                    {
                        steps[next] = steps[current] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return steps;
        }

        // 지금 칸에서 그 칸까지 가로·세로 칸의 길 (처음과 끝 포함). 끝이 아닌 포털 칸은 지나지 않는다. 없으면 null.
        private static List<Vector2Int> FindCellPath(Region region, Vector2Int start, Vector2Int goal)
        {
            WalkGrid grid = region.WalkGrid;
            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == goal)
                {
                    var path = new List<Vector2Int>();
                    for (Vector2Int at = goal; at != start; at = previous[at])
                    {
                        path.Add(at);
                    }

                    path.Add(start);
                    path.Reverse();
                    return path;
                }

                if (current != start && region.TryGetPortalAt(current, out RegionPortal _))
                {
                    continue;
                }

                for (int i = 0; i < FourSides.Length; i++)
                {
                    Vector2Int next = current + FourSides[i];
                    if (!previous.ContainsKey(next) && grid.IsWalkable(next))
                    {
                        previous[next] = current;
                        queue.Enqueue(next);
                    }
                }
            }

            return null;
        }
    }
}
