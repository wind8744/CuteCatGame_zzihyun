using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 창을 여는 대상은 탭한 그 프레임에 창이 열리고, 고양이는 창 뒤에서 옆 칸까지 걸어가 대상을 보는지 본다 (M10c S2).
    /// 몸으로 하는 대상은 지금처럼 걸어가서 하고, 창 뒤의 걷기는 포털에서 끝나지 않고, 다른 흐름은 걷기를 멈춘다.
    /// 탭은 화면 탭과 같은 경로(RequestTapAt)로 준다.
    /// </summary>
    public sealed class OpenOnTapTests : SceneTestBase
    {
        // 선분의 가운데쯤에서 탭하려고 기다리는 거리 (칸에 대한 비율).
        private const float MidSegmentMin = 0.25f;
        private const float MidSegmentMax = 0.75f;

        // 선 뒤에 지역이 바뀌지 않는지, 걷기가 다시 시작되지 않는지 더 보는 실제 시간.
        private const float SettleSeconds = 0.5f;

        // 다른 흐름을 시험하려고 걷게 하는 거리 (칸).
        private const int LongWalkCells = 4;
        private const int MaxScanCells = 12;

        private const string FarmRegionId = "Farm";
        private const string CarrotItemId = "Carrot";
        private const int OneCarrot = 1;
        private const int NothingHarvested = 0;

        // Mochi 의 아침 칸과, 거기서 세 칸 오른쪽, 길에서 처음 닿는 칸 (ResidentInputTests 와 같다).
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _farFromMochi = new Vector2Int(11, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        // 창을 닫은 뒤 탭해 볼 풀밭 (ResidentInputTests 의 것).
        private readonly Vector2Int _grass = new Vector2Int(4, 14);

        // Farm 의 집 문 앞과 출하 상자 (EconomyInputTests 와 같다).
        private readonly Vector2Int _fromHome = new Vector2Int(22, 2);
        private readonly Vector2Int _bin = new Vector2Int(24, 4);

        private static readonly Vector2Int[] s_directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
        };

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TapSeedShop_FromFar_OpensThatFrameAndCatArrivesBeside()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Region region = World.CurrentRegion;
            SeedShop shop = region.GetComponentInChildren<SeedShop>();
            Assert.IsNotNull(shop, "시작 지역에 씨앗 가게가 없다");
            Vector2Int shopCell = region.WorldToCell(shop.transform.position);
            Assert.IsFalse(TapPathPlanner.InReach(PlayerCell, shopCell, TapPathPlanner.InteractRange), "전제: 가게가 닿지 않는 곳에 있다");

            Assert.IsTrue(TapCell(shopCell), "가게 탭이 받아들여지지 않았다");

            // 같은 호출 안에서 창이 떴다. 고양이는 창 뒤에서 걷는다.
            Assert.IsTrue(Shop.IsOpen, "가게를 탭한 그 프레임에 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "창이 떴는데 흐름이 아니다");
            Assert.IsFalse(Player.enabled, "창이 떴는데 입력이 잠기지 않았다");
            Assert.IsTrue(Mover.IsMoving, "창 뒤에서 고양이가 가게 쪽으로 걷지 않는다");

            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 가게 옆에 도착함");
            Assert.IsTrue(Shop.IsOpen, "걷는 동안 창이 닫혔다");
            Assert.IsTrue(TapPathPlanner.InReach(PlayerCell, shopCell, TapPathPlanner.InteractRange), "가게 옆 칸에 서지 않았다");
            AssertFacing(shop.transform.position, "도착한 고양이가 가게를 보지 않는다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator TapResident_FromFar_OpensThatFrameAndBothFaceEachOther()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_farFromMochi);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");
            CatMover mochi = ResidentOf(MochiId).GetComponent<CatMover>();

            Assert.IsTrue(TapCell(_mochiMorning), "주민 탭이 받아들여지지 않았다");

            Assert.IsTrue(DialoguePanel.IsOpen, "주민을 탭한 그 프레임에 대사 창이 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "대화가 그 프레임에 일어나지 않았다");
            Assert.IsTrue(Mover.IsMoving, "창 뒤에서 고양이가 주민 쪽으로 걷지 않는다");
            Assert.IsFalse(mochi.IsFacingLeft, "주민이 오른쪽의 고양이 쪽으로 돌지 않았다");

            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 주민 옆에 도착함");
            Assert.IsTrue(DialoguePanel.IsOpen, "걷는 동안 대사 창이 닫혔다");
            Assert.AreEqual(_rightOfMochi, PlayerCell, "주민 옆 칸에 서야 한다");
            Assert.IsTrue(Mover.IsFacingLeft, "도착한 고양이가 왼쪽의 주민을 보지 않는다");
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "대화 중에 주민이 자리를 떴다");

            // 창이 닫힌 뒤의 탭은 평소대로 걷는다.
            yield return CloseDialogue();
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 잠긴 채다");
            Assert.IsTrue(TapCell(_grass), "창을 닫은 뒤의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving && PlayerCell == _grass, "창을 닫은 뒤 탭한 칸으로 걸어감");
        }

        [UnityTest]
        public IEnumerator TapStove_InHome_OpensThatFrame()
        {
            yield return LoadKitchen(false, null);
            Time.timeScale = FastTimeScale;
            Stove stove = World.CurrentRegion.GetComponentInChildren<Stove>();
            Assert.IsNotNull(stove, "집에 화덕이 없다");

            Assert.IsTrue(TapCell(World.CurrentRegion.WorldToCell(stove.transform.position)), "화덕 탭이 받아들여지지 않았다");

            Assert.IsTrue(Kitchen.IsOpen, "화덕을 탭한 그 프레임에 요리 창이 뜨지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 선다");
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator TapBed_StillWalksThenAsks()
        {
            yield return LoadKitchen(false, null);
            Time.timeScale = FastTimeScale;
            Bed bed = World.CurrentRegion.GetComponentInChildren<Bed>();
            Assert.IsNotNull(bed, "집에 침대가 없다");
            Vector2Int bedCell = World.CurrentRegion.WorldToCell(bed.transform.position);
            Assert.IsFalse(TapPathPlanner.InReach(PlayerCell, bedCell, TapPathPlanner.InteractRange), "전제: 침대가 닿지 않는 곳에 있다");

            Assert.IsTrue(TapCell(bedCell), "침대 탭이 받아들여지지 않았다");

            // 몸으로 하는 대상은 그 프레임에 묻지 않고 걸어간다.
            Assert.IsFalse(SleepConfirm.IsOpen, "침대를 탭한 그 프레임에 잠자기 확인이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "침대를 탭한 그 프레임에 흐름이 시작됐다");
            Assert.IsTrue(Mover.IsMoving, "침대 쪽으로 걷지 않는다");

            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "걸어가서 침대 옆에 도착해 잠자기 확인이 뜸");
            Assert.IsTrue(TapPathPlanner.InReach(PlayerCell, bedCell, TapPathPlanner.InteractRange), "침대 옆 칸에서 물어야 한다");

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 눌러 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator TapShippingBin_StillWalksThenShips()
        {
            Vector2Int bin = _bin;
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, OneCarrot));
            yield return LoadGameWithEconomy(
                false, FarmRegionId, _fromHome, PlayModeTestHelpers.FarmJson(NothingHarvested), bag, null);
            Time.timeScale = FastTimeScale;
            Assert.IsFalse(TapPathPlanner.InReach(PlayerCell, bin, TapPathPlanner.InteractRange), "전제: 상자가 닿지 않는 곳에 있다");

            Assert.IsTrue(TapCell(bin), "상자 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Economy.ShippedCount, "상자를 탭한 그 프레임에 출하했다");
            Assert.IsTrue(Mover.IsMoving, "상자 쪽으로 걷지 않는다");
            yield return PlayModeTestHelpers.WaitUntil(() => Economy.ShippedCount == OneCarrot, "걸어가서 상자 옆에 도착해 출하함");
        }

        [UnityTest]
        public IEnumerator TapResidentBesideDoor_WhileWalkingIntoDoor_DoesNotLeaveBehindWindow()
        {
            yield return LoadGame();
            Time.timeScale = 1f;
            Region village = World.CurrentRegion;
            FindDoorSetup(village, out Vector2Int door, out Vector2Int before, out Vector2Int beside);

            // 문 옆에 Mochi 를 세우고, 고양이는 문 앞에서 문 칸으로 걷게 한다.
            ResidentOf(MochiId).Place(village.CellToWorld(beside), true);
            StandAt(before);
            Assert.IsTrue(Player.RequestMoveTo(village.CellToWorld(door)), "전제: 문으로 걷지 않는다");
            Vector3 from = default;
            Vector3 to = default;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Mover.TryGetSegment(out from, out to) && village.WorldToCell(to) == door && IsMidSegment(from, to),
                "문 칸으로 가는 칸 사이에 들어섬");

            // 문 칸에서 이미 주민에게 닿는다. 그대로 두면 창 뒤의 걸음이 문 칸에서 끝나 지역이 바뀐다.
            Assert.IsTrue(TapCell(beside), "주민 탭이 받아들여지지 않았다");
            Assert.IsTrue(DialoguePanel.IsOpen, "주민을 탭한 그 프레임에 대사 창이 뜨지 않았다");

            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 선다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);

            Assert.AreSame(village, World.CurrentRegion, "창 뒤에서 문을 넘어 지역이 바뀌었다");
            Assert.IsFalse(World.IsTransitioning, "창 뒤에서 전환이 시작됐다");
            Assert.AreNotEqual(door, PlayerCell, "창 뒤에서 문 칸에 섰다");
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 닫혔다");

            yield return CloseDialogue();
            Assert.AreSame(village, World.CurrentRegion, "창을 닫은 뒤 지역이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Sleep_WhileWalking_StillStopsWalk()
        {
            yield return LoadGame();
            Time.timeScale = 1f;
            Vector2Int direction = FindOpenDirection(World.CurrentRegion, PlayerCell, LongWalkCells);
            Assert.IsTrue(TapCell(PlayerCell + direction * LongWalkCells), "전제: 걷지 않는다");
            yield return null;
            Assert.IsTrue(Mover.IsMoving, "전제: 걷는다");

            RequestSleep(false);

            Assert.IsTrue(SleepConfirm.IsOpen, "잠자기 확인이 뜨지 않았다");
            Assert.IsFalse(Mover.IsMoving, "잠자기 확인이 떴는데 고양이가 걷는다");
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 눌러 흐름이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
            Assert.IsFalse(Mover.IsMoving, "흐름이 끝난 뒤 멈췄던 걷기가 되살아났다");
        }

        [UnityTest]
        public IEnumerator WindowRequested_WhileWalkingElsewhere_StopsWalk()
        {
            yield return LoadGame();
            Time.timeScale = 1f;
            Vector2Int direction = FindOpenDirection(World.CurrentRegion, PlayerCell, LongWalkCells);
            Assert.IsTrue(TapCell(PlayerCell + direction * LongWalkCells), "전제: 걷지 않는다");
            yield return null;
            Assert.IsTrue(Mover.IsMoving, "전제: 걷는다");

            // 창을 연 대상 옆으로 가는 길이 아니면 창의 잠금도 지금처럼 걷기를 멈춘다 (그 길은 포털에서 끝날 수 있다).
            RequestShop();

            Assert.IsTrue(Shop.IsOpen, "가게 창이 뜨지 않았다");
            Assert.IsFalse(Mover.IsMoving, "탭한 대상의 창이 아닌데 창 뒤에서 걷는다");
            yield return CloseShop();
        }

        // 고양이 그림이 그 점 쪽(왼쪽이나 오른쪽)을 보는지 본다. 바로 위나 아래면 볼 것이 없다.
        private void AssertFacing(Vector3 point, string message)
        {
            float dx = point.x - Player.transform.position.x;
            if (Mathf.Approximately(dx, 0f))
            {
                return;
            }

            Assert.AreEqual(dx < 0f, Mover.IsFacingLeft, message);
        }

        private bool IsMidSegment(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            float walked = Vector3.Distance(from, Player.transform.position);
            return length > 0f && walked > length * MidSegmentMin && walked < length * MidSegmentMax;
        }

        // 문 칸, 그 문으로 곧게 들어서는 앞 칸, 문 칸에 닿는 다른 걸을 수 있는 칸(주민 자리)을 찾는다. 둘 다 문이 아니다.
        private static void FindDoorSetup(Region region, out Vector2Int door, out Vector2Int before, out Vector2Int beside)
        {
            WalkGrid grid = region.WalkGrid;
            RegionPortal[] portals = region.GetComponentsInChildren<RegionPortal>();
            for (int p = 0; p < portals.Length; p++)
            {
                door = region.WorldToCell(portals[p].transform.position);
                if (!grid.IsWalkable(door))
                {
                    continue;
                }

                for (int d = 0; d < s_directions.Length; d++)
                {
                    before = door + s_directions[d];
                    if (!IsPlainWalkable(region, before))
                    {
                        continue;
                    }

                    for (int dy = -TapPathPlanner.InteractRange; dy <= TapPathPlanner.InteractRange; dy++)
                    {
                        for (int dx = -TapPathPlanner.InteractRange; dx <= TapPathPlanner.InteractRange; dx++)
                        {
                            beside = door + new Vector2Int(dx, dy);
                            if (beside != door && beside != before && IsPlainWalkable(region, beside))
                            {
                                return;
                            }
                        }
                    }
                }
            }

            door = default;
            before = default;
            beside = default;
            Assert.Fail("전제: 문 앞과 문 옆이 둘 다 걸을 수 있는 문이 없다");
        }

        private static bool IsPlainWalkable(Region region, Vector2Int cell)
        {
            return region.WalkGrid.IsWalkable(cell) && !region.TryGetPortalAt(cell, out RegionPortal _);
        }

        // 막히지 않은 칸이 가장 길게 이어진 방향. 그 길이가 required 보다 짧으면 실패한다.
        private static Vector2Int FindOpenDirection(Region region, Vector2Int start, int required)
        {
            Vector2Int best = Vector2Int.zero;
            int bestCount = -1;
            for (int d = 0; d < s_directions.Length; d++)
            {
                int count = 0;
                while (count < MaxScanCells && IsPlainWalkable(region, start + s_directions[d] * (count + 1)))
                {
                    count++;
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    best = s_directions[d];
                }
            }

            Assert.GreaterOrEqual(bestCount, required, "전제: 시작 칸에서 곧게 걸을 수 있는 방향이 없다");
            return best;
        }
    }
}
