using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 부스의 흐름을 Game 씬에서 확인한다: 부스를 탭하면 앞 칸 (19, 9) 으로 걸어가고, 축제가 열려 있으면 창이 뜨고 시계와 입력이 잠기며,
    /// 아니면 창 없이 안내 하나("Next fair: …", "Opens at 10:00", "Fair is over")만 뜨고 잠금이 그 호출 안에서 풀린다.
    /// 걷는 테스트는 시간을 흘리고 결과(안내나 창)로 기다린다. 그 밖은 [정지] 이고 요청을 버스로 낸다.
    /// 같은 글자의 안내를 다시 기대할 때는 그 사이에 판을 비운다 (판은 글자를 덮어쓸 뿐이다).
    /// </summary>
    public sealed class FestivalBoothTests : SceneTestBase
    {
        private const string HoeItemId = "Hoe";
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const int NoSelectedIndex = -1;

        private const string NextSpringText = "Next fair: Spring 20";
        private const string NextSummerText = "Next fair: Summer 20";
        private const string NextAutumnText = "Next fair: Autumn 20";
        private const string NextWinterText = "Next fair: Winter 20";
        private const string SpringTitle = "Sprout Fair";
        private const string SummerTitle = "Fish Fair";
        private const string WinterTitle = "Snow Feast";
        private const string OpenTileName = "TILE_FestivalBoothOpen";
        private const string PickHint = "Pick an entry";

        // 판을 비우는 긴 걸음과, 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float ClearSeconds = 60f;
        private const float LongAdvanceSeconds = 60f;

        private const int FirstDay = 1;
        private const int DayAfterSpringFair = 21;
        private const int DayAfterSummerFair = 49;
        private const int DayAfterAutumnFair = 77;
        private const int DayAfterWinterFair = 105;
        private const int LastDayOfYear = 112;
        private const int NineOClock = 540;
        private const int LastMinuteBeforeOpen = 599;
        private const int LastOpenMinute = 1199;
        private const int LateEvening = 1430;
        private const int RadishEntry = 2;
        private const int ExpectedNoticeCount = 2;

        // 부스에서 떨어진 길 위의 칸, 부스의 대각 칸 (닿는 거리지만 앞 칸은 아니다).
        private readonly Vector2Int _roadCell = new Vector2Int(29, 16);
        private readonly Vector2Int _diagonalCell = new Vector2Int(32, 16);

        // 버스에서 받은 축제의 안내.
        private readonly List<FestivalNotice> _notices = new List<FestivalNotice>();

        // [흐름]
        [UnityTest]
        public IEnumerator Tap_OnOrdinaryDay_WalksToFrontAndShowsNextFair()
        {
            yield return LoadFestival(
                false, FirstDay, PlayModeTestHelpers.FairOpenMinute, PlayModeTestHelpers.VillageRegionId, _roadCell, ToolBag(), null);
            Time.timeScale = FastTimeScale;
            ClearNotice();

            Assert.IsTrue(UseCell(BoothCell), "부스 옆까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => Notice.IsVisible && Notice.Text == NextSpringText, "부스를 탭해 다음 축제의 안내가 뜸");

            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "부스 바로 아래의 칸에 서야 한다");
            Assert.IsFalse(FestivalWindow.IsOpen, "축제 날이 아닌데 창이 떴다");
            Assert.IsTrue(Player.enabled, "안내만 냈는데 입력이 잠겨 있다");
            Assert.IsFalse(Cycle.IsBusy, "안내만 냈는데 흐름이 잠겨 있다");
        }

        [UnityTest]
        public IEnumerator Tap_AfterSpringFair_NamesSummerFair()
        {
            yield return LoadFestivalAtBooth(true, DayAfterSpringFair, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            ClearNotice();

            RequestBooth();
            AssertClosedNotice(NextSummerText, "봄 축제 다음 날");

            ClearNotice();
            Cycle.SetTime(DayAfterSummerFair, PlayModeTestHelpers.FairOpenMinute);
            RequestBooth();
            AssertClosedNotice(NextAutumnText, "여름 축제 다음 날");

            ClearNotice();
            Cycle.SetTime(DayAfterAutumnFair, PlayModeTestHelpers.FairOpenMinute);
            RequestBooth();
            AssertClosedNotice(NextWinterText, "가을 축제 다음 날");
        }

        [UnityTest]
        public IEnumerator Tap_AfterWinterFair_NamesNextSpring()
        {
            yield return LoadFestivalAtBooth(true, DayAfterWinterFair, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            ClearNotice();

            RequestBooth();
            AssertClosedNotice(NextSpringText, "겨울 축제 다음 날");

            // 같은 글자를 다시 기대한다. 비우지 않으면 둘째 요청이 아무것도 내지 않아도 통과한다.
            ClearNotice();
            Cycle.SetTime(LastDayOfYear, PlayModeTestHelpers.FairOpenMinute);
            RequestBooth();
            AssertClosedNotice(NextSpringText, "해의 마지막 날");
        }

        [UnityTest]
        public IEnumerator Tap_BeforeOpen_ShowsOpensAt()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, NineOClock, ToolBag(), null);
            ClearNotice();

            RequestBooth();
            AssertClosedNotice(FairOpensText, "축제 날 09:00");

            // 열기 바로 전의 분. 이 분을 열린 것으로 잘못 보면 안내 없이 창이 뜬다.
            ClearNotice();
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, LastMinuteBeforeOpen);
            RequestBooth();
            AssertClosedNotice(FairOpensText, "축제 날 09:59");
        }

        [UnityTest]
        public IEnumerator Tap_AfterClose_ShowsFairIsOver()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute, ToolBag(), null);
            ClearNotice();

            RequestBooth();
            AssertClosedNotice(FairOverText, "축제 날 20:00");

            ClearNotice();
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, LateEvening);
            RequestBooth();
            AssertClosedNotice(FairOverText, "축제 날 23:50");
        }

        // [흐름]
        [UnityTest]
        public IEnumerator Tap_WhileOpen_OpensWindow()
        {
            yield return LoadFestivalAtBooth(
                false, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            Time.timeScale = FastTimeScale;
            ClearNotice();

            Assert.IsTrue(UseCell(BoothCell), "부스의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => FestivalWindow.IsOpen, "열린 축제의 부스를 탭해 창이 뜸");

            Assert.IsFalse(Player.enabled, "축제 창이 떴는데 입력이 잠기지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "축제 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Notice.IsVisible, "창이 뜨는데 안내가 같이 떴다: " + Notice.Text);
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "부스 바로 아래의 칸에 서야 한다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Request_AtLastOpenMinute_OpensWindow()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, LastOpenMinute, ToolBag(), null);

            RequestBooth();

            // 그 호출 안에서 창이 뜬다.
            Assert.IsTrue(FestivalWindow.IsOpen, "닫기 바로 전의 분에 창이 뜨지 않았다");
            Assert.AreEqual(SpringTitle, FestivalWindow.TitleText, "봄 축제의 제목");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Request_OnRainyFairDay_OpensWindow()
        {
            // 축제는 날씨와 무관하다. 비가 와도 연다.
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.RainyFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            AssertWeather(PlayModeTestHelpers.RainyFairDay, Weather.Rain);
            Assert.AreEqual(Season.Summer, Seasons.GetSeason(PlayModeTestHelpers.RainyFairDay), "전제: 여름의 축제 날이다");

            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "비 오는 축제 날 10:00 의 단계");
            Assert.AreEqual(OpenTileName, BoothTileName(), "비 오는 축제 날의 부스의 타일");

            RequestBooth();

            // 그 호출 안에서 창이 뜬다.
            Assert.IsTrue(FestivalWindow.IsOpen, "비 오는 축제 날에 창이 뜨지 않았다");
            Assert.AreEqual(SummerTitle, FestivalWindow.TitleText, "여름 축제의 제목");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Request_OnSnowyFairDay_OpensWindow()
        {
            // 눈이 와도 연다.
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SnowyFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            AssertWeather(PlayModeTestHelpers.SnowyFairDay, Weather.Snow);
            Assert.AreEqual(Season.Winter, Seasons.GetSeason(PlayModeTestHelpers.SnowyFairDay), "전제: 겨울의 축제 날이다");

            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "눈 오는 축제 날 10:00 의 단계");
            Assert.AreEqual(OpenTileName, BoothTileName(), "눈 오는 축제 날의 부스의 타일");

            RequestBooth();

            // 그 호출 안에서 창이 뜬다.
            Assert.IsTrue(FestivalWindow.IsOpen, "눈 오는 축제 날에 창이 뜨지 않았다");
            Assert.AreEqual(WinterTitle, FestivalWindow.TitleText, "겨울 축제의 제목");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Request_WhenClosed_LeavesInputUnlockedSameFrame()
        {
            yield return LoadFestivalAtBooth(true, FirstDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);

            RequestBooth();

            // 프레임을 넘기지 않는다. 첫 await 없이 끝난 흐름은 요청한 그 호출 안에서 잠금을 푼다.
            Assert.IsTrue(Player.enabled, "안내만 낸 흐름 뒤에 입력이 잠겨 있다");
            Assert.IsFalse(Cycle.IsBusy, "안내만 낸 흐름 뒤에 흐름이 잠겨 있다");
            Assert.IsFalse(FestivalWindow.IsOpen, "축제 날이 아닌데 창이 떴다");

            // M10d S4b (L): 잠금이 풀렸으면 스틱으로 걷는다 ([정지] 를 풀고 실제로 걷는다).
            Time.timeScale = 1f;
            yield return WalkToCell(_diagonalCell);
            Assert.AreEqual(_diagonalCell, PlayerCell, "잠금이 풀렸는데 스틱으로 걷지 못했다");
        }

        [UnityTest]
        public IEnumerator Request_WhenClosedTwiceInOneFrame_PublishesTwoNoticesAndStaysUnlocked()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, NineOClock, ToolBag(), null);
            ClearNotice();
            EventBus bus = Services.Get<EventBus>();
            _notices.Clear();
            bus.Subscribe<FestivalNotice>(OnFestivalNoticeRecorded);
            try
            {
                RequestBooth();
                RequestBooth();

                // 첫 흐름이 그 호출 안에서 풀려 둘째 요청도 통과한다.
                Assert.AreEqual(ExpectedNoticeCount, _notices.Count, "같은 프레임의 닫힌 날 요청 둘이 낸 안내의 수");
                for (int i = 0; i < _notices.Count; i++)
                {
                    Assert.AreEqual(FestivalNoticeKind.OpensAt, _notices[i].Kind, "안내의 종류: " + i);
                    Assert.AreEqual(PlayModeTestHelpers.FairOpenMinute, _notices[i].Value, "안내에 실린 여는 분: " + i);
                }
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<FestivalNotice>(OnFestivalNoticeRecorded);
            }

            AssertClosedNotice(FairOpensText, "요청 둘 뒤");
            Assert.IsTrue(Player.enabled, "안내만 낸 흐름 뒤에 입력이 잠겨 있다");
            Assert.IsFalse(Cycle.IsBusy, "안내만 낸 흐름 뒤에 흐름이 잠겨 있다");

            // 흐름이 막혀 있지 않다: 다른 창이 열리고 닫힌다.
            yield return OpenShop();
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Request_WhileOpen_StopsClockUntilClose()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);

            RequestBooth();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(FestivalWindow.IsOpen, "요청했는데 축제 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "축제 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "축제 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute);
            Assert.IsFalse(UseCell(_diagonalCell), "입력이 잠겨 있는데 탭이 받아들여졌다");

            yield return CloseFestival();

            // 닫힌 뒤에는 같은 걸음이 시계를 민다. 위의 단언이 "원래 흐르지 않아서"가 아님을 본다.
            Cycle.Advance(LongAdvanceSeconds);
            Assert.Greater(Cycle.MinuteOfDay, PlayModeTestHelpers.FairOpenMinute, "창이 닫혔는데 시계가 흐르지 않는다");
        }

        [UnityTest]
        public IEnumerator Request_WhileWindowOpen_IsIgnored()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            yield return OpenFestival();

            Assert.DoesNotThrow(RequestBooth, "창이 뜬 채 온 부스 요청이 던졌다");
            yield return null;

            Assert.IsTrue(FestivalWindow.IsOpen, "창이 뜬 채 온 부스 요청에 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "창이 뜬 채 온 부스 요청에 흐름이 풀렸다");

            // 흐름은 하나뿐이다. Close 한 번에 닫히고 입력이 풀린다.
            yield return CloseFestival();
            Assert.IsTrue(Player.enabled, "창을 닫았는데 입력이 풀리지 않았다");
        }

        [UnityTest]
        public IEnumerator Request_WhileShopOpen_IsIgnored()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            yield return OpenShop();
            ClearNotice();

            RequestBooth();

            Assert.IsFalse(FestivalWindow.IsOpen, "가게 창이 뜬 채 축제 창이 떴다");
            Assert.IsFalse(Notice.IsVisible, "가게 창이 뜬 채 온 부스 요청에 안내가 떴다: " + Notice.Text);
            Assert.IsTrue(Shop.IsOpen, "부스 요청에 가게 창이 닫혔다");

            yield return CloseShop();
            yield return OpenFestival();
            yield return CloseFestival();
        }

        // S5 에서 지움: 대각선에서도 바로 열린다. 대신하는 시험: ActionOfferTests 이웃 물러서기 (M10d 분류표 B).
        // [흐름]
        [UnityTest]
        public IEnumerator Tap_StandingDiagonal_StepsToFrontAndOpensWindow()
        {
            yield return LoadFestival(
                false,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                PlayModeTestHelpers.VillageRegionId,
                _diagonalCell,
                ToolBag(),
                null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_diagonalCell, PlayerCell, "전제: 부스의 대각 칸에 서 있다");

            Assert.IsTrue(TapCell(BoothCell), "부스의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => FestivalWindow.IsOpen, "대각 칸에서 부스를 탭해 창이 뜸");

            // 닿는 대각 칸에 서 있어도 앞 칸으로 한 칸 걸어와 연다.
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(BoothFrontCell, PlayerCell, "부스 바로 아래의 칸으로 걸어와야 한다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Close_ThenTapAgain_ReopensWithFreshPick()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, SpringBag(), null);
            yield return OpenFestival();
            ClickEntry(RadishEntry);
            Assert.AreEqual(RadishEntry, FestivalWindow.SelectedEntry, "전제: 칸을 골랐다");

            yield return CloseFestival();
            yield return OpenFestival();

            // 고른 칸을 기억하지 않는다.
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "다시 연 창에 고른 칸이 남아 있다");
            Assert.AreEqual(PickHint, FestivalWindow.HintText, "다시 연 창의 힌트");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "다시 연 창의 Enter 가 켜져 있다");
            yield return CloseFestival();
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(HoeItemId, 1));
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, Hoe 1. 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, 3),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 2),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(HoeItemId, 1));
        }

        // 판을 비우고 비었는지 본다.
        private void ClearNotice()
        {
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
        }

        // 그 글자의 안내가 떠 있고 창은 닫혀 있다.
        private void AssertClosedNotice(string expected, string when)
        {
            Assert.IsTrue(Notice.IsVisible, when + ": 부스를 탭했는데 안내가 뜨지 않았다");
            Assert.AreEqual(expected, Notice.Text, when + ": 안내의 글자");
            Assert.IsFalse(FestivalWindow.IsOpen, when + ": 축제가 열려 있지 않은데 창이 떴다");
        }

        private void OnFestivalNoticeRecorded(FestivalNotice message)
        {
            _notices.Add(message);
        }
    }
}
