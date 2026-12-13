using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 목장의 실제 입력 경로를 검증한다: 동물의 칸을 누르면 걸어가 돌보고, 산출물의 칸을 누르면 걸어가 줍고,
    /// 탭해야 하는 칸(동물 셋, 산출물 셋, 농장의 문)은 고양이가 닿는 칸에 섰을 때 탭을 받는 UI 밑이 아니다. 배치 모드의 화면(4:3)에서 본다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class RanchTouchTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FromRanchSpawnId = "FromRanch";
        private const string SlotNamePrefix = "Slot";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 재는 방식이 맞는지 보는 전제의 칸: 핫바의 첫 칸은 탭을 받는 UI 다.
        private const int FirstSlot = 0;

        private const int FirstChicken = 0;
        private const int Cow = 2;

        // 날 2 에서 시작한다 (날 1 에 돌본 것의 산출물이 놓여 있는 날).
        private const int FirstDay = 1;
        private const int StartDay = 2;

        // 목장에서 탭해야 하는 칸의 수 (동물 셋, 산출물 셋).
        private const int TappableRanchCellCount = 6;

        // 목장의 스폰 FromFarm, 소가 서는 칸, 0번 닭의 산출물이 놓이는 칸 (명세 6.3절).
        // Farm 의 문과 그 앞 칸, 그리고 핫바의 판에 가리는 아래쪽 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _cowCell = new Vector2Int(17, 9);
        private readonly Vector2Int _firstEggCell = new Vector2Int(5, 9);
        private readonly Vector2Int _gate = new Vector2Int(29, 8);
        private readonly Vector2Int _besideGate = new Vector2Int(28, 8);
        private readonly Vector2Int _farmBottom = new Vector2Int(5, 1);

        // 농장의 맨 아래 줄(숲 가장자리)의 칸. 고양이가 _farmBottom 에 서면 핫바의 판 밑이다 (화면 세로 7.5 칸에서 판은 1.3 칸쯤).
        private readonly Vector2Int _farmBottomEdge = new Vector2Int(5, 0);

        // 화면 좌표에 걸린 UI 를 받는 목록. 칸마다 다시 쓴다.
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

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

        // [8배속]
        [UnityTest]
        public IEnumerator Finger_OnAnimalCell_WalksAndTends()
        {
            yield return LoadRanch(false, _ranchSpawn, StartDay, null, null);
            Time.timeScale = FastTimeScale;
            StandAt(_ranchSpawn);
            Assert.IsFalse(Ranch.IsTendedToday(Cow), "전제: 소를 아직 돌보지 않았다");

            // 그 칸의 화면 좌표에 탭을 받는 UI 가 있으면 손가락이 월드에 닿지 않아 돌봐지지 않는다.
            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _cowCell));
            yield return PlayModeTestHelpers.WaitUntil(() => Ranch.IsTendedToday(Cow), "동물의 칸을 터치해 걸어가 돌봄");

            Assert.IsTrue(AnimalObject(Cow).IsHeartShown, "돌봤는데 하트가 켜지지 않았다");
        }

        // [8배속]
        [UnityTest]
        public IEnumerator Finger_OnProductCell_WalksAndCollects()
        {
            yield return LoadRanch(
                false,
                _ranchSpawn,
                StartDay,
                null,
                PlayModeTestHelpers.RanchJson(PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0)));
            Time.timeScale = FastTimeScale;
            StandAt(_ranchSpawn);
            Assert.IsTrue(ProductObject(FirstChicken).gameObject.activeInHierarchy, "전제: 0번의 산출물이 놓여 있다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _firstEggCell));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.EggItemId) == 1, "산출물의 칸을 터치해 걸어가 주움");

            Assert.IsFalse(ProductObject(FirstChicken).gameObject.activeInHierarchy, "주웠는데 산출물이 켜져 있다");
        }

        [UnityTest]
        public IEnumerator TappableCells_AreNotUnderUi()
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, null);
            Region ranch = World.CurrentRegion;

            // 동물과 그 산출물은 이웃한 칸이다. 한쪽에 서면 다른 쪽에 닿는다.
            int checkedCells = 0;
            for (int i = 0; i < RanchData.AnimalCount; i++)
            {
                Vector2Int animalCell = RanchData.GetAnimalCell(i);
                Vector2Int productCell = RanchData.GetProductCell(i);
                AssertCellIsNotUnderUi(ranch, productCell, animalCell);
                AssertCellIsNotUnderUi(ranch, animalCell, productCell);
                checkedCells += 2;
            }

            Assert.AreEqual(TappableRanchCellCount, checkedCells, "목장에서 본 칸의 수");

            // 농장의 문도 그 앞 칸에 섰을 때 가려지지 않는다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromRanchSpawnId), "Farm 으로 옮기지 못했다");
            Region farm = World.CurrentRegion;
            AssertCellIsNotUnderUi(farm, _besideGate, _gate);

            // 재는 방식이 맞는지: 농장의 맨 아래 줄은 핫바의 판 밑이다.
            StandAt(_farmBottom);
            Assert.Greater(
                CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfCell(farm, _farmBottomEdge)),
                0,
                "핫바의 판 밑의 칸에서 UI 가 맞지 않았다 (재는 방식이 틀렸다)");
            Assert.Greater(
                CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfUi(FindSlot(FirstSlot))), 0, "핫바의 칸에서 UI 가 맞지 않았다 (재는 방식이 틀렸다)");
        }

        // 고양이를 standCell 에 세워 카메라를 맞추고, target 칸의 가운데에 탭을 받는 UI 가 없는지 본다.
        private void AssertCellIsNotUnderUi(Region region, Vector2Int standCell, Vector2Int target)
        {
            StandAt(standCell);
            int hits = CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfCell(region, target));
            Assert.AreEqual(0, hits, "탭해야 하는 칸이 탭을 받는 UI 밑에 있다: " + region.Id + " " + target);
        }

        // 그 화면 좌표에서 레이캐스트를 받는 UI 의 수. PlayerController 가 탭이 UI 위인지 묻는 방식과 같다.
        private int CountUiHitsAt(Vector2 screenPoint)
        {
            EventSystem eventSystem = EventSystem.current;
            Assert.IsNotNull(eventSystem, "씬에 EventSystem 이 없다");
            var pointer = new PointerEventData(eventSystem) { position = screenPoint };
            _hits.Clear();
            eventSystem.RaycastAll(pointer, _hits);
            int count = _hits.Count;
            _hits.Clear();
            return count;
        }

        // 핫바의 칸. 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform FindSlot(int index)
        {
            string slotName = SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform slot = Hotbar.transform.Find(slotName);
            Assert.IsNotNull(slot, "핫바 아래에 칸이 없다: " + slotName);
            return slot;
        }
    }
}
