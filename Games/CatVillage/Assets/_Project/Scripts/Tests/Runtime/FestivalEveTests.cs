using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 전날의 안내를 Game 씬에서 확인한다: 계절의 19일에 시계가 그날 안에서 처음 움직일 때 한 번 "… tomorrow" 가 뜬다.
    /// 켠 직후의 발행과 날이 넘어온 발행에는 나지 않고, 떠 있는 안내를 덮지 않고 기다렸다 뜨며, 저장하지 않아 켤 때마다 한 번이다.
    /// 모든 테스트가 씬을 띄우기 전에 버스의 FestivalNotice 를 듣는다. 띄운 뒤에 들으면 켜는 동안의 발행을 놓쳐
    /// "켠 직후에는 나지 않는다"가 늘 참이 된다. 따로 적지 않으면 [정지] 이고 부스 앞, 도구뿐인 가방이다.
    /// 민다 = Cycle.Advance(NudgeSeconds) (게임 2분), 띄운다 = Notice.Advance(Tick).
    /// </summary>
    public sealed class FestivalEveTests : SceneTestBase
    {
        private const string HoeItemId = "Hoe";
        private const int NoSelectedIndex = -1;

        private const string SpringEveText = "Sprout Fair tomorrow";
        private const string SummerEveText = "Fish Fair tomorrow";
        private const string AutumnEveText = "Acorn Fair tomorrow";
        private const string WinterEveText = "Snow Feast tomorrow";
        private const string FirstFestivalGolden = "{\"_tickets\":0,\"_entryDay\":0,\"_entryScore\":0}";

        // 시계를 한 번 미는 걸음 (게임 2분), 기다리는 안내를 띄우는 걸음, 판을 비우는 긴 걸음 (초).
        private const float NudgeSeconds = 1f;
        private const float Tick = 0.01f;
        private const float ClearSeconds = 60f;

        private const int FirstDay = 1;
        private const int SixteenthDay = 16;
        private const int SeventeenthDay = 17;
        private const int EighteenthDay = 18;
        private const int DayAfterSpringFair = 21;
        private const int LastDayOfSpring = 28;
        private const int DayBeforeSummerEve = 46;
        private const int FairDayOfSeason = 20;
        private const int SixOClock = 360;
        private const int NudgedSixOClock = 362;
        private const int TenOClock = 600;
        private const int OnePastTen = 601;
        private const int TwoOClock = 840;
        private const int ThreeOClock = 900;
        private const int LateEvening = 1430;
        private const int ExtraNudgeCount = 5;
        private const int SkippedOntoEve = 3;
        private const int SkippedPastEve = 3;
        private const int SkippedOntoFair = 2;
        private const int SkippedOverEveNight = 1;
        private const int OutOfRangeSeason = 99;
        private const float SoonAlpha = 0.5f;
        private const float AlphaTolerance = 0.001f;

        // 버스에서 받은 전날 안내의 계절과 값. 수는 이 목록의 길이다.
        private readonly List<Season> _eveSeasons = new List<Season>();
        private readonly List<int> _eveValues = new List<int>();

        private EventBus _bus;

        [UnityTest]
        public IEnumerator Clock_FirstMoveOnEveOfEachFair_ShowsFairTomorrow()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);

                // 켠 직후의 발행에는 나지 않는다.
                Assert.AreEqual(0, _eveSeasons.Count, "켜는 동안 전날 안내가 나갔다");
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "켠 직후에 안내가 떴다: " + Notice.Text);

                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "전제: 민 뒤에도 같은 날이다");
                Assert.AreEqual(NudgedSixOClock, Cycle.MinuteOfDay, "전제: 한 번 밀면 게임 2분이 흐른다");
                Assert.AreEqual(1, _eveSeasons.Count, "전날에 시계가 처음 움직였는데 안내가 나가지 않았다");
                Assert.AreEqual(Season.Spring, _eveSeasons[0], "안내에 실린 계절");
                Assert.AreEqual(FairDayOfSeason, _eveValues[0], "안내에 실린 축제의 날");
                Notice.Advance(Tick);
                AssertShown(SpringEveText);

                ClearNotice();
                NudgeOn(PlayModeTestHelpers.SummerFairEveDay);
                AssertShown(SummerEveText);

                ClearNotice();
                NudgeOn(PlayModeTestHelpers.AutumnFairEveDay);
                AssertShown(AutumnEveText);

                ClearNotice();
                NudgeOn(PlayModeTestHelpers.WinterFairEveDay);
                AssertShown(WinterEveText);

                Assert.AreEqual(4, _eveSeasons.Count, "네 축제의 전날에 나간 안내의 수");
                Assert.AreEqual(Season.Spring, _eveSeasons[0], "첫 안내의 계절");
                Assert.AreEqual(Season.Summer, _eveSeasons[1], "둘째 안내의 계절");
                Assert.AreEqual(Season.Autumn, _eveSeasons[2], "셋째 안내의 계절");
                Assert.AreEqual(Season.Winter, _eveSeasons[3], "넷째 안내의 계절");

                // 글자가 설정의 축제 이름에서 나온 것과도 같다.
                Assert.AreEqual(SpringEveText, FairTomorrowText(Season.Spring), "설정의 봄 축제의 이름");
                Assert.AreEqual(SummerEveText, FairTomorrowText(Season.Summer), "설정의 여름 축제의 이름");
                Assert.AreEqual(AutumnEveText, FairTomorrowText(Season.Autumn), "설정의 가을 축제의 이름");
                Assert.AreEqual(WinterEveText, FairTomorrowText(Season.Winter), "설정의 겨울 축제의 이름");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Clock_MoveOnOtherDays_ShowsNothing()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, EighteenthDay, SixOClock, ToolBag(), null);
                Notice.Advance(Tick);

                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertNoEve("18일");

                NudgeOn(PlayModeTestHelpers.SpringFairDay);
                AssertNoEve("20일");

                // 축제의 날에는 깃발만 뜬다.
                Assert.IsTrue(FestivalFlag.IsShown, "축제의 날에 깃발이 보이지 않는다");

                NudgeOn(DayAfterSpringFair);
                AssertNoEve("21일");
                NudgeOn(FirstDay);
                AssertNoEve("1일");
                NudgeOn(LastDayOfSpring);
                AssertNoEve("28일");
                NudgeOn(DayBeforeSummerEve);
                AssertNoEve("여름 18일");
                NudgeOn(PlayModeTestHelpers.SummerFairDay);
                AssertNoEve("여름 20일");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Clock_MoveOnSecondYearEve_ShowsAgain()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);

                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
                ClearNotice();

                NudgeOn(PlayModeTestHelpers.SecondSpringFairEveDay);
                AssertShown(SpringEveText);
                Assert.AreEqual(2, _eveSeasons.Count, "이듬해의 전날에 나간 안내까지의 수");

                // 낸 날을 하나만 기억한다. 디버그로 돌아온 같은 날에는 다시 낸다.
                Cycle.SetTime(PlayModeTestHelpers.SpringFairEveDay, SixOClock);
                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(3, _eveSeasons.Count, "돌아온 전날에 나간 안내까지의 수");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Clock_MovingOnThroughEve_PublishesOnce()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);

                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(1, _eveSeasons.Count, "전제: 전날의 첫 움직임에 안내가 나갔다");
                ClearNotice();

                for (int i = 0; i < ExtraNudgeCount; i++)
                {
                    Cycle.Advance(NudgeSeconds);
                }

                Cycle.SetTime(PlayModeTestHelpers.SpringFairEveDay, ThreeOClock);
                Cycle.SetTime(PlayModeTestHelpers.SpringFairEveDay, LateEvening);
                Cycle.Advance(NudgeSeconds);

                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "전제: 아직 같은 날이다");
                Assert.AreEqual(1, _eveSeasons.Count, "같은 날에 전날 안내가 또 나갔다");
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "같은 날에 전날 안내가 또 떴다: " + Notice.Text);
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator SetTime_JumpingOntoEve_WaitsForClockToMove()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, FirstDay, SixOClock, ToolBag(), null);

                // 날이 넘어온 발행에는 나지 않는다.
                Cycle.SetTime(PlayModeTestHelpers.SpringFairEveDay, TenOClock);
                Notice.Advance(Tick);
                Assert.AreEqual(0, _eveSeasons.Count, "날이 넘어온 발행에 전날 안내가 나갔다");
                Assert.IsFalse(Notice.IsVisible, "날이 넘어온 발행에 안내가 떴다: " + Notice.Text);

                // 같은 날의 다음 발행.
                Cycle.SetTime(PlayModeTestHelpers.SpringFairEveDay, OnePastTen);
                Assert.AreEqual(1, _eveSeasons.Count, "전날 안에서 시계가 움직였는데 안내가 나가지 않았다");
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Load_OnEveAfternoon_ShowsOnceEveryLaunchAndSavesNothing()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, TwoOClock, ToolBag(), null);

                Notice.Advance(Tick);
                Assert.AreEqual(0, _eveSeasons.Count, "켜는 동안 전날 안내가 나갔다");
                Assert.IsFalse(Notice.IsVisible, "켠 직후에 안내가 떴다: " + Notice.Text);

                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
                Assert.AreEqual(1, _eveSeasons.Count, "전날 오후에 시계가 움직인 뒤의 안내의 수");

                // 안내한 날은 저장에 없다.
                Saver.SaveNow();
                Assert.AreEqual(
                    FirstFestivalGolden,
                    PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.FestivalSectionId),
                    "전날 안내를 낸 뒤의 축제 섹션");

                yield return Relaunch(SceneNames.Game);

                // 듣기는 띄우기 전부터다. 다시 켜는 동안의 발행에도 나지 않는다.
                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "다시 켠 뒤의 날");
                Assert.AreEqual(1, _eveSeasons.Count, "다시 켜는 동안 전날 안내가 나갔다");
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "다시 켠 직후에 안내가 떴다: " + Notice.Text);

                // 켤 때마다 한 번.
                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
                Assert.AreEqual(2, _eveSeasons.Count, "다시 켠 뒤 시계가 움직인 뒤의 안내의 수");
            }
            finally
            {
                StopListening();
            }
        }

        // [흐름]
        [UnityTest]
        public IEnumerator Sleep_FromEighteenth_ShowsAfterSummaryCloses()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(false, EighteenthDay, TenOClock, ToolBag(), null);
                Time.timeScale = FastTimeScale;
                ClearNotice();

                yield return SleepInBedToSummary();

                // 날이 넘어온 순간에는 내지 않는다.
                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "잠을 잔 뒤의 날");
                Assert.AreEqual(0, _eveSeasons.Count, "정산이 떠 있는 동안 전날 안내가 나갔다");
                Assert.IsFalse(Notice.IsVisible, "정산이 떠 있는 동안 안내가 떴다: " + Notice.Text);

                yield return DismissSummary();
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Notice.IsVisible && Notice.Text == SpringEveText, "정산을 닫고 시계가 움직여 전날 안내가 뜸");

                Assert.AreEqual(1, _eveSeasons.Count, "정산을 닫은 뒤 나간 전날 안내의 수");
                Assert.IsTrue(Player.enabled, "정산을 닫았는데 입력이 잠겨 있다");
                Assert.IsFalse(Cycle.IsBusy, "정산을 닫았는데 흐름이 잠겨 있다");
                Assert.Greater(Cycle.MinuteOfDay, SixOClock, "안내가 떴는데 시계가 깨어난 분 그대로다");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator ForcedSleep_FromEighteenth_ShowsAfterSummaryCloses()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, EighteenthDay, LateEvening, ToolBag(), null);

                // 24:00 의 강제 취침과 같은 하루의 끝의 길이다.
                yield return SleepToSummary();

                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "강제 취침 뒤의 날");
                Assert.AreEqual(0, _eveSeasons.Count, "정산이 떠 있는 동안 전날 안내가 나갔다");

                yield return DismissSummary();

                // 시계가 아직 깨어난 분이다.
                Notice.Advance(Tick);
                Assert.AreEqual(0, _eveSeasons.Count, "시계가 움직이기 전에 전날 안내가 나갔다");
                Assert.IsFalse(Notice.IsVisible, "시계가 움직이기 전에 안내가 떴다: " + Notice.Text);

                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
                Assert.AreEqual(1, _eveSeasons.Count, "깨어나 시계가 움직인 뒤의 안내의 수");
                Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "강제 취침은 집에서 깨어난다");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator SkipAhead_LandingOnEve_ShowsAfterAwaySummaryCloses()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, SixteenthDay, TenOClock, ToolBag(), null);

                Assert.IsTrue(Cycle.SkipAhead(SkippedOntoEve, true), "한가한데 날을 넘기지 못했다");
                yield return WaitForAwaySummary();

                Assert.AreEqual(PlayModeTestHelpers.SpringFairEveDay, Cycle.Day, "사흘을 넘긴 뒤의 날");
                Assert.AreEqual(0, _eveSeasons.Count, "그동안 화면이 떠 있는 동안 전날 안내가 나갔다");

                yield return DismissSummary();

                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertShown(SpringEveText);
                Assert.AreEqual(1, _eveSeasons.Count, "그동안 화면을 닫고 시계가 움직인 뒤의 안내의 수");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator SkipAhead_PastEve_ShowsNothing()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, SeventeenthDay, TenOClock, ToolBag(), null);

                Assert.IsTrue(Cycle.SkipAhead(SkippedPastEve, true), "한가한데 날을 넘기지 못했다");
                yield return WaitForAwaySummary();
                yield return DismissSummary();

                Assert.AreEqual(PlayModeTestHelpers.SpringFairDay, Cycle.Day, "사흘을 넘긴 뒤의 날");
                Cycle.Advance(NudgeSeconds);
                Notice.Advance(Tick);
                AssertNoEve("19일을 지나 20일에 내린 뒤");
                Assert.IsTrue(FestivalFlag.IsShown, "축제 날 아침에 깃발이 보이지 않는다");
                Assert.AreEqual(SoonAlpha, FestivalFlag.Alpha, AlphaTolerance, "축제 날 아침의 깃발의 알파");

                // 둘째 바퀴: 깨어서 맞은 날로 넘기는 길.
                Cycle.SetTime(DayBeforeSummerEve, TenOClock);
                Assert.IsTrue(Cycle.SkipAhead(SkippedOntoFair, false), "한가한데 날을 넘기지 못했다");
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "날을 넘긴 뒤 정산 패널이 열림");
                yield return DismissSummary();

                Assert.AreEqual(PlayModeTestHelpers.SummerFairDay, Cycle.Day, "이틀을 넘긴 뒤의 날");
                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(0, _eveSeasons.Count, "전날을 지나기만 했는데 전날 안내가 나갔다");
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Eve_BehindOtherNotices_WaitsItsTurnWithoutCovering()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);
                float noticeSeconds = NoticeSeconds();

                _bus.Publish(new InventoryFull());
                _bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.CarpItemId));
                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(1, _eveSeasons.Count, "전제: 전날 안내가 나갔다");

                // 떠 있는 안내를 덮지 않는다.
                Notice.Advance(Tick);
                AssertShown(BagFullNoticeText);

                // 새 항목이 먼저다.
                Notice.Advance(noticeSeconds);
                AssertShown(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CarpItemId));

                Notice.Advance(noticeSeconds);
                AssertShown(SpringEveText);

                Notice.Advance(noticeSeconds);
                Assert.IsFalse(Notice.IsVisible, "전날 안내가 내려가지 않았다: " + Notice.Text);
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "내려간 전날 안내가 돌아왔다: " + Notice.Text);

                // 둘째 바퀴: 긴 걸음 하나가 셋을 다 지난다.
                Cycle.SetTime(PlayModeTestHelpers.SummerFairEveDay, SixOClock);
                _bus.Publish(new InventoryFull());
                _bus.Publish(new AlmanacItemDiscovered(PlayModeTestHelpers.EggItemId));
                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(2, _eveSeasons.Count, "전제: 여름 축제의 전날 안내가 나갔다");

                Notice.Advance(ClearSeconds);

                Assert.IsFalse(Notice.IsVisible, "긴 걸음 하나 뒤에 안내가 남았다: " + Notice.Text);
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "긴 걸음 뒤에 기다리던 안내가 떴다: " + Notice.Text);
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Eve_QueuedWhenDayRollsOver_IsDropped()
        {
            ListenForEve();
            try
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);
                float noticeSeconds = NoticeSeconds();

                // 다른 안내가 떠 있어 전날 안내가 기다린다.
                _bus.Publish(new InventoryFull());
                Cycle.Advance(NudgeSeconds);
                Assert.AreEqual(1, _eveSeasons.Count, "전제: 전날 안내가 나갔다");
                Notice.Advance(Tick);
                AssertShown(BagFullNoticeText);

                // 그 사이에 날이 넘어간다. 날 넘기기는 이 호출 안에서 끝난다 (프레임이 흐르지 않아 떠 있는 안내가 그대로다).
                Assert.IsTrue(Cycle.SkipAhead(SkippedOverEveNight, true), "한가한데 날을 넘기지 못했다");
                Assert.AreEqual(PlayModeTestHelpers.SpringFairDay, Cycle.Day, "전제: 날이 축제의 날로 넘어갔다");

                // 기다리던 전날 안내는 버려졌다. 축제의 날에 "내일" 이라고 뜨지 않는다.
                Notice.Advance(noticeSeconds);
                Assert.IsFalse(Notice.IsVisible, "날을 넘겨 기다리던 전날 안내가 떴다: " + Notice.Text);
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "날을 넘긴 뒤 전날 안내가 떴다: " + Notice.Text);
                Notice.Advance(ClearSeconds);
                Assert.IsFalse(Notice.IsVisible, "판을 끝까지 비운 뒤에 안내가 떴다: " + Notice.Text);
                Assert.AreEqual(1, _eveSeasons.Count, "날을 넘긴 뒤 전날 안내가 또 나갔다");

                yield return WaitForAwaySummary();
                yield return DismissSummary();
                Assert.IsFalse(Notice.IsVisible, "그동안 화면을 닫은 뒤에 안내가 떴다: " + Notice.Text);
            }
            finally
            {
                StopListening();
            }
        }

        [UnityTest]
        public IEnumerator Eve_PublishedOnBus_QueuesAndYieldsToLaterNotice()
        {
            ListenForEve();
            try
            {
                // 주인은 내지 않는 날이다. 안내를 버스로 직접 낸다.
                yield return LoadFestivalAtBooth(true, FirstDay, SixOClock, ToolBag(), null);
                float noticeSeconds = NoticeSeconds();

                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Winter, FairDayOfSeason));

                // 온 자리에서 띄우지 않는다.
                Assert.IsFalse(Notice.IsVisible, "전날 안내가 온 자리에서 떴다");
                Notice.Advance(Tick);
                AssertShown(WinterEveText);

                // 보통 안내가 덮는다. 덮인 전날 안내는 돌아오지 않는다.
                _bus.Publish(new InventoryFull());
                AssertShown(BagFullNoticeText);
                Notice.Advance(noticeSeconds);
                Assert.IsFalse(Notice.IsVisible, "덮은 안내가 내려가지 않았다: " + Notice.Text);
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "덮인 전날 안내가 돌아왔다: " + Notice.Text);

                // 없는 계절. 예외 로그가 나면 테스트가 실패한다.
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, (Season)OutOfRangeSeason, FairDayOfSeason));
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "없는 계절의 전날 안내가 떴다: " + Notice.Text);

                // 기다리는 칸은 하나다. 나중 것이 남는다.
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Spring, FairDayOfSeason));
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Summer, FairDayOfSeason));
                Notice.Advance(Tick);
                AssertShown(SummerEveText);
                Notice.Advance(noticeSeconds);
                Assert.IsFalse(Notice.IsVisible, "전날 안내가 내려가지 않았다: " + Notice.Text);
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible, "기다리는 전날 안내가 둘이었다: " + Notice.Text);
            }
            finally
            {
                StopListening();
            }
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(HoeItemId, 1));
        }

        private static float NoticeSeconds()
        {
            return PlayModeTestHelpers.FindLoadedAsset<GameSettings>().NoticeSeconds;
        }

        // 씬보다 먼저 버스를 준비해 듣는다. 켜는 동안 나간 안내를 놓치지 않는다. 버스는 씬을 다시 불러와도 그대로다.
        private void ListenForEve()
        {
            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            _bus = Services.Get<EventBus>();
            _eveSeasons.Clear();
            _eveValues.Clear();
            _bus.Subscribe<FestivalNotice>(OnFestivalNoticeRecorded);
        }

        // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
        private void StopListening()
        {
            _bus.Unsubscribe<FestivalNotice>(OnFestivalNoticeRecorded);
        }

        private void OnFestivalNoticeRecorded(FestivalNotice message)
        {
            if (message.Kind != FestivalNoticeKind.Eve)
            {
                return;
            }

            _eveSeasons.Add(message.Season);
            _eveValues.Add(message.Value);
        }

        // 그 날의 06:00 으로 옮기고 (날이 넘어온 발행), 시계를 한 번 밀고, 기다리는 안내를 띄운다.
        private void NudgeOn(int day)
        {
            Cycle.SetTime(day, SixOClock);
            Cycle.Advance(NudgeSeconds);
            Notice.Advance(Tick);
        }

        // 판을 비우고 비었는지 본다.
        private void ClearNotice()
        {
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
        }

        private void AssertShown(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대한 글자: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }

        private void AssertNoEve(string when)
        {
            Assert.AreEqual(0, _eveSeasons.Count, when + ": 전날이 아닌데 전날 안내가 나갔다");
            Assert.IsFalse(Notice.IsVisible, when + ": 전날이 아닌데 안내가 떴다: " + Notice.Text);
        }
    }
}
