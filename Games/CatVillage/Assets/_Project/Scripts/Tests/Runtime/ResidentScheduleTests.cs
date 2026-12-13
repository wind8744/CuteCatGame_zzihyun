using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 주민 셋이 시각과 지역에 맞춰 놓이고, 같은 날 시간대가 바뀌면 걷고, 날이 바뀌면 놓이는지 Game 씬에서 확인한다.
    /// 주민의 위치는 저장되지 않는다: 들어온 순간의 시각과 일과에서 정해진다. 표시가 없는 테스트는 [정지] 다.
    /// </summary>
    public sealed class ResidentScheduleTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";

        // Residents 아래의 이름과 그림.
        private const string ResidentNamePrefix = "Resident_";
        private const string SpriteChildName = "Body/Sprite";
        private const string SpriteNamePrefix = "SPR_Cat";
        private const string SpriteNameSuffix = "_Stand";

        // 주민을 그리는 순서. 고양이(10)보다 아래다.
        private const int ResidentSortingOrder = 9;

        // 주민의 수.
        private const int ResidentCount = 3;

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 일어나는 시각과, 시간대가 바뀌는 시각들 (SO_Resident_* 의 값과 같다).
        private const int WakeMinute = 360;
        private const int MinuteBeforeKkamiDaytime = 479;
        private const int KkamiDaytimeMinute = 480;
        private const int NabiDaytimeMinute = 540;
        private const int MochiDaytimeMinute = 600;
        private const int MochiEveningMinute = 1020;
        private const int MochiNightMinute = 1200;

        // 세 마리가 다 낮 자리인 시각, 다 저녁 자리인 시각, 다 집 안인 시각.
        private const int MidDaytimeMinute = 700;
        private const int NoonMinute = 720;
        private const int EveningMinute = 1100;
        private const int NightMinute = 1380;

        // 12번: 저장에 심는 Mochi 의 점수와 받은 날, 자리를 비운 날의 수.
        private const int SeededMochiPoints = 130;
        private const int SeededReceivedDay = 1;
        private const int AwayDays = 2;

        // 칸의 중심에 있는지 볼 때 봐주는 오차 (유닛).
        private const float CenterTolerance = 0.001f;

        // 세 마리의 id. 씬의 순서(로스터의 순서)와 같다.
        private readonly string[] _residentIds = { MochiId, NabiId, KkamiId };

        // 아침(집 앞), 낮, 저녁의 칸. _residentIds 와 같은 순서다.
        private readonly Vector2Int[] _morningCells = { new Vector2Int(8, 16), new Vector2Int(32, 16), new Vector2Int(34, 16) };
        private readonly Vector2Int[] _daytimeCells = { new Vector2Int(13, 17), new Vector2Int(24, 5), new Vector2Int(37, 19) };
        private readonly Vector2Int[] _eveningCells = { new Vector2Int(12, 12), new Vector2Int(27, 13), new Vector2Int(12, 8) };

        // Mochi 의 칸들.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _mochiDaytime = new Vector2Int(13, 17);
        private readonly Vector2Int _mochiEvening = new Vector2Int(12, 12);

        // Village 의 스폰 Start 와 Farm 의 집 문 앞.
        private readonly Vector2Int _start = new Vector2Int(7, 2);
        private readonly Vector2Int _farmDoor = new Vector2Int(1, 8);

        // 14번: Mochi 의 아침 칸 (8, 16) 을 사이에 둔 두 칸.
        private readonly Vector2Int _leftOfMochi = new Vector2Int(6, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(10, 16);

        [UnityTest]
        public IEnumerator NewGame_VillageMorning_ShowsThreeResidentsAtMorningCells()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 새 게임은 Village 에서 시작한다");
            AssertClock(FirstDay, WakeMinute);

            AssertAllStandAt(_morningCells);
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedAtNoon_PlacesResidentsAtDaytimeCells()
        {
            yield return LoadGameWithResidents(true, FirstDay, NoonMinute, VillageRegionId, _start, null, null);

            // 들어온 순간 그 시간대의 자리에 놓인다. 아침 칸에서 걸어오지 않는다.
            AssertAllStandAt(_daytimeCells);
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedAtNight_HidesResidentsIndoors()
        {
            yield return LoadGameWithResidents(true, FirstDay, NightMinute, VillageRegionId, _start, null, null);

            AssertNoneVisible();
            Assert.IsFalse(
                World.CurrentRegion.TryGetInteractableAt(_mochiMorning, out Interactable found),
                "집 안에 있는 주민이 집 앞 칸에서 탭으로 찾아진다");
            Assert.IsTrue(found == null, "찾지 못했는데 대상이 채워졌다");
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedInFarm_ShowsNoResidentsUntilVillage()
        {
            yield return LoadGameWithResidents(true, FirstDay, NoonMinute, FarmRegionId, _farmDoor, null, null);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전제: 저장된 지역에서 시작한다");

            AssertNoneVisible();

            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");
            AssertAllStandAt(_daytimeCells);

            // 새 지역 인스턴스에 다시 알렸어야 탭으로 찾아진다.
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(_mochiDaytime, out Interactable found),
                "Village 에 들어왔는데 주민이 선 칸에서 찾아지지 않는다");
            Assert.AreSame(ResidentOf(MochiId), found, "Mochi 의 칸에서 찾은 대상이 Mochi 가 아니다");

            // 테스트가 끝나기 전에 이전 지역이 파괴되게 한다.
            yield return null;
        }

        [UnityTest]
        public IEnumerator SetTime_SlotBoundary_FollowsEachResidentsOwnSchedule()
        {
            yield return LoadGameFrozen();

            // [정지] 라 걷기 시작한 주민은 그대로 걷는 중이다.
            Cycle.SetTime(FirstDay, MinuteBeforeKkamiDaytime);
            AssertWalking(false, false, false);

            Cycle.SetTime(FirstDay, KkamiDaytimeMinute);
            AssertWalking(false, false, true);

            Cycle.SetTime(FirstDay, NabiDaytimeMinute);
            AssertWalking(false, true, true);

            Cycle.SetTime(FirstDay, MochiDaytimeMinute);
            AssertWalking(true, true, true);
        }

        [UnityTest]
        public IEnumerator SetTime_NextSlotSameDay_WalksToNextCell()
        {
            yield return LoadGame();
            Resident mochi = ResidentOf(MochiId);

            Cycle.SetTime(FirstDay, MochiDaytimeMinute);

            // 같은 날이면 놓이지 않고 걷는다.
            Assert.IsTrue(mochi.IsWalking, "같은 날 시간대가 바뀌었는데 걷기 시작하지 않았다");
            AssertAtCenter(MochiId, _mochiMorning);

            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(
                () => !mochi.IsWalking && ResidentCell(MochiId) == _mochiDaytime, "Mochi 가 낮 자리까지 걸어가 섬");

            AssertAtCenter(MochiId, _mochiDaytime);
            Assert.IsTrue(IsResidentVisible(MochiId), "낮 자리에 도착한 주민이 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator SetTime_IndoorSlot_WalksHomeThenHides()
        {
            yield return LoadGame();
            Resident mochi = ResidentOf(MochiId);

            Cycle.SetTime(FirstDay, MochiEveningMinute);
            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(
                () => !mochi.IsWalking && ResidentCell(MochiId) == _mochiEvening, "Mochi 가 저녁 자리까지 걸어가 섬");

            Cycle.SetTime(FirstDay, MochiNightMinute);

            // 집 앞까지는 보이는 채로 걷는다.
            Assert.IsTrue(IsResidentVisible(MochiId), "집으로 걷기 시작한 주민이 바로 사라졌다");
            Assert.IsTrue(mochi.IsWalking, "집 안의 시간대가 됐는데 걷기 시작하지 않았다");

            yield return PlayModeTestHelpers.WaitUntil(() => !IsResidentVisible(MochiId), "Mochi 가 집 앞에 닿아 집에 들어감");

            AssertAtCenter(MochiId, _mochiMorning);
        }

        [UnityTest]
        public IEnumerator SetTime_BackToDaytimeSameDay_ComesOutOfHomeAndWalks()
        {
            yield return LoadGameWithResidents(false, FirstDay, NightMinute, VillageRegionId, _start, null, null);
            Resident mochi = ResidentOf(MochiId);
            AssertNoneVisible();

            Cycle.SetTime(FirstDay, MidDaytimeMinute);

            // 집 안에 있던 주민은 집 앞 칸에서 나와 걷는다.
            Assert.IsTrue(IsResidentVisible(MochiId), "낮의 시간대가 됐는데 주민이 집에서 나오지 않았다");
            Assert.IsTrue(mochi.IsWalking, "집에서 나온 주민이 걷기 시작하지 않았다");
            AssertAtCenter(MochiId, _mochiMorning);

            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(
                () => !mochi.IsWalking && ResidentCell(MochiId) == _mochiDaytime, "Mochi 가 낮 자리까지 걸어가 섬");
            Assert.IsTrue(IsResidentVisible(MochiId), "낮 자리에 도착한 주민이 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator SetTime_NewDay_PlacesWithoutWalking()
        {
            yield return LoadGameFrozen();
            Resident mochi = ResidentOf(MochiId);

            Cycle.SetTime(FirstDay, NoonMinute);
            Assert.IsTrue(mochi.IsWalking, "전제: 같은 날의 시간대 변경은 걷기다");
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: [정지] 라 제자리다");

            Cycle.SetTime(SecondDay, NoonMinute);

            // 날짜가 바뀌면 놓는다. 걷게 하는 구현은 [정지] 에서 아침 칸에 남는다.
            AssertAtCenter(MochiId, _mochiDaytime);
            Assert.IsFalse(mochi.IsWalking, "날짜가 바뀌었는데 걷는 중이다");
            Assert.IsTrue(IsResidentVisible(MochiId), "낮 자리에 놓인 주민이 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator Sleep_InVillageOvernight_PlacesResidentsAtMorningCells()
        {
            yield return LoadGameFrozen();

            // 집 앞 칸에 있었으므로 걷지 않고 들어간다.
            Cycle.SetTime(FirstDay, NightMinute);
            AssertNoneVisible();

            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            AssertClock(SecondDay, WakeMinute);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "스스로 잔 고양이는 옮겨지지 않는다");
            AssertAllStandAt(_morningCells);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator ForcedSleep_ThenReturnToVillage_PlacesResidentsByClock()
        {
            yield return LoadGameFrozen();

            // 강제 취침은 고양이를 집으로 옮긴다.
            yield return SleepToSummary();
            AssertNoneVisible();
            yield return DismissSummary();

            Cycle.SetTime(SecondDay, EveningMinute);
            AssertNoneVisible();

            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");
            AssertAllStandAt(_eveningCells);

            // 테스트가 끝나기 전에 이전 지역이 파괴되게 한다.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Away_TwoDaysInVillage_HidesResidentsAndKeepsFriendship()
        {
            FreezeTime();
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, SeededMochiPoints, SeededReceivedDay, SeededReceivedDay));
            WriteResidentSave(FirstDay, MochiDaytimeMinute, VillageRegionId, _start, null, residents);

            // 씬이 떠 있지 않을 때 시각을 민다. 다시 켠 씬이 그 틈을 본다.
            Now += (long)AwayDays * PlayModeTestHelpers.AwayDaySeconds;
            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            // 오프라인 뒤에 주민에게 따로 하는 일이 없다: 고양이는 집에 있고 호감도는 저장된 그대로다.
            Assert.AreEqual(ThirdDay, Cycle.Day, "자리를 비운 이틀이 넘어가지 않았다");
            AssertNoneVisible();
            Assert.AreEqual(SeededMochiPoints, Residents.GetPoints(MochiId), "자리를 비운 사이에 호감도가 바뀌었다");
            Assert.AreEqual(SeededReceivedDay, Residents.GetLastTalkDay(MochiId), "대화 점수를 받은 날이 바뀌었다");
            Assert.AreEqual(SeededReceivedDay, Residents.GetLastGiftDay(MochiId), "선물을 받은 날이 바뀌었다");

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator LeaveVillage_WhileResidentWalking_StopsAndForgetsPath()
        {
            yield return LoadGameFrozen();
            Resident mochi = ResidentOf(MochiId);

            Cycle.SetTime(FirstDay, MochiDaytimeMinute);
            Assert.IsTrue(mochi.IsWalking, "전제: Mochi 가 낮 자리로 걷는 중이다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            Assert.IsFalse(IsResidentVisible(MochiId), "지역을 떠났는데 주민이 보인다");
            Assert.IsFalse(mochi.IsWalking, "지역을 떠났는데 걷던 길이 남아 있다");

            // 이전 지역이 파괴된 뒤에 돌아온다.
            yield return null;
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");

            // 걷다 만 자리가 아니라 그 시간대의 자리에 놓인다.
            AssertAtCenter(MochiId, _mochiDaytime);
            Assert.IsTrue(IsResidentVisible(MochiId), "돌아왔는데 주민이 보이지 않는다");
            Assert.IsFalse(mochi.IsWalking, "돌아왔는데 주민이 걷는 중이다");

            yield return null;
        }

        [UnityTest]
        public IEnumerator Walk_ThroughResidentCell_IsNotBlocked()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: Mochi 가 보인다");

            StandAt(_leftOfMochi);
            Assert.IsTrue(TapCell(_rightOfMochi), "주민 너머의 칸으로 가는 탭이 받아들여지지 않았다");

            // 길이 Mochi 의 칸을 지난다. 주민은 길을 막지 않는다.
            bool passedResidentCell = false;
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    passedResidentCell |= PlayerCell == _mochiMorning;
                    return !Mover.IsMoving && PlayerCell == _rightOfMochi;
                },
                "고양이가 주민의 칸을 지나 건너편 칸에 도착함");

            Assert.IsTrue(passedResidentCell, "고양이가 주민의 칸을 지나지 않고 돌아서 갔다");

            Assert.IsFalse(DialoguePanel.IsOpen, "주민의 칸을 지나기만 했는데 대사 창이 떴다");
            Assert.AreEqual(0, Residents.GetPoints(MochiId), "주민의 칸을 지나기만 했는데 호감도가 올랐다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_mochiMorning), "주민이 선 칸이 막힌 칸이 됐다");
        }

        [UnityTest]
        public IEnumerator Scene_Residents_AreThreeInRosterOrderUnderOneRoot()
        {
            yield return LoadGameFrozen();
            Transform root = Residents.transform;
            Assert.AreEqual(ResidentCount, root.childCount, "Residents 의 자식 수");
            Assert.AreEqual(ResidentCount, Residents.ResidentCount, "ResidentController 가 아는 주민의 수");
            int playerSortingOrder = Player.GetComponentInChildren<SpriteRenderer>().sortingOrder;

            var spriteNames = new HashSet<string>();
            for (int i = 0; i < ResidentCount; i++)
            {
                string id = _residentIds[i];
                Transform child = root.GetChild(i);
                Assert.AreEqual(ResidentNamePrefix + id, child.name, "Residents 의 자식 순서가 로스터의 순서가 아니다");
                Assert.IsTrue(child.TryGetComponent(out CatMover _), child.name + " 에 CatMover 가 없다");
                Assert.IsTrue(child.TryGetComponent(out Resident resident), child.name + " 에 Resident 가 없다");
                Assert.AreEqual(id, resident.Id, child.name + " 의 주민 id");
                Assert.AreEqual(i, Residents.IndexOf(id), id + " 의 번호");

                Transform spriteChild = child.Find(SpriteChildName);
                Assert.IsTrue(spriteChild != null, child.name + " 아래에 없다: " + SpriteChildName);
                Assert.IsTrue(
                    spriteChild.TryGetComponent(out SpriteRenderer spriteRenderer), child.name + "/" + SpriteChildName + " 에 SpriteRenderer 가 없다");
                Assert.IsTrue(spriteRenderer.sprite != null, child.name + " 에 그림이 없다");
                Assert.AreEqual(SpriteNamePrefix + id + SpriteNameSuffix, spriteRenderer.sprite.name, child.name + " 의 그림");
                Assert.IsTrue(spriteNames.Add(spriteRenderer.sprite.name), "두 주민이 같은 그림을 쓴다: " + spriteRenderer.sprite.name);

                // 고양이와 한 정렬 순서이고, 겹치면 발바닥(뿌리)의 y 가 작은 쪽이 앞이다 (M10b S3).
                Assert.AreEqual(ResidentSortingOrder, spriteRenderer.sortingOrder, child.name + " 의 그리는 순서");
                Assert.AreEqual(playerSortingOrder, spriteRenderer.sortingOrder, child.name + " 와 고양이의 정렬 순서가 다르다");
                Assert.IsTrue(child.TryGetComponent(out SortingGroup group), child.name + " 에 Sorting Group 이 없다");
                Assert.AreEqual(ResidentSortingOrder, group.sortingOrder, child.name + " 의 Sorting Group 순서");
            }
        }

        // 세 마리가 다 보이고, 받은 칸(_residentIds 와 같은 순서)의 중심에 있고, 걷지 않는다.
        private void AssertAllStandAt(Vector2Int[] cells)
        {
            for (int i = 0; i < _residentIds.Length; i++)
            {
                string id = _residentIds[i];
                Assert.IsTrue(IsResidentVisible(id), id + " 가 보이지 않는다");
                AssertAtCenter(id, cells[i]);
                Assert.IsFalse(ResidentOf(id).IsWalking, id + " 가 걷는 중이다 (놓여야 한다)");
            }
        }

        private void AssertNoneVisible()
        {
            for (int i = 0; i < _residentIds.Length; i++)
            {
                Assert.IsFalse(IsResidentVisible(_residentIds[i]), _residentIds[i] + " 가 보인다");
            }
        }

        // 세 마리가 걷는 중인지 (_residentIds 와 같은 순서).
        private void AssertWalking(bool isMochiWalking, bool isNabiWalking, bool isKkamiWalking)
        {
            string minuteText = " (분 " + Cycle.MinuteOfDay.ToString(CultureInfo.InvariantCulture) + ")";
            Assert.AreEqual(isMochiWalking, ResidentOf(MochiId).IsWalking, MochiId + " 가 걷는 중인지" + minuteText);
            Assert.AreEqual(isNabiWalking, ResidentOf(NabiId).IsWalking, NabiId + " 가 걷는 중인지" + minuteText);
            Assert.AreEqual(isKkamiWalking, ResidentOf(KkamiId).IsWalking, KkamiId + " 가 걷는 중인지" + minuteText);
        }

        // 그 주민이 지금 지역의 그 칸의 중심에 있다.
        private void AssertAtCenter(string residentId, Vector2Int cell)
        {
            Vector3 expected = World.CurrentRegion.CellToWorld(cell);
            Vector3 actual = ResidentOf(residentId).transform.position;
            Assert.AreEqual(expected.x, actual.x, CenterTolerance, residentId + " 의 x 좌표");
            Assert.AreEqual(expected.y, actual.y, CenterTolerance, residentId + " 의 y 좌표");
        }
    }
}
