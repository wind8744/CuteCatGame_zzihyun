using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 하루 한 바퀴를 M10c 의 조작(지도로 건너뛰기, 탭하면 바로 열기, 자동 밭일과 끌기, 접힌 핫바)으로 실제로 돌며 누른 수를 센다 (M10c 끝났다는 기준 5).
    /// 집 침대 옆 → 마을 씨앗 가게에서 씨앗 다섯 → 농장 흙 다섯 칸을 갈고 심고(끌기 하나) 물 주기 → 마을 Mochi 와 말 → 집 침대에서 잠.
    /// 누름은 전부 가상 터치스크린의 실제 손가락이다. 탭 한 번과 끌기 한 번(대고, 끌고, 떼기)을 각각 1 로 센다.
    /// 걷는 탭의 수는 화면비에 따라 다를 수 있다. 이 테스트는 테스트 화면(4:3)의 수이고, 표의 계산(마일스톤 파일)은 19.5:9 폰의 수다. 둘 다 같다.
    /// </summary>
    public sealed class DayLoopTapTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "DayLoopTouchscreen";
        private const string HomeId = "Home";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string CardsPath = "Content/Window";
        private const string PictureName = "Picture";
        private const string MapPicturePrefix = "SPR_Map_";
        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";

        // 씨앗은 가방의 셋째 칸에 들어간다 (호미, 물뿌리개 다음).
        private const int SeedSlotIndex = 2;
        private const int NoSelection = -1;

        // 가게 창의 첫 줄이 캣닢 씨앗(값 10)이다. 다섯 개를 살 만큼보다 넉넉한 재화.
        private const int CatnipSeedsRow = 0;
        private const int SeedsToBuy = 5;
        private const int Coins = 100;

        // 11:00. Mochi 가 10:00 부터 17:00 까지 서는 낮 자리에 있다.
        private const int StartMinute = 660;
        private const int StartDay = 1;

        // 하루 한 바퀴에 누르는 수 (M10c). 내역은 마일스톤 파일의 표와 같다:
        // 지도 2, 가게 1, 사기 5, 닫기 1, 지도 2, 씨앗 고르기 2, 끌기 2, 지도 2, 걷기 1, 주민 1, 대사 닫기 1, 지도 2, 침대 1, 잘까요 1.
        // M10c R1: 씨앗을 든 채 맨흙을 끌면 갈고 바로 심어 끌기가 셋에서 둘이 됐다 (25 → 24).
        private const int ExpectedTaps = 24;

        // 농장의 흙 아랫줄에서 끌 칸의 수.
        private const int SoilCount = 5;

        // 지역에 도착하거나 걸은 뒤 카메라가 고양이를 따라와 서도록 기다리는 실제 시간.
        private const float CameraSettleSeconds = 0.3f;

        // 집: 침대 옆 (1, 4) 에서 깨고, 침대는 (1, 5) 다.
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _bed = new Vector2Int(1, 5);

        // 마을: 씨앗 가게 좌판 (5, 13). Mochi 의 낮 자리 (13, 17) 는 입구 (7, 12) 에서 보이지 않아 (11, 14) 까지 한 번 걷는다.
        private readonly Vector2Int _seedStall = new Vector2Int(5, 13);
        private readonly Vector2Int _waypointToMochi = new Vector2Int(11, 14);
        private readonly Vector2Int _mochiDay = new Vector2Int(13, 17);

        // 농장: 흙의 아랫줄 (5, 10) 부터 오른쪽으로 다섯 칸.
        private readonly Vector2Int _soilStart = new Vector2Int(5, 10);

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;
        private int _taps;

        [SetUp]
        public void SetUpTouchscreen()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
            _taps = 0;
        }

        [TearDown]
        public void TearDownTouchscreen()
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
        public IEnumerator OneDay_WithMapAutoFarmAndDrag_TakesTwentyFourTaps()
        {
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelection, PlayModeTestHelpers.SlotJson(HoeItemId, 1), PlayModeTestHelpers.SlotJson(WateringCanItemId, 1));
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now,
                "clock", PlayModeTestHelpers.ClockJson(StartDay, StartMinute),
                "world", PlayModeTestHelpers.WorldJson(HomeId, _bedSide.x, _bedSide.y),
                "inventory", bag,
                "economy", PlayModeTestHelpers.EconomyJson(Coins));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(HomeId, World.CurrentRegion.Id, "전제: 집에서 시작한다");
            Assert.AreEqual(_bedSide, PlayerCell, "전제: 침대 옆에서 시작한다");
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗이 없다");

            // 1. 지도로 마을 (탭 2). 2. 씨앗 가게 (탭 1, 바로 열림). 3. 다섯 번 사고 닫기 (탭 6).
            yield return TravelByMap(VillageId);
            yield return Tap(PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _seedStall));
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "좌판을 탭해 가게 창이 뜸");
            yield return WaitForWindowTapGuards();
            Transform buy = ShopRow(CatnipSeedsRow).Find(BuyButtonName);
            for (int i = 0; i < SeedsToBuy; i++)
            {
                yield return Tap(CenterOnScreen((RectTransform)buy));
                yield return null;
            }

            yield return Tap(CenterOnScreen((RectTransform)Shop.transform.Find(ShopContentName + "/" + ShopWindowName + "/" + CloseButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 탭해 가게 흐름이 끝남");
            Assert.AreEqual(SeedsToBuy, Bag.CountOf(CatnipSeedsItemId), "씨앗 다섯을 샀다");

            // 4. 지도로 농장 (탭 2). 5. 씨앗 고르기: 접힌 칸 → 펼친 칸 (탭 2). 6. 갈고 심기, 물 주기를 끌기 둘로 (탭 2).
            yield return TravelByMap(FarmId);
            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return null;
            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(SeedSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == SeedSlotIndex, "씨앗 칸을 골랐다");

            Vector2Int[] row = SoilRow();
            yield return DragAndFinish(row, cell => Farm.TryGetPlot(FarmId, cell, out FarmPlot plot) && plot.HasCrop, "다섯 칸을 갈고 심음");
            yield return DragAndFinish(row, cell => Farm.TryGetPlot(FarmId, cell, out FarmPlot plot) && plot.IsWatered, "다섯 칸에 물을 줌");

            // 7. 지도로 마을 (탭 2). 8. Mochi 가 보이는 데까지 한 번 걷고 탭 (탭 2, 바로 열림). 9. 대사 닫기 (탭 1).
            yield return TravelByMap(VillageId);
            Assert.AreEqual(_mochiDay, ResidentCell(MochiId), "전제: Mochi 가 낮 자리에 있다");
            yield return Tap(PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _waypointToMochi));
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell == _waypointToMochi && !Mover.IsMoving, "Mochi 가 보이는 칸까지 걸음");
            yield return PlayModeTestHelpers.WaitForRealSeconds(CameraSettleSeconds);
            Vector2 mochi = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _mochiDay);
            AssertTappableWorld(mochi, MochiId);
            yield return Tap(mochi);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "Mochi 를 탭해 대사 창이 뜸");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 Mochi 옆에 도착함");
            yield return WaitForWindowTapGuards();
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "대사 창을 닫아 대화가 끝남");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "Mochi 와 말했다");

            // 10. 지도로 집 (탭 2). 11. 침대와 "잘까요?" 의 확인 (탭 2). 아침의 하루 정리 창은 다음 날의 것이라 세지 않는다.
            yield return TravelByMap(HomeId);
            yield return Tap(PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _bed));
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "침대를 탭해 잘지 묻는 창이 뜸");
            yield return null;
            yield return Tap(CenterOnScreen(ButtonNamed(SleepConfirm, PrimaryButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == StartDay + 1, "자기로 해 다음 날이 됨");

            Assert.AreEqual(ExpectedTaps, _taps, "하루 한 바퀴에 누른 수");
        }

        private IEnumerator Tap(Vector2 screenPoint)
        {
            _taps++;
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, screenPoint);
            yield return null;
        }

        // 지도 버튼 → 그 지역의 카드 (탭 2). 도착과 흐름의 끝을 기다린다.
        private IEnumerator TravelByMap(string regionId)
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var map = hud.Find(MapPanelName).GetComponent<MapPanel>();
            yield return Tap(CenterOnScreen((RectTransform)hud.Find(MapButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => map.IsOpen, "지도 버튼을 탭해 지도가 뜸");
            yield return WaitForWindowTapGuards();
            Canvas.ForceUpdateCanvases();
            yield return Tap(CenterOnScreen((RectTransform)CardOf(map, regionId)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == regionId && !Cycle.IsBusy && !World.IsTransitioning, regionId + " 카드를 탭해 도착함");
            yield return PlayModeTestHelpers.WaitForRealSeconds(CameraSettleSeconds);
        }

        // 첫 칸에 손가락을 대고 한 프레임에 한 칸씩 끌고 뗀다 (끌기 1). 예약이 다 끝날 때까지 기다린다.
        private IEnumerator DragAndFinish(Vector2Int[] cells, System.Func<Vector2Int, bool> isDone, string description)
        {
            _taps++;
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[0]));
            yield return null;
            for (int i = 1; i < cells.Length; i++)
            {
                PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Moved, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[i]));
                yield return null;
            }

            yield return null;
            PlayModeTestHelpers.QueueTouch(
                _touchscreen, TouchPhase.Ended, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[cells.Length - 1]));
            yield return PlayModeTestHelpers.WaitUntil(() => AllDone(cells, isDone), description);
            FarmQueueMarks marks = Object.FindAnyObjectByType<FarmQueueMarks>();
            yield return PlayModeTestHelpers.WaitUntil(() => marks.VisibleCount == 0 && !Mover.IsMoving, description + " 뒤 예약이 빔");
        }

        private static bool AllDone(Vector2Int[] cells, System.Func<Vector2Int, bool> isDone)
        {
            foreach (Vector2Int cell in cells)
            {
                if (!isDone(cell))
                {
                    return false;
                }
            }

            return true;
        }

        private Vector2Int[] SoilRow()
        {
            var row = new Vector2Int[SoilCount];
            for (int i = 0; i < SoilCount; i++)
            {
                row[i] = new Vector2Int(_soilStart.x + i, _soilStart.y);
            }

            return row;
        }

        // 그 점이 화면 안이고 UI 밑이 아니다 (월드의 탭이 된다).
        private static void AssertTappableWorld(Vector2 point, string what)
        {
            Assert.IsTrue(new Rect(0f, 0f, Screen.width, Screen.height).Contains(point), what + " 이 화면 밖이다: " + point);
            var data = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.AreEqual(0, hits.Count, what + " 이 UI 밑이다: " + (hits.Count > 0 ? hits[0].gameObject.name : string.Empty));
        }

        private static RectTransform ButtonNamed(Component root, string buttonName)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == buttonName)
                {
                    return (RectTransform)button.transform;
                }
            }

            Assert.Fail(root.name + " 아래에 버튼이 없다: " + buttonName);
            return null;
        }

        // 그 지역의 카드: 카드 그림의 이름으로 찾는다 (MapFlowTests 와 같다).
        private static Transform CardOf(MapPanel panel, string regionId)
        {
            Transform window = panel.transform.Find(CardsPath);
            for (int i = 0; i < window.childCount; i++)
            {
                Transform card = window.GetChild(i);
                Transform picture = card.Find(PictureName);
                if (picture != null && picture.TryGetComponent(out Image image) && image.sprite != null
                    && image.sprite.name == MapPicturePrefix + regionId)
                {
                    return card;
                }
            }

            Assert.Fail("지도에 그 지역의 카드가 없다: " + regionId);
            return null;
        }

        // 그 사각형의 한가운데의 화면 좌표 (피벗이 아니다).
        private static Vector2 CenterOnScreen(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }
    }
}
