using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 조종 걸음의 확정 (M10d S1): 키보드 Move(WASD·방향키)가 조이스틱과 같은 길로 걷는다, 바라보는 방향 넷과 히스테리시스,
    /// 낚시 중 잠깐 민 스틱은 줄을 거두지 않는다, 주민은 지나가는 고양이에게 비키지 않고 멈춰 선 고양이에게 비킨다, 조종하는 동안은 칸을 예약하지 않는다,
    /// 앞 칸에 놓은 가구에 걸친 몸은 선 칸 안으로 밀린다, 카메라가 걷는 고양이를 화면 안에 두고 튀지 않는다, 조종 한 프레임은 할당이 없다.
    /// </summary>
    public sealed class SteerWalkTests : SteerTestBase
    {
        private const string FarmRegionId = "Farm";
        private const int OpenRunCells = 4;

        // 바라보는 방향의 히스테리시스(10°) 안의 대각선과 밖의 입력.
        private static readonly Vector2 Diagonal = new Vector2(1f, 1f);
        private static readonly Vector2 MostlyUp = new Vector2(0.4f, 1f);

        // 낚시: Farm 의 물가 (19, 10) 와 바로 위의 물 칸. 스틱은 물에서 멀어지는 아래로 민다.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);
        private const int BriefStickFrames = 2;
        private const float LongStickSeconds = 0.6f;

        // Village 의 Mochi (아침 칸 (8, 16)) 와 그 왼쪽·오른쪽 칸.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _leftOfMochi = new Vector2Int(7, 16);
        private const float PassedX = 9.5f;
        private const float OnMochiX = 8.45f;

        // 멈춘 뒤 아직 차지하지 않은 동안 (ControlSettings 의 0.3 초보다 짧다)과 비키기를 기다리는 게임 시간 (초).
        private const float BeforeClaimSeconds = 0.15f;
        private const float SettleSeconds = 3f;

        // 집의 가운데 칸과 그 오른쪽. 몸은 오른쪽 칸에 0.15 칸 걸친 자리에 둔다.
        private readonly Vector2Int _homeCenter = new Vector2Int(3, 3);
        private readonly Vector2Int _rightOfHomeCenter = new Vector2Int(4, 3);
        private const float OverlapOffset = 0.35f;
        private const int ChairCount = 2;
        private const int BaseDecorLevel = 0;

        // 카메라: 걷는 동안 고양이가 화면 안쪽(가장자리 10% 밖이 아님)에 있고, 한 프레임에 카메라가 반 칸 넘게 튀지 않는다.
        private const float WatchCameraSeconds = 1f;
        private const float ViewportMargin = 0.1f;
        private const float MaxCameraStepPerFrame = 0.5f;

        // 할당 검사에서 한 번에 부르는 조종 프레임 수.
        private const int MeasuredSteerCalls = 3;

        [UnityTest]
        public IEnumerator Keyboard_WasdAndArrowKeys_WalkLikeTheStick()
        {
            yield return LoadGame();
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);

            Vector2 start = BodyPosition;
            HoldKeys(LetterKey(direction));
            yield return PlayModeTestHelpers.WaitUntil(
                () => (BodyPosition - start).magnitude > WalkedCells, "WASD 로 걷기 시작함");
            Vector2 walked = BodyPosition - start;
            Assert.Greater(Vector2.Dot(walked, direction), WalkedCells, "누른 키 쪽으로 걸었다");
            Assert.AreEqual((Vector2Int)direction, Player.Facing, "누른 키 쪽을 본다");
            Assert.IsTrue(Mover.IsMoving, "누른 동안 걷는 중이다");

            HoldKeys();
            yield return null;
            yield return null;
            Vector2 stoppedAt = BodyPosition;
            yield return null;
            Assert.AreEqual(0f, (BodyPosition - stoppedAt).magnitude, StillTolerance, "떼면 선다");

            // 돌아오는 쪽을 방향키로.
            Vector2 back = BodyPosition;
            HoldKeys(ArrowKey(-direction));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector2.Dot(BodyPosition - back, -(Vector2)direction) > WalkedCells, "방향키로 되돌아 걸음");
            HoldKeys();
        }

        [UnityTest]
        public IEnumerator Facing_DiagonalWithinHysteresis_KeepsAxisThenTurnsPastIt()
        {
            yield return LoadGame();
            Player.Steer(Vector2.zero);
            Player.Steer(Vector2.right);
            Assert.AreEqual(Vector2Int.right, Player.Facing);

            Player.Steer(Diagonal);
            Assert.AreEqual(Vector2Int.right, Player.Facing, "대각선은 지금 방향을 붙든다 (깜빡이지 않는다)");

            Player.Steer(MostlyUp);
            Assert.AreEqual(Vector2Int.up, Player.Facing, "히스테리시스를 넘으면 위를 본다");

            Player.Steer(Diagonal);
            Assert.AreEqual(Vector2Int.up, Player.Facing, "되돌아온 대각선도 지금 방향(위)을 붙든다");
        }

        [UnityTest]
        public IEnumerator Fishing_StickBrushed_KeepsLineAndStands_StickHeld_ReelsInAndWalks()
        {
            yield return LoadWild(
                false, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Assert.IsTrue(Fishing.CastAt(_waterEdge), "전제: 물가에서 드리웠다");
            Vector2 start = BodyPosition;

            HoldStick(Vector2.down);
            for (int i = 0; i < BriefStickFrames; i++)
            {
                yield return null;
            }

            ReleaseStick();
            yield return null;
            yield return null;
            Assert.IsTrue(Fishing.IsActive, "스틱을 스친 것으로 줄을 거뒀다");
            Assert.AreEqual(0f, (BodyPosition - start).magnitude, StillTolerance, "낚시 중 잠깐 민 스틱으로 걸었다");

            HoldStick(Vector2.down);
            yield return PlayModeTestHelpers.WaitForRealSeconds(LongStickSeconds);
            Assert.IsFalse(Fishing.IsActive, "스틱을 오래 밀었는데 줄을 거두지 않았다");
            Assert.Greater(start.y - BodyPosition.y, WalkedCells, "줄을 거둔 뒤 민 쪽으로 걷는다");
            ReleaseStick();
        }

        [UnityTest]
        public IEnumerator Resident_CatSteersThroughItsCell_DoesNotStepAside()
        {
            yield return LoadGame();
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");
            StandAt(_leftOfMochi);
            yield return null;

            bool passed = false;
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    passed |= PlayerCell == _mochiMorning;
                    Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "지나가는 고양이에게 Mochi 가 비켰다");
                    Assert.IsFalse(ResidentOf(MochiId).IsWalking, "지나가는 고양이에게 Mochi 가 걷기 시작했다");
                    return BodyPosition.x > PassedX;
                },
                "고양이가 Mochi 의 칸을 지나감");
            ReleaseStick();
            Assert.IsTrue(passed, "고양이가 Mochi 의 칸을 지나지 않았다");
        }

        [UnityTest]
        public IEnumerator Resident_CatStopsOnItsCell_StepsAsideOnlyAfterClaimDelay()
        {
            yield return LoadGame();
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");
            StandAt(_leftOfMochi);
            yield return null;

            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => BodyPosition.x > OnMochiX, "고양이가 Mochi 의 칸에 들어섬");
            ReleaseStick();
            yield return null;
            yield return null;
            Assert.AreEqual(_mochiMorning, PlayerCell, "전제: 고양이가 Mochi 의 칸에 섰다");

            yield return WaitGameSeconds(BeforeClaimSeconds);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "멈추자마자(차지하기 전에) Mochi 가 비켰다");
            Assert.IsFalse(ResidentOf(MochiId).IsWalking, "멈추자마자 Mochi 가 걷기 시작했다");

            yield return PlayModeTestHelpers.WaitUntil(
                () => ResidentCell(MochiId) != _mochiMorning && !ResidentOf(MochiId).IsWalking, "멈춰 선 고양이에게 Mochi 가 비켜 섬");
            Assert.AreEqual(_mochiMorning, PlayerCell, "플레이어가 밀려났다");
        }

        [UnityTest]
        public IEnumerator Occupancy_WhileSteering_NoPlayerReservationUntilClaimDelay()
        {
            // M10d R1: 조종하는 동안 플레이어는 칸을 예약하지 않는다 (지나가는 길의 칸을 막아 주민·애완동물이 돌아가지 않게). 멈춘 뒤 지연이 지나야 선 칸을 차지한다.
            yield return LoadGame();
            StandAt(_leftOfMochi);
            yield return null;

            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "스틱으로 걷기 시작");

            // 걷기 시작한 프레임에는 칸 예약이 플레이어보다 먼저 돌았을 수 있다 (선 채 차지한 것을 다음 프레임에 지운다).
            yield return null;
            for (int i = 0; i < OpenRunCells; i++)
            {
                Assert.IsFalse(World.Occupancy.TryGetCells(World.PlayerOccupant, out _, out _), "조종하는 동안 칸을 예약했다");
                yield return null;
            }

            ReleaseStick();
            yield return null;
            yield return WaitGameSeconds(BeforeClaimSeconds);
            Assert.IsFalse(World.Occupancy.TryGetCells(World.PlayerOccupant, out _, out _), "멈추자마자(지연 전에) 칸을 예약했다");

            yield return PlayModeTestHelpers.WaitUntil(
                () => World.Occupancy.TryGetCells(World.PlayerOccupant, out Vector2Int standing, out _) && standing == PlayerCell,
                "멈춘 뒤 지연이 지나 선 칸을 차지함");
        }

        [UnityTest]
        public IEnumerator PlaceInFront_BodyOverlapsPlacedCell_BodyIsPushedBackIntoOwnCell()
        {
            yield return LoadHome(
                true, _homeCenter,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, ChairCount)),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseDecorLevel));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Region region = World.CurrentRegion;
            float radius = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().BodyRadius;

            // 조종으로 오른쪽 칸 가까이 선 몸: 가운데에서 오른쪽으로 비켜 오른쪽 칸에 걸친다.
            Vector3 center = region.CellToWorld(_homeCenter);
            Mover.Teleport(region.GridToWorld(BodyPosition + new Vector2(OverlapOffset, 0f), center.z));
            Player.Steer(Vector2.zero);
            Assert.AreEqual(Vector2Int.right, Player.Facing, "전제: 오른쪽을 본다");
            Assert.AreEqual(_homeCenter, PlayerCell, "전제: 몸 가운데는 가운데 칸이다");

            Assert.IsTrue(Player.Act(), "앞 칸에 놓지 못했다");

            AssertPiece(_rightOfHomeCenter, PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(GridBody.Fits(region.WalkGrid, BodyPosition, radius), "몸이 놓인 가구에 걸쳐 있다: " + BodyPosition);
            Assert.AreEqual(_homeCenter, PlayerCell, "몸은 선 칸 안에 남는다");
        }

        [UnityTest]
        public IEnumerator Camera_WhileSteering_KeepsCatInViewWithoutJumps()
        {
            yield return LoadGame();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);
            HoldStick(direction);

            Vector3 previous = camera.transform.position;
            float end = Time.realtimeSinceStartup + WatchCameraSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                Vector3 now = camera.transform.position;
                Assert.Less((now - previous).magnitude, MaxCameraStepPerFrame, "카메라가 한 프레임에 튀었다");
                previous = now;

                Vector3 viewport = camera.WorldToViewportPoint(Player.transform.position);
                Assert.IsTrue(
                    viewport.x > ViewportMargin && viewport.x < 1f - ViewportMargin
                    && viewport.y > ViewportMargin && viewport.y < 1f - ViewportMargin,
                    "걷는 고양이가 화면 가장자리 밖으로 나갔다: " + viewport);
            }

            ReleaseStick();
        }

        [UnityTest]
        public IEnumerator Steer_OneFrameAndTraffic_DoNotAllocate()
        {
            yield return LoadGame();
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);
            CellTraffic traffic = Object.FindAnyObjectByType<CellTraffic>();
            Assert.IsNotNull(traffic, "게임 씬에 CellTraffic 이 없다");
            Vector2 input = direction;

            TestDelegate steer = () =>
            {
                for (int i = 0; i < MeasuredSteerCalls; i++)
                {
                    Player.Steer(input);
                }

                traffic.Advance(Time.deltaTime);
            };

            Player.Steer(Vector2.zero);
            steer();
            Assert.That(steer, Is.Not.AllocatingGCMemory());
            Assert.IsTrue(Mover.IsSteering, "재는 동안 조종 걸음이 실제로 돌았다");
        }

        private static IEnumerator WaitGameSeconds(float seconds)
        {
            float waited = 0f;
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    waited += Time.deltaTime;
                    return waited >= seconds;
                },
                "게임 시간이 흐름");
        }

        private static Key LetterKey(Vector2Int direction)
        {
            if (direction == Vector2Int.right)
            {
                return Key.D;
            }

            if (direction == Vector2Int.left)
            {
                return Key.A;
            }

            return direction == Vector2Int.up ? Key.W : Key.S;
        }

        private static Key ArrowKey(Vector2Int direction)
        {
            if (direction == Vector2Int.right)
            {
                return Key.RightArrow;
            }

            if (direction == Vector2Int.left)
            {
                return Key.LeftArrow;
            }

            return direction == Vector2Int.up ? Key.UpArrow : Key.DownArrow;
        }
    }
}
