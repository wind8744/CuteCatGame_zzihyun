using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감의 새 항목 알림을 Game 씬에서 확인한다: 살아 있는 동안 처음 얻은 물건마다 "New: 이름" 이 안내 판에 뜬다.
    /// 알림은 온 자리에서 뜨지 않고 판이 비었을 때 뜬다. 떠 있는 안내를 덮지 않고 그 뒤에 이어 뜨며, 여럿이면 한 번에 "New: 첫 이름 +나머지 수" 다.
    /// 켤 때 이미 가진 것(가방, 집, 출하 상자, 저장된 기록)과 칸이 없는 것(도구, 씨앗), 들어오지 못한 것은 알리지 않는다.
    /// 시간은 프레임을 넘기지 않고 Notice.Advance 로 흘린다 (사이에 Update 가 끼면 흐른 시간이 달라진다). 실제 프레임으로 보는 것은 하나뿐이다.
    /// 따로 적지 않으면 집에서 처음 가방으로 켜고, 켠 뒤 안내를 비우고 시작한다. 전부 [정지] 다.
    /// </summary>
    public sealed class AlmanacNoticeTests : SceneTestBase
    {
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipSeedsItemId = "CatnipSeeds";

        private const string NoticeLabelPath = "Plate/Label";
        private const string PlateName = "Plate";

        // 알림을 띄우는 한 걸음과, 떠 있는 것과 기다리던 것을 함께 지우는 긴 걸음 (초).
        private const float Tick = 0.01f;
        private const float ClearSeconds = 10f;

        // 떠 있는 안내의 시간을 나눠 흘릴 때의 한 걸음 (안내 시간의 비율). 두 걸음으로는 남고 세 걸음으로는 넘는다.
        private const float PartialStepFraction = 0.4f;

        // 떠 있는 안내 밑에서 할당을 잴 때의 걸음 (Tick 의 비율). 재는 동안 안내가 내려가지 않는다.
        private const float TinyStepFraction = 0.01f;

        // 글자와 판의 가장자리 사이에 남겨야 하는 폭 (캔버스 단위, 양쪽 합).
        private const float PlatePadding = 32f;
        private const float LayoutTolerance = 0.5f;

        // 한 번에 기다릴 수 있는 나머지의 가장 큰 수: 물건 칸 서른셋에서 먼저 온 하나를 뺀다.
        private const int MaxMore = 32;
        private const int ItemCellTotal = 33;

        private const int FirstExtraSlot = 4;
        private const int FirstSlot = 0;
        private const int SomeCoins = 500;
        private const int BaseLevel = 0;

        // 가게의 첫 줄(Catnip 씨앗), 가구 가게의 첫 줄(Chair), 작업대의 PumpkinLamp 줄, 부엌의 FishSkewer 줄.
        private const int CatnipSeedsRow = 0;
        private const int ChairRow = 0;
        private const int PumpkinLampRow = 2;
        private const int FishSkewerRecipe = 0;
        private const int PumpkinNeeded = 2;
        private const int AcornNeeded = 3;
        private const int MinnowNeeded = 3;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수와 저장의 물 표시.
        private const int CatnipDays = 2;
        private const int Dry = 0;

        // 받는 상자를 심는 날과 상자에 든 것.
        private const int ThirdDay = 3;
        private const int MinnowsInCrate = 4;
        private const int EggsInCrate = 2;
        private const string SixTakenText = "6";

        // 순서의 진단에 남기는 글자.
        private const string OrderBagFirst = "가방의 Start 가 먼저 (가드가 일을 했다)";
        private const string OrderAlmanacFirst = "도감의 Start 가 먼저 (훑기가 먼저 기록했다)";
        private const string OrderUnknown = "Carrot 의 칸이 발행되지 않았다";

        // 집의 열린 바닥(고양이의 시작 칸), 가구가 놓인 칸, 일꾼 게시판의 앞.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _pieceCell = new Vector2Int(5, 3);
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        // 마을의 스폰 Start. Farm 의 흙과 그 옆의 풀밭, 물가와 닿는 물.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

        // 씬보다 먼저 구독한 핸들러가 적는 값.
        private int _discoveredCount;
        private string _startOrder;

        // 씬이 뜨는 순간(모든 OnEnable 뒤, 어느 Start 보다 앞)의 훅이 적는 값.
        private bool _hookRan;
        private bool _hookFoundAlmanac;
        private bool _knownBeforeHook;

        // 할당을 재는 델리게이트가 읽는 값.
        private float _measuredStep;

        [UnityTest]
        public IEnumerator FirstItem_ShowsNewOnNextAdvance()
        {
            yield return LoadQuietHome(null);
            float noticeSeconds = NoticeSeconds();

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);

            // 온 자리에서는 뜨지 않는다. 다음 걸음에 뜬다.
            Assert.IsFalse(Notice.IsVisible, "알림이 얻은 자리에서 떴다");
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.MinnowItemId));

            // 다른 안내와 같은 시간만큼 떠 있다.
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "알림이 안내의 시간이 지나도 내려가지 않았다");
        }

        [UnityTest]
        public IEnumerator FirstItem_ShowsNewWithinFrames()
        {
            yield return LoadQuietHome(null);

            AddToBag(CarrotItemId, 1);

            // 실제 Update 가 띄우고, [정지] 에서도 실제 시간으로 내린다. 긴 프레임이 끼어도 알림은 한 프레임 넘게 떠 있다.
            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "처음 얻은 것의 알림이 프레임 안에 뜸");
            Assert.AreEqual(PlayModeTestHelpers.NewEntryNotice(CarrotItemId), Notice.Text);
            yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "[정지] 에서도 알림이 실제 시간으로 사라짐");
        }

        [UnityTest]
        public IEnumerator Name_IsFormattedWithSpaces()
        {
            yield return LoadQuietHome(null);

            AddToBag(PlayModeTestHelpers.CatnipCookieItemId, 1);
            Notice.Advance(Tick);
            AssertShown("New: Catnip Cookie");

            // 가구도 알린다.
            Notice.Advance(ClearSeconds);
            AddToBag(PlayModeTestHelpers.PumpkinLampItemId, 1);
            Notice.Advance(Tick);
            AssertShown("New: Pumpkin Lamp");
        }

        [UnityTest]
        public IEnumerator SecondTime_ShowsNothing()
        {
            yield return LoadQuietHome(null);
            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.MinnowItemId));
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 첫 알림이 내려갔다");

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Notice.Advance(Tick);

            Assert.IsFalse(Notice.IsVisible, "이미 아는 것을 또 얻었는데 알림이 떴다");
        }

        [UnityTest]
        public IEnumerator RemovedAndReacquired_ShowsNothing()
        {
            yield return LoadQuietHome(PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)));
            Assert.IsTrue(Bag.TryRemoveAt(FirstExtraSlot, 1), "Carrot 을 빼지 못했다");
            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "전제: Carrot 이 가방에 없다");

            AddToBag(CarrotItemId, 1);
            Notice.Advance(Tick);

            // 기록은 줄지 않는다. 다 쓰고 다시 얻은 것은 처음이 아니다.
            Assert.IsFalse(Notice.IsVisible, "다 쓰고 다시 얻은 것에 알림이 떴다");
        }

        [UnityTest]
        public IEnumerator RestoredBag_ShowsNothing()
        {
            // 씬보다 먼저 버스를 준비해 듣는다. 켜는 동안 나간 발견을 놓치지 않는다. 버스는 씬을 다시 불러와도 그대로다.
            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            EventBus bus = Services.Get<EventBus>();
            _discoveredCount = 0;
            _startOrder = null;
            bus.Subscribe<AlmanacItemDiscovered>(OnDiscoveredCounted);
            bus.Subscribe<HotbarSlotChanged>(OnSlotChangedForOrder);
            try
            {
                yield return LoadHome(
                    true,
                    _homeFloor,
                    PlayModeTestHelpers.StarterBagJson(
                        PlayModeTestHelpers.SlotJson(CarrotItemId, 1),
                        PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 1),
                        PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, 1)));

                // 순서의 진단. 단언하지 않는다: 가방이 먼저일 때만 가드가 일을 한다.
                TestContext.WriteLine("AlmanacNoticeTests 6 순서의 진단: " + (_startOrder ?? OrderUnknown));

                // 비우지 않고 본다. 켤 때 가진 것은 조용히 기록된다.
                Assert.AreEqual(0, _discoveredCount, "켜는 동안 발견이 나갔다");
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "켤 때 가방에 있던 것에 알림이 떴다");
                Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "켤 때 가방에 있던 Carrot 이 기록되지 않았다");
                Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "켤 때 가방에 있던 Minnow 가 기록되지 않았다");
                Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.ChairItemId), "켤 때 가방에 있던 Chair 가 기록되지 않았다");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<AlmanacItemDiscovered>(OnDiscoveredCounted);
                bus.Unsubscribe<HotbarSlotChanged>(OnSlotChangedForOrder);
            }
        }

        [UnityTest]
        public IEnumerator HotbarSlotChanged_BeforeStart_RecordsSilently()
        {
            // 두 Start 의 순서와 무관하게 가드를 밟는다: 씬이 뜨는 순간에 가방에 없는 것의 칸을 먼저 낸다 (훑기가 대신 기록해 줄 수 없다).
            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            EventBus bus = Services.Get<EventBus>();
            _discoveredCount = 0;
            _hookRan = false;
            _hookFoundAlmanac = false;
            _knownBeforeHook = false;
            bus.Subscribe<AlmanacItemDiscovered>(OnDiscoveredCounted);
            SceneManager.sceneLoaded += OnSceneLoadedBeforeStart;
            try
            {
                // 처음 가방에는 Pumpkin 이 없고 도감의 섹션도 없다.
                yield return LoadHome(true, _homeFloor, null);

                Assert.IsTrue(_hookRan, "Game 씬이 뜰 때 훅이 불리지 않았다");
                Assert.IsTrue(_hookFoundAlmanac, "훅이 불린 때에 도감의 주인이 없었다");
                Assert.IsFalse(_knownBeforeHook, "전제: 내기 전에는 Pumpkin 을 모른다");
                Assert.AreEqual(0, Bag.CountOf(PumpkinItemId), "전제: 가방에 Pumpkin 이 없다");

                // 비우지 않고 본다. 살아 있기 전에 온 것은 기록만 하고 알리지 않는다.
                Assert.AreEqual(0, _discoveredCount, "Start 전에 온 칸에 발견이 나갔다");
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "Start 전에 온 칸에 알림이 떴다");
                Assert.IsTrue(Almanac.IsItemKnown(PumpkinItemId), "Start 전에 온 칸이 기록되지 않았다");
            }
            finally
            {
                // 훅과 버스는 테스트 사이에 살아남는다. 남기지 않는다.
                SceneManager.sceneLoaded -= OnSceneLoadedBeforeStart;
                bus.Unsubscribe<AlmanacItemDiscovered>(OnDiscoveredCounted);
            }
        }

        [UnityTest]
        public IEnumerator Sweep_PlacedAndShipped_ShowsNothing()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TableItemId, _pieceCell.x, _pieceCell.y)),
                "economy",
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TroutItemId, 1)));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TableItemId), "전제: 가방에 탁자가 없다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TroutItemId), "전제: 가방에 Trout 가 없다");

            // 비우지 않고 본다.
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "켤 때 집과 출하 상자에 있던 것에 알림이 떴다");

            // 놓여 있던 탁자를 거둔다. 훑기가 이미 기록했다.
            Assert.IsTrue(UseCell(_pieceCell), "탁자의 동작이 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "전제: 거둔 탁자가 가방에 들었다");
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "집에 놓여 있던 것을 거두자 알림이 떴다");

            // 출하 상자의 것도 훑기가 기록했다.
            AddToBag(PlayModeTestHelpers.TroutItemId, 1);
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "출하 상자에 있던 것을 얻자 알림이 떴다");
        }

        [UnityTest]
        public IEnumerator RestoredSection_KnownItem_ShowsNothing()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { PlayModeTestHelpers.MinnowItemId }));
            Notice.Advance(ClearSeconds);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 가방에 Minnow 가 없다");

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "저장된 기록에 있는 것에 알림이 떴다");

            // 대조: 모르는 것은 뜬다.
            AddToBag(PlayModeTestHelpers.CarpItemId, 1);
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId));
        }

        [UnityTest]
        public IEnumerator SeedsAndTools_ShowNothing()
        {
            yield return LoadVillage();
            int seedsBefore = Bag.CountOf(CatnipSeedsItemId);

            yield return OpenShop();
            ClickBuy(CatnipSeedsRow);
            Assert.AreEqual(seedsBefore + 1, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗을 하나 샀다");
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "씨앗을 샀는데 알림이 떴다");

            // M11 S6: 도감에 칸이 없는 도구는 호미 대신 낚싯대로 본다.
            Services.Get<EventBus>().Publish(new HotbarSlotChanged(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, 1));
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "도구에 알림이 떴다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Harvest_FirstCrop_ShowsNew()
        {
            yield return LoadGameWithFarm(true, PlayModeTestHelpers.FarmRegionId, _besideSoil, GrownCatnipFarm(), null);
            Notice.Advance(ClearSeconds);

            // 수확에는 다른 안내가 없다.
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "전제: 수확물 하나가 가방에 들어왔다");
            Assert.IsFalse(Notice.IsVisible, "알림이 얻은 자리에서 떴다");

            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(CatnipItemId));
        }

        [UnityTest]
        public IEnumerator Fishing_FirstCatch_ShowsCaughtThenNew()
        {
            yield return LoadWild(
                true, PlayModeTestHelpers.FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Notice.Advance(ClearSeconds);
            float noticeSeconds = NoticeSeconds();

            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 동작이 받아들여지지 않았다");
            StartBite();
            Assert.IsTrue(UseCell(_waterEdge), "입질 중의 동작이 받아들여지지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "전제: Carp 를 낚았다");
            AssertShown(CaughtText);

            // 떠 있는 안내를 덮지 않는다. 그것이 내려간 걸음에 이어 뜬다.
            Notice.Advance(Tick);
            AssertShown(CaughtText);
            Notice.Advance(noticeSeconds);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId));
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "알림이 안내의 시간이 지나도 내려가지 않았다");
        }

        [UnityTest]
        public IEnumerator Cook_FirstDish_ShowsCookedThenNewOverWindow()
        {
            yield return LoadKitchen(
                true,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowNeeded)));
            Notice.Advance(ClearSeconds);
            float noticeSeconds = NoticeSeconds();

            yield return OpenKitchen();
            RequestCook(FishSkewerRecipe);
            AssertShown(CookedText);

            // 창이 닫힐 때까지 미루지 않는다. 판은 창 위에 그려진다.
            Notice.Advance(noticeSeconds);
            AssertShown("New: Fish Skewer");
            Assert.IsTrue(Kitchen.IsOpen, "알림이 뜨는 사이에 부엌 창이 닫혔다");
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "알림이 안내의 시간이 지나도 내려가지 않았다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator FurnitureBuy_First_ShowsBoughtThenNew()
        {
            yield return LoadVillage();
            float noticeSeconds = NoticeSeconds();

            yield return OpenFurnitureShop();
            ClickOrder(ChairRow);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "전제: 의자를 샀다");
            AssertShown(BoughtText);
            Notice.Advance(noticeSeconds);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.ChairItemId));

            // 둘째는 알리지 않는다.
            ClickOrder(ChairRow);
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "전제: 의자를 하나 더 샀다");
            AssertShown(BoughtText);
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "둘째로 산 의자에 알림이 떴다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_First_ShowsCraftedThenNew()
        {
            yield return LoadQuietHome(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PumpkinItemId, PumpkinNeeded),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, AcornNeeded)));
            float noticeSeconds = NoticeSeconds();

            yield return OpenCraft();
            ClickOrder(PumpkinLampRow);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PumpkinLampItemId), "전제: 호박 등을 만들었다");
            AssertShown(CraftedText);

            // 재료는 켤 때 가방에 있었다. 나머지의 수가 붙지 않는다.
            Notice.Advance(noticeSeconds);
            AssertShown("New: Pumpkin Lamp");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator CrateTake_TwoKinds_ShowsGotThenNewWithCount()
        {
            string work = PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0) },
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowsInCrate),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, EggsInCrate));
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, work);
            Notice.Advance(ClearSeconds);
            float noticeSeconds = NoticeSeconds();

            yield return OpenWorkBoard();
            RequestTake();
            AssertShown(GotPrefix + SixTakenText);

            // 한 번에 온 둘은 한 번에 뜬다. 먼저 온 것의 이름과 나머지의 수다.
            Notice.Advance(noticeSeconds);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.MinnowItemId, 1));
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "나머지가 따로 한 번 더 떴다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "꺼낸 Minnow 가 기록되지 않았다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.EggItemId), "꺼낸 Egg 가 기록되지 않았다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator PendingBehindRegular_WaitsUntilItExpires()
        {
            yield return LoadQuietHome(null);
            float step = NoticeSeconds() * PartialStepFraction;
            EventBus bus = Services.Get<EventBus>();
            string newCarp = PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId);

            // 안내가 먼저, 발견이 나중.
            bus.Publish(new InventoryFull());
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
            AssertShown(BagFullNoticeText);

            // 기다리는 것이 떠 있는 안내의 시간을 줄이지도 늘리지도 않는다.
            Notice.Advance(step);
            Notice.Advance(step);
            AssertShown(BagFullNoticeText);
            Notice.Advance(step);
            AssertShown(newCarp);

            // 발견이 먼저, 안내가 나중 (실제 길의 순서). 결과가 같다.
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 내려갔다");
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
            bus.Publish(new InventoryFull());
            AssertShown(BagFullNoticeText);
            Notice.Advance(step);
            Notice.Advance(step);
            AssertShown(BagFullNoticeText);
            Notice.Advance(step);
            AssertShown(newCarp);
        }

        [UnityTest]
        public IEnumerator RegularOverNew_ReplacesAndNewDoesNotReturn()
        {
            yield return LoadQuietHome(null);
            float noticeSeconds = NoticeSeconds();
            EventBus bus = Services.Get<EventBus>();

            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId));

            // 다른 안내는 떠 있는 알림을 바꾼다. 덮인 알림은 이미 떴으므로 돌아오지 않는다.
            bus.Publish(new InventoryFull());
            AssertShown(BagFullNoticeText);
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "안내가 정해진 시간이 지나도 내려가지 않았다");
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "덮인 알림이 다시 떴다");

            // 빈 id 는 알리지 않는다.
            bus.Publish(new AlmanacItemDiscovered(string.Empty));
            bus.Publish(new AlmanacItemDiscovered(null));
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "빈 id 에 알림이 떴다");

            // 빈 id 는 수에도 들지 않는다.
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.EggItemId));
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator PendingWhileNewShowing_ShowsAfterIt()
        {
            yield return LoadQuietHome(null);
            float noticeSeconds = NoticeSeconds();
            EventBus bus = Services.Get<EventBus>();
            string newCarp = PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId);

            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
            Notice.Advance(Tick);
            AssertShown(newCarp);

            // 떠 있는 알림도 덮지 않는다.
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.EggItemId));
            AssertShown(newCarp);
            Notice.Advance(noticeSeconds);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.EggItemId));
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "둘째 알림이 안내의 시간이 지나도 내려가지 않았다");
        }

        [UnityTest]
        public IEnumerator TwoInOneFrame_ShowsFirstNameAndCount()
        {
            yield return LoadQuietHome(null);
            float noticeSeconds = NoticeSeconds();

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            AddToBag(PlayModeTestHelpers.CarpItemId, 1);
            AddToBag(PlayModeTestHelpers.EggItemId, 1);
            Assert.IsFalse(Notice.IsVisible, "알림이 얻은 자리에서 떴다");

            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.MinnowItemId, 2));
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "나머지가 따로 한 번 더 떴다");
        }

        [UnityTest]
        public IEnumerator Advance_Long_ClearsRegularAndPending()
        {
            yield return LoadQuietHome(null);
            float noticeSeconds = NoticeSeconds();
            EventBus bus = Services.Get<EventBus>();

            // 긴 걸음은 떠 있는 안내와 기다리던 알림을 함께 지운다. 남는 시간이 이어서 뜬 알림에 흐른다.
            bus.Publish(new InventoryFull());
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "긴 걸음 뒤에 안내가 남았다");
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "긴 걸음이 기다리던 알림을 지우지 않았다");

            // 판이 비어 있었어도 같다: 띄우고 남은 시간이 그 알림에 흐른다.
            bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.EggItemId));
            Notice.Advance(noticeSeconds + Tick);
            Assert.IsFalse(Notice.IsVisible, "띄운 걸음의 남은 시간이 그 알림에 흐르지 않았다");
        }

        [UnityTest]
        public IEnumerator Advance_Idle_DoesNotAllocate()
        {
            yield return LoadQuietHome(null);
            Assert.IsFalse(Notice.IsVisible, "전제: 떠 있는 안내가 없다");

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 곧바로 잰다.
            _measuredStep = Tick;
            TestDelegate idle = AdvanceOnce;
            idle();
            Assert.That(idle, Is.Not.AllocatingGCMemory());
            Assert.IsFalse(Notice.IsVisible, "기다리는 것이 없는데 안내가 떴다");

            // 다른 안내가 떠 있을 때의 걸음. 재는 동안 내려가지 않는다.
            Services.Get<EventBus>().Publish(new InventoryFull());
            AssertShown(BagFullNoticeText);
            _measuredStep = Tick * TinyStepFraction;
            TestDelegate showing = AdvanceOnce;
            showing();
            Assert.That(showing, Is.Not.AllocatingGCMemory());
            AssertShown(BagFullNoticeText);
        }

        [UnityTest]
        public IEnumerator EveryNewNotice_FitsPlate()
        {
            yield return LoadQuietHome(null);
            Transform plate = Notice.transform.Find(PlateName);
            Assert.IsNotNull(plate, NoticeName + " 아래에 판이 없다");
            TMP_Text label = NoticeLabel();
            float limit = label.rectTransform.rect.width - PlatePadding;

            // 이름을 고르지 않는다. 물건 칸 전부와 나머지의 수 전부를 잰다.
            string widestText = null;
            string widestId = null;
            int widestMore = 0;
            float widestWidth = 0f;
            int ids = 0;

            // 꺼져 있는 판을 잠깐 켜서 재고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
                {
                    AlmanacCategory category = AlmanacData.GetCategory(tab);
                    for (int cell = 0; cell < category.ItemCount; cell++)
                    {
                        string id = category.GetItem(cell).Id;
                        string name = AlmanacPanel.FormatName(id);
                        ids++;
                        for (int more = 0; more <= MaxMore; more++)
                        {
                            string text = more == 0
                                ? PlayModeTestHelpers.NewEntryNotice(name)
                                : PlayModeTestHelpers.NewEntryNotice(name, more);
                            float width = label.GetPreferredValues(text).x;
                            Assert.LessOrEqual(width, limit, "새 항목의 안내가 판을 넘친다: " + text);
                            if (width > widestWidth)
                            {
                                widestWidth = width;
                                widestText = text;
                                widestId = id;
                                widestMore = more;
                            }
                        }
                    }
                }
            }
            finally
            {
                plate.gameObject.SetActive(false);
            }

            Assert.AreEqual(ItemCellTotal, ids, "잰 물건 칸의 수");
            Assert.IsNotNull(widestText, "잰 글자가 없다");
            TestContext.WriteLine(
                "AlmanacNoticeTests 22 가장 넓은 글자: \"" + widestText + "\" "
                + widestWidth.ToString("F2", CultureInfo.InvariantCulture)
                + " (한도 " + limit.ToString("F2", CultureInfo.InvariantCulture) + ")");

            // 실제 길로 한 번: 그 글자가 뜨고, 한 줄이며 넘치지 않는다.
            EventBus bus = Services.Get<EventBus>();
            string otherId = widestId == PlayModeTestHelpers.EggItemId ? PlayModeTestHelpers.MilkItemId : PlayModeTestHelpers.EggItemId;
            bus.Publish(new AlmanacItemDiscovered(widestId));
            for (int i = 0; i < widestMore; i++)
            {
                bus.Publish(new AlmanacItemDiscovered(otherId));
            }

            Notice.Advance(Tick);
            AssertShown(widestText);
            Assert.AreEqual(Notice.Text, label.text, "전제: 안내가 보이는 글자가 이 글자다");
            Canvas.ForceUpdateCanvases();
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, NoticeName + " 의 글자가 세로로 넘친다: " + label.text);
            Assert.AreEqual(1, label.textInfo.lineCount, NoticeName + " 의 글자가 접혔다: " + label.text);
            Assert.LessOrEqual(
                label.GetPreferredValues().x,
                label.rectTransform.rect.width + LayoutTolerance,
                NoticeName + " 의 글자가 가로로 넘친다: " + label.text);
        }

        [UnityTest]
        public IEnumerator BagFull_FirstItemRejected_ShowsOnlyBagFull()
        {
            yield return LoadGameWithFarm(
                true,
                PlayModeTestHelpers.FarmRegionId,
                _besideSoil,
                GrownCatnipFarm(),
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection));
            Notice.Advance(ClearSeconds);
            float noticeSeconds = NoticeSeconds();
            string[] bag = SnapshotBag();

            UseCell(_soil);

            // 들어오지 않은 것은 얻은 것이 아니다.
            AssertShown(BagFullNoticeText);
            AssertBagUnchanged(bag, "가득 찬 가방이 바뀌었다");
            Assert.IsFalse(Almanac.IsItemKnown(CatnipItemId), "가방에 들어오지 못한 것이 기록됐다");
            Notice.Advance(noticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "들어오지 못한 것에 알림이 이어 떴다");
        }

        [UnityTest]
        public IEnumerator Relaunch_DropsPendingButKeepsRecord()
        {
            yield return LoadQuietHome(null);
            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Notice.Advance(Tick);
            AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.MinnowItemId));

            // Minnow 를 가방에서 뺀다. 다시 켰을 때 훑기가 다시 잡지 못한다.
            Assert.AreEqual(PlayModeTestHelpers.MinnowItemId, Bag.GetItemId(FirstExtraSlot), "전제: Minnow 는 4번 칸에 있다");
            Assert.IsTrue(Bag.TryRemoveAt(FirstExtraSlot, 1), "Minnow 를 빼지 못했다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: Minnow 가 가방에 없다");

            // 다른 안내 뒤에서 기다리는 알림을 둔 채 저장하고 다시 켠다.
            Services.Get<EventBus>().Publish(new InventoryFull());
            AddToBag(PlayModeTestHelpers.CarpItemId, 1);
            AssertShown(BagFullNoticeText);
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);

            // 비우지 않고 본다. 기다리던 알림은 넘어오지 않는다. Carp 는 가방에 있어 훑기가 조용히 기록한다.
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "기다리던 알림이 다시 켠 뒤에 떴다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.CarpItemId), "가방의 Carp 가 기록되지 않았다");

            // 가방에도 집에도 출하 상자에도 없다. 도감의 섹션이 저장하고 복원한 것이다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 다시 켠 뒤에도 Minnow 가 가방에 없다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "저장된 기록이 복원되지 않았다");

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "다시 켠 뒤 이미 기록된 것에 알림이 떴다");
        }

        private void OnDiscoveredCounted(AlmanacItemDiscovered message)
        {
            _discoveredCount++;
        }

        // 씬의 구독자보다 먼저 불린다. Carrot 의 칸이 처음 온 순간에 도감이 이미 기록했는지를 적는다.
        private void OnSlotChangedForOrder(HotbarSlotChanged message)
        {
            if (_startOrder != null || message.ItemId != CarrotItemId)
            {
                return;
            }

            AlmanacController almanac = Object.FindAnyObjectByType<AlmanacController>();
            if (almanac == null)
            {
                return;
            }

            _startOrder = almanac.IsItemKnown(CarrotItemId) ? OrderAlmanacFirst : OrderBagFirst;
        }

        // Game 씬이 뜰 때 한 번만 낸다. 도감은 OnEnable 에서 이미 듣고 있고 Start 는 아직이다. 여기서는 적기만 하고 단언하지 않는다.
        private void OnSceneLoadedBeforeStart(Scene scene, LoadSceneMode mode)
        {
            if (_hookRan || scene.name != SceneNames.Game)
            {
                return;
            }

            _hookRan = true;
            AlmanacController almanac = Object.FindAnyObjectByType<AlmanacController>();
            _hookFoundAlmanac = almanac != null;
            _knownBeforeHook = _hookFoundAlmanac && almanac.IsItemKnown(PumpkinItemId);
            Services.Get<EventBus>().Publish(new HotbarSlotChanged(FirstSlot, PumpkinItemId, 1));
        }

        private void AdvanceOnce()
        {
            Notice.Advance(_measuredStep);
        }

        // 집에서 그 가방으로 켜고 안내를 비운다 (켤 때의 안내도, 기다리던 알림도).
        private IEnumerator LoadQuietHome(string inventoryJson)
        {
            yield return LoadHome(true, _homeFloor, inventoryJson);
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 떠 있는 안내가 없다");
        }

        // 마을에서 재화 500 과 처음 가방으로 켜고 안내를 비운다.
        private IEnumerator LoadVillage()
        {
            yield return LoadWild(
                true,
                PlayModeTestHelpers.VillageRegionId,
                _villageStart,
                SeededDay,
                SeededMinute,
                null,
                "economy",
                PlayModeTestHelpers.EconomyJson(SomeCoins));
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 떠 있는 안내가 없다");
        }

        // Farm 의 흙 한 칸에 다 자란 Catnip 이 있는 "farm" 섹션.
        private string GrownCatnipFarm()
        {
            return PlayModeTestHelpers.FarmJson(
                0, PlayModeTestHelpers.PlotJson(PlayModeTestHelpers.FarmRegionId, _soil.x, _soil.y, CatnipItemId, CatnipDays, Dry));
        }

        // 그 아이템을 가방에 넣는다 (얻는 길이 무엇이든 가방은 이 메서드로 받는다). 들어가지 않으면 실패한다.
        private void AddToBag(string itemId, int count)
        {
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(itemId, out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemId);
            Assert.IsTrue(Bag.TryAdd(item, count), "가방에 넣지 못했다: " + itemId);
        }

        private void AssertShown(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대한 글자: " + expected);
            Assert.AreEqual(expected, Notice.Text);
        }

        private TMP_Text NoticeLabel()
        {
            Transform labelTransform = Notice.transform.Find(NoticeLabelPath);
            Assert.IsNotNull(labelTransform, NoticeName + " 아래에 없다: " + NoticeLabelPath);
            Assert.IsTrue(labelTransform.TryGetComponent(out TMP_Text label), NoticeName + "/" + NoticeLabelPath + " 에 글자가 없다");
            return label;
        }

        private static float NoticeSeconds()
        {
            return PlayModeTestHelpers.FindLoadedAsset<GameSettings>().NoticeSeconds;
        }
    }
}
