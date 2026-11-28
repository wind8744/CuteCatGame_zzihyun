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
    /// 가상 터치스크린으로 채집의 실제 입력 경로를 검증한다: 자리에 손가락을 대면 줍고, 핫바의 판 바로 위에 있는 Farm 의 자리도 손가락으로 주워지고,
    /// 고양이가 그 위에 섰을 때 어느 자리도 탭을 받는 UI 밑이 아니다. 전부 [정지] 다. 배치 모드의 화면(4:3)에서 본다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class ForageTouchTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string FromVillageSpawnId = "FromVillage";
        private const string SlotNamePrefix = "Slot";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 재는 방식이 맞는지 보는 전제의 칸: 핫바의 첫 칸은 탭을 받는 UI 다.
        private const int FirstSlot = 0;

        // 채집 자리의 수 (Village 넷, Farm 넷).
        private const int SpotCount = 8;

        // Village: 자리 0 과 그 옆. Farm: 자리 6 과 그 위의 길. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _spotZero = new Vector2Int(1, 11);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(2, 11);
        private readonly Vector2Int _spotSix = new Vector2Int(10, 4);
        private readonly Vector2Int _pathAboveSpotSix = new Vector2Int(10, 5);

        // 화면 좌표에 걸린 UI 를 받는 목록. 자리마다 다시 쓴다.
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

        [UnityTest]
        public IEnumerator Touch_OnSpot_PicksIt()
        {
            yield return LoadStandingAt(VillageRegionId, _besideSpotZero);
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "전제: 자리 0 에 주울 것이 있다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _spotZero));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.DandelionItemId) == 1, "닿는 자리를 터치해 주움");

            Assert.AreEqual(1, Forage.ForagedToday);
            Assert.IsFalse(Mover.IsMoving, "닿는 자리를 터치했는데 고양이가 걷는다");
            Assert.AreEqual(_besideSpotZero, PlayerCell, "닿는 자리는 걷지 않고 그 자리에서 줍는다");
        }

        [UnityTest]
        public IEnumerator Touch_OnFarmSpotAboveHotbar_PicksIt()
        {
            // 자리 6 은 Farm 의 아래쪽이다. 핫바의 판 밑이면 PlayerController 가 그 탭을 건너뛰어 여기서 시간 초과로 실패한다.
            yield return LoadStandingAt(FarmRegionId, _pathAboveSpotSix);
            Assert.IsTrue(Forage.CanPickAt(_spotSix), "전제: 자리 6 에 주울 것이 있다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _spotSix));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.DandelionItemId) == 1, "핫바 위의 자리를 터치해 주움");

            Assert.AreEqual(1, Forage.ForagedToday);
            Assert.AreEqual(_pathAboveSpotSix, PlayerCell, "닿는 자리는 걷지 않고 그 자리에서 줍는다");
        }

        [UnityTest]
        public IEnumerator Spots_CatStandingOnThem_AreNotUnderUi()
        {
            yield return LoadStandingAt(VillageRegionId, _besideSpotZero);

            // 재는 방식이 맞는지의 전제: 핫바의 칸은 탭을 받는 UI 다.
            Assert.Greater(
                CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfUi(FindSlot(FirstSlot))), 0, "전제: 핫바의 칸에서 UI 가 맞지 않았다 (재는 방식이 틀렸다)");

            int checkedSpots = AssertSpotsHereAreNotUnderUi();
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            checkedSpots += AssertSpotsHereAreNotUnderUi();

            Assert.AreEqual(SpotCount, checkedSpots, "두 지역에서 본 채집 자리의 수");
        }

        // [정지] 그 지역의 그 칸에 섰다 (날 1, 분 600, 진짜 시작 가방). 화면 좌표를 구할 수 있게 카메라를 맞춘다.
        private IEnumerator LoadStandingAt(string regionId, Vector2Int catCell)
        {
            yield return LoadWild(true, regionId, catCell, SeededDay, SeededMinute, null);
            StandAt(catCell);
            Assert.AreEqual(catCell, PlayerCell, "전제: 고양이가 준비한 칸에 있다");
        }

        // 지금 지역의 채집 자리마다: 고양이를 그 위에 세워 카메라를 맞추고, 그 칸의 가운데에 탭을 받는 UI 가 없는지 본다. 본 자리의 수를 돌려준다.
        private int AssertSpotsHereAreNotUnderUi()
        {
            Region region = World.CurrentRegion;
            int count = 0;
            for (int i = 0; i < Wilds.ForageSpotCount; i++)
            {
                if (Wilds.GetForageRegionId(i) != region.Id)
                {
                    continue;
                }

                Vector2Int cell = Wilds.GetForageCell(i);
                StandAt(cell);
                int hits = CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfCell(region, cell));
                Assert.AreEqual(0, hits, "채집 자리가 탭을 받는 UI 밑에 있다: " + region.Id + " " + cell);
                count++;
            }

            return count;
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
