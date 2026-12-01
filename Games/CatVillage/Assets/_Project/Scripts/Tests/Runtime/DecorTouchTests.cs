using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 집 꾸미기의 실제 입력 경로를 확인한다: 손가락으로 빈 바닥을 누르면 놓이고, 놓인 가구를 누르면 거둬지고,
    /// 한 프레임에 두 손가락이 두 칸을 누르면 둘 다 놓인다. 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class DecorTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 함께 닿는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

        private const int BaseLevel = 0;

        // 고양이가 선 칸과, 그 칸에 닿는 양옆의 빈 바닥.
        private readonly Vector2Int _center = new Vector2Int(3, 3);
        private readonly Vector2Int _rightOfCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _leftOfCenter = new Vector2Int(2, 3);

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
        public IEnumerator Finger_OnOpenCell_WithFurnitureSelected_Places()
        {
            yield return LoadHomeWith(ChairBag(1));
            SelectItem(PlayModeTestHelpers.ChairItemId);

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _rightOfCenter));
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "손가락으로 누른 빈 바닥에 가구가 놓임");

            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(_center, PlayerCell, "닿는 칸인데 걸었다");
        }

        [UnityTest]
        public IEnumerator Finger_OnPiece_PicksUp()
        {
            yield return LoadHomeWith(
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _rightOfCenter.x, _rightOfCenter.y));
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _rightOfCenter));
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 0, "손가락으로 누른 가구가 거둬짐");

            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");
        }

        [UnityTest]
        public IEnumerator TwoFingers_InOneFrameOnTwoOpenCells_PlaceBoth()
        {
            yield return LoadHomeWith(ChairBag(2));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Vector2 rightPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _rightOfCenter);
            Vector2 leftPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _leftOfCenter);

            // 두 손가락이 같은 프레임에 닿고, 그 뒤에 둘 다 뗀다. 한 프레임의 탭은 닿은 순서대로 전부 처리한다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, rightPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, leftPoint);
            yield return null;
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, rightPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, leftPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 2, "한 프레임의 두 손가락이 둘 다 놓음");

            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_leftOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(_center, PlayerCell, "닿는 칸인데 걸었다");
        }

        // 집의 가운데에서 시작한다. 시간은 흐른다 (입력은 프레임마다 처리된다). 조각은 처음 단계의 "decor" 섹션으로 심는다.
        private IEnumerator LoadHomeWith(string inventoryJson, params string[] pieceJsons)
        {
            yield return LoadHome(
                false,
                _center,
                inventoryJson,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseLevel, pieceJsons));
            Assert.AreEqual(_center, PlayerCell, "전제: 고양이가 집의 가운데에 있다");
        }

        // 시작 물품 뒤의 칸에 의자 묶음을 든 가방. 고른 칸은 없다.
        private static string ChairBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, count));
        }
    }
}
