using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    public sealed class SaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string StartSpawnId = "Start";
        private const string CorruptSuffix = ".corrupt-";
        private const string NewerSuffix = ".newer-";
        private const string HomeRegionId = "Home";
        private const string UnknownRegionId = "Moon";
        private const string FromVillageSpawnId = "FromVillage";
        private const string BedSideSpawnId = "BedSide";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string UnknownSectionId = "museum";
        private const string UnknownSectionJson = "{\"_exhibits\":3}";
        private const string FormatVersionOne = "\"_formatVersion\":1";
        private const string FormatVersionTwo = "\"_formatVersion\":2";
        private const string FadeFinishedInOneFrame = "페이드가 한 프레임에 끝났다";

        // M2 가 쓴 세이브 파일의 글자 그대로다. 이후의 빌드가 이 파일을 읽는지 지킨다. 앞으로 고치지 않는다.
        private const string GoldenV1Text = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // 그 파일의 저장 시각. 이 값을 지금으로 삼아 읽으면 저장한 그 순간에 다시 켠 것이 된다 (자리를 비운 틈이 없다).
        private const long GoldenSavedAtUnix = 1795535276L;

        [UnityTest]
        public IEnumerator SaveNow_ThenRelaunch_RestoresDayTimeRegionAndCell()
        {
            yield return LoadGameFrozen();
            Cycle.SetTime(3, 615);
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            Assert.IsTrue(FindAutoSave().SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            AssertClock(3, 615);
            Assert.AreEqual("Spring 3  10:10", FindHud().Text);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(new Vector2Int(1, 8), PlayerCell);
        }

        [UnityTest]
        public IEnumerator RegionTransition_SavesNewRegion()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            Assert.IsFalse(File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "걷기 전에 이미 세이브 파일이 있다");

            Assert.IsTrue(Player.RequestMoveTo(portal.transform.position), "포털까지 가는 길을 찾지 못했다");

            // 걷기의 시작이나 끝이 아니라 결과(지역이 바뀌고 전환이 끝남)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == FarmRegionId && !World.IsTransitioning, "Farm 으로 넘어가 전환이 끝남");

            // 화면이 가려진 동안 새 지역의 스폰 칸이 저장된다.
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(FarmRegionId, 1, 8),
                PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_WithoutSaveTrigger_ReturnsToLastSavedState()
        {
            yield return LoadGameFrozen();
            Cycle.SetTime(2, 500);
            Assert.IsTrue(FindAutoSave().SaveNow(), "저장하지 못했다");

            // 저장 지점 없이 시간과 위치만 바뀐다.
            Cycle.SetTime(2, 900);
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));

            yield return Relaunch(SceneNames.Game);

            AssertClock(2, 500);
            AssertAtSpawn(VillageRegionId, StartSpawnId);
        }

        [UnityTest]
        public IEnumerator Relaunch_KilledDuringSleepFade_IsAwakeOnSameDay()
        {
            yield return OpenSleepConfirmBesideBed();
            CanvasGroup fader = FindFader();
            AutoSave autoSave = FindAutoSave();

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => fader.alpha > 0f, "잠자기 페이드가 시작됨");

            // 전제: 아직 페이드 도중이다. 한 프레임이 페이드 길이보다 길었다면 하루가 이미 넘어갔으므로 여기서 멈춘다 (다시 돌린다).
            Assert.Less(fader.alpha, 1f, FadeFinishedInOneFrame);
            Assert.IsFalse(SummaryPanel.IsOpen, FadeFinishedInOneFrame);
            AssertClock(2, 700);

            // 잠자기 연출 동안 시계가 멈춘다.
            Assert.IsTrue(Cycle.IsBusy);
            Cycle.Advance(60f);
            AssertClock(2, 700);

            autoSave.NotifyPause(true);
            Assert.IsTrue(File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "일시정지에서 저장되지 않았다");

            yield return Relaunch(SceneNames.Game);

            AssertAwakeBesideBedOnDayTwo();
        }

        [UnityTest]
        public IEnumerator Relaunch_KilledOnSummaryScreen_IsNextDayBesideBed()
        {
            yield return OpenSleepConfirmBesideBed();
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");

            // 정산이 뜬 뒤에는 저장을 부르지 않는다. 하루를 넘길 때의 저장만으로 다음 날이 남아야 한다.
            yield return Relaunch(SceneNames.Game);

            AssertClock(3, 360);
            AssertAtSpawn(HomeRegionId, BedSideSpawnId);
            Assert.IsFalse(Cycle.IsBusy);
            Assert.IsFalse(SummaryPanel.IsOpen, "정산 화면이 다시 나왔다");
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedAtBedtime_SleepsOnFirstFrame()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(2, 1440),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(VillageRegionId, 5, 3));

            yield return Relaunch(SceneNames.Game);

            // 하루의 끝을 상태로 확인하므로 불러온 첫 Update 에서 강제 취침이 시작된다.
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");

            AssertClock(3, 360);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
            Assert.IsFalse(SleepConfirm.IsOpen, "강제 취침은 묻지 않는다");
            StringAssert.Contains("neighbor", SummaryPanel.BodyText);
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedCellBlocked_SnapsToNearestWalkable()
        {
            FreezeTime();

            // Village 의 (0, 0) 은 나무다.
            var blocked = new Vector2Int(0, 0);
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, WorldSectionId, PlayModeTestHelpers.WorldJson(VillageRegionId, blocked.x, blocked.y));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(blocked), "전제: 저장된 칸은 막혀 있다");
            Vector2Int cell = PlayerCell;
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(cell), "걸을 수 없는 칸에 놓였다: " + cell);
            Assert.AreEqual(
                1,
                Mathf.Max(Mathf.Abs(cell.x - blocked.x), Mathf.Abs(cell.y - blocked.y)),
                "저장된 칸 바로 옆에 놓여야 한다");
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedCellFarOutside_UsesRegionDefaultSpawn()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, WorldSectionId, PlayModeTestHelpers.WorldJson(FarmRegionId, 500, 500));

            yield return Relaunch(SceneNames.Game);

            // 가까운 칸이 없으면 그 지역의 기본 스폰이다.
            AssertAtSpawn(FarmRegionId, FromVillageSpawnId);
            Assert.AreEqual(new Vector2Int(1, 8), PlayerCell);
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownRegion_UsesStartRegion()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, WorldSectionId, PlayModeTestHelpers.WorldJson(UnknownRegionId, 3, 3));

            yield return Relaunch(SceneNames.Game);

            AssertAtSpawn(VillageRegionId, StartSpawnId);
            Assert.AreEqual(new Vector2Int(7, 12), PlayerCell);
        }

        [UnityTest]
        public IEnumerator Relaunch_OutOfRangeClock_IsClamped()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, ClockSectionId, PlayModeTestHelpers.ClockJson(2000000, 100));

            // 날짜의 상한과 분의 범위는 던지지 않고 잘라 넣는다. 기대해 둔 로그가 없으므로 Error 나 Exception 이 나면 실패한다.
            yield return Relaunch(SceneNames.Game);

            AssertClock(999999, 360);
        }

        [UnityTest]
        public IEnumerator Relaunch_GarbageWorldSection_KeepsClockAndStartsAtStartRegion()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(3, 615),
                WorldSectionId,
                "not json");
            string original = ReadSaveText();

            // 위치 섹션의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 Relaunch 안의 씬 로드에서 난다.
            LogAssert.Expect(LogType.Exception, new Regex("ArgumentException: JSON parse error"));
            yield return Relaunch(SceneNames.Game);

            // 위치 섹션만 기본값이 된다. 시계는 정상으로 복원된다.
            AssertClock(3, 615);
            AssertAtSpawn(VillageRegionId, StartSpawnId);

            // 덮어쓰기 전에 원본이 보존된다.
            Assert.IsTrue(FindAutoSave().SaveNow());
            string aside = AsidePath(CorruptSuffix);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_CorruptSave_StartsNewGameAndKeepsFile()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, "not json");

            // 깨진 파일을 읽는 오류 로그는 Relaunch 안에서 난다. 기대를 그 앞에, 테스트 본문에 둔다.
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] Corrupt:"));
            yield return Relaunch(SceneNames.Game);

            AssertClock(1, 360);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(StartSpawnId, out Vector3 start));
            Assert.AreEqual(World.CurrentRegion.WorldToCell(start), PlayerCell);

            string aside = AsidePath(CorruptSuffix);
            Assert.IsTrue(File.Exists(aside), "깨진 파일이 남아 있지 않다: " + aside);
            Assert.AreEqual("not json", File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_CorruptMainWithBackup_ContinuesFromBackup()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();
            Cycle.SetTime(2, 500);
            Assert.IsTrue(autoSave.SaveNow(), "첫 저장을 하지 못했다");

            // 둘째 저장이 첫 저장을 백업으로 민다.
            Now += 10;
            Cycle.SetTime(3, 700);
            Assert.IsTrue(autoSave.SaveNow(), "둘째 저장을 하지 못했다");

            PlayModeTestHelpers.WriteRawSave(SaveDirectory, "garbage");

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] Corrupt:"));
            yield return Relaunch(SceneNames.Game);

            AssertClock(2, 500);
            Assert.AreEqual("garbage", File.ReadAllText(AsidePath(CorruptSuffix)));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV1File_Loads()
        {
            Now = GoldenSavedAtUnix;
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenV1Text);

            yield return Relaunch(SceneNames.Game);

            AssertClock(3, 615);
            Assert.AreEqual("Spring 3  10:10", FindHud().Text);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(new Vector2Int(16, 1), PlayerCell);
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownSection_SurvivesGameSave()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(3, 615),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(FarmRegionId, 16, 1),
                UnknownSectionId,
                UnknownSectionJson);

            yield return Relaunch(SceneNames.Game);

            Cycle.SetTime(5, 400);
            Assert.IsTrue(FindAutoSave().SaveNow());

            // 이 빌드에 주인이 없는 섹션은 글자 그대로 다시 쓰인다.
            StringAssert.Contains("\"_day\":5", PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            Assert.AreEqual(UnknownSectionJson, PlayModeTestHelpers.ReadSection(SaveDirectory, UnknownSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_NewerFormatSave_StartsNewGameAndPreservesFileAtFirstSave()
        {
            FreezeTime();
            string newer = GoldenV1Text.Replace(FormatVersionOne, FormatVersionTwo);
            StringAssert.Contains(FormatVersionTwo, newer);
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, newer);

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] NewerFormat:"));
            yield return Relaunch(SceneNames.Game);

            AssertClock(1, 360);
            AssertAtSpawn(VillageRegionId, StartSpawnId);
            Assert.AreEqual(newer, ReadSaveText(), "불러오기만으로 더 새 파일을 건드렸다");

            // 이 빌드가 그 자리에 쓰기 직전에 원본을 옮겨 둔다.
            Assert.IsTrue(FindAutoSave().SaveNow());
            Assert.AreEqual(newer, File.ReadAllText(AsidePath(NewerSuffix)));
            StringAssert.Contains(FormatVersionOne, ReadSaveText());
        }

        [UnityTest]
        public IEnumerator Relaunch_ClockDayBelowOne_StartsAtDayOneAndPreservesFile()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                "clock",
                PlayModeTestHelpers.ClockJson(-4, 500),
                "world",
                PlayModeTestHelpers.WorldJson(FarmRegionId, 16, 1));
            string original = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));

            // 이 게임이 쓸 수 없는 날짜다. 시계 주인이 던지고 SaveSystem 이 기록한다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return Relaunch(SceneNames.Game);

            // 시계 섹션만 기본값이 된다. 위치는 정상으로 복원된다.
            AssertClock(1, 360);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);

            // 덮어쓰기 전에 원본이 보존된다.
            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsTrue(autoSave.SaveNow());
            Assert.AreEqual(original, File.ReadAllText(AsidePath(CorruptSuffix)));
        }

        [UnityTest]
        public IEnumerator Relaunch_WorldSectionWithoutRegionId_KeepsClockAndPreservesFile()
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(3, 615),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(string.Empty, 4, 4));
            string original = ReadSaveText();

            // 이 게임은 지역 id 없이 저장하지 않는다. 위치 주인이 던지고 SaveSystem 이 기록한다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return Relaunch(SceneNames.Game);

            // 위치 섹션만 기본값이 된다. 시계는 정상으로 복원된다.
            AssertClock(3, 615);
            AssertAtSpawn(VillageRegionId, StartSpawnId);

            // 덮어쓰기 전에 원본이 보존된다.
            Assert.IsTrue(FindAutoSave().SaveNow());
            Assert.AreEqual(original, File.ReadAllText(AsidePath(CorruptSuffix)));
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedOnPortalCell_StaysInRegion()
        {
            FreezeTime();

            // Village 의 포털 칸. 전환 페이드 도중의 일시정지 저장이 이 칸을 남길 수 있다.
            var portalCell = new Vector2Int(39, 10);
            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now, WorldSectionId, PlayModeTestHelpers.WorldJson(VillageRegionId, portalCell.x, portalCell.y));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsTrue(World.CurrentRegion.TryGetPortalAt(portalCell, out RegionPortal _), "전제: 저장된 칸에 포털이 있다");
            Assert.AreEqual(portalCell, PlayerCell);

            // 포털은 걸어서 도착할 때만 반응한다. 불러온 자리에 놓인 것만으로는 넘어가지 않는다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.5f);

            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
            Assert.IsFalse(World.IsTransitioning);
            Assert.AreEqual(portalCell, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Relaunch_PausedWhileConfirmOpen_IsAwakeOnSameDay()
        {
            yield return OpenSleepConfirmBesideBed();

            // 확인 패널이 떠 있는 동안(하루를 넘기기 전)에 앱이 뒤로 간다.
            FindAutoSave().NotifyPause(true);
            Assert.IsTrue(File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "일시정지에서 저장되지 않았다");

            yield return Relaunch(SceneNames.Game);

            AssertAwakeBesideBedOnDayTwo();
        }

        // Home 의 침대 옆에서 Day 2 의 700분에 잠자기 확인 패널을 띄운다.
        private IEnumerator OpenSleepConfirmBesideBed()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            Cycle.SetTime(2, 700);
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 열림");
        }

        // 하루를 넘기기 전에 저장됐으면 다시 켰을 때 같은 날, 같은 자리에서 깨어 있다.
        private void AssertAwakeBesideBedOnDayTwo()
        {
            AssertClock(2, 700);
            AssertAtSpawn(HomeRegionId, BedSideSpawnId);
            Assert.IsFalse(Cycle.IsBusy);
            Assert.IsFalse(SleepConfirm.IsOpen);
            Assert.IsFalse(SummaryPanel.IsOpen);
        }

        private void AssertAtSpawn(string regionId, string spawnId)
        {
            Assert.AreEqual(regionId, World.CurrentRegion.Id);
            Assert.IsTrue(
                World.CurrentRegion.TryGetSpawnPosition(spawnId, out Vector3 spawn),
                "지역 " + regionId + " 에 스폰 지점이 없다: " + spawnId);
            Assert.AreEqual(World.CurrentRegion.WorldToCell(spawn), PlayerCell);
        }

        private string ReadSaveText()
        {
            return File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
        }

        private string AsidePath(string suffix)
        {
            return PlayModeTestHelpers.SaveFilePath(SaveDirectory) + suffix + Now.ToString(CultureInfo.InvariantCulture);
        }

        private static AutoSave FindAutoSave()
        {
            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(autoSave, "게임 씬에 AutoSave 가 없다");
            return autoSave;
        }

        private static ClockHud FindHud()
        {
            ClockHud hud = Object.FindAnyObjectByType<ClockHud>();
            Assert.IsNotNull(hud, "게임 씬에 ClockHud 가 없다");
            return hud;
        }

        private static CanvasGroup FindFader()
        {
            ScreenFader fader = Object.FindAnyObjectByType<ScreenFader>();
            Assert.IsNotNull(fader, "게임 씬에 ScreenFader 가 없다");
            return fader.GetComponent<CanvasGroup>();
        }
    }
}
