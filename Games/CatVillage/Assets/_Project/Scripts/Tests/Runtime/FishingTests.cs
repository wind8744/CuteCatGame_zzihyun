using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 낚시를 Game 씬에서 확인한다: 낚싯대를 고르고 물 칸을 탭하면 드리우고, 입질 중의 탭으로 잡고, 늦으면 놓친다.
    /// 낚시 중의 탭은 걷지 않고 당기기이며, 어떤 흐름이나 지역 이동이든 줄을 거둔다.
    /// 표시가 없는 테스트는 [정지] 다. 낚시의 초는 테스트가 Fishing.Advance 로 직접 흘린다.
    /// [8배속] 에서는 줄이 실제로 흐르므로 "낚시 중이거나 놓침을 받음"을 드리웠다는 증거로 삼는다.
    /// </summary>
    public sealed class FishingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const int ToolCount = 1;
        private const int StarterSeedCount = 6;

        // 새 게임의 가방에서 호미가 든 칸과 첫 빈 칸 (첫 물고기가 들어오는 칸).
        private const int HoeSlot = 0;
        private const int FirstEmptySlot = 4;

        // 가득 찬 가방에서 고르는 낚싯대의 칸 (시작 물품 네 칸 바로 뒤).
        private const int FullBagRodSlot = 4;

        // 주사위의 표 (명세 6.4절): 준비 시각(날 1, 분 600)의 Farm 은 Carp 이고 맑은 날의 기다림은 7.515초, 두 분 뒤는 Minnow 다.
        private const int TwoMinutesLater = 602;
        private const float SeededWaitSeconds = 7.515f;

        // 첫 비 오는 날(날 12) 분 600 의 기다림. 맑았다면 8.121초이고 비라서 3/4 이다.
        private const float RainyWaitSeconds = 6.091f;
        private const float SecondsTolerance = 0.001f;

        // 하루의 끝 1분 전과, 시계를 게임 2분 흘리는 초 (게임 1분 = 0.5초).
        private const int LastMinuteOfDay = 1439;
        private const float TwoGameMinutesSeconds = 1f;
        private const int TwoGameMinutes = 2;

        // 물 칸에 낚싯대가 닿는 거리 (칸, 대각선 포함). PlayerController 의 값과 같다.
        private const int CastRange = 2;

        // 할당을 잴 때 흘리는 초 (한 프레임쯤).
        private const float FrameSeconds = 0.01f;

        // 정산 본문의 줄.
        private const string CaughtOneLine = "Fish caught: 1";
        private const string ShippedOneLine = "Shipped: 1";
        private const string EarnedLinePrefix = "Earned: ";
        private const string ShippedOneText = "Shipped 1";

        // 선물 테스트의 준비 (ResidentGiftTests.Gift_LikedProduce_AddsFortyPoints 와 같다): 첫날 일어나는 시각, Village 의 Start.
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int NeverReceivedDay = 0;

        // 버스에서 받은 이벤트의 수.
        private int _escapedCount;
        private int _caughtCount;

        // Farm: 물가(풀), 물의 가장자리, 안쪽(물가에서 2칸), 건너편 가장자리(물가에서 3칸), 서쪽 가장자리, 먼 길 위, 맨흙.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);
        private readonly Vector2Int _waterInterior = new Vector2Int(19, 12);
        private readonly Vector2Int _waterFarEdge = new Vector2Int(19, 13);
        private readonly Vector2Int _waterWestEdge = new Vector2Int(18, 12);
        private readonly Vector2Int _farPath = new Vector2Int(5, 8);
        private readonly Vector2Int _bareSoil = new Vector2Int(10, 10);

        // 지도 밖의 칸. 주변 어디에도 걸을 수 있는 칸이 없어 갈 수 없다.
        private readonly Vector2Int _nowhere = new Vector2Int(-20, -20);

        // Village: 물가, 물, 스폰 Start.
        private readonly Vector2Int _villageShore = new Vector2Int(19, 13);
        private readonly Vector2Int _villageWater = new Vector2Int(19, 14);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator TapWater_RodSelectedInReach_CastsWithoutWalking()
        {
            yield return LoadAtShore();
            Assert.IsTrue(Fishing.CanCastAt(_waterEdge), "전제: 낚싯대를 들면 물 칸에 드리울 수 있다");
            Assert.IsFalse(Fishing.CanCastAt(_shore), "낚싯대를 들었어도 풀밭에는 드리울 수 없다");
            Assert.IsFalse(Fishing.CanCastAt(_farPath), "낚싯대를 들었어도 길에는 드리울 수 없다");

            Assert.IsTrue(TapCell(_waterEdge), "물 칸의 탭이 받아들여지지 않았다");

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(_waterEdge, Fishing.TargetCell, "찌가 놓인 칸");
            Assert.IsNotNull(Fishing.HookedFish, "걸릴 물고기가 정해지지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.CarpItemId, Fishing.HookedFish.Id);
            Assert.IsTrue(Bobber.activeInHierarchy, "찌가 뜨지 않았다");
            Assert.AreEqual(_shore, PlayerCell, "닿는 물에는 걷지 않고 그 자리에서 드리운다");
            Assert.IsFalse(Mover.IsMoving, "닿는 물을 탭했는데 고양이가 걷는다");
        }

        [UnityTest]
        public IEnumerator TapWater_NoRodSelected_DoesNotCast()
        {
            yield return LoadWild(
                true, FarmRegionId, _farPath, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            Vector3 waterPosition = World.CurrentRegion.CellToWorld(_waterWestEdge);

            // 고른 것이 없다. 물 칸의 탭은 평소의 이동이다.
            bool tapWithNothing = TapCell(_waterWestEdge);
            bool isMovingWithNothing = Mover.IsMoving;
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "낚싯대를 고르지 않았는데 드리웠다");
            Assert.IsFalse(Bobber.activeInHierarchy, "낚싯대를 고르지 않았는데 찌가 떴다");

            // 호미를 골랐다. 마찬가지다.
            Mover.Stop();
            SelectItem(HoeItemId);
            bool tapWithHoe = TapCell(_waterWestEdge);
            bool isMovingWithHoe = Mover.IsMoving;
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "호미를 들고 드리웠다");
            Assert.IsFalse(Bobber.activeInHierarchy, "호미를 들었는데 찌가 떴다");

            // 같은 자리에서 RequestMoveTo 를 직접 부른 것과 반환도 걷기도 같다.
            Mover.Stop();
            bool moveResult = Player.RequestMoveTo(waterPosition);
            bool isMovingByMove = Mover.IsMoving;
            Assert.IsTrue(moveResult, "전제: 물 칸으로의 이동은 가까운 물가로 받아들여진다");
            Assert.IsTrue(isMovingByMove, "전제: 먼 물가로 걷기 시작한다");
            Assert.AreEqual(moveResult, tapWithNothing, "고른 것이 없을 때의 반환");
            Assert.AreEqual(isMovingByMove, isMovingWithNothing, "고른 것이 없을 때 걷는지");
            Assert.AreEqual(moveResult, tapWithHoe, "호미를 들었을 때의 반환");
            Assert.AreEqual(isMovingByMove, isMovingWithHoe, "호미를 들었을 때 걷는지");
            Assert.AreEqual(_farPath, PlayerCell, "[정지] 라 걷기가 나아가지 않는다");

            // 닿는 물도 마찬가지다. 먼 물은 던지려고 걷는 것과 그냥 걷는 것이 같아 보이므로 물가에서 한 번 더 본다.
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 것이 없다");

            TapCell(_waterEdge);
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "물가에서 낚싯대를 고르지 않았는데 드리웠다");
            Assert.IsFalse(Bobber.activeInHierarchy, "물가에서 낚싯대를 고르지 않았는데 찌가 떴다");
            Assert.IsFalse(Fishing.CanCastAt(_waterEdge), "고른 것이 없는데 물 칸에 드리울 수 있다고 한다");

            Mover.Stop();
            SelectItem(HoeItemId);
            TapCell(_waterEdge);
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "물가에서 호미를 들고 드리웠다");
            Assert.IsFalse(Bobber.activeInHierarchy, "물가에서 호미를 들었는데 찌가 떴다");
            Assert.IsFalse(Fishing.CanCastAt(_waterEdge), "호미를 들었는데 물 칸에 드리울 수 있다고 한다");
        }

        // [8배속]
        [UnityTest]
        public IEnumerator TapWater_FarAway_WalksToShoreThenCasts()
        {
            yield return LoadFarAwayFast();

            EventBus bus = Services.Get<EventBus>();
            ResetCounts();
            bus.Subscribe<FishEscaped>(OnFishEscaped);
            try
            {
                Assert.IsTrue(TapCell(_waterWestEdge), "먼 물 칸의 탭이 받아들여지지 않았다");
                Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "닿지 않는 물에 그 자리에서 드리웠다");
                Assert.IsTrue(Mover.IsMoving, "먼 물을 탭했는데 걷지 않는다");

                // 줄이 실제로 흐른다. 드리웠다는 증거는 낚시 중이거나 이미 놓친 것이다.
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Fishing.IsActive || _escapedCount > 0, "물가에 도착해 드리움");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<FishEscaped>(OnFishEscaped);
            }

            AssertStandsInCastReach(_waterWestEdge);
        }

        [UnityTest]
        public IEnumerator TapInteriorWater_FromShore_CastsTwoCellsAway()
        {
            yield return LoadAtShore();

            Assert.IsTrue(TapCell(_waterInterior), "물가에서 2칸인 물의 탭이 받아들여지지 않았다");

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "2칸 떨어진 물에 그 자리에서 드리우지 않았다");
            Assert.AreEqual(_waterInterior, Fishing.TargetCell, "찌가 놓인 칸");
            Assert.IsFalse(Mover.IsMoving, "닿는 물을 탭했는데 고양이가 걷는다");
            Assert.AreEqual(_shore, PlayerCell);
        }

        // [8배속]
        [UnityTest]
        public IEnumerator TapWater_ThreeCellsAway_WalksInsteadOfCastingFromHere()
        {
            yield return LoadWild(
                false, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");

            EventBus bus = Services.Get<EventBus>();
            ResetCounts();
            bus.Subscribe<FishEscaped>(OnFishEscaped);
            try
            {
                Assert.IsTrue(TapCell(_waterFarEdge), "3칸 떨어진 물 칸의 탭이 받아들여지지 않았다");
                Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "3칸 떨어진 물에 그 자리에서 드리웠다");
                Assert.IsTrue(Mover.IsMoving, "3칸 떨어진 물을 탭했는데 걷지 않는다");

                yield return PlayModeTestHelpers.WaitUntil(
                    () => Fishing.IsActive || _escapedCount > 0, "건너편 물가에 도착해 드리움");
            }
            finally
            {
                bus.Unsubscribe<FishEscaped>(OnFishEscaped);
            }

            AssertStandsInCastReach(_waterFarEdge);
        }

        // [8배속]
        [UnityTest]
        public IEnumerator Cast_WithoutAdvance_BitesOnItsOwn()
        {
            yield return LoadWild(
                false, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");

            EventBus bus = Services.Get<EventBus>();
            ResetCounts();
            bus.Subscribe<FishEscaped>(OnFishEscaped);
            try
            {
                Assert.IsTrue(TapCell(_waterEdge), "물 칸의 탭이 받아들여지지 않았다");
                Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 드리워 기다리는 중이다");

                // 테스트는 초를 넣지 않는다. 낚시의 주인이 게임의 시간으로 스스로 흘려야 입질이 온다.
                // 입질을 보기 전에 지나갔다면 놓침이 와 있다.
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Fishing.Phase == FishingPhase.Biting || _escapedCount > 0, "줄이 스스로 흘러 입질이 옴");
            }
            finally
            {
                bus.Unsubscribe<FishEscaped>(OnFishEscaped);
            }

            Assert.AreEqual(_shore, PlayerCell, "기다리는 동안 고양이가 움직였다");
        }

        [UnityTest]
        public IEnumerator Advance_MaxWait_StartsBiteAndShowsAlert()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.IsTrue(Bobber.activeInHierarchy, "전제: 찌가 떴다");
            Assert.IsFalse(Alert.activeInHierarchy, "기다리는 중인데 느낌표가 떴다");

            StartBite();

            Assert.IsTrue(Alert.activeInHierarchy, "입질 중인데 느낌표가 뜨지 않았다");
            Assert.AreEqual(Wilds.BiteSeconds, Fishing.SecondsLeft, "입질의 남은 초 (넘친 초는 버린다)");
        }

        [UnityTest]
        public IEnumerator Tap_DuringBite_CatchesHookedFish()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            StartBite();

            // 어디를 누르든 당기기다.
            Assert.IsTrue(TapCell(_farPath), "입질 중의 탭이 받아들여지지 않았다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "걸린 물고기가 가방에 들어오지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.CarpItemId, Bag.GetItemId(FirstEmptySlot), "물고기는 가장 낮은 빈 칸에 들어온다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase);
            Assert.IsNull(Fishing.HookedFish, "잡은 뒤에는 걸린 물고기가 없다");
            Assert.AreEqual(1, Fishing.CaughtToday);
            Assert.IsFalse(Bobber.activeInHierarchy, "잡았는데 찌가 떠 있다");
            Assert.IsFalse(Alert.activeSelf, "잡았는데 느낌표가 켜져 있다");
            Assert.IsTrue(Notice.IsVisible, "잡았다는 안내가 뜨지 않았다");
            Assert.AreEqual(CaughtText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Tap_DuringWait_ReelsInSilently()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            Assert.IsTrue(TapCell(_farPath), "기다리는 중의 탭이 받아들여지지 않았다");

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase);
            AssertNoFishInBag();
            Assert.AreEqual(0, Fishing.CaughtToday);
            Assert.IsFalse(Bobber.activeInHierarchy, "거뒀는데 찌가 떠 있다");
            Assert.IsFalse(Notice.IsVisible, "조용히 거둬야 하는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Advance_PastBite_EscapesAndShowsNotice()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            StartBite();

            Fishing.Advance(Wilds.BiteSeconds);

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "입질이 끝났는데 줄이 그대로다");
            AssertNoFishInBag();
            Assert.AreEqual(0, Fishing.CaughtToday);
            Assert.IsTrue(Notice.IsVisible, "놓쳤다는 안내가 뜨지 않았다");
            Assert.AreEqual(EscapedText, Notice.Text);
            Assert.IsFalse(Bobber.activeInHierarchy, "놓쳤는데 찌가 떠 있다");
            Assert.IsFalse(Alert.activeSelf, "놓쳤는데 느낌표가 켜져 있다");
        }

        [UnityTest]
        public IEnumerator Tap_WhileFishing_DoesNotMoveCat()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));

            Assert.IsTrue(TapCell(_farPath), "낚시 중의 탭이 받아들여지지 않았다");

            Assert.AreEqual(_shore, PlayerCell, "낚시 중의 탭이 고양이를 옮겼다");
            Assert.IsFalse(Mover.IsMoving, "낚시 중의 탭으로 고양이가 걷는다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "낚시 중의 탭은 당기기다");

            // 줄을 거둔 뒤의 탭은 평소의 탭이다.
            Assert.IsTrue(TapCell(_farPath), "거둔 뒤의 탭이 받아들여지지 않았다");
            Assert.IsTrue(Mover.IsMoving, "거둔 뒤에 한 번 더 탭했는데 걷지 않는다");
        }

        [UnityTest]
        public IEnumerator TapSoil_WhileFishing_DoesNotFarm()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));

            // 핫바에서 호미를 고른다. 줄은 그대로다.
            TapSlot(HoeSlot);
            Assert.AreEqual(HoeSlot, Bag.SelectedIndex, "전제: 호미를 골랐다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 다른 칸을 골라도 낚시가 이어진다");

            Assert.IsTrue(TapCell(_bareSoil), "낚시 중의 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Farm.PlotCount, "낚시 중의 탭이 밭을 갈았다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "낚시 중의 탭은 당기기다");
            Assert.IsFalse(Mover.IsMoving, "낚시 중의 탭으로 고양이가 걷는다");
            Assert.IsTrue(Farm.CanUseAt(_bareSoil), "전제: 낚시 중이 아니었다면 그 탭은 호미질이다");
        }

        [UnityTest]
        public IEnumerator Cast_BagFull_ShowsBagFullAndStaysIdle()
        {
            // 시작 물품 네 칸 뒤가 전부 낚싯대라 빈 칸이 없다. 칸 4 의 낚싯대를 골랐다.
            string bag = PlayModeTestHelpers.FullBagJson(
                FullBagRodSlot,
                PlayModeTestHelpers.SlotJson(HoeItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount));
            yield return LoadWild(true, FarmRegionId, _shore, SeededDay, SeededMinute, bag);
            Assert.IsTrue(Fishing.CanCastAt(_waterEdge), "전제: 가방이 가득 차도 물 칸의 탭은 낚시의 것이다");
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            // 결과와 무관하게 탭은 받아들여진 것이다.
            Assert.IsTrue(TapCell(_waterEdge), "가득 찬 가방으로 한 물 칸의 탭이 받아들여지지 않았다");

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "물고기가 들어갈 자리가 없는데 드리웠다");
            Assert.IsNull(Fishing.HookedFish);
            Assert.IsFalse(Bobber.activeInHierarchy, "드리우지 못했는데 찌가 떴다");
            Assert.IsFalse(Mover.IsMoving);
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Cast_SameMinuteTwice_HooksSameFish()
        {
            yield return LoadAtShore();

            Assert.IsTrue(TapCell(_waterEdge));
            string firstFish = Fishing.HookedFish.Id;
            float firstWait = Fishing.SecondsLeft;

            // 거두고 같은 분에 다시 던진다.
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "전제: 둘째 탭은 거두기다");
            Assert.IsTrue(TapCell(_waterEdge));

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(PlayModeTestHelpers.CarpItemId, firstFish);
            Assert.AreEqual(firstFish, Fishing.HookedFish.Id, "같은 날 같은 분에 던졌는데 물고기가 다르다");
            Assert.AreEqual(firstWait, Fishing.SecondsLeft, "같은 날 같은 분에 던졌는데 기다림이 다르다");
            Assert.AreEqual(SeededWaitSeconds, firstWait, SecondsTolerance, "준비 시각의 기다림 (명세 6.4절)");
        }

        [UnityTest]
        public IEnumerator Cast_TwoMinutesLater_HooksOtherFish()
        {
            yield return LoadAtShore();
            Cycle.SetTime(SeededDay, TwoMinutesLater);

            Assert.IsTrue(TapCell(_waterEdge));

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(PlayModeTestHelpers.MinnowItemId, Fishing.HookedFish.Id, "두 분 뒤의 물고기 (명세 6.4절)");
        }

        [UnityTest]
        public IEnumerator Cast_OnRainyDay_WaitsThreeQuarters()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, PlayModeTestHelpers.FirstRainyDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            Assert.IsTrue(TapCell(_waterEdge));

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(RainyWaitSeconds, Fishing.SecondsLeft, SecondsTolerance, "비 오는 날의 기다림은 3/4 이다");
        }

        [UnityTest]
        public IEnumerator Cast_InWinter_HooksWinterFish()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, PlayModeTestHelpers.FirstWinterDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));

            // 연못은 얼지 않는다.
            Assert.IsTrue(TapCell(_waterEdge));

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(PlayModeTestHelpers.SmeltItemId, Fishing.HookedFish.Id, "겨울 첫날 Farm 의 물고기 (명세 6.4절)");
        }

        [UnityTest]
        public IEnumerator Cast_InVillagePond_HooksVillageFish()
        {
            yield return LoadWild(
                true, VillageRegionId, _villageShore, PlayModeTestHelpers.FirstSummerDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Assert.AreEqual(_villageShore, PlayerCell, "전제: 고양이가 Village 의 물가에 있다");

            Assert.IsTrue(TapCell(_villageWater));

            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(_villageWater, Fishing.TargetCell);
            Assert.AreEqual(
                PlayModeTestHelpers.CatfishItemId, Fishing.HookedFish.Id, "여름 첫날 Village 의 물고기 (명세 6.4절)");
        }

        [UnityTest]
        public IEnumerator SleepRequested_WhileWaiting_CancelsLine()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            RequestSleep(true);

            // 흐름이 시작되는 그 호출 안에서 줄이 거둬진다.
            Assert.IsTrue(Cycle.IsBusy, "전제: 강제 취침이 시작됐다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "잠자기 흐름이 시작됐는데 줄이 그대로다");
            Assert.IsFalse(Bobber.activeInHierarchy, "잠자기 흐름이 시작됐는데 찌가 떠 있다");

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "강제 취침의 정산 패널이 열림");
            yield return DismissSummary();

            // 기대해 둔 로그가 없으므로 흐름 중에 Error 나 Exception 이 났으면 테스트 러너가 실패로 만든다.
            AssertNoFishInBag();
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase);
            Assert.AreEqual(0, Fishing.CaughtToday);
        }

        [UnityTest]
        public IEnumerator Advance_ReachingMidnightWhileWaiting_CancelsAndForcesSleep()
        {
            yield return LoadAtShore();
            Cycle.SetTime(SeededDay, LastMinuteOfDay);
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            Cycle.Advance(TwoGameMinutesSeconds);

            Assert.IsTrue(Cycle.IsBusy, "하루의 끝에 닿았는데 강제 취침이 시작되지 않았다 (낚시가 흐름을 막으면 안 된다)");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "강제 취침이 시작됐는데 줄이 그대로다");
            Assert.IsFalse(Bobber.activeInHierarchy);

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "강제 취침의 정산 패널이 열림");
            yield return DismissSummary();
            AssertNoFishInBag();
        }

        [UnityTest]
        public IEnumerator Away_WhileWaiting_CancelsLine()
        {
            yield return LoadAtShore();

            // 지금의 실제 시각을 한 번 보게 한 뒤에 드리운다.
            Cycle.Advance(0f);
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);

            Assert.IsTrue(Cycle.IsBusy, "전제: 그동안 흐름이 시작됐다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "그동안 흐름이 시작됐는데 줄이 그대로다");
            Assert.IsFalse(Bobber.activeInHierarchy);

            yield return WaitForAwaySummary();
            yield return DismissSummary();
            AssertNoFishInBag();
        }

        [UnityTest]
        public IEnumerator WarpTo_WhileWaiting_CancelsLine()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "전제: 지역을 옮겼다");

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "지역이 바뀌었는데 줄이 그대로다");
            Assert.IsFalse(Bobber.activeInHierarchy, "지역이 바뀌었는데 찌가 떠 있다");
            Assert.IsNull(Fishing.HookedFish);
            AssertNoFishInBag();
        }

        [UnityTest]
        public IEnumerator SelectOtherSlot_WhileWaiting_KeepsLine()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));

            TapSlot(HoeSlot);

            Assert.AreEqual(HoeSlot, Bag.SelectedIndex, "전제: 호미를 골랐다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "다른 칸을 골랐다고 줄이 거둬졌다");
            Assert.IsTrue(Bobber.activeInHierarchy, "다른 칸을 골랐다고 찌가 꺼졌다");

            // 낚싯대를 내려놓은 채로도 잡힌다.
            StartBite();
            Assert.IsTrue(TapCell(_farPath));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "낚싯대를 내려놓은 채 당긴 물고기가 들어오지 않았다");
        }

        [UnityTest]
        public IEnumerator Advance_ClockWhileWaiting_KeepsRunningAndNotBusy()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            float secondsLeft = Fishing.SecondsLeft;

            Cycle.Advance(TwoGameMinutesSeconds);

            // 낚시는 흐름이 아니다. 시계는 흐르고 잠기지 않는다.
            AssertClock(SeededDay, SeededMinute + TwoGameMinutes);
            Assert.IsFalse(Cycle.IsBusy, "낚시 중에 흐름이 잠겼다");
            Assert.IsTrue(Player.enabled, "낚시 중에 입력이 잠겼다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase);
            Assert.AreEqual(secondsLeft, Fishing.SecondsLeft, "시계가 낚시의 초를 흘렸다 (낚시의 주인이 스스로 흘린다)");
        }

        [UnityTest]
        public IEnumerator RequestMoveTo_WhileWaiting_CancelsAndWalks()
        {
            yield return LoadAtShore();
            Region region = World.CurrentRegion;
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            Assert.IsTrue(Player.RequestMoveTo(region.CellToWorld(_farPath)), "갈 수 있는 곳으로의 이동이 거절됐다");

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "받아들인 이동이 줄을 거두지 않았다");
            Assert.IsFalse(Bobber.activeInHierarchy);
            Assert.IsTrue(Mover.IsMoving, "받아들인 이동인데 걷지 않는다");

            // 갈 수 없는 곳을 가리킨 요청은 낚시를 건드리지 않는다. 고양이는 [정지] 라 아직 물가다.
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 다시 드리웠다");
            Assert.IsFalse(Player.RequestMoveTo(region.CellToWorld(_nowhere)), "전제: 갈 수 없는 곳으로의 이동은 거절된다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "거절된 이동이 줄을 거뒀다");
            Assert.IsTrue(Bobber.activeInHierarchy, "거절된 이동이 찌를 껐다");
        }

        [UnityTest]
        public IEnumerator TwoTaps_InOneFrame_CastThenReelIn()
        {
            yield return LoadAtShore();

            // 프레임을 넘기지 않는다. 첫 탭이 드리우고 둘째 탭이 (기다리는 중이므로) 거둔다.
            bool firstTap = TapCell(_waterEdge);
            bool secondTap = TapCell(_waterEdge);

            Assert.IsTrue(firstTap, "첫 탭");
            Assert.IsTrue(secondTap, "둘째 탭");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase);
            Assert.IsFalse(Bobber.activeInHierarchy);
            AssertNoFishInBag();
            Assert.AreEqual(0, Fishing.CaughtToday);
        }

        [UnityTest]
        public IEnumerator Sleep_AfterCatching_AddsFishCaughtLineAndSells()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            StartBite();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "전제: Carp 를 잡았다");

            // 물고기는 수확물과 같은 길로 출하된다.
            RequestShip();
            Assert.AreEqual(ShippedOneText, Notice.Text);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "출하한 물고기가 가방에 남았다");
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Bag.GetItemId(PlayModeTestHelpers.RodSlot), "낚싯대가 출하됐다");

            yield return SleepToSummary();

            string body = SummaryPanel.BodyText;
            string earnedLine = EarnedLinePrefix + PlayModeTestHelpers.CarpSellPrice.ToString(CultureInfo.InvariantCulture);
            int caughtAt = body.IndexOf(CaughtOneLine, StringComparison.Ordinal);
            int shippedAt = body.IndexOf(ShippedOneLine, StringComparison.Ordinal);
            int earnedAt = body.IndexOf(earnedLine, StringComparison.Ordinal);
            Assert.GreaterOrEqual(caughtAt, 0, "정산에 잡은 수의 줄이 없다: " + body);
            Assert.Greater(shippedAt, caughtAt, "Fish caught 줄은 Shipped 줄보다 위다: " + body);
            Assert.Greater(earnedAt, shippedAt, "Earned 줄은 Shipped 줄보다 아래다: " + body);

            yield return DismissSummary();
            Assert.AreEqual(PlayModeTestHelpers.CarpSellPrice, Economy.Coins, "Carp 한 마리의 값");
            Assert.AreEqual(0, Fishing.CaughtToday, "새 날인데 어제 잡은 수가 남았다");
        }

        [UnityTest]
        public IEnumerator TalkRequested_HoldingRodThenLikedFish_GiftsOnlyTheFish()
        {
            // Carp 가 칸 4, 낚싯대가 칸 11 이다.
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, 1));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _villageStart, bag, null);
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastGiftDay(MochiId), "전제: 선물을 받은 적이 없다");

            // 먼저 낚싯대. 도구는 선물이 아니다. 평소의 대화가 된다.
            SelectRod();
            RequestTalk(MochiId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "낚싯대를 들고 말을 걸어 대사 창이 뜸");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.RodItemId), "낚싯대가 선물로 빠졌다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "낚싯대를 든 대화의 점수");
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastGiftDay(MochiId), "낚싯대가 선물로 세어졌다");
            yield return CloseDialogue();

            // 그다음 물고기. Mochi 가 좋아하는 선물이다.
            SelectItem(PlayModeTestHelpers.CarpItemId);
            RequestTalk(MochiId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "물고기를 들고 말을 걸어 대사 창이 뜸");
            yield return GiveInDialogue();

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "선물한 물고기가 줄지 않았다");
            Assert.AreEqual(
                PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LikedGiftPoints,
                Residents.GetPoints(MochiId),
                "좋아하는 선물의 점수만큼 늘어야 한다");
            Assert.AreEqual(FirstDay, Residents.GetLastGiftDay(MochiId), "선물을 받은 날");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.RodItemId));
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Advance_WhileWaiting_DoesNotAllocate()
        {
            yield return LoadAtShore();
            Assert.IsTrue(TapCell(_waterEdge));
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate measured = AdvanceAndAskOnce;
            measured();
            float before = Fishing.SecondsLeft;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 초를 흘렸다 (LateUpdate 가 프레임마다 타는 경로다).
            Assert.Less(Fishing.SecondsLeft, before, "재는 호출이 낚시의 초를 흘리지 않았다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "재는 동안 입질까지 넘어갔다");
        }

        // [8배속]
        [UnityTest]
        public IEnumerator TapWater_RodDeselectedWhileWalking_DoesNotCastOnArrival()
        {
            yield return LoadFarAwayFast();

            EventBus bus = Services.Get<EventBus>();
            ResetCounts();
            bus.Subscribe<FishEscaped>(OnFishEscaped);
            bus.Subscribe<FishCaught>(OnFishCaught);
            try
            {
                Assert.IsTrue(TapCell(_waterWestEdge), "먼 물 칸의 탭이 받아들여지지 않았다");
                Assert.IsTrue(Mover.IsMoving, "먼 물을 탭했는데 걷지 않는다");

                // 프레임을 넘기지 않고 호미로 바꿔 든다. 걷던 길은 그대로다.
                TapSlot(HoeSlot);
                Assert.AreEqual(HoeSlot, Bag.SelectedIndex, "전제: 호미를 골랐다");

                yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "물가에 도착함");

                // 도착한 순간의 선택으로 다시 판정한다. 낚싯대를 내려놓았으므로 드리우지 않는다.
                Assert.AreNotEqual(_farPath, PlayerCell, "고양이가 걷지 않았다");
                Assert.IsFalse(Fishing.IsActive, "낚싯대를 내려놓고 도착했는데 드리웠다");
                Assert.IsFalse(Bobber.activeInHierarchy, "낚싯대를 내려놓고 도착했는데 찌가 떴다");
                Assert.AreEqual(0, _escapedCount, "드리운 적이 없는데 놓침이 왔다");
                Assert.AreEqual(0, _caughtCount, "드리운 적이 없는데 잡음이 왔다");
            }
            finally
            {
                bus.Unsubscribe<FishEscaped>(OnFishEscaped);
                bus.Unsubscribe<FishCaught>(OnFishCaught);
            }
        }

        // [정지] Farm 의 물가에 서서 낚싯대를 골랐다 (날 1, 분 600).
        private IEnumerator LoadAtShore()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "전제: 낚싯대를 골랐다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "전제: 드리우지 않았다");
        }

        // [8배속] Farm 의 먼 길 위에 서서 낚싯대를 골랐다.
        private IEnumerator LoadFarAwayFast()
        {
            yield return LoadWild(
                false, FarmRegionId, _farPath, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_farPath, PlayerCell, "전제: 고양이가 먼 길 위에 있다");
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "전제: 낚싯대를 골랐다");
        }

        // 걸어가서 드리운 뒤: 고양이가 걸을 수 있는 칸에 섰고 그 물 칸에서 2칸 안이다.
        private void AssertStandsInCastReach(Vector2Int water)
        {
            Vector2Int cell = PlayerCell;
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(cell), "고양이가 걸을 수 없는 칸에 섰다: " + cell);
            int distance = Mathf.Max(Mathf.Abs(cell.x - water.x), Mathf.Abs(cell.y - water.y));
            Assert.LessOrEqual(distance, CastRange, "고양이가 물 칸에서 2칸 밖에 섰다: " + cell);
        }

        // 가방에 물고기가 없다: 시작 물품 네 칸과 끝 칸의 낚싯대뿐이다.
        private void AssertNoFishInBag()
        {
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "가방에 Carp 가 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "가방에 Minnow 가 있다");
            for (int i = FirstEmptySlot; i < PlayModeTestHelpers.RodSlot; i++)
            {
                Assert.AreEqual(string.Empty, Bag.GetItemId(i), "빈 칸이어야 하는 칸에 무엇이 들어왔다");
            }

            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Bag.GetItemId(PlayModeTestHelpers.RodSlot), "끝 칸의 낚싯대");
        }

        // 한 프레임의 낚시: 초를 흘리고, 탭이 묻는 판정을 한 번 한다.
        private void AdvanceAndAskOnce()
        {
            Fishing.Advance(FrameSeconds);
            Fishing.CanCastAt(_waterEdge);
        }

        private void ResetCounts()
        {
            _escapedCount = 0;
            _caughtCount = 0;
        }

        private void OnFishEscaped(FishEscaped message)
        {
            _escapedCount++;
        }

        private void OnFishCaught(FishCaught message)
        {
            _caughtCount++;
        }
    }
}
