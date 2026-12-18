using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "work" 를 Game 씬에서 확인한다: 일마다 맡은 주민의 id 와 날짜 둘을 싣고, 껐다 켜도 배정과 날짜가 그대로다.
    /// 날짜는 날이 넘어가도 지우지 않는다. 섹션이 없는 옛 저장은 배정 없이 시작하고, 손상된 섹션은 그 주인만 기본 상태가 된다.
    /// 전부 [정지] 다. 저장은 임시 폴더에 심는다.
    /// </summary>
    public sealed class WorkSaveLoadTests : SceneTestBase
    {
        private const string CookingSectionId = "cooking";
        private const string EconomySectionId = "economy";

        // 새 게임의 골든. 이 글자가 바뀌면 이미 저장된 파일을 읽지 못한다.
        private const string NewGameWorkText = "{\"_jobs\":[{\"_jobId\":\"Water\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0},{\"_jobId\":\"Ranch\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0},{\"_jobId\":\"Gather\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0},{\"_jobId\":\"Atelier\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0}],\"_crate\":[]}";

        // 주민의 표에 없는 id.
        private const string UnknownResidentId = "Bob";

        // 일의 번호 (창의 줄)와 주민의 열.
        private const int WaterJob = 0;
        private const int GatherJob = 2;
        private const int NabiColumn = 1;

        // 받는 상자에 심는 수와 그때 창에 적히는 글자.
        private const int CrateEggCount = 2;
        private const int CrateMinnowCount = 4;
        private const string SixInCrateText = "Box 6/80";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 다른 섹션이 그대로 읽혔는지 볼 때 심는 재화.
        private const int OtherSectionCoins = 77;

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesWorkSectionGolden()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 맡은 주민이 없는 일도 적는다. 일당, 문턱, 창의 상태는 싣지 않는다.
            Assert.AreEqual(NewGameWorkText, ReadSection(PlayModeTestHelpers.WorkSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterAssign_KeepsWorkerAndShowsIt()
        {
            yield return LoadBoard(null);
            yield return OpenWorkBoard();
            ClickCell(WaterJob, NabiColumn);
            yield return CloseWorkBoard();
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "전제: 맡겼다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "껐다 켜니 배정이 사라졌다");
            yield return OpenWorkBoard();
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "껐다 켠 뒤의 창에 맡은 색이 없다");
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutWorkSection_StartsEmptyAndKeepsOtherSections()
        {
            // 일꾼이 생기기 전의 저장: work 섹션이 없다. 로그 없이 읽힌다.
            yield return LoadWild(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                SeededMinute,
                null,
                CookingSectionId,
                PlayModeTestHelpers.CookingJson(ThirdDay),
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(OtherSectionCoins));

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "섹션이 없는데 맡은 주민이 있다");
            Assert.AreEqual(WorkStatus.None, Work.GetStatus(WaterJob));
            Assert.AreEqual(OtherSectionCoins, Economy.Coins, "재화가 저장된 대로가 아니다");
            Assert.AreEqual(ThirdDay, Cooking.FedDay, "먹은 날이 저장된 대로가 아니다");
        }

        [UnityTest]
        public IEnumerator Load_UnknownResident_LeavesJobEmptyAndKeepsDay()
        {
            yield return LoadBoard(WaterWork(UnknownResidentId, ThirdDay, 0));

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "없는 주민이 일을 맡고 있다");

            // 주민만 비고 날짜는 살았다: 다른 주민을 맡기면 오늘 일한 것으로 보인다.
            RequestAssign(WaterJob, NabiColumn);
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "전제: 맡겼다");
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob), "일한 날이 함께 버려졌다");
        }

        [UnityTest]
        public IEnumerator Load_DuplicateJob_LogsAndStartsEmptyAndKeepsOtherSections()
        {
            string duplicated = PlayModeTestHelpers.WorkJson(new[]
            {
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, MochiId, 0, 0),
            });

            // 일꾼의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(OtherSectionCoins),
                null,
                duplicated);

            // 섹션 전체를 버린다. 어느 쪽 주민도 남지 않는다.
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "손상된 섹션의 배정이 들어왔다");

            // 일꾼의 섹션만 기본 상태가 된다. 시계와 재화는 저장된 대로다.
            AssertClock(ThirdDay, SeededMinute);
            Assert.AreEqual(OtherSectionCoins, Economy.Coins, "재화가 저장된 대로가 아니다");
        }

        [UnityTest]
        public IEnumerator Relaunch_WorkedDayOfYesterday_IsKeptNotCleared()
        {
            yield return LoadBoard(WaterWork(NabiId, SecondDay, FirstDay));
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 불러오기와 저장이 지난 날짜를 지우지 않는다. 오늘과 같지 않을 뿐이다.
            WorkJobSaveData saved = SavedWorkJob(PlayModeTestHelpers.WaterJobId);
            Assert.AreEqual(NabiId, saved.ResidentId, "맡은 주민");
            Assert.AreEqual(SecondDay, saved.WorkedDay, "일한 날");
            Assert.AreEqual(FirstDay, saved.UnpaidDay, "재화가 모자랐던 날");
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob), "어제 일한 일의 오늘의 상태");
        }

        [UnityTest]
        public IEnumerator Relaunch_CrateContents_Survive()
        {
            yield return LoadBoard(PlayModeTestHelpers.WorkJson(
                null,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, CrateEggCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, CrateMinnowCount)));
            Assert.AreEqual(CrateEggCount, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "전제: 심은 상자가 읽혔다");

            // 내용이 직전 저장과 같으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(CrateEggCount, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "껐다 켜니 상자의 Egg 가 달라졌다");
            Assert.AreEqual(CrateMinnowCount, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "껐다 켜니 상자의 Minnow 가 달라졌다");
            Assert.AreEqual(CrateEggCount + CrateMinnowCount, Work.CrateCount, "상자의 합");
            yield return OpenWorkBoard();
            Assert.AreEqual(SixInCrateText, WorkWindow.CrateText);
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Load_SameResidentOnTwoJobs_KeepsTheFirstJob()
        {
            // 한 주민은 많아야 한 일이다. 파일의 앞쪽이 이긴다.
            yield return LoadBoard(PlayModeTestHelpers.WorkJson(new[]
            {
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, NabiId, 0, 0),
            }));

            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "앞의 일의 배정이 사라졌다");
            Assert.AreEqual(string.Empty, Work.GetWorkerId(GatherJob), "한 주민이 두 일을 맡고 있다");
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. 재화 100, 시작 가방, 주민 셋 다 문턱의 호감도.
        private IEnumerator LoadBoard(string workJson)
        {
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, workJson);
        }

        // 물 주기 하나의 기록만 든 "work" 섹션.
        private static string WaterWork(string residentId, int workedDay, int unpaidDay)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, residentId, workedDay, unpaidDay) });
        }

        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }
    }
}
