using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 고양이끼리 한 칸에 겹쳐 서지 않는지(M10c S4) Game 씬에서 본다: 길 위의 플레이어 앞에서 주민이 기다렸다 돌아가거나 지나가고,
    /// 플레이어가 주민·애완동물의 칸에 서면 그쪽이 비켰다가 돌아오고, 비켜 서는 칸과 쉬는 칸은 머물기 금지 칸이 아니다.
    /// 플레이어는 예약을 보지 않는다. 시간은 흘린다 (걸어서 일어나는 일이다).
    /// </summary>
    public sealed class CellTrafficTests : SceneTestBase
    {
        private const int FirstDay = 1;

        // 따라다니는 참새의 날과 친밀도 (PetFollowTests 와 같다: 날 3, 어제 먹었다).
        private const int FollowDay = 3;
        private const int FollowBond = 8;

        // Mochi 가 낮 자리로 걷기 시작하는 시각.
        private const int MochiDaytimeMinute = 600;

        // 한 칸에 겹쳐 서도 되는 가장 긴 시간 (게임 시간, 초). 마일스톤의 끝났다는 기준이다.
        private const float MaxOverlapSeconds = 2f;

        // 비켜 선 칸은 원래 칸의 이웃이다 (칸, 대각선 포함).
        private const int NeighborDistance = 1;

        // 비키거나 돌아와 자리를 잡을 때까지 기다리는 게임 시간 (초). 한 칸을 걷는 데 1초가 안 걸린다.
        private const float SettleSeconds = 3f;

        private const string CaptureFileName = "m10c-traffic-beside-resident.png";

        // Mochi 의 아침 칸과 낮 칸.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _mochiDaytime = new Vector2Int(13, 17);

        // Village 의 스폰 Start (Mochi 에게서 멀다).
        private readonly Vector2Int _start = new Vector2Int(7, 2);

        // Mochi 의 아침 칸의 두 이웃.
        private readonly Vector2Int _leftOfMochi = new Vector2Int(7, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        // Village 에서 Farm 으로 가는 포털.
        private readonly Vector2Int _farmPortal = new Vector2Int(39, 10);

        // 참새가 오는 날의 참새의 야생 칸.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);

        [UnityTest]
        public IEnumerator Resident_NarrowPathBlockedByPlayer_WaitsThenPassesWithoutLongOverlap()
        {
            yield return LoadGame();
            Region region = World.CurrentRegion;
            Resident mochi = ResidentOf(MochiId);
            List<Vector2Int> path = MochiPath(region);

            Vector2Int blocking = path[path.Count / 2];
            StandAt(blocking);
            Cycle.SetTime(FirstDay, MochiDaytimeMinute);
            Assert.IsTrue(mochi.IsWalking, "전제: Mochi 가 낮 자리로 걷기 시작했다");

            // 걷기 시작한 뒤 그 길 하나만 남겨 좁은 길로 만든다. 돌아갈 곳이 없다 (대각선의 모서리도 막혀 다시 찾은 길이 없다).
            var keep = new HashSet<Vector2Int>(path) { _mochiMorning };
            WalkGrid grid = region.WalkGrid;
            for (int i = 0; i < grid.CellCount; i++)
            {
                Vector2Int cell = grid.FromIndex(i);
                if (!keep.Contains(cell))
                {
                    grid.SetWalkable(cell, false);
                }
            }

            Time.timeScale = FastTimeScale;
            var overlap = new OverlapClock();
            bool wasHeld = false;
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    wasHeld |= mochi.GetComponent<CatMover>().IsHeld;
                    overlap.Observe(ResidentCell(MochiId) == PlayerCell, Time.deltaTime);
                    return !mochi.IsWalking && ResidentCell(MochiId) == _mochiDaytime;
                },
                "Mochi 가 좁은 길의 고양이를 지나 낮 자리에 도착함");

            Assert.IsTrue(wasHeld, "Mochi 가 차 있는 칸 앞에서 기다리지 않았다");
            Assert.LessOrEqual(overlap.Longest, MaxOverlapSeconds, "한 칸에 너무 오래 겹쳐 섰다");
            Assert.AreEqual(blocking, PlayerCell, "플레이어가 밀려났다");
        }

        [UnityTest]
        public IEnumerator Resident_OpenPathBlockedByPlayer_GoesAroundWithoutOverlap()
        {
            yield return LoadGame();
            Region region = World.CurrentRegion;
            Resident mochi = ResidentOf(MochiId);
            List<Vector2Int> path = MochiPath(region);
            Vector2Int blocking = path[path.Count / 2];
            StandAt(blocking);

            Cycle.SetTime(FirstDay, MochiDaytimeMinute);
            Time.timeScale = FastTimeScale;
            var overlap = new OverlapClock();
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    overlap.Observe(ResidentCell(MochiId) == PlayerCell, Time.deltaTime);
                    return !mochi.IsWalking && ResidentCell(MochiId) == _mochiDaytime;
                },
                "Mochi 가 길 위의 고양이를 돌아 낮 자리에 도착함");

            Assert.AreEqual(0f, overlap.Total, "돌아갈 곳이 있는데 고양이의 칸에 들어섰다");
            Assert.AreEqual(blocking, PlayerCell, "플레이어가 밀려났다");
        }

        [UnityTest]
        public IEnumerator Resident_PlayerStandsOnItsCell_StepsAsideThenComesBack()
        {
            yield return LoadGame();
            Region region = World.CurrentRegion;
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");

            // 첫 이웃 둘(왼쪽, 오른쪽)을 머물기 금지로 칠한다. 비키는 칸은 그 둘이 아니어야 한다.
            region.NoStayCells.AddTarget(new Vector2Int(_leftOfMochi.x, _leftOfMochi.y + 1));
            region.NoStayCells.AddTarget(new Vector2Int(_rightOfMochi.x, _rightOfMochi.y + 1));
            Assert.IsTrue(region.NoStayCells.Contains(_leftOfMochi), "전제: 왼쪽 이웃이 금지 칸이다");
            Assert.IsTrue(region.NoStayCells.Contains(_rightOfMochi), "전제: 오른쪽 이웃이 금지 칸이다");

            StandAt(_mochiMorning);
            Time.timeScale = FastTimeScale;
            yield return WaitGameSeconds(SettleSeconds);

            Vector2Int aside = ResidentCell(MochiId);
            Assert.AreNotEqual(_mochiMorning, aside, "고양이가 선 칸에서 Mochi 가 비키지 않았다");
            Assert.AreEqual(NeighborDistance, Distance(aside, _mochiMorning), "비켜 선 칸이 이웃이 아니다");
            Assert.IsFalse(region.NoStayCells.Contains(aside), "머물기 금지 칸에 비켜 섰다: " + aside);
            Assert.IsFalse(ResidentOf(MochiId).IsWalking, "비킨 뒤 서 있지 않다");
            Assert.AreEqual(_mochiMorning, PlayerCell, "플레이어가 밀려났다");

            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                string capturePath = Path.Combine(directory, CaptureFileName);
                PlayModeTestHelpers.Capture(capturePath, true);
                Assert.IsTrue(File.Exists(capturePath), "캡처 파일이 없다: " + capturePath);
            }

            // 고양이가 떠나면 제자리로 돌아온다.
            StandAt(_start);
            yield return WaitGameSeconds(SettleSeconds);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "고양이가 떠났는데 Mochi 가 제자리로 돌아오지 않았다");
            Assert.IsFalse(ResidentOf(MochiId).IsWalking, "제자리에 돌아와 서 있지 않다");
        }

        [UnityTest]
        public IEnumerator Resident_PlayerOnlyPassesThrough_StaysPutAndPlayerIsNotBlocked()
        {
            yield return LoadGame();
            StandAt(_leftOfMochi);
            Time.timeScale = FastTimeScale;

            Assert.IsTrue(TapCell(_rightOfMochi), "주민 너머의 칸으로 가는 탭이 받아들여지지 않았다");
            bool passed = false;
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    passed |= PlayerCell == _mochiMorning;
                    Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "지나가기만 하는 고양이에게 Mochi 가 비켰다");
                    return !Mover.IsMoving && PlayerCell == _rightOfMochi;
                },
                "고양이가 Mochi 의 칸을 지나 건너편에 도착함");
            Assert.IsTrue(passed, "고양이가 Mochi 의 칸을 지나지 않았다");
        }

        [UnityTest]
        public IEnumerator WildPet_PlayerStandsOnItsCell_StepsAsideThenComesBack()
        {
            yield return LoadPets(
                false, PlayModeTestHelpers.VillageRegionId, _start, PlayModeTestHelpers.SparrowVisitDay, null, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);

            StandAt(_sparrowCell);
            Time.timeScale = FastTimeScale;
            yield return WaitGameSeconds(SettleSeconds);

            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int aside), "참새가 놓여 있지 않다");
            Assert.AreNotEqual(_sparrowCell, aside, "고양이가 선 칸에서 참새가 비키지 않았다");
            Assert.AreEqual(NeighborDistance, Distance(aside, _sparrowCell), "비켜 선 칸이 이웃이 아니다");
            Assert.IsFalse(World.CurrentRegion.NoStayCells.Contains(aside), "머물기 금지 칸에 비켜 섰다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, aside);

            StandAt(_start);
            yield return WaitGameSeconds(SettleSeconds);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
        }

        [UnityTest]
        public IEnumerator Companion_PlayerStopsWithRestCellOnResident_RestsBesideInstead()
        {
            // 따라다니는 참새. 10:00 이라 Mochi 는 낮 칸에 놓여 서 있다. 고양이가 Mochi 의 칸을 지나 멈추면 쉴 칸(떠난 칸)이 Mochi 의 칸이다.
            Vector2Int left = new Vector2Int(_mochiDaytime.x - 1, _mochiDaytime.y);
            Vector2Int right = new Vector2Int(_mochiDaytime.x + 1, _mochiDaytime.y);
            yield return LoadPets(false, PlayModeTestHelpers.VillageRegionId, left, FollowDay, null, FollowingSparrow());
            Assert.IsTrue(Pets.IsFollowing, "전제: 참새가 따라다닌다");
            Assert.AreEqual(_mochiDaytime, ResidentCell(MochiId), "전제: Mochi 가 낮 칸에 서 있다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(right), "전제: Mochi 너머의 칸을 걸을 수 있다");

            Time.timeScale = FastTimeScale;
            Assert.IsTrue(TapCell(right), "탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == right, "고양이가 Mochi 너머에 도착함");
            yield return WaitGameSeconds(SettleSeconds);

            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int rest), "참새가 놓여 있지 않다");
            Assert.AreEqual(_mochiDaytime, ResidentCell(MochiId), "전제: Mochi 는 그대로 서 있다");
            Assert.AreNotEqual(_mochiDaytime, rest, "참새가 Mochi 의 칸에서 쉰다");
            Assert.AreNotEqual(PlayerCell, rest, "참새가 고양이의 칸에서 쉰다");
            Assert.IsFalse(World.CurrentRegion.NoStayCells.Contains(rest), "참새가 머물기 금지 칸에서 쉰다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, rest);
        }

        [UnityTest]
        public IEnumerator Companion_PlayerStopsNextToDoor_DoesNotRestOnNoStayCell()
        {
            Vector2Int doorSide = new Vector2Int(_farmPortal.x - 1, _farmPortal.y);
            yield return LoadPets(false, PlayModeTestHelpers.VillageRegionId, doorSide, FollowDay, null, FollowingSparrow());
            Assert.IsTrue(Pets.IsFollowing, "전제: 참새가 따라다닌다");
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.NoStayCells.Contains(doorSide), "전제: 포털 옆 칸은 머물기 금지다");

            // 포털 옆에서 한 칸 걸어 금지 칸 밖에 선다. 쉴 칸(떠난 칸)은 포털 옆이다.
            // 참새가 선 칸은 탭하면 참새의 탭이라 그 칸이 아닌 곳으로 간다.
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int placed), "참새가 놓여 있지 않다");
            Vector2Int outside = doorSide;
            for (int dy = -NeighborDistance; dy <= NeighborDistance; dy++)
            {
                var candidate = new Vector2Int(doorSide.x - NeighborDistance, doorSide.y + dy);
                if (candidate != placed && region.WalkGrid.IsWalkable(candidate) && !region.NoStayCells.Contains(candidate))
                {
                    outside = candidate;
                    break;
                }
            }

            Assert.AreNotEqual(doorSide, outside, "전제: 포털 옆의 이웃에 머물 수 있는 빈 칸이 있다");

            Time.timeScale = FastTimeScale;
            Assert.IsTrue(TapCell(outside), "탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == outside, "고양이가 포털에서 한 칸 걸어 섬");
            yield return WaitGameSeconds(SettleSeconds);

            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int rest), "참새가 놓여 있지 않다");
            Assert.IsFalse(region.NoStayCells.Contains(rest), "참새가 문 앞에서 쉰다: " + rest);
            Assert.AreNotEqual(PlayerCell, rest, "참새가 고양이의 칸에서 쉰다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, rest);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "지역이 바뀌었다");
        }

        // Mochi 의 아침 칸에서 낮 칸까지의 길 (아침 칸 다음 칸부터). 길이 셋 이상이어야 가운데에 설 수 있다.
        private List<Vector2Int> MochiPath(Region region)
        {
            var path = new List<Vector2Int>();
            Assert.IsTrue(
                new GridPathfinder().TryFindPath(region.WalkGrid, _mochiMorning, _mochiDaytime, path), "전제: Mochi 의 길이 있다");
            Assert.GreaterOrEqual(path.Count, 3, "전제: 길의 가운데에 설 수 있다");
            return path;
        }

        // 따라다니는 참새의 저장: 친구이고 어제 먹었다 (시무룩하지 않다).
        private static string FollowingSparrow()
        {
            return PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FollowBond, FollowDay - 1));
        }

        // 게임 시간으로 그만큼 흘려 기다린다.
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

        // 체비쇼프 거리 (대각선 포함).
        private static int Distance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y));
        }

        // 겹친 시간을 잰다: 이어서 겹친 가장 긴 시간과 모두 합한 시간.
        private sealed class OverlapClock
        {
            private float _current;

            public float Longest { get; private set; }

            public float Total { get; private set; }

            public void Observe(bool isOverlapping, float seconds)
            {
                if (!isOverlapping)
                {
                    _current = 0f;
                    return;
                }

                _current += seconds;
                Total += seconds;
                Longest = Mathf.Max(Longest, _current);
            }
        }
    }
}
