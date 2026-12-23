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
    /// 동작 한 번이 밭에 닿는 경로(UseCell → 동작 버튼 → UseAt → 밭 기록 → 타일)를 Game 씬에서 확인한다. 입력 기기를 쓰지 않는다.
    /// 밭과 가방의 처음 상태는 저장을 심어 만든다. 밭일은 걷지 않으므로 [정지] 에서 본다.
    /// </summary>
    public sealed class FarmingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";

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

        // Farm 의 흙 전체 (6칸 × 3줄, 왼쪽 아래와 오른쪽 위)와 화면 좌표 비교의 오차.
        private static readonly Vector2Int SoilMin = new Vector2Int(5, 10);
        private static readonly Vector2Int SoilMax = new Vector2Int(10, 12);
        private const float ScreenPixelTolerance = 1f;

        // 밭 카메라 경계 넘기 (M10d S7): 다섯 칸을 0.05 칸씩. 한 걸음에 카메라는 고양이 걸음의 4 배까지 (치우침이 1.5 칸에 걸쳐 약 3 칸 풀리면 걸음의 3 배 안팎).
        private const int EdgeWalkCells = 5;
        private const float EdgeStepCells = 0.05f;
        private const float MaxEdgeStepRatio = 4f;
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
        public IEnumerator UseCell_SeedOnBareSoilInReach_TillsWithoutWalking()
        {
            // M11 S6: 호미 대신 씨앗을 든다. 맨흙은 무엇을 들었든 갈기이고, "갈기는 든 것을 쓰지 않는다"를 씨앗으로 본다.
            yield return LoadFarmFrozen();
            SelectItem(CatnipSeedsItemId);
            int seedSlot = Bag.SelectedIndex;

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

            // 갈기는 든 것을 쓰지 않는다. 갈고 난 뒤에도 씨앗이 그 칸에 그대로 있다 (심기는 갈린 흙에서만).
            Assert.AreEqual(CatnipSeedsItemId, Bag.GetItemId(seedSlot), "갈았더니 씨앗이 칸에서 사라졌다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "갈았더니 씨앗의 수가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator UseCell_EmptyHandOnVillageSoil_TillsInVillage()
        {
            // M11 S6: 호미 대신 빈손이다. 빈손도 맨흙을 간다 (M10c). 지키는 것은 Village 의 흙도 밭이라는 것이다.
            yield return LoadGameWithFarm(
                true, VillageRegionId, _besideVillageSoil, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            Assert.IsTrue(UseCell(_villageSoil), "Village 의 닿는 맨흙의 동작이 거절됐다");

            AssertPlot(PlotAt(VillageRegionId, _villageSoil), NoCrop, 0, false);
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _villageSoil), "Village 의 FarmSoil 층");
        }

        [UnityTest]
        public IEnumerator UseCell_SeedOnTilledSoil_PlantsAndUsesOneSeed()
        {
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, NoCrop, 0, Dry));
            SelectItem(CatnipSeedsItemId);

            Assert.IsTrue(UseCell(_soil), "갈린 흙에 씨앗을 쓰는 동작이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, false);
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "씨앗이 하나 줄어야 한다");
            AssertFarmTiles(_soil, TilledTileName, CatnipSeedTileName);
        }

        [UnityTest]
        public IEnumerator UseCell_EmptyHandOnPlantedSoil_WatersOnce()
        {
            // M11 S6: 물뿌리개 대신 빈손이다. 심고 마른 칸의 동작은 든 것과 무관하게 물이고, 지키는 것은 한 번만 준다는 것이다.
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, CatnipCropId, 0, Dry));
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            Assert.IsTrue(UseCell(_soil), "심긴 흙에 물을 주는 동작이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _soil), "물 준 흙의 그림");
            Assert.IsFalse(Mover.IsMoving, "닿는 칸에 물을 줬는데 걷기 시작했다");

            // 이미 물 준 칸에는 할 일이 없다. 둘째 동작은 아무 일도 하지 않는다.
            Assert.IsFalse(UseCell(_soil), "이미 물 준 흙에 할 일이 있다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);
            Assert.AreEqual(1, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator UseCell_EmptyHandOnTilledEmptySoil_OnlyOffersSeed()
        {
            // M10c: 갈린 빈 흙에는 씨앗을 들었을 때만 할 일(심기)이 있다. 물은 심은 칸에만 준다 (물 표시는 심어도 남아 결과가 같다).
            // M11 S6: 물뿌리개 대신 빈손이다. 빈 흙에 물만 주는 일이 없다는 것은 든 것과 무관하다.
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, NoCrop, 0, Dry));
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            // M10f S1: 밭의 할 일은 여전히 없고, 버튼은 씨앗 고르기다. 눌러도 밭은 그대로다.
            Assert.IsFalse(Farm.CanUseAt(_soil), "갈린 빈 흙에 빈손으로 할 일이 있다고 답했다");
            Assert.IsTrue(UseCell(_soil), "가방에 씨앗이 있는데 씨앗 고르기가 없다");
            Assert.AreEqual(ActionKind.PickSeed, Player.PickOffer().Kind);

            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            AssertFarmTiles(_soil, TilledTileName, null);
        }

        [UnityTest]
        public IEnumerator UseCell_MatureCropNothingSelected_HarvestsIntoBag()
        {
            yield return LoadFarmFrozen(MatureCatnipPlot());
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 아무것도 고르지 않았다");
            Assert.AreEqual(
                CatnipMatureTileName, FarmTileNameAt(FarmCropsLayerName, _soil), "전제: 불러온 직후 다 자란 작물이 그려져 있다");

            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");

            // 수확한 칸은 갈린 빈 흙으로 남는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어와야 한다");
            Assert.AreEqual(1, Farm.HarvestedToday);
            AssertFarmTiles(_soil, TilledTileName, null);
        }

        [UnityTest]
        public IEnumerator UseCell_MatureCropSeedSelected_HarvestsInsteadOfPlanting()
        {
            // M11 S6: 물뿌리개 대신 씨앗을 든다. 다른 일(심기)을 할 수 있는 손이어도 다 자란 칸은 수확이 먼저라는 것을 지킨다.
            yield return LoadFarmFrozen(MatureCatnipPlot());
            SelectItem(CatnipSeedsItemId);

            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");

            // 다 자란 칸은 무엇을 골랐든 수확이다. 물을 주거나 심지 않는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어와야 한다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "수확한 칸에 씨앗을 심었다");
        }

        [UnityTest]
        public IEnumerator UseCell_MatureCropBagFull_KeepsCropAndPublishesInventoryFull()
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
        public IEnumerator UseCell_MatureCropRoomInStack_AddsToExistingStack()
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
        public IEnumerator UseCell_EmptyHandOnGrass_WalksInsteadOfTilling()
        {
            // M11 S6: 호미 대신 빈손이다. 빈손도 맨흙을 가는 손이라 "풀밭은 갈리지 않는다"를 같게 지킨다.
            yield return LoadFarmFrozen();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            Assert.IsFalse(UseCell(_grassAboveCat), "풀밭에 할 일이 있다");

            Assert.AreEqual(0, Farm.PlotCount, "풀밭이 갈렸다");
        }

        [UnityTest]
        public IEnumerator UseCell_EmptyHandOnHomeFloor_DoesNotTill()
        {
            // M11 S6: 호미 대신 빈손이다. 빈손도 맨흙을 가는 손이라 "실내 바닥은 갈리지 않는다"를 같게 지킨다.
            yield return LoadGameWithFarm(true, HomeRegionId, _homeEntry, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            Assert.IsFalse(UseCell(_homeFloor), "실내 바닥에 할 일이 있다");

            Assert.AreEqual(0, Farm.PlotCount, "실내 바닥이 갈렸다");
        }

        [UnityTest]
        public IEnumerator UseCell_RodOnBareSoil_TillsThenOnlyOffersSeed()
        {
            // M11 S7 (§9 171): 밭일은 손에 든 것과 무관하게 흙 상태로 정해진다. 밭일과 무관한 것(낚싯대)을 들어도 맨흙은 갈린다.
            // (M10c 부터 S6 까지는 낚싯대를 들면 흙에 할 일이 없었다. 그 규칙을 지키던 UseCell_NothingToDoOnSoil_WalksOntoCell 을 바꿨다.)
            yield return LoadFarmFrozen();
            SelectRod();
            StandFacing(_grassAboveCat, Vector2Int.right);

            Assert.IsTrue(UseCell(_soil), "낚싯대를 든 채 본 맨흙이 갈리지 않았다");

            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            AssertFarmTiles(_soil, TilledTileName, null);
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Bag.GetItemId(Bag.SelectedIndex), "갈았더니 든 것이 바뀌었다");

            // 갈린 빈 흙의 할 일은 심기뿐이고 심기는 씨앗을 든 때만이다. 낚싯대로는 할 일이 없다.
            // M10f S1: 버튼은 씨앗 고르기다. 눌러도 밭은 그대로다.
            Assert.IsFalse(Farm.CanUseAt(_soil), "갈린 빈 흙에 낚싯대로 할 일이 있다고 답했다");
            Assert.IsTrue(UseCell(_soil), "가방에 씨앗이 있는데 씨앗 고르기가 없다");
            Assert.AreEqual(ActionKind.PickSeed, Player.PickOffer().Kind);
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            Assert.AreEqual(1, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator UseCell_RodOnPlantedDrySoil_Waters()
        {
            // M11 S7 (§9 171): 심고 마른 칸의 물도 든 것과 무관하다.
            yield return LoadFarmFrozen(Plot(FarmRegionId, _soil, CatnipCropId, 0, Dry));
            SelectRod();

            Assert.IsTrue(UseCell(_soil), "낚싯대를 든 채 심긴 마른 흙에 물을 주지 못했다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _soil), "물 준 흙의 그림");
        }

        [UnityTest]
        public IEnumerator UseCell_SeedOnSoilUnderCat_PlantsWithoutWalking()
        {
            // 닿는 칸에는 고양이가 밟고 있는 칸 자신도 든다.
            yield return LoadGameWithFarm(
                true, FarmRegionId, _soil, PlayModeTestHelpers.FarmJson(0, Plot(FarmRegionId, _soil, NoCrop, 0, Dry)), null);
            Assert.AreEqual(_soil, PlayerCell, "전제: 고양이가 갈린 흙 S 위에 있다");
            SelectItem(CatnipSeedsItemId);

            Assert.IsTrue(UseCell(_soil), "밟고 있는 갈린 흙에 씨앗을 쓰는 동작이 거절됐다");

            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, false);
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "씨앗이 하나 줄어야 한다");
            Assert.AreEqual(_soil, PlayerCell, "밟고 있는 칸인데 고양이가 자리를 옮겼다");
            Assert.IsFalse(Mover.IsMoving, "밟고 있는 칸인데 걷기 시작했다");
        }

        [UnityTest]
        public IEnumerator UseCell_WhileSleepConfirmOpen_ReturnsFalse()
        {
            // M11 S6: 호미를 고르지 않는다. 빈손도 맨흙을 가니 잠긴 입력이 갈기를 막는지 그대로 본다.
            yield return LoadFarmFrozen();
            Assert.IsTrue(Farm.CanUseAt(_soil), "전제: 잠기지 않았으면 그 흙을 갈 수 있다");
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            Assert.IsFalse(UseCell(_soil), "입력이 잠겨 있는데 동작이 받아들여졌다");

            Assert.AreEqual(0, Farm.PlotCount, "입력이 잠겨 있는데 밭이 갈렸다");

            // 열린 패널을 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator UseCell_DuringRegionTransition_ReturnsFalse()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;

            // M11 S6: 호미를 고르지 않는다. 빈손도 맨흙을 가니 전환 중의 탭이 갈기를 막는지 그대로 본다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Region village = World.CurrentRegion;
            Assert.AreEqual(VillageRegionId, village.Id, "전제: 새 게임은 Village 에서 시작한다");

            RegionPortal portal = village.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            yield return WalkToCell(village.WorldToCell(portal.transform.position), false);
            Assert.IsTrue(World.IsTransitioning, "지역 전환 시작");

            // 전환 중임을 확인한 그 프레임에 동작한다.
            Assert.IsFalse(UseCell(_villageSoil), "지역 전환 중인데 동작이 받아들여졌다");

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

        // 낚싯대 둘과 씨앗 세 가지 뒤의 세 칸을 수확물로 채운 가방. 그 뒤의 네 칸도 낚싯대라 빈 칸이 없다. Catnip 의 수만 정하고 나머지 둘은 가득 채운다.
        // M11 S6: 앞 두 칸은 호미·물뿌리개 대신 낚싯대다. 가방이 가득 찼다는 것만 쓰는 채움이다.
        private static string BagWithProduceJson(int catnipCount)
        {
            return PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, StarterToolCount),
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
                return UseCell(cell);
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

        [UnityTest]
        public IEnumerator Camera_BesideSoil_ShowsWholeSoilBetweenHudBands()
        {
            // 흙 (5, 10)–(10, 12) 의 왼쪽 아래 (4, 9) 에 선다 (M10d S5 에서 FarmTouchTests 를 지우며 옮겼다).
            var besideSoil = new Vector2Int(4, 9);
            yield return LoadGameWithFarm(false, FarmRegionId, besideSoil, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(besideSoil, PlayerCell, "전제: 고양이가 흙에 닿는 칸에 있다");
            yield return null;

            // 흙에 가까이 서면 흙 전체가 위 HUD 띠 아래, 아래 띠 위에 들어오고 고양이도 화면 안이다 (M10c R1).
            var settings = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.GameSettings>();
            Camera camera = Camera.main;
            Region region = World.CurrentRegion;
            Vector3 half = (region.CellToWorld(SoilMin + Vector2Int.one) - region.CellToWorld(SoilMin)) * 0.5f;
            half.z = 0f;
            float top = float.MinValue;
            float bottom = float.MaxValue;
            float left = float.MaxValue;
            float right = float.MinValue;
            for (int y = SoilMin.y; y <= SoilMax.y; y++)
            {
                for (int x = SoilMin.x; x <= SoilMax.x; x++)
                {
                    Vector3 center = region.CellToWorld(new Vector2Int(x, y));
                    Vector3 high = camera.WorldToScreenPoint(center + half);
                    Vector3 low = camera.WorldToScreenPoint(center - half);
                    top = Mathf.Max(top, high.y);
                    right = Mathf.Max(right, high.x);
                    bottom = Mathf.Min(bottom, low.y);
                    left = Mathf.Min(left, low.x);
                }
            }

            Assert.LessOrEqual(top, Screen.height * (1f - settings.CameraTopInset) + ScreenPixelTolerance, "흙의 윗변이 위 HUD 띠 밑에 숨는다");
            Assert.GreaterOrEqual(bottom, Screen.height * settings.CameraBottomInset - ScreenPixelTolerance, "흙의 아랫변이 아래 띠 밑에 숨는다");
            Assert.GreaterOrEqual(left, -ScreenPixelTolerance, "흙의 왼쪽이 화면 밖이다");
            Assert.LessOrEqual(right, Screen.width + ScreenPixelTolerance, "흙의 오른쪽이 화면 밖이다");
            Vector3 cat = camera.WorldToScreenPoint(Player.transform.position);
            Assert.IsTrue(cat.x > 0f && cat.x < Screen.width && cat.y > 0f && cat.y < Screen.height, "고양이가 화면 밖이다");
        }

        [UnityTest]
        public IEnumerator Camera_WalkingAcrossFarmRangeEdge_MovesWithoutJump()
        {
            // 흙 (5, 10)–(10, 12) 아래 (7, 9) 에서 곧장 아래로 다섯 칸: 흙에서 3칸(FarmCameraRange)의 경계를 넘어 치우침이 없어지는 데까지 (M10d S7).
            var start = new Vector2Int(7, 9);
            yield return LoadGameWithFarm(true, FarmRegionId, start, PlayModeTestHelpers.FarmJson(0), null);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow, "카메라 따라가기가 없다");
            Region region = World.CurrentRegion;
            Vector3 from = region.CellToWorld(start);
            Vector3 to = region.CellToWorld(start + Vector2Int.down * EdgeWalkCells);

            // 고양이를 조금씩 옮기며 카메라가 원하는 자리(보간 없이)를 잰다. 한 걸음에 카메라가 고양이보다 크게 움직인 몫이 튐이다.
            int steps = Mathf.RoundToInt(EdgeWalkCells / EdgeStepCells);
            Player.transform.position = from;
            follow.SnapToTarget();
            Vector3 previous = follow.transform.position;
            float leanAtStart = previous.y - from.y;
            float largest = 0f;
            for (int i = 1; i <= steps; i++)
            {
                Player.transform.position = Vector3.Lerp(from, to, (float)i / steps);
                follow.SnapToTarget();
                Vector3 now = follow.transform.position;
                largest = Mathf.Max(largest, (now - previous).magnitude);
                previous = now;
            }

            float leanAtEnd = previous.y - to.y;
            Assert.Greater(leanAtStart - leanAtEnd, EdgeStepCells * MaxEdgeStepRatio, "전제: 흙 가까이에서는 카메라가 흙 쪽으로 치우치고 멀어지면 풀린다");
            Assert.LessOrEqual(largest, EdgeStepCells * MaxEdgeStepRatio, "경계를 넘는 걸음에서 카메라의 원하는 자리가 튄다");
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
