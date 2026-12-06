using System.Collections;
using System.Collections.Generic;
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
    /// 축제의 단계가 화면에 드러나는 두 곳을 Game 씬에서 확인한다: HUD 의 깃발(없음, 흐림, 또렷함)과 마을의 부스 타일(닫힘, 열림).
    /// 따로 적지 않으면 [정지] 이고 부스 앞에서 시작한다. 부스의 타일은 마을에 서 있을 때만 읽는다 (다른 지역에는 그 타일맵이 없다).
    /// </summary>
    public sealed class FestivalPhaseTests : SceneTestBase
    {
        private const string HoeItemId = "Hoe";
        private const string ClosedTileName = "TILE_FestivalBoothClosed";
        private const string OpenTileName = "TILE_FestivalBoothOpen";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromVillageSpawnId = "FromVillage";
        private const int NoSelectedIndex = -1;

        private const float SoonAlpha = 0.5f;
        private const float OpenAlpha = 1f;
        private const float AlphaTolerance = 0.001f;

        private const int FirstDay = 1;
        private const int DayAfterSpringFair = 21;
        private const int SixOClock = 360;
        private const int TenToTen = 590;
        private const int MidOpenMinute = 700;
        private const int LastOpenMinute = 1199;

        // 농장의 FromVillage 스폰 칸.
        private readonly Vector2Int _farmSpawnCell = new Vector2Int(1, 5);

        // 버스에서 받은 단계의 바뀜.
        private readonly List<FestivalPhase> _phases = new List<FestivalPhase>();

        [UnityTest]
        public IEnumerator Load_OnOrdinaryDay_HidesFlagAndKeepsBoothClosed()
        {
            yield return LoadFestivalAtBooth(true, FirstDay, SixOClock, ToolBag(), null);

            Assert.AreEqual(FestivalPhase.None, Festival.Phase, "날 1 의 단계");
            Assert.IsFalse(FestivalFlag.IsShown, "축제 날이 아닌데 깃발이 보인다");
            Assert.AreEqual(ClosedTileName, BoothTileName(), "날 1 의 부스의 타일");

            // 전날에도 깃발은 없다.
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairEveDay, SixOClock, ToolBag(), null);

            Assert.AreEqual(FestivalPhase.None, Festival.Phase, "전날의 단계");
            Assert.IsFalse(FestivalFlag.IsShown, "축제 전날에 깃발이 보인다");
            Assert.AreEqual(ClosedTileName, BoothTileName(), "전날의 부스의 타일");
        }

        [UnityTest]
        public IEnumerator Load_FairDayBeforeOpen_ShowsDimFlagAndClosedBooth()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, SixOClock, ToolBag(), null);

            Assert.AreEqual(FestivalPhase.Soon, Festival.Phase, "축제 날 06:00 의 단계");
            Assert.IsTrue(FestivalFlag.IsShown, "축제 날 아침에 깃발이 보이지 않는다");
            Assert.AreEqual(SoonAlpha, FestivalFlag.Alpha, AlphaTolerance, "열기 전의 깃발의 알파");
            Assert.AreEqual(ClosedTileName, BoothTileName(), "열기 전의 부스의 타일");
        }

        [UnityTest]
        public IEnumerator Load_FairDayWhileOpen_ShowsFullFlagAndOpenBooth()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);

            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "축제 날 10:00 의 단계");
            Assert.IsTrue(FestivalFlag.IsShown, "열린 축제에 깃발이 보이지 않는다");
            Assert.AreEqual(OpenAlpha, FestivalFlag.Alpha, AlphaTolerance, "열린 축제의 깃발의 알파");
            Assert.AreEqual(OpenTileName, BoothTileName(), "열린 축제의 부스의 타일");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(BoothCell), "타일을 바꾼 뒤 부스의 칸을 걸을 수 있다");
        }

        [UnityTest]
        public IEnumerator Load_FairDayAfterClose_HidesFlagAndClosesBooth()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute, ToolBag(), null);

            Assert.AreEqual(FestivalPhase.Over, Festival.Phase, "축제 날 20:00 의 단계");
            Assert.IsFalse(FestivalFlag.IsShown, "끝난 축제에 깃발이 보인다");
            Assert.AreEqual(ClosedTileName, BoothTileName(), "끝난 축제의 부스의 타일");
        }

        [UnityTest]
        public IEnumerator SetTime_AcrossOpenMinute_OpensBoothAndPublishesOnce()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, TenToTen, ToolBag(), null);
            Assert.AreEqual(ClosedTileName, BoothTileName(), "전제: 09:50 에는 닫힌 타일이다");
            EventBus bus = Services.Get<EventBus>();
            _phases.Clear();
            bus.Subscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            try
            {
                Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute);

                Assert.AreEqual(1, _phases.Count, "여는 분을 넘었을 때 나간 단계의 바뀜의 수");
                Assert.AreEqual(FestivalPhase.Open, _phases[0], "여는 분을 넘었을 때의 단계");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            }

            Assert.AreEqual(OpenTileName, BoothTileName(), "여는 분을 넘은 뒤의 부스의 타일");
            Assert.IsTrue(FestivalFlag.IsShown, "열린 축제에 깃발이 보이지 않는다");
            Assert.AreEqual(OpenAlpha, FestivalFlag.Alpha, AlphaTolerance, "여는 분을 넘은 뒤의 깃발의 알파");
        }

        [UnityTest]
        public IEnumerator SetTime_AcrossCloseMinute_ClosesBooth()
        {
            yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, LastOpenMinute, ToolBag(), null);
            Assert.AreEqual(OpenTileName, BoothTileName(), "전제: 19:59 에는 열린 타일이다");
            EventBus bus = Services.Get<EventBus>();
            _phases.Clear();
            bus.Subscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            try
            {
                Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute);

                Assert.AreEqual(1, _phases.Count, "닫는 분을 넘었을 때 나간 단계의 바뀜의 수");
                Assert.AreEqual(FestivalPhase.Over, _phases[0], "닫는 분을 넘었을 때의 단계");
            }
            finally
            {
                bus.Unsubscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            }

            Assert.AreEqual(ClosedTileName, BoothTileName(), "닫는 분을 넘은 뒤의 부스의 타일");
            Assert.IsFalse(FestivalFlag.IsShown, "끝난 축제에 깃발이 보인다");
        }

        [UnityTest]
        public IEnumerator SetTime_WithinSamePhase_PublishesNothing()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            Assert.AreEqual(OpenTileName, BoothTileName(), "전제: 10:00 에는 열린 타일이다");
            EventBus bus = Services.Get<EventBus>();
            _phases.Clear();
            bus.Subscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            try
            {
                Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, MidOpenMinute);
                Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, LastOpenMinute);

                Assert.AreEqual(0, _phases.Count, "같은 단계 안에서 시각만 바뀌었는데 단계의 바뀜이 나갔다");
            }
            finally
            {
                bus.Unsubscribe<FestivalPhaseChanged>(OnPhaseRecorded);
            }

            // 타일을 두 번 바꾸면 닫힌 그림이 된다.
            Assert.AreEqual(OpenTileName, BoothTileName(), "같은 단계 안에서 부스의 타일이 바뀌었다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "같은 단계 안의 단계");
        }

        [UnityTest]
        public IEnumerator EnterVillage_WhileOpen_PaintsOpenBoothOnNewInstance()
        {
            yield return LoadFestival(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                PlayModeTestHelpers.FarmRegionId,
                _farmSpawnCell,
                ToolBag(),
                null);

            // 농장에서도 단계와 깃발은 같다.
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "농장에서 본 열린 축제의 단계");
            Assert.IsTrue(FestivalFlag.IsShown, "농장에서 열린 축제의 깃발이 보이지 않는다");
            Assert.AreEqual(OpenAlpha, FestivalFlag.Alpha, AlphaTolerance, "농장에서 본 깃발의 알파");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.VillageRegionId, FromFarmSpawnId), "마을로 옮기지 못했다");

            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "전제: 마을에 서 있다");
            Assert.AreEqual(OpenTileName, BoothTileName(), "새로 들어온 마을의 부스의 타일");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(BoothCell), "타일을 바꾼 뒤 부스의 칸을 걸을 수 있다");
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(BoothCell, out Interactable found), "타일을 바꾼 뒤 부스의 칸에 상호작용이 없다");
            Assert.IsInstanceOf<FestivalBooth>(found, "부스의 칸의 상호작용이 부스가 아니다");
        }

        [UnityTest]
        public IEnumerator LeaveAndReenterVillage_AfterClose_ShowsClosedBooth()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            Assert.AreEqual(OpenTileName, BoothTileName(), "전제: 열린 축제의 마을에는 열린 타일이다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "농장으로 옮기지 못했다");
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute);
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.VillageRegionId, FromFarmSpawnId), "마을로 옮기지 못했다");

            Assert.AreEqual(ClosedTileName, BoothTileName(), "밖에 있는 동안 끝난 축제의 부스의 타일");

            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);

            Assert.AreEqual(OpenTileName, BoothTileName(), "다음 축제가 열린 뒤의 부스의 타일");

            // 지역에 들어올 때 "지금 칠한 그림"을 되돌리지 않으면 새 인스턴스에 닫힌 그림이 남는다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "농장으로 옮기지 못했다");
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.VillageRegionId, FromFarmSpawnId), "마을로 옮기지 못했다");

            Assert.AreEqual(OpenTileName, BoothTileName(), "열린 축제 중에 나갔다 들어온 마을의 부스의 타일");
        }

        // [흐름]
        [UnityTest]
        public IEnumerator SleepInVillage_FromOpenFair_ClosesBoothAndHidesFlagNextDay()
        {
            yield return LoadFestivalAtBooth(
                false, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, ToolBag(), null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(OpenTileName, BoothTileName(), "전제: 열린 축제의 마을에는 열린 타일이다");
            Assert.IsTrue(FestivalFlag.IsShown, "전제: 열린 축제의 깃발이 보인다");

            // 평소의 잠은 고양이를 옮기지 않는다. 강제 취침은 집으로 옮겨 부스의 타일을 읽을 수 없다.
            yield return SleepInBedToSummary();
            yield return DismissSummary();

            Assert.AreEqual(DayAfterSpringFair, Cycle.Day, "잠을 잔 뒤의 날");
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "평소의 잠이 고양이를 옮겼다");
            Assert.AreEqual(ClosedTileName, BoothTileName(), "축제 다음 날의 부스의 타일");
            Assert.IsFalse(FestivalFlag.IsShown, "축제 다음 날에 깃발이 보인다");
            Assert.AreEqual(FestivalPhase.None, Festival.Phase, "축제 다음 날의 단계");
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(HoeItemId, 1));
        }

        private void OnPhaseRecorded(FestivalPhaseChanged message)
        {
            _phases.Add(message.Phase);
        }
    }
}
