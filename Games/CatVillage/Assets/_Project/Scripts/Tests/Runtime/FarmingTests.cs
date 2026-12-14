using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 탭 한 번이 밭에 닿는 경로(RequestTapAt → UseAt → 밭 기록 → 타일)를 Game 씬에서 확인한다. 입력 기기를 쓰지 않는다.
    /// 밭과 가방의 처음 상태는 저장을 심어 만든다. 닿는 칸의 밭일은 걷지 않으므로 [정지] 에서 보고, 걸어가서 하는 밭일만 [8배속] 으로 본다.
    /// </summary>
    public sealed class FarmingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string NoCrop = "";

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다.
        private const string TilledTileName = "TILE_SoilTilled";
        private const string WateredTileName = "TILE_SoilWatered";
        private const string CatnipSeedTileName = "TILE_CropCatnip_Seed";
        private const string CatnipMatureTileName = "TILE_CropCatnip_Mature";
        private const string CarrotSproutTileName = "TILE_CropCarrot_Sprout";

        // 작물 타일의 배율 (PlaceholderFarming.CropScale, M10b S4f). 작물은 칸의 가운데를 중심으로 줄고 흙은 한 칸 그대로다.
        private const float CropScale = 0.75f;
        private const float ScaleTolerance = 0.001f;
        private const string GridPathPrefix = "Grid/";

        // 새 게임의 가방: 칸 0 이 호미이고, 도구는 하나씩, 씨앗은 여섯 개씩이다.
        private const int HoeSlotIndex = 0;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;

        // 수확물의 최대 묶음과, 거기서 하나 모자란 수.
        private const int FullStack = 99;
        private const int AlmostFullStack = 98;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // 닿았다고 보는 거리 (칸, 대각선 포함).
        private const int ReachCells = 1;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 칸의 중심에 섰다고 보는 오차 (유닛).
        private const float CenterTolerance = 0.01f;

        // 어느 지역의 격자에서도 멀리 벗어난 월드 좌표. 가까이에 걸을 수 있는 칸이 없어 이동 요청이 거절된다.
        private const float FarOutsideX = -50f;
        private const float FarOutsideY = -50f;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // S: Farm 의 흙.
        private readonly Vector2Int[] _fourDirections = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private readonly Vector2Int _soil = new Vector2Int(5, 10);

        // S2: S 오른쪽의 흙.
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);

        // 어느 테스트도 기록을 심지 않는 Farm 의 흙.
        private readonly Vector2Int _untouchedSoil = new Vector2Int(7, 11);

        // T: Farm 의 흙에서 스폰과 가장 먼 모서리.
        private readonly Vector2Int _farSoil = new Vector2Int(10, 12);

        // N: Farm 의 풀밭. 닿는 흙은 S 하나뿐이다.
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // F: Farm 의 스폰 FromVillage. 닿는 흙이 없다. F 에서 S 로 가는 길(길찾기의 정해진 순서)은 N 에서 처음 S 에 닿는다.
        private readonly Vector2Int _farSpawn = new Vector2Int(1, 8);

        // G: Farm 의 풀밭. 어떤 흙에도 닿지 않는다.
        private readonly Vector2Int _awayGrass = new Vector2Int(4, 7);

        // T 의 대각선 이웃인 풀밭. 흙이 아니고 T 에 닿는다.
        private readonly Vector2Int _grassBesideFarSoil = new Vector2Int(11, 13);

        // N 바로 위의 풀밭. 걸을 수 있고 흙이 아니다.
        private readonly Vector2Int _grassAboveCat = new Vector2Int(4, 10);

        // N 에서 오른쪽으로 멀리 떨어진 풀밭.
        private readonly Vector2Int _distantGrass = new Vector2Int(12, 9);

        // V: Village 의 흙. VN: 그 아래의 풀밭.
        private readonly Vector2Int _villageSoil = new Vector2Int(16, 4);
        private readonly Vector2Int _besideVillageSoil = new Vector2Int(16, 3);

        // Home 의 들어오는 자리(스폰 FromFarm)와 바닥 한 칸.
        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        // 테스트가 구독한 동안 받은 InventoryFull 의 수.
        private int _inventoryFullCount;

        [UnityTest]
        public IEnumerator RequestTapAt_HoeOnBareSoilInReach_TillsWithoutWalking()
        {
            yield return LoadFarmFrozen();
            SelectItem(HoeItemId);

            // M10d S4b (G): 밭일은 앞 칸과 발밑만이다. 시작 칸 (대각선) 에서는 어느 쪽을 봐도 그 흙이 골라지지 않는다 (옆 줄 흙에 손이 가지 않는다).
            for (int i = 0; i < _fourDirections.Length; i++)
            {
                StandFacing(_besideSoil, _fourDirections[i]);
                Assert.AreNotEqual(_soil, Player.PickOffer().Cell, "대각선의 흙이 골라졌다: " + _fourDirections[i]);
            }

            // 가로 옆 칸에서 그 흙을 보고 누르면 그 자리에서 간다.
            StandFacing(_grassAboveCat, Vector2Int.right);
            Assert.IsTrue(UseCell(_soil), "옆 칸에서 본 맨흙의 동작 버튼이 거절됐다");

            // 그 호출 안에서 끝난다. 프레임을 넘기지 않고 본다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(_grassAboveCat, PlayerCell, "닿는 칸인데 고양이가 자리를 옮겼다");
            Assert.IsFalse(Mover.IsMoving, "닿는 칸인데 걷기 시작했다");
            AssertFarmTiles(_soil, TilledTileName, null);

            // 도구는 닳지 않는다. 갈고 난 뒤에도 호미가 그 칸에 그대로 있다.
            Assert.AreEqual(HoeItemId, Bag.GetItemId(HoeSlotIndex), "갈았더니 호미가 칸에서 사라졌다");
            Assert.AreEqual(StarterToolCount, Bag.CountOf(HoeItemId), "호미의 수가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_HoeOnVillageSoil_TillsInVillage()
        {
            yield return LoadGameWithFarm(
                true, VillageRegionId, _besideVillageSoil, PlayModeTestHelpers.FarmJson(0), null);
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_villageSoil), "Village 의 닿는 맨흙의 탭이 거절됐다");

            AssertPlot(PlotAt(VillageRegionId, _villageSoil), NoCrop, 0, false);
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _villageSoil), "Village 의 FarmSoil 층");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_SeedOnTilledSoil_PlantsAndUsesOneSeed()
        {
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, NoCrop, 0, Dry));
            SelectItem(CatnipSeedsItemId);

            Assert.IsTrue(TapCell(_soil), "갈린 흙에 씨앗을 쓰는 탭이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, false);
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "씨앗이 하나 줄어야 한다");
            AssertFarmTiles(_soil, TilledTileName, CatnipSeedTileName);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_WateringCanOnPlantedSoil_WatersOnce()
        {
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, CatnipCropId, 0, Dry));
            SelectItem(WateringCanItemId);

            Assert.IsTrue(TapCell(_soil), "심긴 흙에 물을 주는 탭이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _soil), "물 준 흙의 그림");
            Assert.IsFalse(Mover.IsMoving, "닿는 칸에 물을 줬는데 걷기 시작했다");

            // 이미 물 준 칸에는 할 일이 없다. 둘째 탭은 밭일이 아니라 그 칸으로 가는 이동이다 ([정지] 라 걷는 중인 채로 남는다).
            Assert.IsTrue(TapCell(_soil), "할 일이 없는 흙의 탭은 이동으로 받아들여져야 한다");

            Assert.IsTrue(Mover.IsMoving, "둘째 탭이 이동이 되지 않았다");
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);
            Assert.AreEqual(1, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_WateringCanOnTilledEmptySoil_HasNothingToDo()
        {
            // M10c: 갈린 빈 흙에는 씨앗을 들었을 때만 할 일(심기)이 있다. 물은 심은 칸에만 준다 (물 표시는 심어도 남아 결과가 같다).
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, NoCrop, 0, Dry));
            SelectItem(WateringCanItemId);

            Assert.IsFalse(Farm.CanUseAt(_soil), "갈린 빈 흙에 물뿌리개로 할 일이 있다고 답했다");
            Assert.IsTrue(TapCell(_soil), "할 일이 없는 흙의 탭은 이동으로 받아들여져야 한다");

            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            AssertFarmTiles(_soil, TilledTileName, null);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_MatureCropNothingSelected_HarvestsIntoBag()
        {
            yield return LoadFarmFrozen(MatureCatnipPlot());
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 아무것도 고르지 않았다");
            Assert.AreEqual(
                CatnipMatureTileName, FarmTileNameAt(FarmCropsLayerName, _soil), "전제: 불러온 직후 다 자란 작물이 그려져 있다");

            Assert.IsTrue(TapCell(_soil), "다 자란 칸의 탭이 거절됐다");

            // 수확한 칸은 갈린 빈 흙으로 남는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어와야 한다");
            Assert.AreEqual(1, Farm.HarvestedToday);
            AssertFarmTiles(_soil, TilledTileName, null);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_MatureCropWateringCanSelected_HarvestsInsteadOfWatering()
        {
            yield return LoadFarmFrozen(MatureCatnipPlot());
            SelectItem(WateringCanItemId);

            Assert.IsTrue(TapCell(_soil), "다 자란 칸의 탭이 거절됐다");

            // 다 자란 칸은 무엇을 골랐든 수확이다. 물은 주지 않는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어와야 한다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_MatureCropBagFull_KeepsCropAndPublishesInventoryFull()
        {
            yield return LoadGameWithFarm(
                true,
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(0, MatureCatnipPlot()),
                BagWithProduceJson(FullStack));

            // 가방이 가득 차 수확하지 못해도 탭은 받아들여진 것이다.
            Assert.IsTrue(TapCountingInventoryFull(_soil), "다 자란 칸의 탭이 거절됐다");

            Assert.AreEqual(1, _inventoryFullCount, "InventoryFull 은 정확히 한 번 나와야 한다");
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(CatnipCropId, plot.CropId, "가방이 가득 찼는데 작물이 사라졌다");
            Assert.IsTrue(Farm.IsMature(plot), "가방이 가득 찼는데 작물이 다 자란 상태가 아니다");
            Assert.AreEqual(FullStack, Bag.CountOf(CatnipItemId), "가방이 바뀌었다");
            Assert.AreEqual(0, Farm.HarvestedToday);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_MatureCropRoomInStack_AddsToExistingStack()
        {
            yield return LoadGameWithFarm(
                true,
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(0, MatureCatnipPlot()),
                BagWithProduceJson(AlmostFullStack));

            Assert.IsTrue(TapCountingInventoryFull(_soil), "다 자란 칸의 탭이 거절됐다");

            // 빈 칸이 없어도 같은 수확물의 묶음에 자리가 있으면 수확된다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(FullStack, Bag.CountOf(CatnipItemId), "묶음에 하나가 더해져야 한다");
            Assert.AreEqual(0, _inventoryFullCount, "수확됐는데 InventoryFull 이 나왔다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_HoeOnGrass_WalksInsteadOfTilling()
        {
            yield return LoadFarmFrozen();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_grassAboveCat), "풀밭의 탭은 이동으로 받아들여져야 한다");

            Assert.AreEqual(0, Farm.PlotCount, "풀밭이 갈렸다");
            Assert.IsTrue(Mover.IsMoving, "풀밭의 탭이 이동이 되지 않았다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_HoeOnHomeFloor_DoesNotTill()
        {
            yield return LoadGameWithFarm(true, HomeRegionId, _homeEntry, PlayModeTestHelpers.FarmJson(0), null);
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_homeFloor), "실내 바닥의 탭은 이동으로 받아들여져야 한다");

            Assert.AreEqual(0, Farm.PlotCount, "실내 바닥이 갈렸다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_SoilOutOfReach_StopsInReachAndTills()
        {
            yield return LoadFarmWalking();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_soil), "닿지 않는 맨흙까지 가는 탭이 거절됐다");
            Assert.IsFalse(HasFarmPlot(_soil), "닿지 않는 칸인데 걸어가기 전에 갈렸다");

            // 걷기의 시작이나 끝이 아니라 결과(흙이 갈림)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => HasFarmPlot(_soil), "닿는 칸까지 걸어가 S 를 갊");

            // F 에서 S 로 가는 가장 짧은 길은 하나뿐이라 서는 칸을 직접 단언한다. 탭한 칸 위에는 올라서지 않는다.
            Assert.IsFalse(Mover.IsMoving, "밭일을 한 뒤에도 계속 걷는다");
            Assert.AreEqual(_besideSoil, PlayerCell, "처음 닿는 칸(N)에 서야 한다");
            AssertCatAtCenterOf(_besideSoil);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_NothingToDoOnSoil_WalksOntoCell()
        {
            // M10c: 빈손은 맨흙을 간다. 밭일과 무관한 것(낚싯대)을 들면 다 자라지 않은 흙에 할 일이 없다.
            yield return LoadFarmWalking();
            SelectRod();

            Assert.IsTrue(TapCell(_soil), "할 일이 없는 흙의 탭은 이동으로 받아들여져야 한다");

            // 할 일이 없으면 평소의 이동이다. 흙 칸 위까지 걸어 올라선다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _soil, "흙 칸 위에 도착해 멈춤");

            Assert.AreEqual(0, Farm.PlotCount, "낚싯대를 들었는데 밭이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_SeedOnSoilUnderCat_PlantsWithoutWalking()
        {
            // 닿는 칸에는 고양이가 밟고 있는 칸 자신도 든다.
            yield return LoadGameWithFarm(
                true, FarmRegionId, _soil, PlayModeTestHelpers.FarmJson(0, Plot(FarmRegionId, _soil, NoCrop, 0, Dry)), null);
            Assert.AreEqual(_soil, PlayerCell, "전제: 고양이가 갈린 흙 S 위에 있다");
            SelectItem(CatnipSeedsItemId);

            Assert.IsTrue(TapCell(_soil), "밟고 있는 갈린 흙에 씨앗을 쓰는 탭이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, false);
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "씨앗이 하나 줄어야 한다");
            Assert.AreEqual(_soil, PlayerCell, "밟고 있는 칸인데 고양이가 자리를 옮겼다");
            Assert.IsFalse(Mover.IsMoving, "밟고 있는 칸인데 걷기 시작했다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_ThenAcceptedMoveElsewhere_CancelsPendingUse()
        {
            yield return LoadFarmWalking();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_farSoil), "먼 맨흙(T)까지 가는 탭이 거절됐다");

            // 둘째 목적지는 T 에 닿는 풀밭이다. 기다리던 밭일이 지워지지 않으면 도착했을 때 T 가 갈려 이 테스트가 실패한다.
            // (T 에 닿지 않는 칸으로 가면 도착 때의 거리 검사가 대신 막아, 지우는 줄이 빠져도 통과한다.)
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_grassBesideFarSoil), "전제: T 옆의 풀밭은 걸을 수 있다");
            Assert.IsTrue(InReach(_grassBesideFarSoil, _farSoil), "전제: 둘째 목적지가 T 에 닿는다");

            // 같은 프레임의 받아들여진 이동 요청이 걷던 길과 기다리던 밭일을 대체한다.
            Assert.IsTrue(
                Player.RequestMoveTo(World.CurrentRegion.CellToWorld(_grassBesideFarSoil)), "걸을 수 있는 칸인데 요청이 거절됐다");

            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _grassBesideFarSoil, "T 옆의 풀밭에 도착해 멈춤");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(0, Farm.PlotCount, "걷기만 골랐는데 기다리던 밭일이 실행됐다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_ThenRejectedMove_StillActs()
        {
            yield return LoadFarmWalking();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_soil), "닿지 않는 맨흙까지 가는 탭이 거절됐다");

            // 거절된 요청은 걷던 길도 기다리던 밭일도 바꾸지 않는다.
            Assert.IsFalse(
                Player.RequestMoveTo(new Vector3(FarOutsideX, FarOutsideY, 0f)), "갈 수 없는 곳인데 요청이 받아들여졌다");

            yield return PlayModeTestHelpers.WaitUntil(() => HasFarmPlot(_soil), "거절된 탭 뒤에도 걸어가 S 를 갊");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_SelectionChangedToRodBeforeArrival_DoesNothing()
        {
            yield return LoadFarmWalking();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_farSoil), "먼 맨흙(T)까지 가는 탭이 거절됐다");

            // 같은 프레임에 낚싯대로 바꾼다. 무엇을 할지는 도착한 순간의 선택으로 정해진다.
            // M10c: 빈손은 맨흙을 가므로 선택을 푸는 대신 밭일과 무관한 것을 든다.
            SelectRod();

            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && InReach(PlayerCell, _farSoil), "T 에 닿는 칸에 도착해 멈춤");

            // 가장 짧은 길이 둘이라 서는 칸을 직접 단언하지 않는다: 대상에 닿고, 대상 칸이 아니고, 칸의 중심이다.
            Vector2Int stoodAt = PlayerCell;
            Assert.AreNotEqual(_farSoil, stoodAt, "탭한 칸 위에 올라섰다");
            AssertCatAtCenterOf(stoodAt);

            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(0, Farm.PlotCount, "낚싯대로 바꿨는데 도착해서 밭을 갈았다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_InReachWhileWalking_StopsAndActs()
        {
            yield return LoadFarmFrozen();
            SelectItem(HoeItemId);
            Assert.IsTrue(
                Player.RequestMoveTo(World.CurrentRegion.CellToWorld(_distantGrass)), "걸을 수 있는 칸인데 요청이 거절됐다");
            Assert.IsTrue(Mover.IsMoving, "전제: 걷는 중이다");

            Assert.IsTrue(TapCell(_soil), "걷는 중에 닿는 맨흙을 탭했는데 거절됐다");

            // 받아들인 탭이 걷던 길을 대체한다. 닿는 칸이므로 멈추고 그 자리에서 한다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.IsFalse(Mover.IsMoving, "밭일을 했는데 계속 걷는다");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_WhileSleepConfirmOpen_ReturnsFalse()
        {
            yield return LoadFarmFrozen();
            SelectItem(HoeItemId);
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            Assert.IsFalse(TapCell(_soil), "입력이 잠겨 있는데 탭이 받아들여졌다");

            Assert.AreEqual(0, Farm.PlotCount, "입력이 잠겨 있는데 밭이 갈렸다");

            // 열린 패널을 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator RequestTapAt_DuringRegionTransition_ReturnsFalse()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            TapSlot(HoeSlotIndex);
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "전제: 호미를 골랐다");
            Region village = World.CurrentRegion;
            Assert.AreEqual(VillageRegionId, village.Id, "전제: 새 게임은 Village 에서 시작한다");

            // 전환 중에는 지역이 바뀌므로 Village 의 흙(V)의 월드 좌표를 걷기 전에 구해 둔다.
            Vector3 villageSoilPosition = village.CellToWorld(_villageSoil);
            RegionPortal portal = village.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            Assert.IsTrue(Player.RequestMoveTo(portal.transform.position), "포털까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => World.IsTransitioning, "지역 전환 시작");

            // 전환 중임을 확인한 그 프레임에 탭한다.
            Assert.IsFalse(Player.RequestTapAt(villageSoilPosition), "지역 전환 중인데 탭이 받아들여졌다");

            yield return PlayModeTestHelpers.WaitUntil(() => !World.IsTransitioning, "지역 전환이 끝남");
            Assert.AreEqual(0, Farm.PlotCount, "지역 전환 중의 탭이 밭을 갈았다");
        }

        [UnityTest]
        public IEnumerator RegionEntered_AfterLeavingAndReturning_RepaintsPlots()
        {
            yield return LoadFarmFrozen(
                Plot(FarmRegionId, _soil, CarrotCropId, 1, Watered), Plot(FarmRegionId, _secondSoil, NoCrop, 0, Dry));
            Region firstFarm = World.CurrentRegion;

            // 불러온 직후: 지역에 들어간 그 프레임에 그려져 있다. 기록이 없는 흙은 두 층 모두 비어 있다.
            AssertFarmTiles(_soil, WateredTileName, CarrotSproutTileName);
            AssertFarmTiles(_secondSoil, TilledTileName, null);
            AssertFarmTiles(_untouchedSoil, null, null);

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            yield return null;

            // Village 의 같은 좌표는 길이다. 다른 지역의 기록을 지금 지역에 칠하지 않는다.
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsNull(FarmTileNameAt(FarmSoilLayerName, _soil), "Farm 의 기록(S)이 Village 의 FarmSoil 층에 칠해졌다");
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, _secondSoil), "Farm 의 기록(S2)이 Village 의 FarmSoil 층에 칠해졌다");
            Assert.IsNull(FarmTileNameAt(FarmCropsLayerName, _soil), "Farm 의 작물(S)이 Village 의 FarmCrops 층에 칠해졌다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;

            // 새로 띄운 지역 인스턴스에 처음과 같은 그림이 다시 그려진다.
            Assert.AreNotSame(firstFarm, World.CurrentRegion, "전제: Farm 을 새로 띄웠다");
            AssertFarmTiles(_soil, WateredTileName, CarrotSproutTileName);
            AssertFarmTiles(_secondSoil, TilledTileName, null);
            AssertFarmTiles(_untouchedSoil, null, null);
        }

        [UnityTest]
        public IEnumerator RequestTapAt_SecondSoilWhileWalking_ActsOnlyOnSecond()
        {
            yield return LoadFarmWalking();
            SelectItem(HoeItemId);

            Assert.IsTrue(TapCell(_farSoil), "먼 맨흙(T)까지 가는 탭이 거절됐다");

            // 같은 프레임의 둘째 탭. 나중에 받아들인 탭이 앞의 길과 기다리던 칸을 대체한다.
            Assert.IsTrue(TapCell(_soil), "둘째 맨흙(S)까지 가는 탭이 거절됐다");

            yield return PlayModeTestHelpers.WaitUntil(() => HasFarmPlot(_soil), "닿는 칸까지 걸어가 S 를 갊");
            Assert.IsFalse(Mover.IsMoving, "밭일을 한 뒤에도 계속 걷는다");
            Assert.AreEqual(_besideSoil, PlayerCell, "S 에 처음 닿는 칸(N)에 서야 한다");

            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 일감을 줄 세우지 않는다. T 는 갈리지 않았다.
            Assert.AreEqual(1, Farm.PlotCount, "앞의 탭(T)까지 실행됐다");
            Assert.IsFalse(HasFarmPlot(_farSoil), "앞의 탭(T)이 갈렸다");
        }

        // [정지] 로 Farm 을 불러온다: 고양이는 S 에 닿는 풀밭(N), 밭은 받은 기록, 가방은 시작 물품이다.
        private IEnumerator LoadFarmFrozen(params string[] plotJsons)
        {
            return LoadGameWithFarm(true, FarmRegionId, _besideSoil, PlayModeTestHelpers.FarmJson(0, plotJsons), null);
        }

        // [8배속] 으로 Farm 을 불러온다: 고양이는 어느 흙에도 닿지 않는 스폰(F), 밭은 비어 있고 가방은 시작 물품이다.
        private IEnumerator LoadFarmWalking()
        {
            yield return LoadGameWithFarm(false, FarmRegionId, _farSpawn, PlayModeTestHelpers.FarmJson(0), null);
            Time.timeScale = FastTimeScale;
        }

        private static string Plot(string regionId, Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(regionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        // S 에 심긴, 물을 주지 않은 다 자란 Catnip.
        private string MatureCatnipPlot()
        {
            return Plot(FarmRegionId, _soil, CatnipCropId, CatnipDays, Dry);
        }

        // 도구 둘과 씨앗 세 가지 뒤의 세 칸을 수확물로 채운 가방. 그 뒤의 네 칸은 낚싯대라 빈 칸이 없다. Catnip 의 수만 정하고 나머지 둘은 가득 채운다.
        private static string BagWithProduceJson(int catnipCount)
        {
            return PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(HoeItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, catnipCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, FullStack),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, FullStack));
        }

        // InventoryFull 을 세면서 칸을 탭한다. 구독하는 동안 프레임을 넘기지 않으므로 finally 가 반드시 해제한다.
        private bool TapCountingInventoryFull(Vector2Int cell)
        {
            EventBus bus = Services.Get<EventBus>();
            _inventoryFullCount = 0;
            bus.Subscribe<InventoryFull>(OnInventoryFull);
            try
            {
                return TapCell(cell);
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }
        }

        private void OnInventoryFull(InventoryFull message)
        {
            _inventoryFullCount++;
        }

        private bool HasFarmPlot(Vector2Int cell)
        {
            return Farm.TryGetPlot(FarmRegionId, cell, out FarmPlot _);
        }

        private static bool InReach(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y)) <= ReachCells;
        }

        private static void AssertPlot(FarmPlot plot, string cropId, int growthDays, bool isWatered)
        {
            Assert.AreEqual(cropId, plot.CropId, "밭 기록의 작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, "밭 기록의 성장일");
            Assert.AreEqual(isWatered, plot.IsWatered, "밭 기록의 오늘 물 줌");
        }

        // 지금 지역의 밭 그림 두 층에서 그 칸의 타일 이름을 본다. null 이면 그 층의 그 칸이 비어 있어야 한다.
        private void AssertFarmTiles(Vector2Int cell, string soilTileName, string cropTileName)
        {
            Assert.AreEqual(soilTileName, FarmTileNameAt(FarmSoilLayerName, cell), "FarmSoil 층의 타일 " + CellText(cell));
            Assert.AreEqual(cropTileName, FarmTileNameAt(FarmCropsLayerName, cell), "FarmCrops 층의 타일 " + CellText(cell));
            if (cropTileName == null)
            {
                return;
            }

            // 작물은 칸의 가운데에 줄어 그려지고, 흙은 한 칸을 채운다.
            var position = new Vector3Int(cell.x, cell.y, 0);
            Matrix4x4 crop = FarmLayer(FarmCropsLayerName).GetTransformMatrix(position);
            Matrix4x4 soil = FarmLayer(FarmSoilLayerName).GetTransformMatrix(position);
            Assert.AreEqual(CropScale, crop.lossyScale.x, ScaleTolerance, "작물의 가로 배율 " + CellText(cell));
            Assert.AreEqual(CropScale, crop.lossyScale.y, ScaleTolerance, "작물의 세로 배율 " + CellText(cell));
            Assert.AreEqual(Vector4.zero, crop.GetColumn(3) - new Vector4(0f, 0f, 0f, 1f), "작물이 칸의 가운데에서 밀렸다 " + CellText(cell));
            Assert.AreEqual(1f, soil.lossyScale.y, ScaleTolerance, "흙은 한 칸을 채운다 " + CellText(cell));
        }

        private Tilemap FarmLayer(string layerName)
        {
            Transform layer = World.CurrentRegion.transform.Find(GridPathPrefix + layerName);
            Assert.IsNotNull(layer, "지역에 층이 없다: " + layerName);
            Assert.IsTrue(layer.TryGetComponent(out Tilemap tilemap), layerName + " 에 Tilemap 이 없다");
            return tilemap;
        }

        private void AssertCatAtCenterOf(Vector2Int cell)
        {
            Vector3 center = World.CurrentRegion.CellToWorld(cell);
            Vector3 position = Player.transform.position;
            Assert.AreEqual(center.x, position.x, CenterTolerance, "고양이의 x 가 칸의 중심이 아니다 " + CellText(cell));
            Assert.AreEqual(center.y, position.y, CenterTolerance, "고양이의 y 가 칸의 중심이 아니다 " + CellText(cell));
        }

        private static string CellText(Vector2Int cell)
        {
            return "(" + cell.x.ToString(CultureInfo.InvariantCulture) + ", "
                + cell.y.ToString(CultureInfo.InvariantCulture) + ")";
        }
    }
}
