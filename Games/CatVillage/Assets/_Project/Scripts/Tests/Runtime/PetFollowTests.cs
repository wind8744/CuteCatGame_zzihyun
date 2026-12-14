using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 함께 다니는 애완동물의 따라가기를 Game 씬에서 확인한다: 고양이가 방금 떠난 칸으로 걷고, 지역이 바뀌거나 고양이가 이웃이 아닌 칸으로
    /// 옮겨지면 고양이 옆의 빈 칸에 걷지 않고 다시 놓인다 (문, 다른 대상, 다른 애완동물, 조각의 칸을 피한다).
    /// 길을 막지 않고 탭으로 찾아지는 대상이 아니며, 시무룩하면 따라오지 않는다. 프레임마다의 걸음과 다시 놓기는 할당이 없다.
    /// 저장: 날 3, 동반 Sparrow, 친구 Sparrow (친밀도 6, 따로 적지 않으면 어제 먹였다).
    /// [정지] 의 "걸음"은 StandAt(이웃 칸) 뒤의 Pets.Advance 다.
    /// </summary>
    public sealed class PetFollowTests : SceneTestBase
    {
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromRanchSpawnId = "FromRanch";
        private const string CookingSectionId = "cooking";
        private const string QuestSectionId = "quest";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        // 친구의 친밀도 (하트 하나).
        private const int Bond = 6;

        // 처음 집의 걸을 수 있는 칸의 수 (바닥 34 + 문).
        private const int HomeWalkableCellCount = 35;

        // 처음 집.
        private const int BaseLevel = 0;

        // 걸음을 끝까지 흘리는 시간과, 걸음 하나를 재는 시간, 할당을 잴 때 한 번에 흘리는 시간 (초).
        private const float LongSeconds = 10f;
        private const float StepSeconds = 0.1f;
        private const float MeasuredFrameSeconds = 0.016f;

        // StepSeconds 동안의 걸음 (칸): 평소 4.4 × 0.1, 먹은 날 4.4 × 1.5 × 0.1.
        private const float StepDistance = 0.44f;
        private const float FedStepDistance = 0.66f;
        private const float StepTolerance = 0.001f;

        // 걷지 않고 놓였을 때와 걸어서 닿았을 때의 자리의 허용 오차 (칸).
        private const float PlacedTolerance = 0.001f;
        private const float ArrivedTolerance = 0.01f;

        // Farm 의 큰길 한 줄 (y = 8).
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);
        private readonly Vector2Int _farmWest = new Vector2Int(5, 8);
        private readonly Vector2Int _farmEast = new Vector2Int(7, 8);
        private readonly Vector2Int _farmTwoEast = new Vector2Int(8, 8);
        private readonly Vector2Int _farmThreeEast = new Vector2Int(9, 8);
        private readonly Vector2Int _farmWalkEnd = new Vector2Int(12, 8);
        private readonly Vector2Int _farmBeforeWalkEnd = new Vector2Int(11, 8);

        // Farm 의 먼 풀밭과 그 서쪽.
        private readonly Vector2Int _farmFar = new Vector2Int(14, 12);
        private readonly Vector2Int _farmFarWest = new Vector2Int(13, 12);

        // Farm 의 스폰 셋과 그 옆: FromVillage (1, 8) 은 서쪽이 포털이다. FromHome (22, 2) 의 북쪽이 집의 문 (22, 3) 이다.
        private readonly Vector2Int _farmFromVillage = new Vector2Int(1, 8);
        private readonly Vector2Int _farmFromVillageEast = new Vector2Int(2, 8);
        private readonly Vector2Int _farmFromHome = new Vector2Int(22, 2);
        private readonly Vector2Int _farmFromHomeWest = new Vector2Int(21, 2);

        // FromHome 의 서·동은 문의 이웃이라 머물기 금지다 (M10c S4). 동반은 남쪽에 선다.
        private readonly Vector2Int _farmFromHomeSouth = new Vector2Int(22, 1);
        private readonly Vector2Int _farmDoor = new Vector2Int(22, 3);
        private readonly Vector2Int _farmFromRanchWest = new Vector2Int(27, 8);

        // 집: 가운데와 그 양옆, 문 안과 그 서쪽, 문, 침대 옆과 그 동쪽, 첫 후보 칸과 그 옆과 그 서쪽.
        private readonly Vector2Int _homeCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _homeCenterWest = new Vector2Int(3, 3);
        private readonly Vector2Int _homeCenterEast = new Vector2Int(5, 3);
        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);
        private readonly Vector2Int _homeEntryWest = new Vector2Int(3, 1);

        // 문 안의 서·동·남은 문과 그 이웃이라 머물기 금지다 (M10c S4). 동반은 북쪽에 선다.
        private readonly Vector2Int _homeEntryNorth = new Vector2Int(4, 2);
        private readonly Vector2Int _homeDoor = new Vector2Int(4, 0);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _bedSideEast = new Vector2Int(2, 4);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _besideFirstSpot = new Vector2Int(6, 2);
        private readonly Vector2Int _besideFirstSpotWest = new Vector2Int(5, 2);

        // Village: 스폰 Start 와 그 양옆. 야생 참새의 칸과 그 동쪽 칸 (30, 15) 의 남북.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 12);
        private readonly Vector2Int _villageStartWest = new Vector2Int(6, 12);
        private readonly Vector2Int _villageStartEast = new Vector2Int(8, 12);
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _eastOfSparrow = new Vector2Int(30, 15);
        private readonly Vector2Int _southOfEast = new Vector2Int(30, 14);
        private readonly Vector2Int _northOfEast = new Vector2Int(30, 16);
        private readonly Vector2Int _awayFromSparrow = new Vector2Int(28, 13);

        // Ranch 의 스폰 FromFarm 과 그 동쪽 (서쪽은 포털이다).
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _ranchSpawnEast = new Vector2Int(2, 7);
        private readonly Vector2Int _ranchSpawnTwoEast = new Vector2Int(3, 7);

        // 다시 놓기를 잴 때 번갈아 옮기는 두 자리.
        private Vector3 _hopFar;
        private Vector3 _hopNear;
        private bool _isHopFar;

        [UnityTest]
        public IEnumerator Follow_OnLoad_CompanionStandsWestOfTheCat()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);

            AssertCompanionPlacedAt(_farmWest);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "저장의 동반이 읽히지 않았다");
            Assert.IsNull(CompanionObject().BadgeSprite, "어제 먹였고 오늘은 아직인데 표시가 떠 있다");
        }

        [UnityTest]
        public IEnumerator Follow_WestIsAPortal_TakesTheEast()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmFromVillage, SecondDay, null);
            Region region = World.CurrentRegion;
            Vector2Int west = _farmFromVillage + Vector2Int.left;
            Assert.IsTrue(region.TryGetPortalAt(west, out _), "전제: 서쪽 칸은 포털이다");
            Assert.IsTrue(region.WalkGrid.IsWalkable(west), "전제: 포털의 칸은 걸을 수 있다 (걸을 수 없어서 건너뛴 것이 아니다)");

            AssertCompanionPlacedAt(_farmFromVillageEast);
        }

        [UnityTest]
        public IEnumerator Follow_CatStepsOneCell_RestsOnTheCellJustLeft()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);

            StandAt(_farmEast);
            Pets.Advance(0f);

            // 시간이 흐르지 않았으면 걷지 않는다.
            AssertCompanionPlacedAt(_farmWest);

            Pets.Advance(LongSeconds);

            // 고양이가 방금 떠난 칸에 닿아 선다. 고양이의 칸이 아니다.
            AssertCompanionPlacedAt(_farmCat);
            Assert.AreEqual(_farmEast, PlayerCell, "고양이가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator Follow_CatWalksAPath_EndsOnThePreviousPathCell()
        {
            yield return LoadFollowing(false, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionAt(_farmWest);

            // 동쪽으로 곧게 걷는다. 긴 프레임이 걸음을 다시 놓기로 읽어도 서쪽 이웃이 곧 방금 떠난 칸이다.
            Assert.IsTrue(TapCell(_farmWalkEnd), "걸을 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _farmWalkEnd && IsCompanionSettledAt(_farmBeforeWalkEnd),
                "고양이가 걸음을 끝내고 동반이 길의 바로 앞 칸에 닿아 섬");

            AssertCompanionAt(_farmBeforeWalkEnd);
            AssertCompanionCentered(_farmBeforeWalkEnd, ArrivedTolerance);
            Assert.AreNotEqual(PlayerCell, CompanionCell(), "동반이 고양이와 한 칸에 섰다");
        }

        [UnityTest]
        public IEnumerator Follow_CatTurnsBack_TheySwapCells()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);

            StandAt(_farmEast);
            Pets.Advance(0f);
            StandAt(_farmCat);
            Pets.Advance(0f);
            Pets.Advance(LongSeconds);

            // 쉴 칸은 고양이가 마지막으로 떠난 칸이다.
            AssertCompanionPlacedAt(_farmEast);
            Assert.AreEqual(_farmCat, PlayerCell, "고양이가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator Follow_Advance_MovesAtFollowSpeed()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            Assert.AreEqual(1f, Mover.SpeedMultiplier, StepTolerance, "전제: 먹지 않았다");
            StandAt(_farmEast);
            Pets.Advance(0f);
            Vector3 before = CompanionObject().transform.position;

            Pets.Advance(StepSeconds);

            // 동쪽의 쉴 칸으로 곧게 걷는다.
            Vector3 after = CompanionObject().transform.position;
            Assert.AreEqual(StepDistance, after.x - before.x, StepTolerance, "동반의 걸음 (평소)");
            Assert.AreEqual(before.y, after.y, StepTolerance, "곧은 걸음인데 세로로 움직였다");
        }

        [UnityTest]
        public IEnumerator Follow_AfterEating_MovesOneAndAHalfTimesFaster()
        {
            yield return LoadFollowing(
                true,
                PlayModeTestHelpers.FarmRegionId,
                _farmCat,
                SecondDay,
                null,
                CookingSectionId,
                PlayModeTestHelpers.CookingJson(ThirdDay));
            Assert.IsTrue(Cooking.IsFed, "전제: 오늘 요리를 먹었다");
            Assert.AreEqual(
                PlayModeTestHelpers.FedSpeedMultiplier, Mover.SpeedMultiplier, StepTolerance, "전제: 고양이가 빨라졌다");
            StandAt(_farmEast);
            Pets.Advance(0f);
            Vector3 before = CompanionObject().transform.position;

            Pets.Advance(StepSeconds);

            Vector3 after = CompanionObject().transform.position;
            Assert.AreEqual(FedStepDistance, after.x - before.x, StepTolerance, "동반의 걸음 (고양이가 먹은 날)");
            Assert.AreEqual(before.y, after.y, StepTolerance, "곧은 걸음인데 세로로 움직였다");
        }

        [UnityTest]
        public IEnumerator Follow_CatTeleportsFar_IsPlacedBesideItAtOnce()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);

            StandAt(_farmFar);
            Pets.Advance(0f);

            // 시간을 흘리지 않았는데 고양이 옆 칸의 한가운데에 있다 (걷지 않고 놓였다).
            AssertCompanionPlacedAt(_farmFarWest);
        }

        [UnityTest]
        public IEnumerator Follow_WarpToAnotherRegion_IsPlacedBesideTheCatThere()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");
            Assert.AreEqual(_villageStart, PlayerCell, "전제: Village 의 스폰 Start");
            AssertCompanionPlacedAt(_villageStartWest);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            Assert.AreEqual(_farmFromVillage, PlayerCell, "전제: Farm 의 스폰 FromVillage");
            AssertCompanionPlacedAt(_farmFromVillageEast);
        }

        [UnityTest]
        public IEnumerator Follow_ThroughTheDoorBothWays_ArrivesBesideTheCatNotOnTheDoor()
        {
            yield return LoadFollowing(false, PlayModeTestHelpers.FarmRegionId, _farmFromHome, SecondDay, null);
            AssertCompanionAt(_farmFromHomeSouth);
            Assert.IsTrue(World.CurrentRegion.NoStayCells.Contains(_farmFromHomeWest), "전제: 집 앞의 서쪽은 문의 이웃이다");

            // 집의 문으로 걸어 들어간다. RegionEntered 는 전환 도중에 온다.
            Assert.IsTrue(TapCell(_farmDoor), "집 문의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning,
                "문으로 걸어 들어가 집에 섬");
            Assert.AreEqual(_homeEntry, PlayerCell, "전제: 집의 문 안");
            AssertCompanionPlacedAt(_homeEntryNorth);
            Assert.AreNotEqual(_homeDoor, CompanionCell(), "동반이 문 위에 놓였다");
            Assert.IsTrue(World.CurrentRegion.NoStayCells.Contains(_homeEntryWest), "전제: 문 안의 서쪽은 문의 이웃이다");

            // 문으로 걸어 나간다.
            Assert.IsTrue(TapCell(_homeDoor), "문의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.FarmRegionId && !World.IsTransitioning,
                "문으로 걸어 나가 Farm 에 섬");
            Assert.AreEqual(_farmFromHome, PlayerCell, "전제: Farm 의 집 앞");
            AssertCompanionPlacedAt(_farmFromHomeSouth);
            Assert.AreNotEqual(_farmDoor, CompanionCell(), "동반이 집의 문 위에 놓였다");
        }

        [UnityTest]
        public IEnumerator Follow_BlockingFurnitureOnTheRestCell_HopsBesideTheCat()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, 1));
            yield return LoadFollowing(true, PlayModeTestHelpers.HomeRegionId, _homeCenter, SecondDay, bag);
            AssertCompanionPlacedAt(_homeCenterWest);
            SelectItem(PlayModeTestHelpers.ChairItemId);

            // 꾸미기가 애완동물보다 먼저다: 가구를 든 채 동반이 선 앞 칸을 보고 누르면 가구가 놓인다 (M10d S4b G3).
            Assert.IsTrue(UseCell(_homeCenterWest), "동반이 선 칸을 본 동작 버튼이 거절됐다");
            AssertPiece(_homeCenterWest, PlayModeTestHelpers.ChairItemId);
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_homeCenterWest), "전제: 의자의 칸은 걸을 수 없다");

            Pets.Advance(0f);

            // 서쪽이 막혀 동쪽에 다시 놓인다.
            AssertCompanionPlacedAt(_homeCenterEast);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(CompanionCell()), "동반이 걸을 수 없는 칸에 놓였다");
            Assert.AreEqual(_homeCenter, PlayerCell, "고양이가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator Follow_Companion_ChangesNoWalkableCellAndIsNoTapTarget()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.HomeRegionId, _homeCenter, SecondDay, null);
            AssertCompanionPlacedAt(_homeCenterWest);
            Region home = World.CurrentRegion;
            WalkGrid grid = home.WalkGrid;

            int walkable = 0;
            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid.IsWalkable(grid.FromIndex(i)))
                {
                    walkable++;
                }
            }

            Assert.AreEqual(HomeWalkableCellCount, walkable, "동반이 놓였더니 걸을 수 있는 칸의 수가 바뀌었다");
            Assert.IsTrue(grid.IsWalkable(_homeCenterWest), "동반이 선 칸이 막혔다");
            Assert.IsFalse(
                home.TryGetInteractableAt(_homeCenterWest, out Interactable _), "동반이 탭으로 찾아지는 대상이 됐다");
            Assert.IsTrue(Pets.CanUseAt(_homeCenterWest), "동반이 선 칸에 애완동물의 탭이 없다");
        }

        [UnityTest]
        public IEnumerator Follow_CatPath_GoesThroughTheCompanionCell()
        {
            yield return LoadFollowing(false, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionAt(_farmWest);

            // 고양이를 한 칸 서쪽으로 옮겨 동반이 고양이의 동쪽에 서게 한다.
            StandAt(_farmWest);
            Pets.Advance(LongSeconds);
            AssertCompanionAt(_farmCat);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_farmCat), "동반이 선 칸이 막혔다");

            // 동반의 칸을 지나는 곧은 길이다.
            Assert.IsTrue(TapCell(_farmThreeEast), "동반 너머의 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _farmThreeEast && IsCompanionSettledAt(_farmTwoEast),
                "동반의 칸을 지나 그 너머에 도착하고 동반이 뒤따라 섬");

            AssertCompanionAt(_farmTwoEast);
            Assert.AreNotEqual(PlayerCell, CompanionCell(), "동반이 고양이와 한 칸에 섰다");
        }

        [UnityTest]
        public IEnumerator Follow_RestingOnAPortalCell_TheTapStillUsesThePortal()
        {
            yield return LoadFollowing(false, PlayModeTestHelpers.FarmRegionId, _farmFromHome, SecondDay, null);
            Assert.IsTrue(World.CurrentRegion.TryGetPortalAt(_farmDoor, out _), "전제: 집의 문은 포털이다");

            // 고양이가 문을 밟았다가 물러났다. 떠난 칸은 문이지만 멈춘 고양이 곁의 머물 수 있는 칸에서 쉰다 (M10c S4).
            StandAt(_farmDoor);
            Pets.Advance(0f);
            StandAt(_farmFromHome);
            Pets.Advance(0f);
            Pets.Advance(LongSeconds);
            AssertCompanionAt(_farmFromHomeSouth);
            Assert.IsFalse(World.CurrentRegion.NoStayCells.Contains(CompanionCell()), "동반이 문 앞에서 쉰다");

            // 동반이 문 곁을 지나도 그 칸의 탭은 문의 것이다.
            Assert.IsFalse(Pets.CanUseAt(_farmDoor), "문 위의 동반이 탭을 가로챘다");
            Assert.IsTrue(TapCell(_farmDoor), "문의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning,
                "동반이 선 문으로 걸어 들어가 집에 섬");

            Assert.AreEqual(_homeEntry, PlayerCell, "문을 지나 집의 문 안에 서지 않았다");
            Assert.IsTrue(Pets.IsFollowing, "문을 지난 뒤 동반이 따라오지 않는다");
        }

        [UnityTest]
        public IEnumerator Follow_SulkyCompanion_StaysAtHomeAndIsHiddenOutside()
        {
            // 그저께 먹였다: 어제를 굶어 시무룩하다.
            yield return LoadFollowing(true, PlayModeTestHelpers.HomeRegionId, _homeCenter, FirstDay, null);

            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 시무룩하다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.AreSame(PetData.SulkBadge, CompanionObject().BadgeSprite, "시무룩한 표시가 아니다");
            Assert.IsFalse(Pets.IsFollowing, "시무룩한데 따라온다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "시무룩해도 고른 것은 그대로다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.IsFalse(Pets.IsFollowing, "집 밖에서 시무룩한 것이 따라온다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "집 밖으로 나갔더니 고른 것이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Follow_ForcedSleepAwayFromHome_WakesWithTheCompanionBesideTheBed()
        {
            // 오늘 먹였다: 내일 아침에 시무룩하지 않다.
            yield return LoadFollowing(false, PlayModeTestHelpers.VillageRegionId, _villageStart, ThirdDay, null);
            AssertCompanionAt(_villageStartWest);

            yield return SleepToSummary();
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId
                    && !World.IsTransitioning
                    && PlayerCell == _bedSide
                    && IsCompanionSettledAt(_bedSideEast),
                "강제 취침 뒤 집의 침대 옆에서 깨고 동반이 그 옆에 놓임");

            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertCompanionAt(_bedSideEast);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 먹였는데 시무룩하다");
            Assert.AreEqual(Bond, Pets.GetBond(PlayModeTestHelpers.SparrowPetId), "굶지 않았는데 친밀도가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Follow_WindowOpen_CompanionFinishesItsStepAndWaits()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.VillageRegionId, _villageStart, SecondDay, null);
            AssertCompanionPlacedAt(_villageStartWest);

            // 한 칸 걸은 직후에 창이 열린다. 걸음이 남아 있다.
            StandAt(_villageStartEast);
            Pets.Advance(0f);
            yield return OpenShop();
            Assert.IsTrue(Shop.IsOpen, "전제: 가게 창이 열려 있다");

            Pets.Advance(LongSeconds);

            // 창이 떠 있어도 쉴 칸까지 마저 걷고 선다.
            AssertCompanionPlacedAt(_villageStart);

            yield return CloseShop();

            Assert.AreEqual(_villageStartEast, PlayerCell, "창을 닫았더니 고양이가 옮겨졌다");
            AssertCompanionPlacedAt(_villageStart);
        }

        [UnityTest]
        public IEnumerator Follow_SleepInBed_CompanionKeepsItsCell()
        {
            // 오늘 먹였다.
            yield return LoadFollowing(false, PlayModeTestHelpers.HomeRegionId, _bedSide, ThirdDay, null);
            AssertCompanionAt(_bedSideEast);
            Assert.AreSame(PetData.FedBadge, CompanionObject().BadgeSprite, "전제: 오늘 먹인 표시가 떠 있다");

            yield return SleepInBedToSummary();
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            Assert.AreEqual(_bedSide, PlayerCell, "평소의 잠인데 고양이가 옮겨졌다");
            AssertCompanionAt(_bedSideEast);
            AssertCompanionCentered(_bedSideEast, ArrivedTolerance);

            // 새 날에는 아직 안 먹였고, 어제 먹였으니 시무룩하지도 않다.
            Assert.IsNull(CompanionObject().BadgeSprite, "새 날인데 표시가 남았다");
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 먹였는데 시무룩하다");
        }

        [UnityTest]
        public IEnumerator Follow_WestNeighborHasARug_TakesTheEast()
        {
            string decor = PlayModeTestHelpers.DecorJson(
                BaseLevel,
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, _homeCenterWest.x, _homeCenterWest.y));
            yield return LoadFollowing(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _homeCenter,
                SecondDay,
                null,
                PlayModeTestHelpers.DecorSectionId,
                decor);
            AssertPiece(_homeCenterWest, PlayModeTestHelpers.RugItemId);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_homeCenterWest), "전제: 깔개의 칸은 걸을 수 있다");

            // 조각 위에는 놓이지 않는다. 그래서 그 칸의 탭은 꾸미기(거두기)의 것으로 남는다.
            AssertCompanionPlacedAt(_homeCenterEast);
            Assert.IsTrue(Decor.CanUseAt(_homeCenterWest), "깔개를 거둘 수 없다");
            Assert.IsFalse(Pets.CanUseAt(_homeCenterWest), "아무도 없는 깔개의 칸에 애완동물의 탭이 있다");
        }

        [UnityTest]
        public IEnumerator Follow_NeighborsHoldAWildPetAndAResident_TakesTheNextFree()
        {
            // 날 2: 야생 참새가 오는 날이다. 동반은 수달 (어제 먹였다).
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.OtterPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, Bond, FirstDay));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.VillageRegionId,
                _awayFromSparrow,
                PlayModeTestHelpers.SparrowVisitDay,
                null,
                pets);
            Region region = World.CurrentRegion;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.IsTrue(Pets.IsFollowing, "전제: 수달이 따라온다");

            // 주민 둘이 남쪽과 동쪽 이웃에 선다. 지도를 넓힌 뒤(M10b S4g)로는 동쪽이 나무가 아니라 주민으로 막는다.
            Vector2Int eastOfEast = _eastOfSparrow + Vector2Int.right;
            ResidentOf(MochiId).Place(region.CellToWorld(_southOfEast), true);
            ResidentOf(NabiId).Place(region.CellToWorld(eastOfEast), true);
            Assert.IsTrue(region.TryGetInteractableAt(_southOfEast, out Interactable _), "전제: 남쪽 칸에 주민이 있다");
            Assert.IsTrue(region.TryGetInteractableAt(eastOfEast, out Interactable _), "전제: 동쪽 칸에 주민이 있다");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_sparrowCell), "전제: 참새의 칸은 걸을 수 있다");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_southOfEast), "전제: 주민의 칸은 걸을 수 있다");

            StandAt(_eastOfSparrow);
            Pets.Advance(0f);

            // 서 (야생 참새), 동 (주민), 남 (주민) 을 건너뛰고 북에 놓인다.
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _northOfEast);
            AssertCentered(PlayModeTestHelpers.OtterPetId, _northOfEast, PlacedTolerance);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
        }

        [UnityTest]
        public IEnumerator Follow_CatMovesTwoCells_IsPlacedNotWalked()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);

            StandAt(_farmTwoEast);
            Pets.Advance(0f);

            // 두 칸은 걸음이 아니다: 시간을 흘리지 않았는데 고양이의 서쪽 칸 한가운데에 있다.
            AssertCompanionPlacedAt(_farmEast);

            Pets.Advance(LongSeconds);

            AssertCompanionPlacedAt(_farmEast);
        }

        [UnityTest]
        public IEnumerator Follow_CatJumpsToTheEastOfTheCompanion_KeepsItsOwnCell()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);
            StandAt(_farmWest);
            Pets.Advance(LongSeconds);
            AssertCompanionPlacedAt(_farmCat);

            // 고양이가 동반의 동쪽 옆 칸으로 두 칸을 옮겨졌다 (다시 놓기).
            StandAt(_farmEast);
            Pets.Advance(0f);

            // 자기가 선 칸을 다른 애완동물의 칸으로 보지 않는다: 서쪽 이웃이 곧 자기 칸이다.
            AssertCompanionPlacedAt(_farmCat);
            Assert.AreNotEqual(_farmTwoEast, CompanionCell(), "자기 칸을 건너뛰고 동쪽에 놓였다");
        }

        [UnityTest]
        public IEnumerator Follow_ForcedSleepAtHome_IsPlacedBesideTheBed()
        {
            // 오늘 먹였다.
            yield return LoadFollowing(false, PlayModeTestHelpers.HomeRegionId, _besideFirstSpot, ThirdDay, null);
            AssertCompanionAt(_besideFirstSpotWest);

            // 이미 집이라 RegionEntered 없이 고양이만 침대 옆으로 옮겨진다. 다음 Advance 가 다시 놓는다.
            yield return SleepToSummary();
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitUntil(
                () => PlayerCell == _bedSide && IsCompanionSettledAt(_bedSideEast), "강제 취침 뒤 동반이 침대 옆에 놓임");

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "집이 아니다");
            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            Assert.AreEqual(_bedSide, PlayerCell, "고양이가 침대 옆에서 깨지 않았다");
            AssertCompanionAt(_bedSideEast);
            AssertCompanionCentered(_bedSideEast, ArrivedTolerance);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 먹였는데 시무룩하다");
        }

        [UnityTest]
        public IEnumerator Follow_InTheRanch_IsPlacedBesideTheCatAndFollows()
        {
            yield return LoadFollowing(
                true,
                PlayModeTestHelpers.RanchRegionId,
                _ranchSpawn,
                SecondDay,
                null,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(SeededDay));
            Assert.IsTrue(
                World.CurrentRegion.TryGetPortalAt(_ranchSpawn + Vector2Int.left, out _), "전제: 서쪽 칸은 포털이다");

            // 서쪽이 포털이라 동쪽이다.
            AssertCompanionPlacedAt(_ranchSpawnEast);

            StandAt(_ranchSpawnEast);
            Pets.Advance(LongSeconds);

            // 떠난 칸(스폰)은 포털의 이웃이라 머물기 금지다. 멈춘 고양이의 동쪽에서 쉰다 (M10c S4).
            Assert.IsTrue(World.CurrentRegion.NoStayCells.Contains(_ranchSpawn), "전제: 스폰은 포털의 이웃이다");
            AssertCompanionPlacedAt(_ranchSpawnTwoEast);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromRanchSpawnId), "Farm 으로 옮기지 못했다");
            AssertCompanionPlacedAt(_farmFromRanchWest);
        }

        [UnityTest]
        public IEnumerator Advance_WithACompanion_DoesNotAllocate()
        {
            yield return LoadFollowing(true, PlayModeTestHelpers.FarmRegionId, _farmCat, SecondDay, null);
            AssertCompanionPlacedAt(_farmWest);
            Region region = World.CurrentRegion;

            // 걸음이 남아 있는 상태에서 잰다.
            StandAt(_farmEast);
            Pets.Advance(0f);
            Vector3 before = CompanionObject().transform.position;

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate walk = WalkOnce;
            walk();
            Assert.That(walk, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 걸었고 아직 닿지 않았다.
            Vector3 after = CompanionObject().transform.position;
            Assert.Greater(after.x, before.x, "재는 동안 동반이 걷지 않았다");
            Assert.Less(after.x, region.CellToWorld(_farmCat).x, "재기 전에 동반이 쉴 칸에 닿았다 (걸음을 재지 못했다)");

            // 다시 놓기: 고양이를 먼 두 자리로 번갈아 옮긴다. StandAt 은 카메라를 찾으므로 쓰지 않는다.
            _hopFar = region.CellToWorld(_farmFar);
            _hopNear = region.CellToWorld(_farmCat);
            _isHopFar = false;
            TestDelegate hop = HopOnce;
            hop();
            AssertCompanionPlacedAt(_farmFarWest);
            Assert.That(hop, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 다시 놓았다: 어느 자리에서 끝났든 고양이의 서쪽 칸 한가운데다.
            AssertCompanionPlacedAt(PlayerCell + Vector2Int.left);
        }

        private void WalkOnce()
        {
            Pets.Advance(MeasuredFrameSeconds);
        }

        private void HopOnce()
        {
            _isHopFar = !_isHopFar;
            Mover.Teleport(_isHopFar ? _hopFar : _hopNear);
            Pets.Advance(0f);
        }

        // 그 지역의 그 칸에서 날 3 10:00 에 시작한다. 동반은 Sparrow 이고 마지막으로 먹인 날이 lastFedDay 다.
        // extraSections 는 섹션 id 와 JSON 을 번갈아 준다.
        private IEnumerator LoadFollowing(
            bool isFrozen,
            string regionId,
            Vector2Int catCell,
            int lastFedDay,
            string inventoryJson,
            params string[] extraSections)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, lastFedDay));
            yield return LoadPets(isFrozen, regionId, catCell, ThirdDay, inventoryJson, pets, extraSections);
            Assert.AreEqual(regionId, World.CurrentRegion.Id, "전제: 심은 지역에서 시작한다");
            Assert.AreEqual(ThirdDay, Cycle.Day, "전제: 심은 날짜");
            Assert.AreEqual(catCell, PlayerCell, "전제: 심은 칸에 서 있다");
        }

        private Pet CompanionObject()
        {
            return PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
        }

        private Vector2Int CompanionCell()
        {
            Assert.IsTrue(
                Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell), "동반이 놓여 있지 않다");
            return cell;
        }

        // 동반(Sparrow)이 따라다니는 채로 그 칸에 있다.
        private void AssertCompanionAt(Vector2Int cell)
        {
            Assert.IsTrue(Pets.IsFollowing, "따라다니는 것이 놓여 있지 않다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, cell);
        }

        // 동반(Sparrow)이 그 칸의 한가운데에 있다 (걷지 않고 놓였거나, 주어진 시간 안에 닿았다).
        private void AssertCompanionPlacedAt(Vector2Int cell)
        {
            AssertCompanionAt(cell);
            AssertCompanionCentered(cell, PlacedTolerance);
        }

        private void AssertCompanionCentered(Vector2Int cell, float tolerance)
        {
            AssertCentered(PlayModeTestHelpers.SparrowPetId, cell, tolerance);
        }

        private void AssertCentered(string petId, Vector2Int cell, float tolerance)
        {
            Vector3 expected = World.CurrentRegion.CellToWorld(cell);
            Vector3 actual = PetObject(Pets.IndexOf(petId)).transform.position;
            Assert.AreEqual(expected.x, actual.x, tolerance, "그 칸의 중심이 아니다 (x): " + petId);
            Assert.AreEqual(expected.y, actual.y, tolerance, "그 칸의 중심이 아니다 (y): " + petId);
        }

        // 동반(Sparrow)이 따라다니는 채로 그 칸의 중심에 닿아 섰으면 true. 기다림의 조건으로 쓴다.
        private bool IsCompanionSettledAt(Vector2Int cell)
        {
            if (!Pets.IsFollowing
                || !Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int found)
                || found != cell)
            {
                return false;
            }

            Vector3 expected = World.CurrentRegion.CellToWorld(cell);
            Vector3 actual = CompanionObject().transform.position;
            return Mathf.Abs(expected.x - actual.x) <= ArrivedTolerance
                && Mathf.Abs(expected.y - actual.y) <= ArrivedTolerance;
        }
    }
}
