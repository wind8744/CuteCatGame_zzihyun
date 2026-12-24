using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 채집을 Game 씬에서 확인한다: 그날 난 것이 지금 지역의 자리에 그려지고, 동작 버튼으로 줍고 (지나가기만 해서는 줍지 않는다),
    /// 주운 자리는 그날 다시 주워지지 않고, 날이 바뀌면 지우는 것 없이 날짜의 표대로 다시 난다. 주운 것은 수확물과 같은 길로 선물되고 출하된다.
    /// 표시가 없는 테스트는 [정지] 다. 무엇이 나는지는 명세 6.4절의 표를 상수로 적었다 (표가 맞는지는 EditMode 의 WildAssetTests 가 본다).
    /// </summary>
    public sealed class ForageTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const int ToolCount = 1;
        private const int StarterSeedCount = 6;

        // 새 게임의 가방에서 첫 빈 칸 (첫 채집물이 들어오는 칸).
        private const int FirstEmptySlot = 2;

        // 씬의 채집물 그림의 수 (Foraging/Spot0 ~ Spot3) 와 채집 자리의 수 (Village 넷, Farm 넷).
        private const int SpotRendererCount = 4;
        private const int SpotCount = 8;

        // 한 지역의 자리가 그림에 맡겨지는 순서: Village 의 자리 0~3 은 Spot0~3, Farm 의 자리 6 (10, 4) 은 셋째라 Spot2 다.
        private const int FirstSpot = 0;
        private const int SecondSpot = 1;
        private const int ThirdSpot = 2;
        private const int FourthSpot = 3;

        // 줍는 곳에 닿는 거리 (칸, 대각선 포함). PlayerController 의 값과 같다.
        private const int InteractRange = 1;

        // 날짜의 표 (명세 6.4절)에서 쓰는 날.
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int DayAfterThreeAway = 4;
        private const long ThreeDaysAway = 3L * PlayModeTestHelpers.AwayDaySeconds;

        // 14번: 떠나기 전에 잡아 둔 물고기의 수.
        private const string FishingSectionId = "fishing";
        private const int CaughtBefore = 2;

        // 정산 본문의 줄과 라벨.
        private const string ForagedTwoLine = "Foraged: 2";
        private const string CaughtTwoLine = "Fish caught: 2";
        private const string ForagedLabel = "Foraged";
        private const char LineBreak = '\n';

        // Village: 자리 0 과 그 옆, 자리 0 에서 정확히 2칸 떨어진 풀, 자리 1, 자리 2 와 그 위의 길, 자리 3, 스폰 Start.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);
        private readonly Vector2Int _twoFromSpotZero = new Vector2Int(2, 17);
        private readonly Vector2Int _spotOne = new Vector2Int(21, 19);
        private readonly Vector2Int _spotTwo = new Vector2Int(11, 4);
        private readonly Vector2Int _pathAboveSpotTwo = new Vector2Int(11, 5);
        private readonly Vector2Int _spotThree = new Vector2Int(31, 6);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        // Farm: 자리 4 와 그 옆, 자리 6, 물가(풀)와 물의 가장자리.
        private readonly Vector2Int _spotFour = new Vector2Int(2, 12);
        private readonly Vector2Int _besideSpotFour = new Vector2Int(3, 12);
        private readonly Vector2Int _spotSix = new Vector2Int(12, 5);
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

        [UnityTest]
        public IEnumerator Start_DayOneVillage_ShowsFourSeededSpots()
        {
            yield return LoadBesideSpotZero();

            AssertSpotShows(FirstSpot, _spotZero, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(ThirdSpot, _spotTwo, PlayModeTestHelpers.CloverItemId);
            AssertSpotShows(FourthSpot, _spotThree, PlayModeTestHelpers.DandelionItemId);
            Assert.AreEqual(0, Forage.ForagedToday);
        }

        [UnityTest]
        public IEnumerator RegionEntered_Farm_ShowsOnlyFarmSpots()
        {
            yield return LoadBesideSpotZero();

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            // 날 1 의 Farm 에는 자리 6 하나에만 났다. Village 의 그림이 남아 있으면 안 된다.
            Assert.AreEqual(1, CountShownSpots(), "Farm 에서 켜진 채집물의 그림 수");
            AssertSpotShows(ThirdSpot, _spotSix, PlayModeTestHelpers.DandelionItemId);
        }

        [UnityTest]
        public IEnumerator RegionEntered_Home_ShowsNothing()
        {
            yield return LoadBesideSpotZero();
            Assert.AreEqual(SpotRendererCount, CountShownSpots(), "전제: Village 에는 넷이 켜져 있다");

            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId), "Home 으로 옮기지 못했다");

            Assert.AreEqual(0, CountShownSpots(), "실내에 채집물의 그림이 켜져 있다");
        }

        [UnityTest]
        public IEnumerator UseSpot_InReach_PicksIntoBag()
        {
            yield return LoadBesideSpotZero();
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "전제: 자리 0 에 주울 것이 있다");

            Assert.IsTrue(UseCell(_spotZero), "채집 자리의 동작이 받아들여지지 않았다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "주운 것이 가방에 들어오지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.DandelionItemId, Bag.GetItemId(FirstEmptySlot), "첫 빈 칸에 들어와야 한다");
            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "주웠는데 그림이 켜져 있다");
            Assert.AreEqual(1, Forage.ForagedToday);
            Assert.AreEqual(_besideSpotZero, PlayerCell, "닿는 자리는 걷지 않고 그 자리에서 줍는다");
            Assert.IsFalse(Mover.IsMoving, "닿는 자리를 탭했는데 고양이가 걷는다");

            // 나머지 셋은 그대로다.
            Assert.AreEqual(SpotRendererCount - 1, CountShownSpots());
        }

        [UnityTest]
        public IEnumerator UseSpot_AlreadyPicked_HasNothingToDo()
        {
            yield return LoadBesideSpotZero();
            Assert.IsTrue(UseCell(_spotZero));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "전제: 한 번 주웠다");

            Assert.IsFalse(Forage.CanPickAt(_spotZero), "오늘 주운 자리를 다시 주울 수 있다고 답했다");
            Assert.IsNull(Forage.GetItemAt(_spotZero));

            // 주울 것이 없는 칸에는 할 일이 없다.
            Assert.IsFalse(UseCell(_spotZero), "주운 자리에 할 일이 있다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "한 자리에서 하루에 두 번 주웠다");
            Assert.AreEqual(1, Forage.ForagedToday);
        }

        [UnityTest]
        public IEnumerator UseSpot_NothingGrewToday_HasNothingToDo()
        {
            // 날 1 의 Farm 자리 4 에는 아무것도 나지 않았다.
            yield return LoadWild(true, FarmRegionId, _besideSpotFour, SeededDay, SeededMinute, null);
            Assert.AreEqual(_besideSpotFour, PlayerCell, "전제: 고양이가 자리 옆에 있다");

            Assert.IsFalse(Forage.CanPickAt(_spotFour), "아무것도 나지 않은 자리를 주울 수 있다고 답했다");
            Assert.IsNull(Forage.GetItemAt(_spotFour));

            Assert.IsFalse(UseCell(_spotFour), "빈 자리에 할 일이 있다");

            AssertNothingForaged();
        }

        [UnityTest]
        public IEnumerator UseSpot_BagFull_ShowsBagFullAndKeepsSpot()
        {
            // 낚싯대 둘과 씨앗 둘 뒤가 전부 낚싯대라 빈 칸이 없다 (M11 S6: 앞 두 칸은 호미·물뿌리개 대신 낚싯대다).
            string bag = PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount));
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, bag);
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "전제: 가방이 가득 차도 자리의 탭은 채집의 것이다");
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            // 결과와 무관하게 탭은 받아들여진 것이다.
            Assert.IsTrue(UseCell(_spotZero), "가득 찬 가방으로 한 자리의 동작이 받아들여지지 않았다");

            Assert.IsTrue(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "줍지 못했는데 그림이 꺼졌다");
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "줍지 못했는데 자리가 주운 것으로 적혔다");
            Assert.AreEqual(0, Forage.ForagedToday);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.DandelionItemId));
            Assert.IsFalse(Mover.IsMoving);
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator UseSpot_ToolSelected_StillPicks()
        {
            // M11 S6: 호미 대신 낚싯대를 든다. 채집과 무관한 도구를 들었다는 것은 같다.
            yield return LoadBesideSpotZero();
            SelectRod();

            Assert.IsTrue(UseCell(_spotZero), "낚싯대를 든 채 한 자리의 동작이 받아들여지지 않았다");

            // 줍기는 무엇을 들었든 한다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "낚싯대를 들었다고 줍지 않았다");
            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy);
            Assert.AreEqual(_besideSpotZero, PlayerCell);
        }

        // [8배속]
        [UnityTest]
        public IEnumerator WalkAcrossSpot_DoesNotPick()
        {
            yield return LoadWild(false, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_besideSpotZero, PlayerCell, "전제: 고양이가 자리 옆에 있다");

            // 스틱으로 그냥 걷는다 (M10d S4b: 탭 길의 RequestMoveTo 대신). 자리는 걸을 수 있는 풀밭이라 그 칸 위에 선다.
            yield return WalkToCell(_spotZero);
            Assert.AreEqual(_spotZero, PlayerCell, "자리의 칸에 닿지 못했다");

            // 밟고 지나가도 줍지 않는다.
            AssertNothingForaged();
            Assert.IsTrue(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "밟았다고 그림이 꺼졌다");
            Assert.IsTrue(Forage.CanPickAt(_spotZero));
        }

        [UnityTest]
        public IEnumerator Sleep_NextDay_RegrowsBySeedAndForgetsYesterday()
        {
            // 자리 2 는 날 1 에 Clover, 날 2 에 Dandelion 이 난다 (자리 0 은 날 2 에 나지 않아 "한 번 주우면 영영 주운 것"을 가리지 못한다).
            yield return LoadWild(true, VillageRegionId, _pathAboveSpotTwo, SeededDay, SeededMinute, null);
            Assert.IsTrue(UseCell(_spotTwo), "자리 2 의 동작이 받아들여지지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 날 1 의 Clover 를 주웠다");
            Assert.IsFalse(SpotRenderer(ThirdSpot).gameObject.activeInHierarchy, "주웠는데 그림이 켜져 있다");

            yield return SleepToSummary();
            yield return DismissSummary();
            Assert.AreEqual(SecondDay, Cycle.Day, "전제: 다음 날이 됐다");
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");

            // 날 2 의 Village 에는 자리 2 하나에만 났다. 어제 주운 기록은 지우지 않아도 오늘의 것이 아니다.
            Assert.AreEqual(1, CountShownSpots(), "날 2 의 Village 에서 켜진 채집물의 그림 수");
            AssertSpotShows(ThirdSpot, _spotTwo, PlayModeTestHelpers.DandelionItemId);
            Assert.IsTrue(Forage.CanPickAt(_spotTwo), "어제 주운 자리가 오늘도 주운 것으로 남았다");
            Assert.AreEqual(0, Forage.ForagedToday, "새 날인데 어제 주운 수가 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "어제 주운 것이 가방에 그대로 있어야 한다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.DandelionItemId));
        }

        [UnityTest]
        public IEnumerator SetTime_OtherDay_RepaintsWithoutSleeping()
        {
            yield return LoadBesideSpotZero();
            Assert.IsTrue(UseCell(_spotZero));
            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "전제: 날 1 에 자리 0 을 주웠다");

            Cycle.SetTime(ThirdDay, SeededMinute);

            // 날 3 의 표: 자리 0, 1, 2 에 나고 자리 3 에는 나지 않는다. 날 1 에 주운 자리 0 도 다시 나 있다.
            AssertSpotShows(FirstSpot, _spotZero, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(ThirdSpot, _spotTwo, PlayModeTestHelpers.CloverItemId);
            Assert.IsFalse(SpotRenderer(FourthSpot).gameObject.activeInHierarchy, "날 3 에 나지 않는 자리 3 이 켜져 있다");
            Assert.IsTrue(Forage.CanPickAt(_spotZero));

            Cycle.SetTime(SeededDay, SeededMinute);

            // 날짜를 되돌리면 그날 주운 기록이 다시 뜻을 갖는다.
            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "날 1 에 주운 자리 0 이 켜져 있다");
            Assert.IsFalse(Forage.CanPickAt(_spotZero));
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(ThirdSpot, _spotTwo, PlayModeTestHelpers.CloverItemId);
            AssertSpotShows(FourthSpot, _spotThree, PlayModeTestHelpers.DandelionItemId);
        }

        [UnityTest]
        public IEnumerator Away_ThreeDays_ShowsOnlyTheDayOfReturn()
        {
            yield return LoadBesideSpotZero();

            // 지금의 실제 시각을 한 번 보게 한 뒤에 줍는다.
            Cycle.Advance(0f);

            // 자리 1 은 날 1 에 Dandelion, 날 4 에 Clover 가 난다 (자리 0 은 날 4 에 나지 않는다). 주인은 거리를 보지 않는다.
            Assert.IsTrue(Forage.PickAt(_spotOne), "자리 1 을 줍지 못했다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "전제: 떠나기 전에 하나 주웠다");

            Now += ThreeDaysAway;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();

            // 그동안 정산에는 주운 수를 넣지 않는다.
            StringAssert.DoesNotContain(ForagedLabel, SummaryPanel.BodyText);

            yield return DismissSummary();
            Assert.AreEqual(DayAfterThreeAway, Cycle.Day, "전제: 사흘 뒤의 날로 돌아왔다");
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");

            // 돌아온 날(날 4)의 표만 있다: 자리 1 과 자리 3 에 Clover. 사이의 날의 것은 쌓이지 않는다.
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.CloverItemId);
            AssertSpotShows(FourthSpot, _spotThree, PlayModeTestHelpers.CloverItemId);
            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "날 4 에 나지 않는 자리 0 이 켜져 있다");
            Assert.IsFalse(SpotRenderer(ThirdSpot).gameObject.activeInHierarchy, "날 4 에 나지 않는 자리 2 가 켜져 있다");
            Assert.IsTrue(Forage.CanPickAt(_spotOne), "떠나기 전에 주운 자리가 돌아온 날에도 주운 것으로 남았다");
            Assert.AreEqual(0, Forage.ForagedToday);

            // 가방의 채집물은 떠나기 전의 하나뿐이다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "자리를 비운 동안의 채집물이 들어왔다");
        }

        [UnityTest]
        public IEnumerator Sleep_AfterForagingAndFishing_OrdersSummaryLines()
        {
            yield return LoadWild(
                true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null,
                FishingSectionId, PlayModeTestHelpers.FishingJson(SeededDay, CaughtBefore));
            Assert.AreEqual(CaughtBefore, Fishing.CaughtToday, "전제: 오늘 잡은 수가 심겼다");
            Assert.IsTrue(UseCell(_spotZero));
            Assert.IsTrue(Forage.PickAt(_spotOne), "자리 1 을 줍지 못했다");
            Assert.AreEqual(2, Forage.ForagedToday, "전제: 두 자리를 주웠다");

            yield return SleepToSummary();

            string[] lines = SummaryPanel.BodyText.Split(LineBreak);
            int foragedAt = Array.IndexOf(lines, ForagedTwoLine);
            Assert.Greater(foragedAt, 0, "Foraged 줄은 첫 줄 아래에 있어야 한다: " + SummaryPanel.BodyText);
            Assert.Less(foragedAt + 1, lines.Length, "Foraged 줄 아래에 줄이 없다: " + SummaryPanel.BodyText);
            Assert.AreEqual(CaughtTwoLine, lines[foragedAt + 1], "Foraged 줄의 바로 다음이 Fish caught 줄이다: " + SummaryPanel.BodyText);

            yield return DismissSummary();
            Assert.AreEqual(0, Forage.ForagedToday, "새 날인데 어제 주운 수가 남았다");
        }

        [UnityTest]
        public IEnumerator Summer_DayTwentyNine_ShowsSummerItems()
        {
            yield return LoadWild(
                true, VillageRegionId, _besideSpotZero, PlayModeTestHelpers.FirstSummerDay, SeededMinute, null);

            AssertSpotShows(FirstSpot, _spotZero, PlayModeTestHelpers.BerryItemId);
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.CloverItemId);
            Assert.IsFalse(SpotRenderer(ThirdSpot).gameObject.activeInHierarchy, "날 29 에 나지 않는 자리 2 가 켜져 있다");
            AssertSpotShows(FourthSpot, _spotThree, PlayModeTestHelpers.BerryItemId);
        }

        [UnityTest]
        public IEnumerator RainyDay_VillageSpots_StillGrow()
        {
            yield return LoadWild(
                true, VillageRegionId, _besideSpotZero, PlayModeTestHelpers.FirstRainyDay, SeededMinute, null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            // 채집은 날씨를 보지 않는다.
            AssertSpotShows(FirstSpot, _spotZero, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(SecondSpot, _spotOne, PlayModeTestHelpers.DandelionItemId);
            AssertSpotShows(ThirdSpot, _spotTwo, PlayModeTestHelpers.DandelionItemId);
        }

        [UnityTest]
        public IEnumerator ShipAndGift_ForagedItem_GoThroughProducePath()
        {
            yield return LoadBesideSpotZero();
            Assert.IsTrue(IsResidentVisible(NabiId), "전제: Nabi 가 Village 에 나와 있다");
            Assert.IsTrue(UseCell(_spotZero));
            Assert.IsTrue(Forage.PickAt(_spotOne), "자리 1 을 줍지 못했다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "전제: Dandelion 을 둘 주웠다");

            // 채집물은 수확물과 같은 길로 선물된다. Nabi 가 좋아하는 것이다.
            SelectItem(PlayModeTestHelpers.DandelionItemId);
            RequestTalk(NabiId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "채집물을 들고 말을 걸어 대사 창이 뜸");
            yield return GiveInDialogue();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "선물한 것이 하나 줄지 않았다");
            Assert.AreEqual(
                PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LikedGiftPoints, Residents.GetPoints(NabiId), "대화와 좋아하는 선물의 점수");
            yield return CloseDialogue();

            // 남은 하나는 수확물과 같은 길로 출하된다.
            RequestShip();

            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.DandelionItemId), "남은 하나가 상자에 들지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "출하한 채집물이 가방에 남았다");
        }

        [UnityTest]
        public IEnumerator UseSpot_WhileFishing_ReelsInInsteadOfPicking()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Assert.IsTrue(Forage.CanPickAt(_spotSix), "전제: 자리 6 에 주울 것이 있다");
            Assert.IsTrue(UseCell(_waterEdge), "전제: 드리웠다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            // 낚시 중의 탭은 어디를 누르든 당기기다.
            Assert.IsTrue(UseCell(_spotSix), "낚시 중의 동작이 받아들여지지 않았다");

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "낚시 중에 자리를 탭했는데 줄이 그대로다");
            AssertNothingForaged();
            Assert.IsTrue(SpotRenderer(ThirdSpot).gameObject.activeInHierarchy, "줍지 않았는데 그림이 꺼졌다");
            Assert.IsFalse(Mover.IsMoving, "낚시 중의 탭으로 고양이가 걷는다");
            Assert.AreEqual(_shore, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Spots_InBothRegions_DoNotChangeWalkGrid()
        {
            yield return LoadBesideSpotZero();
            Assert.AreEqual(SpotCount, Wilds.ForageSpotCount, "전제: 채집 자리의 수");

            int walkable = CountWalkableSpotsHere();
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            walkable += CountWalkableSpotsHere();

            Assert.AreEqual(SpotCount, walkable, "두 지역에서 걸을 수 있는 채집 자리의 수");
        }

        [UnityTest]
        public IEnumerator CanPickAt_AnyCell_DoesNotAllocate()
        {
            yield return LoadBesideSpotZero();

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate measured = AskSpotAndPlainCell;
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 두 갈래(자리인 칸, 아닌 칸)를 탔다.
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "자리인 칸");
            Assert.IsFalse(Forage.CanPickAt(_besideSpotZero), "자리가 아닌 칸");
        }

        // ---- M10e S3: 채집의 사건 ----

        [UnityTest]
        public IEnumerator UseSpot_Picked_PublishesForagePickedOnce()
        {
            yield return LoadBesideSpotZero();
            using (var picked = new EventLog<ForagePicked>())
            using (var bagFull = new EventLog<InventoryFull>())
            {
                Assert.IsTrue(UseCell(_spotZero), "채집 자리의 동작이 받아들여지지 않았다");

                Assert.AreEqual(1, picked.Count, "주운 수");
                Assert.AreEqual(PlayModeTestHelpers.DandelionItemId, picked.Last.ItemId);
                Assert.AreEqual(World.CurrentRegion.CellToWorld(_spotZero), picked.Last.Position, "주운 자리");

                // 주운 자리는 더 할 일이 없다. 다시 눌러도 나지 않는다.
                UseCell(_spotZero);
                Assert.AreEqual(1, picked.Count, "주운 자리를 다시 눌렀는데 또 났다");
                Assert.AreEqual(0, bagFull.Count);
            }
        }

        [UnityTest]
        public IEnumerator UseSpot_BagFull_PublishesNoForagePicked()
        {
            string bag = PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount));
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, bag);
            using (var picked = new EventLog<ForagePicked>())
            {
                Assert.IsTrue(UseCell(_spotZero), "전제: 자리의 동작은 받아들여진다");

                Assert.AreEqual(0, picked.Count, "가방이 가득 차 줍지 못했는데 주운 사건이 났다");
            }
        }

        // [정지] Village 의 자리 0 옆에 섰다 (날 1, 분 600, 진짜 시작 가방).
        private IEnumerator LoadBesideSpotZero()
        {
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null);
            Assert.AreEqual(_besideSpotZero, PlayerCell, "전제: 고양이가 자리 0 옆에 있다");
        }

        // 그 그림이 켜져 있고, 그 칸의 중심에 있고, 그 칸에 오늘 난 것이 기대한 아이템이고, 그림이 그 아이템의 것이다.
        private void AssertSpotShows(int spotIndex, Vector2Int cell, string itemId)
        {
            SpriteRenderer spot = SpotRenderer(spotIndex);
            Assert.IsTrue(spot.gameObject.activeInHierarchy, "채집물의 그림이 꺼져 있다: " + cell);

            ItemDefinition item = Forage.GetItemAt(cell);
            Assert.IsNotNull(item, "그 칸에 오늘 난 것이 없다: " + cell);
            Assert.AreEqual(itemId, item.Id, "그 칸에 오늘 난 것: " + cell);
            Assert.IsNotNull(item.Icon, "아이템에 아이콘이 없다: " + itemId);

            // 채집물은 모두 땅에 난 모습을 따로 그렸다 (M11c 병합 뒤): 그 그림을 줄이지 않고 놓는다 (발이 피벗이라 보이는 가운데로 잰다).
            Vector3 middle = spot.bounds.center;
            Assert.Less((World.CurrentRegion.CellToWorld(cell) - middle).magnitude, 0.0001f, "채집물의 그림이 칸의 중심에 있지 않다: " + cell);
            Assert.AreEqual("SPR_Produce_" + itemId, spot.sprite.name, "그림이 그 아이템의 것이 아니다: " + cell);
            Assert.AreEqual(Vector3.one, spot.transform.localScale, "땅의 그림을 줄였다: " + cell);
        }

        private int CountShownSpots()
        {
            int shown = 0;
            for (int i = 0; i < SpotRendererCount; i++)
            {
                if (SpotRenderer(i).gameObject.activeInHierarchy)
                {
                    shown++;
                }
            }

            return shown;
        }

        // 지금 지역의 채집 자리 가운데 걸을 수 있는 칸의 수. 걸을 수 없는 자리가 있으면 실패한다.
        private int CountWalkableSpotsHere()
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
                Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "채집 자리가 걸을 수 없는 칸이다: " + region.Id + " " + cell);
                count++;
            }

            return count;
        }

        // 가방에 채집물이 없고 오늘 주운 수가 0 이다.
        private void AssertNothingForaged()
        {
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "가방에 Dandelion 이 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "가방에 Clover 가 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.BerryItemId), "가방에 Berry 가 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.AcornItemId), "가방에 Acorn 이 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MushroomItemId), "가방에 Mushroom 이 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PineconeItemId), "가방에 Pinecone 이 있다");
            Assert.AreEqual(0, Forage.ForagedToday);
        }

        // 탭이 묻는 판정을 자리인 칸과 아닌 칸에 한 번씩 한다.
        private void AskSpotAndPlainCell()
        {
            Forage.CanPickAt(_spotZero);
            Forage.CanPickAt(_besideSpotZero);
        }

        private static int Distance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y));
        }
    }
}
