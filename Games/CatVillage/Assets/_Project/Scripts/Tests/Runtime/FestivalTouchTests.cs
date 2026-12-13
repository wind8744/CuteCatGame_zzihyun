using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 축제의 실제 입력 경로를 검증한다: 부스의 칸을 누르면 걸어가 창이 뜨고, 창의 칸·Enter·Buy·Close 는 손가락으로 눌리고,
    /// 창이 떠 있는 동안에는 그 밑의 핫바와 땅이 눌리지 않는다. 다른 손가락이 화면에 닿아 있어도 부스의 탭이 먹힌다.
    /// 시간을 흘린다 (고양이가 걸어야 한다). 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class FestivalTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";
        private const string HoeItemId = "Hoe";
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const string TulipVaseItemId = "TulipVase";
        private const int NoSelectedIndex = -1;

        // 창의 버튼들의 자리 (UI_Festival 아래).
        private const string WindowPath = "Content/Window";
        private const string EnterButtonPath = "Content/Window/EntryRoot/EnterButton";
        private const string CloseButtonPath = "Content/Window/CloseButton";

        // 함께 닿아 있는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        private const int FirstHotbarSlot = 0;
        private const int CarrotCount = 3;
        private const int CheapRow = 0;
        private const int CheapCost = 8;
        private const int PlentyOfTickets = 20;
        private const int FirstTickets = 12;

        // 부스에서 두 칸 아래의 길 (부스의 칸이 화면에 보이는 자리), 그리고 부스 앞에서 걸어갈 수 있는 풀밭.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _roadCell = new Vector2Int(33, 14);
        private readonly Vector2Int _grassCell = new Vector2Int(35, 17);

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
        public IEnumerator Touch_BoothCell_WalksAndOpensWindow()
        {
            yield return LoadOnRoad();
            Assert.IsFalse(FestivalWindow.IsOpen, "전제: 축제 창이 닫혀 있다");

            // 그 칸의 화면 좌표에 탭을 받는 UI 가 있으면 손가락이 월드에 닿지 않아 창이 뜨지 않는다.
            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, BoothCell));
            yield return PlayModeTestHelpers.WaitUntil(() => FestivalWindow.IsOpen, "부스의 칸을 터치해 걸어가 축제 창이 뜸");

            // 창이 뜬 뒤에 칸을 본다 (부스는 칸의 가운데에 닿은 뒤에 열린다).
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "부스 바로 아래의 칸에 서야 한다");
            Assert.IsTrue(Cycle.IsBusy, "축제 창이 떴는데 흐름이 잠기지 않았다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Touch_EntryThenEnter_EntersOnce()
        {
            yield return LoadAtBooth(null);
            int carrotEntry = EntryOf(Season.Spring, CarrotItemId);
            yield return OpenFestival();

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            // 칸의 판 위의 그림과 글자가 탭을 가로채면 칸이 골라지지 않는다.
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(FestivalEntry(carrotEntry)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => FestivalWindow.SelectedEntry == carrotEntry, "Carrot 의 칸을 터치해 골라짐");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "칸을 골랐는데 Enter 가 꺼져 있다");

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(WindowChild(EnterButtonPath)));
            yield return PlayModeTestHelpers.WaitUntil(() => FestivalWindow.IsShowingResults, "Enter 를 터치해 결과가 뜸");

            // 댈 때와 뗄 때 한 번씩 출품하면 그 사이에 더 줄어든다. 떼기가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "터치 한 번에 Carrot 하나만 줄어야 한다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "터치 한 번에 한 번의 표만 받아야 한다");
            Assert.IsTrue(FestivalWindow.IsShowingResults, "출품한 뒤 결과가 떠 있지 않다");
            Assert.AreEqual("You 60", ResultLine(0), "결과의 첫 줄");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Touch_HotbarUnderBlocker_KeepsSelectionAndWindow()
        {
            yield return LoadAtBooth(null);
            yield return OpenFestival();
            yield return null;
            Assert.AreEqual(NoSelectedIndex, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            string[] snapshot = SnapshotBag();

            // 핫바의 칸은 창의 밖이고 가림막의 밑이다. 핫바에는 잠금이 없어 가림막이 막아야 한다. 칸은 펼친 판에만 있다.
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(FirstHotbarSlot));
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertBagUnchanged(snapshot, "축제 창이 떠 있는데 핫바의 칸이 골라졌다");
            Assert.IsTrue(FestivalWindow.IsOpen, "핫바를 눌렀는데 축제 창이 닫혔다");

            // 창의 밖에 보이는, 걸어갈 수 있는 땅. 가림막이 화면 전체를 덮는다.
            // 카메라의 크기(M10b S4e)에 따라 창 밖에 보이는 칸이 달라 고정된 칸 대신 찾는다.
            Vector2 groundPoint = FindGroundPointOutsideWindow();
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, groundPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(FestivalWindow.IsOpen, "창 밖의 땅을 눌렀는데 축제 창이 닫혔다");
            Assert.IsFalse(Mover.IsMoving, "축제 창이 떠 있는데 고양이가 걷는다");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "축제 창이 떠 있는데 고양이가 자리를 옮겼다");
            AssertBagUnchanged(snapshot, "창 밖의 땅을 누른 터치가 가방을 바꿨다");

            yield return CloseFestival();

            // 같은 좌표가 정말 핫바의 칸이다. 창을 닫으면 그 터치가 칸을 고른다 (앞의 단언이 빈 단언이 아니다).
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == FirstHotbarSlot, "창을 닫은 뒤 같은 좌표의 터치가 핫바의 첫 칸을 고름");
        }

        // 화면 안이고 축제 창의 밖에 보이는, 걸을 수 있고 고양이가 서 있지 않은 칸의 화면 좌표. 없으면 실패한다.
        private Vector2 FindGroundPointOutsideWindow()
        {
            Region region = World.CurrentRegion;
            var window = (RectTransform)WindowChild(WindowPath);
            WalkGrid grid = region.WalkGrid;
            for (int y = grid.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!grid.IsWalkable(cell) || cell == PlayerCell)
                    {
                        continue;
                    }

                    Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(region, cell);
                    bool onScreen = point.x >= 0f && point.x <= Screen.width && point.y >= 0f && point.y <= Screen.height;
                    if (onScreen && !RectTransformUtility.RectangleContainsScreenPoint(window, point, null))
                    {
                        return point;
                    }
                }
            }

            Assert.Fail("전제: 창의 밖에 보이는 걸을 수 있는 땅이 없다");
            return Vector2.zero;
        }

        [UnityTest]
        public IEnumerator Touch_BuyButton_BuysOnce()
        {
            yield return LoadAtBooth(PlayModeTestHelpers.FestivalJson(PlentyOfTickets, 0, 0));
            yield return OpenFestival();
            yield return null;
            Assert.IsTrue(FestivalWindow.IsPrizeEnabled(CheapRow), "전제: 표가 넉넉해 첫 줄의 Buy 가 켜져 있다");
            Transform buyButton = FestivalPrize(CheapRow).Find(BuyButtonName);
            Assert.IsNotNull(buyButton, "가게의 줄 아래에 버튼이 없다: " + BuyButtonName);

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(buyButton));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.CountOf(TulipVaseItemId) == 1, "Buy 를 터치해 가구 하나를 삼");

            // 댈 때와 뗄 때 한 번씩, 또는 대고 있는 프레임마다 사면 그 사이에 더 늘어난다. 떼기가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "터치 한 번에 하나만 사야 한다");
            Assert.AreEqual(PlentyOfTickets - CheapCost, Festival.Tickets, "터치 한 번에 한 번의 값만 내야 한다");
            Assert.IsTrue(FestivalWindow.IsOpen, "Buy 를 눌렀는데 축제 창이 닫혔다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Touch_CloseButton_ClosesAndUnlocks()
        {
            yield return LoadAtBooth(null);
            yield return OpenFestival();
            yield return null;

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(WindowChild(CloseButtonPath)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Cycle.IsBusy && Player.enabled, "Close 를 터치해 축제의 흐름이 끝나고 입력이 풀림");
            Assert.IsFalse(FestivalWindow.IsOpen, "Close 를 터치했는데 축제 창이 열려 있다");

            // Close 를 누른 터치가 월드로도 새면 입력이 풀린 고양이가 그 자리로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            Assert.IsFalse(Mover.IsMoving, "Close 를 누른 터치가 월드로 새어 고양이가 걷는다");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "Close 를 누른 터치로 고양이가 자리를 옮겼다");

            // 입력이 정말 풀렸다: 땅을 누르면 걷는다.
            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _grassCell));
            yield return PlayModeTestHelpers.WaitUntil(
                () => PlayerCell == _grassCell && !Mover.IsMoving, "창을 닫은 뒤 땅을 터치해 그 칸까지 걸어감");
            Assert.IsFalse(FestivalWindow.IsOpen, "땅을 눌렀는데 축제 창이 떴다");
        }

        [UnityTest]
        public IEnumerator Touch_BoothWithSecondFingerHeld_StillOpens()
        {
            yield return LoadOnRoad();
            Region region = World.CurrentRegion;
            Vector2 restingPoint = PlayModeTestHelpers.ScreenPointOfCell(region, _roadCell);
            Vector2 boothPoint = PlayModeTestHelpers.ScreenPointOfCell(region, BoothCell);

            // 화면에 얹어 둔 손가락: 고양이가 서 있는 길을 누른 채 떼지 않는다 (그 칸으로의 이동이라 제자리다).
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, restingPoint);
            yield return null;
            yield return null;
            Assert.IsFalse(FestivalWindow.IsOpen, "전제: 길을 누른 것으로는 창이 뜨지 않는다");
            Assert.AreEqual(_roadCell, PlayerCell, "전제: 길을 누른 것으로는 자리를 옮기지 않는다");

            // 얹어 둔 손가락이 있어도 다른 손가락의 탭이 먹힌다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, boothPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => FestivalWindow.IsOpen, "손가락 하나를 얹어 둔 채 다른 손가락으로 누른 부스가 창을 띄움");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "부스 바로 아래의 칸에 서야 한다");

            // 떼는 것은 탭이 아니다. 창도 흐름도 그대로다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, restingPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, boothPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(FestivalWindow.IsOpen, "손가락을 뗀 것으로 축제 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "손가락을 뗀 것으로 흐름이 풀렸다");
            yield return CloseFestival();
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, Hoe 1. 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 2),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(HoeItemId, 1));
        }

        // 봄 축제 날의 여는 분에 부스에서 두 칸 아래의 길에서 시작한다. 시간이 흐른다 (8배속).
        private IEnumerator LoadOnRoad()
        {
            yield return LoadFestival(
                false,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                PlayModeTestHelpers.VillageRegionId,
                _roadCell,
                SpringBag(),
                null);
            Time.timeScale = FastTimeScale;

            // 화면 좌표를 구하기 전에 카메라를 맞춘다.
            StandAt(_roadCell);
            Assert.AreEqual(_roadCell, PlayerCell, "전제: 부스에서 두 칸 아래의 길에 서 있다");
        }

        // 봄 축제 날의 여는 분에 부스 앞에서 봄 가방으로 시작한다. 시간이 흐른다 (8배속).
        private IEnumerator LoadAtBooth(string festivalJson)
        {
            yield return LoadFestivalAtBooth(
                false, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, SpringBag(), festivalJson);
            Time.timeScale = FastTimeScale;

            // 화면 좌표를 구하기 전에 카메라를 맞춘다.
            StandAt(BoothFrontCell);
            Assert.AreEqual(BoothFrontCell, PlayerCell, "전제: 부스 앞에 서 있다");
        }

        // 축제 창의 그 자식. 버튼의 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다. 없으면 실패한다.
        private Transform WindowChild(string path)
        {
            Transform found = FestivalWindow.transform.Find(path);
            Assert.IsNotNull(found, FestivalName + " 아래에 없다: " + path);
            return found;
        }

        // 설정에서 그 계절의 축제의 출품 목록 가운데 그 물건의 칸. 없으면 실패한다.
        private int EntryOf(Season season, string itemId)
        {
            FestivalDefinition festival = FestivalData.GetFestival(season);
            Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + season);
            for (int i = 0; i < festival.EntryCount; i++)
            {
                if (festival.GetEntry(i).Id == itemId)
                {
                    return i;
                }
            }

            Assert.Fail("그 축제의 출품 목록에 없다: " + season + " " + itemId);
            return FestivalPanel.NoSelection;
        }
    }
}
