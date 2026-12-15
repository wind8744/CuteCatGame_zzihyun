using System.Collections;
using UnityEngine;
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
    /// 하루 한 바퀴를 두 엄지 조작(M10d)으로 실제로 돌며 누른 수, 조이스틱 걷기 구간, 걸린 실제 시간을 잰다 (M10d 끝났다는 기준 3).
    /// 길은 M10c 의 DayLoopTapTests 와 같다: 집 침대 옆 → 마을 씨앗 가게에서 씨앗 다섯 → 농장 흙 다섯 칸을 갈고 심고 물 주기 → 마을 Mochi 와 말 → 집 침대에서 잠.
    /// 누름(동작 버튼, UI)은 가상 손가락이 화면의 버튼을 누른다. 걷기는 화면 조이스틱과 같은 Move 액션(가상 게임패드의 스틱)이고, 동작 버튼을 쥔 채 걷는 두 줄은 두 손가락이다.
    /// 시간은 M10c 자동 주행(DayLoopTapTests, 같은 범위: 저장 쓰기 → 다시 켜기 → 잠) 16.14 초의 110% 이하여야 한다.
    /// </summary>
    public sealed class DayLoopControlTests : SceneTestBase
    {
        private const string HomeId = "Home";
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string CardsPath = "Content/Window";
        private const string PictureName = "Picture";
        private const string MapPicturePrefix = "SPR_Map_";
        private const string CatnipSeedsItemId = "CatnipSeeds";

        // 이 시험이 심는 가방은 앞 두 칸이 차 있어 (낚싯대 둘) 산 씨앗이 셋째 칸에 들어간다.
        private const int SeedSlotIndex = 2;
        private const int NoSelection = -1;

        // 가게 창의 첫 줄이 캣닢 씨앗(값 10)이다. 다섯 개를 살 만큼보다 넉넉한 재화.
        private const int CatnipSeedsRow = 0;
        private const int SeedsToBuy = 5;
        private const int Coins = 100;

        // 11:00. Mochi 가 10:00 부터 17:00 까지 서는 낮 자리에 있다.
        private const int StartMinute = 660;
        private const int StartDay = 1;

        // 누름 (동작 버튼 + UI 탭). 내역: 지도 2, 가게 1, 사기 5, 닫기 1, 지도 2, 씨앗 고르기 2, 누른 채 두 줄 2, 지도 2, 주민 1, 대사 닫기 1, 지도 2, 침대 1, 잘까요 1.
        // M10c 는 24 (끌기 둘, 마을에서 Mochi 쪽으로 걷는 탭 하나). 설계 5절 1 의 계산과 같다.
        private const int MaxPresses = 23;

        // 조이스틱 걷기 구간: 가게 앞, 밭 왼쪽, 갈고 심는 줄, 밭 오른쪽 끝, 물 주는 줄, Mochi 앞, 침대 옆. 방향만 돌리는 살짝 밀기는 앞 구간에 든다.
        private const int MaxWalks = 8;

        // M10c 자동 주행의 실제 시간 (M10d S0 에서 단독으로 잼)과 허용 비율.
        private const float TapLoopSeconds = 16.14f;
        private const float AllowedRatio = 1.1f;

        // 지역에 도착한 뒤 카메라가 고양이를 따라와 서도록 기다리는 실제 시간 (M10c 와 같다).
        private const float CameraSettleSeconds = 0.3f;

        // 화면의 동작 버튼을 누르는 손가락 (스틱은 가상 게임패드라 손가락 1 과 겹치지 않는다).
        private const int ActionFingerId = 2;

        // 집: 침대 옆 (1, 4) 에서 깨고, 침대는 (1, 5) 다.
        private static readonly Vector2Int BedSide = new Vector2Int(1, 4);
        private static readonly Vector2Int Bed = new Vector2Int(1, 5);

        // 마을: 씨앗 가게 좌판 (5, 13) 은 아래 (5, 12) 에서 본다. Mochi 의 낮 자리 (13, 17) 는 아래 (13, 16) 에서 본다.
        private static readonly Vector2Int SeedStall = new Vector2Int(5, 13);
        private static readonly Vector2Int SeedStallFront = new Vector2Int(5, 12);
        private static readonly Vector2Int MochiDay = new Vector2Int(13, 17);
        private static readonly Vector2Int MochiFront = new Vector2Int(13, 16);

        // 농장: 흙의 아랫줄 (5, 10)–(9, 10). 왼쪽 풀밭 (4, 10) 에서 오른쪽으로 갈고 심고, 오른쪽 (10, 10) 에서 왼쪽으로 물을 준다.
        private const int SoilCount = 5;
        private static readonly Vector2Int SoilStart = new Vector2Int(5, 10);
        private static readonly Vector2Int RowLeftStand = new Vector2Int(4, 10);
        private static readonly Vector2Int RowRightStand = new Vector2Int(10, 10);

        private int _presses;
        private int _walks;
        private bool _isActHeld;
        private Vector2 _actPoint;

        [UnityTest]
        public IEnumerator OneDay_WithStickAndActionButton_WithinTimeAndPresses()
        {
            float started = Time.realtimeSinceStartup;
            // M11 S6: 앞 두 칸은 호미·물뿌리개 대신 낚싯대다. 산 씨앗이 칸 2 에 들게 하는 채움일 뿐이라 누름 수가 같다.
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now,
                "clock", PlayModeTestHelpers.ClockJson(StartDay, StartMinute),
                "world", PlayModeTestHelpers.WorldJson(HomeId, BedSide.x, BedSide.y),
                "inventory", bag,
                "economy", PlayModeTestHelpers.EconomyJson(Coins));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(HomeId, World.CurrentRegion.Id, "전제: 집에서 시작한다");
            Assert.AreEqual(BedSide, PlayerCell, "전제: 침대 옆에서 시작한다");
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗이 없다");

            // 1. 지도로 마을 (2). 2. 좌판 앞으로 걸어 동작 (걷기 1, 누름 1). 3. 다섯 번 사고 닫기 (6).
            yield return TravelByMap(VillageId);
            yield return WalkAndFace(SeedStallFront, Vector2Int.up);
            AssertOffer(ActionKind.Open, SeedStall, "좌판");
            yield return PressAction();
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "동작 버튼으로 가게 창이 뜸");
            Transform buy = ShopRow(CatnipSeedsRow).Find(BuyButtonName);
            for (int i = 0; i < SeedsToBuy; i++)
            {
                yield return Tap(CenterOnScreen((RectTransform)buy));
                yield return null;
            }

            yield return Tap(CenterOnScreen((RectTransform)Shop.transform.Find(ShopContentName + "/" + ShopWindowName + "/" + CloseButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 눌러 가게 흐름이 끝남");
            Assert.AreEqual(SeedsToBuy, Bag.CountOf(CatnipSeedsItemId), "씨앗 다섯을 샀다");

            // 4. 지도로 농장 (2). 5. 씨앗 고르기: 접힌 칸 → 펼친 칸 (2).
            yield return TravelByMap(FarmId);
            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return null;
            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(SeedSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == SeedSlotIndex, "씨앗 칸을 골랐다");

            // 6. 흙 왼쪽에 서서 동작 버튼을 쥔 채 오른쪽으로 걸어 다섯 칸을 갈고 심는다 (걷기 2, 누름 1).
            Vector2Int rowEnd = SoilCell(SoilCount - 1);
            yield return WalkAndFace(RowLeftStand, Vector2Int.right);
            AssertOffer(ActionKind.Till, SoilStart, "갈기 줄의 첫 칸");
            yield return HoldAction();
            yield return Walk(rowEnd);
            yield return PlayModeTestHelpers.WaitUntil(
                () => AllSoil(cell => Farm.TryGetPlot(FarmId, cell, out FarmPlot plot) && plot.HasCrop), "다섯 칸을 갈고 심음");
            yield return ReleaseAction();

            // 7. 흙 오른쪽 끝에 서서 왼쪽을 보고 쥔 채 걸어 다섯 칸에 물을 준다 (걷기 2, 누름 1).
            yield return WalkAndFace(RowRightStand, Vector2Int.left);
            AssertOffer(ActionKind.Water, rowEnd, "물 줄의 첫 칸");
            yield return HoldAction();
            yield return Walk(SoilStart);
            yield return PlayModeTestHelpers.WaitUntil(
                () => AllSoil(cell => Farm.TryGetPlot(FarmId, cell, out FarmPlot plot) && plot.IsWatered), "다섯 칸에 물을 줌");
            yield return ReleaseAction();

            // 8. 지도로 마을 (2). 9. Mochi 앞으로 걸어 동작 (걷기 1, 누름 1). 10. 대사 닫기 (1).
            yield return TravelByMap(VillageId);
            Assert.AreEqual(MochiDay, ResidentCell(MochiId), "전제: Mochi 가 낮 자리에 있다");
            yield return WalkAndFace(MochiFront, Vector2Int.up);
            AssertOffer(ActionKind.Talk, MochiDay, "Mochi");
            yield return PressAction();
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "동작 버튼으로 대사 창이 뜸");
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "대사 창을 닫아 대화가 끝남");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "Mochi 와 말했다");

            // 11. 지도로 집 (2). 12. 침대 옆으로 걸어 동작, "잘까요?" 의 확인 (걷기 1, 누름 2). 아침의 하루 정리 창은 다음 날의 것이라 세지 않는다.
            yield return TravelByMap(HomeId);
            yield return WalkAndFace(BedSide, Vector2Int.up);
            AssertOffer(ActionKind.Sleep, Bed, "침대");
            yield return PressAction();
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "동작 버튼으로 잘지 묻는 창이 뜸");
            yield return null;
            yield return Tap(CenterOnScreen(ButtonNamed(SleepConfirm, PrimaryButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == StartDay + 1, "자기로 해 다음 날이 됨");

            float seconds = Time.realtimeSinceStartup - started;
            TestContext.Out.WriteLine(
                "하루 한 바퀴: " + seconds.ToString("F2") + " 초, 누름 " + _presses + ", 걷기 구간 " + _walks
                + " (M10c " + TapLoopSeconds.ToString("F2") + " 초)");
            Assert.LessOrEqual(_presses, MaxPresses, "하루 한 바퀴에 누른 수");
            Assert.LessOrEqual(_walks, MaxWalks, "조이스틱 걷기 구간");
            Assert.LessOrEqual(seconds, TapLoopSeconds * AllowedRatio, "하루 한 바퀴의 실제 시간 (M10c 의 110% 이하)");
        }

        [TearDown]
        public void TearDownActionFinger()
        {
            _isActHeld = false;
        }

        // UI 탭 한 번 (누름 1).
        private IEnumerator Tap(Vector2 screenPoint)
        {
            _presses++;
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, screenPoint);
            yield return null;
        }

        // 화면의 동작 버튼을 한 번 누른다 (누름 1).
        private IEnumerator PressAction()
        {
            _presses++;
            yield return TouchActionButton();
        }

        // 화면의 동작 버튼에 손가락을 대고 둔다 (누름 1). ReleaseAction 까지 쥔 채다.
        private IEnumerator HoldAction()
        {
            _presses++;
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var button = (RectTransform)hud.Find(ActionButtonName);
            _actPoint = CenterOnScreen(button);
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Began, _actPoint);
            _isActHeld = true;
            yield return null;
            yield return null;
        }

        private IEnumerator ReleaseAction()
        {
            Assert.IsTrue(_isActHeld, "쥔 동작 버튼이 없다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Ended, _actPoint);
            _isActHeld = false;
            yield return null;
            yield return null;
        }

        // 조이스틱으로 그 칸까지 걷는다 (걷기 1).
        private IEnumerator Walk(Vector2Int cell)
        {
            _walks++;
            yield return WalkToCell(cell);
        }

        // 그 칸까지 걷고 facing 쪽으로 살짝 밀어 그쪽을 본다 (같은 걷기 구간. 막힌 쪽이면 서서 돌고, 열린 쪽이면 한 프레임만큼만 간다).
        private IEnumerator WalkAndFace(Vector2Int cell, Vector2Int facing)
        {
            yield return Walk(cell);
            HoldStick(facing);
            yield return null;
            yield return null;
            ReleaseStick();
            yield return null;
            yield return null;
            Assert.AreEqual(cell, PlayerCell, "방향을 돌리다 칸을 벗어났다");
        }

        private void AssertOffer(ActionKind kind, Vector2Int cell, string what)
        {
            ActionOffer offer = Player.Offer;
            Assert.AreEqual(kind, offer.Kind, what + " 의 제안 종류 (선 칸 " + PlayerCell + ")");
            bool isThatCell = offer.Cell == cell
                || (offer.Target != null && World.CurrentRegion.TryGetInteractableAt(cell, out Interactable target) && target == offer.Target);
            Assert.IsTrue(isThatCell, what + " 이 제안 대상이 아니다: " + offer.Cell);
        }

        // 지도 버튼 → 그 지역의 카드 (누름 2). 도착과 흐름의 끝을 기다린다.
        private IEnumerator TravelByMap(string regionId)
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var map = hud.Find(MapPanelName).GetComponent<MapPanel>();
            yield return Tap(CenterOnScreen((RectTransform)hud.Find(MapButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => map.IsOpen, "지도 버튼을 눌러 지도가 뜸");
            Canvas.ForceUpdateCanvases();
            yield return Tap(CenterOnScreen((RectTransform)CardOf(map, regionId)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == regionId && !Cycle.IsBusy && !World.IsTransitioning, regionId + " 카드를 눌러 도착함");
            yield return PlayModeTestHelpers.WaitForRealSeconds(CameraSettleSeconds);
        }

        private static Vector2Int SoilCell(int index)
        {
            return new Vector2Int(SoilStart.x + index, SoilStart.y);
        }

        private static bool AllSoil(System.Func<Vector2Int, bool> isDone)
        {
            for (int i = 0; i < SoilCount; i++)
            {
                if (!isDone(SoilCell(i)))
                {
                    return false;
                }
            }

            return true;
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
