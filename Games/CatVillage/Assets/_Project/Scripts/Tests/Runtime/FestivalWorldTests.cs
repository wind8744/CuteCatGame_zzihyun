using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제가 다른 시스템과 맞물리는 곳을 Game 씬에서 확인한다: 축제 가구는 여느 가구처럼 집에 놓이고 거둬지고, 출하해도 값이 없고,
    /// 도감의 가구 칸을 늘리지 않는다. 축제 날을 건너뛰면 표와 출품의 기록이 그대로고, 축제 날 아침에 돌아오면 깃발이 보인다.
    /// </summary>
    public sealed class FestivalWorldTests : SceneTestBase
    {
        private const string SnowCatItemId = "SnowCat";
        private const string FishFlagItemId = "FishFlag";
        private const string TulipVaseItemId = "TulipVase";
        private const string FlowerArchItemId = "FlowerArch";
        private const string SnowCatTileName = "TILE_FurnitureSnowCat";
        private const int NoSelectedIndex = -1;
        private const int FirstSlot = 0;

        // 봄 축제의 가게의 값과, 둘을 다 사고 남는 상한의 표.
        private const int CheapCost = 8;
        private const int DearCost = 16;
        private const int MaxTickets = 99;

        // 도감의 가구 탭의 칸의 수 (기본 가구 여덟. 기념 가구와 축제 가구는 칸이 아니다).
        private const int FurnitureCellCount = 8;

        // 건너뛰는 테스트의 날과 표, 정산에 없어야 하는 낱말.
        private const int EighteenthDay = 18;
        private const int DayAfterSkip = 22;
        private const int SkippedAcrossFair = 4;
        private const int SeededTickets = 9;
        private const string NextSummerText = "Next fair: Summer 20";
        private const string FairWord = "Fair";
        private const string LowerFairWord = "fair";
        private const string FeastWord = "Feast";
        private const string TicketWord = "icket";

        // 축제 날 아침.
        private const int SixOClock = 360;
        private const float SoonAlpha = 0.5f;
        private const float AlphaTolerance = 0.001f;

        // 판을 비우는 긴 걸음 (초).
        private const float ClearSeconds = 60f;

        // 집의 열린 바닥과 그 이웃 칸, Farm 의 출하 상자 바로 아래의 풀밭. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _otherFloor = new Vector2Int(4, 4);
        private readonly Vector2Int _besideBin = new Vector2Int(24, 3);

        // 버스에서 받은 전날 안내의 수.
        private EventBus _bus;
        private int _eveCount;

        [UnityTest]
        public IEnumerator Place_FestivalFurnitureAtHome_PlacesAndBlocks()
        {
            yield return LoadHome(false, _homeFloor, FurnitureBag(SnowCatItemId));
            yield return PlaceSnowCat();

            // 여느 가구처럼 놓인다: 모델, 그림, 길, 가방이 함께 바뀐다.
            AssertPiece(_otherFloor, SnowCatItemId);
            Assert.AreEqual(SnowCatTileName, DecorTileNameAt(_otherFloor), "놓은 축제 가구의 타일");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_otherFloor), "길을 막는 축제 가구를 놓았는데 그 칸을 걸을 수 있다");
            Assert.AreEqual(1, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(0, Bag.CountOf(SnowCatItemId), "놓은 가구가 가방에 남았다");

            // 저장하고 다시 켜도 그 자리에 있다.
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "껐다 켜니 집이 아니다");
            Assert.AreEqual(1, Decor.PieceCount, "껐다 켜니 조각의 수가 다르다");
            AssertPiece(_otherFloor, SnowCatItemId);
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_otherFloor), "껐다 켜니 축제 가구의 칸을 걸을 수 있다");
            Assert.AreEqual(0, Bag.CountOf(SnowCatItemId), "껐다 켜니 놓은 가구가 가방에 돌아왔다");
            Assert.AreEqual(0, DecorWarningCount, "축제 가구를 놓고 읽는데 꾸미기의 경고가 났다");
        }

        [UnityTest]
        public IEnumerator Pickup_PlacedFestivalFurniture_ReturnsToBag()
        {
            yield return LoadHome(false, _homeFloor, FurnitureBag(SnowCatItemId));
            yield return PlaceSnowCat();
            AssertPiece(_otherFloor, SnowCatItemId);
            Assert.AreEqual(0, Bag.CountOf(SnowCatItemId), "전제: 놓은 가구가 가방에 없다");

            // 놓인 것을 탭하면 무엇을 골랐든 거둔다.
            Assert.IsTrue(UseCell(_otherFloor), "놓인 축제 가구의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Decor.TryGetPieceAt(_otherFloor, out DecorPiece _), "축제 가구가 거둬짐");

            AssertNoPiece(_otherFloor);
            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(1, Bag.CountOf(SnowCatItemId), "거둔 축제 가구가 가방에 들지 않았다");
            Assert.AreEqual(_homeFloor, PlayerCell, "닿는 칸인데 걸었다");
        }

        [UnityTest]
        public IEnumerator Ship_SelectedFestivalFurniture_IsKept_AndOneLeftInTheBinPaysNothing()
        {
            // M10h S8: 팔아서 0 인 축제 가구는 상자가 받지 않는다 (그 전에는 한 번 물은 뒤 값 없이 가져갔다).
            // 예전 빌드에서 이미 상자에 넣어 둔 것은 전처럼 0 에 팔린다.
            yield return LoadWild(
                true,
                PlayModeTestHelpers.FarmRegionId,
                _besideBin,
                SeededDay,
                SeededMinute,
                FurnitureBag(FishFlagItemId),
                "economy",
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(FishFlagItemId, 1)));
            int coins = Economy.Coins;
            Assert.AreEqual(FirstSlot, Bag.SelectedIndex, "전제: 축제 가구의 칸이 골라져 있다");
            Assert.AreEqual(1, Bag.CountOf(FishFlagItemId), "전제: 가방에 축제 가구가 하나 있다");
            Assert.AreEqual(1, Economy.CountShipped(FishFlagItemId), "전제: 상자에도 하나 들어 있다");

            using (var asked = new EventLog<ShipConfirmChanged>())
            {
                yield return WaitForShipConfirmGap();
                RequestShip();
                yield return WaitForShipConfirmGap();
                RequestShip();
                Assert.AreEqual(0, asked.Count, "축제 가구를 팔지 물었다");
            }

            Assert.AreEqual(1, Bag.CountOf(FishFlagItemId), "값이 없는 축제 가구가 가방에서 빠졌다");
            Assert.AreEqual(1, Economy.CountShipped(FishFlagItemId), "값이 없는 축제 가구가 상자에 더 들었다");

            yield return Sleep();

            // 파는 값이 0 이다. 정산을 지나도 재화가 띄울 때와 같다.
            Assert.AreEqual(SeededDay + 1, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(0, Economy.ShippedCount, "정산했는데 상자가 비지 않았다");
            Assert.AreEqual(coins, Economy.Coins, "축제 가구를 팔았는데 재화가 바뀌었다");
            Assert.AreEqual(1, Bag.CountOf(FishFlagItemId), "가방의 축제 가구가 사라졌다");
        }

        [UnityTest]
        public IEnumerator Almanac_AfterBuyingBoth_FurnitureTabStillEight()
        {
            yield return LoadFestivalAtBooth(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                ToolBag(),
                PlayModeTestHelpers.FestivalJson(MaxTickets, 0, 0));

            // 사기 전의 가구 탭. 책장의 요청은 어느 지역에서나 받는다.
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FurnitureTab);
            Assert.AreEqual(PlayModeTestHelpers.FurnitureTab, AlmanacWindow.SelectedTab, "전제: 가구 탭이 골라졌다");
            Assert.AreEqual(FurnitureCellCount, AlmanacWindow.CellCount, "사기 전의 가구 탭의 칸의 수");
            string progressBefore = AlmanacWindow.ProgressText;
            yield return CloseAlmanac();

            yield return OpenFestival();
            ClickPrize(0);
            ClickPrize(1);
            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "전제: 싼 축제 가구를 샀다");
            Assert.AreEqual(1, Bag.CountOf(FlowerArchItemId), "전제: 비싼 축제 가구를 샀다");
            Assert.AreEqual(MaxTickets - CheapCost - DearCost, Festival.Tickets, "전제: 둘의 값을 냈다");
            yield return CloseFestival();

            // 축제 가구는 도감의 칸이 아니다. 칸의 수도 진행도 그대로다.
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FurnitureTab);
            Assert.AreEqual(PlayModeTestHelpers.FurnitureTab, AlmanacWindow.SelectedTab, "가구 탭이 골라지지 않았다");
            Assert.AreEqual(FurnitureCellCount, AlmanacWindow.CellCount, "축제 가구를 산 뒤의 가구 탭의 칸의 수");
            Assert.AreEqual(progressBefore, AlmanacWindow.ProgressText, "축제 가구를 샀더니 가구 탭의 진행이 바뀌었다");
            Assert.IsFalse(Almanac.IsItemKnown(TulipVaseItemId), "축제 가구가 도감에 기록됐다: " + TulipVaseItemId);
            Assert.IsFalse(Almanac.IsItemKnown(FlowerArchItemId), "축제 가구가 도감에 기록됐다: " + FlowerArchItemId);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator SkipAhead_AcrossFairDay_ChangesNothingInFestivalSection()
        {
            string seeded = PlayModeTestHelpers.FestivalJson(SeededTickets, 0, 0);
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, EighteenthDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), seeded);
                Assert.AreEqual(SeededTickets, Festival.Tickets, "전제: 심은 표");

                // 18일에서 나흘: 19일(전날)과 20일(축제)을 지나기만 한다.
                Assert.IsTrue(Cycle.SkipAhead(SkippedAcrossFair, true), "한가한데 날을 넘기지 못했다");
                yield return WaitForAwaySummary();

                // 그동안 화면에 축제의 줄이 없다.
                string body = SummaryText;
                StringAssert.DoesNotContain(FairWord, body, "그동안 화면에 축제의 줄이 있다");
                StringAssert.DoesNotContain(LowerFairWord, body, "그동안 화면에 축제의 줄이 있다");
                StringAssert.DoesNotContain(FeastWord, body, "그동안 화면에 축제의 줄이 있다");
                StringAssert.DoesNotContain(TicketWord, body, "그동안 화면에 표의 줄이 있다");
                yield return DismissSummary();

                // 놓친 축제는 아무것도 남기지 않는다: 표가 그대로고 출품한 적이 없다. 넘긴 직후의 저장도 심은 것과 같다.
                Assert.AreEqual(DayAfterSkip, Cycle.Day, "나흘을 넘긴 뒤의 날");
                Assert.AreEqual(SeededTickets, Festival.Tickets, "축제 날을 건너뛰었더니 표가 바뀌었다");
                Assert.IsFalse(Festival.HasEnteredToday, "축제 날을 건너뛰었는데 출품한 것으로 적혔다");
                Assert.AreEqual(FestivalPhase.None, Festival.Phase, "축제가 지난 날의 단계");
                Assert.IsFalse(FestivalFlag.IsShown, "축제가 지난 날에 깃발이 보인다");
                Assert.AreEqual(
                    seeded,
                    PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.FestivalSectionId),
                    "축제 날을 건너뛴 뒤의 축제의 저장");

                // 부스는 다음 축제(여름)를 알린다.
                Notice.Advance(ClearSeconds);
                Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
                RequestBooth();
                Assert.IsTrue(Notice.IsVisible, "축제가 지난 날의 부스가 안내를 내지 않았다");
                Assert.AreEqual(NextSummerText, Notice.Text, "축제가 지난 날의 부스의 안내");
                Assert.IsFalse(FestivalWindow.IsOpen, "축제가 지난 날에 창이 열렸다");

                // 19일을 지나기만 했다. 전날 안내는 나가지 않는다.
                Assert.AreEqual(0, _eveCount, "전날을 지나기만 했는데 전날 안내가 나갔다");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Away_ReturningOnFairDay_ShowsFlagAtWake()
        {
            // [정지] 라 19일에 시계가 움직이지 않는다. 전날 안내는 나지 않고, 안내의 글자는 여기서 보지 않는다.
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairEveDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            Assert.IsFalse(FestivalFlag.IsShown, "전제: 전날에는 깃발이 보이지 않는다");

            Assert.IsTrue(Cycle.SkipAhead(1, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();

            // 축제 날 아침 06:00 이다. 열기 전이라 깃발이 반투명하게 보인다.
            AssertClock(PlayModeTestHelpers.SpringFairDay, SixOClock);
            Assert.AreEqual(FestivalPhase.Soon, Festival.Phase, "축제 날 아침의 단계");
            Assert.IsTrue(FestivalFlag.IsShown, "축제 날 아침에 깃발이 보이지 않는다");
            Assert.AreEqual(SoonAlpha, FestivalFlag.Alpha, AlphaTolerance, "축제 날 아침의 깃발의 알파");
            Assert.IsFalse(FestivalWindow.IsOpen, "돌아왔더니 축제 창이 열려 있다");
        }

        // 도구 하나. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 그 가구 하나가 든 칸 0 을 고른 가방.
        private static string FurnitureBag(string itemId)
        {
            return PlayModeTestHelpers.InventoryJson(FirstSlot, PlayModeTestHelpers.SlotJson(itemId, 1));
        }

        // 고른 SnowCat 을 이웃한 빈 바닥에 놓고, 놓일 때까지 기다린다.
        private IEnumerator PlaceSnowCat()
        {
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(FirstSlot, Bag.SelectedIndex, "전제: 축제 가구의 칸이 골라져 있다");
            AssertNoPiece(_otherFloor);

            Assert.IsTrue(UseCell(_otherFloor), "이웃한 빈 바닥의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => Decor.TryGetPieceAt(_otherFloor, out DecorPiece _), "축제 가구가 놓임");
        }

        // 씬보다 먼저 버스를 준비해 듣는다. 켜는 동안 나간 안내를 놓치지 않는다. 버스는 씬을 다시 불러와도 그대로다.
        private void ListenForEve()
        {
            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            _bus = Services.Get<EventBus>();
            _eveCount = 0;
            _bus.Subscribe<FestivalNotice>(OnFestivalNoticeRecorded);
        }

        // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
        private void StopListening()
        {
            _bus.Unsubscribe<FestivalNotice>(OnFestivalNoticeRecorded);
        }

        private void OnFestivalNoticeRecorded(FestivalNotice message)
        {
            if (message.Kind == FestivalNoticeKind.Eve)
            {
                _eveCount++;
            }
        }
    }
}
