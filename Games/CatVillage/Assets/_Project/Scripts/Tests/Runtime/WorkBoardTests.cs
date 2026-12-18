using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 일꾼 게시판과 일꾼 창을 Game 씬에서 확인한다: 창이 뜨고 닫히는 흐름(시계와 입력의 잠금), 줄의 글자와 버튼,
    /// 맡기기·그만두게 하기·바꾸기, 호감도의 문턱, 오늘의 상태. 맡기는 것은 재화·가방·밭을 바꾸지 않는다 (일은 다음 날 아침부터다).
    /// 일 0 (물 주기) 만 쓴다. 저장을 심어 집의 게시판 앞에서 시작한다. 게시판까지 걸어가는 테스트 하나만 [8배속] 이고 나머지는 [정지] 다.
    /// </summary>
    public sealed class WorkBoardTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string CatnipCropId = "Catnip";

        // 일의 번호 (물 주기는 창의 첫 줄이기도 하다)와 주민의 열.
        private const int WaterJob = 0;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;
        private const int KkamiColumn = 2;

        // 범위 밖의 번호.
        private const int TooLargeIndex = 9;
        private const int NegativeIndex = -1;

        // 창의 글자.
        private const string HintText = "Friendship 2+";
        private const string DayOffText = "Day off";
        private const string WorkedText = "Worked";
        private const string NoCoinsText = "No coins";

        // 심는 날과 그 다음 날, 심는 재화 (economyJson 을 주지 않았을 때의 값).
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int SeededCoins = 100;

        // 문턱에서 한 점 모자란 호감도와 처음의 호감도.
        private const int OnePointShort = PlayModeTestHelpers.WorkMinLevelPoints - 1;
        private const int NoPoints = 0;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 20분이다.
        private const float AdvanceSeconds = 10f;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        // 집의 일꾼 게시판(막힌 칸), 그 앞에 서는 칸, 문 앞(FromFarm). Farm 의 흙 한 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _board = new Vector2Int(4, 6);
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _homeDoor = new Vector2Int(4, 1);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);

        [UnityTest]
        public IEnumerator Board_Requested_OpensWindowAndStopsClock()
        {
            yield return LoadBoard(null, null);
            Assert.IsFalse(WorkWindow.IsOpen, "전제: 일꾼 창이 닫혀 있다");

            RequestWorkBoard();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(WorkWindow.IsOpen, "요청했는데 일꾼 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "일꾼 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "일꾼 창이 떴는데 입력이 잠기지 않았다");

            Cycle.Advance(AdvanceSeconds);
            AssertClock(ThirdDay, SeededMinute);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Board_ClosedThenRequestedAgain_OpensAgain()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();
            yield return CloseWorkBoard();

            // 앞번의 Close 가 남아 있으면 다시 연 창이 열자마자 닫힌다.
            yield return OpenWorkBoard();
            Assert.IsTrue(WorkWindow.IsOpen, "다시 연 일꾼 창이 한 프레임 뒤에 닫혀 있다");

            yield return CloseWorkBoard();
            Assert.IsFalse(Cycle.IsBusy, "창이 닫혔는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");
        }

        [UnityTest]
        public IEnumerator Board_RequestedWhileShopOpen_IsIgnored()
        {
            yield return LoadBoard(null, null);
            yield return OpenShop();

            RequestWorkBoard();

            // 흐름은 한 번에 하나다. 다른 흐름 중의 요청은 버린다.
            Assert.IsFalse(WorkWindow.IsOpen, "가게가 열려 있는데 일꾼 창이 떴다");
            Assert.IsTrue(Shop.IsOpen, "일꾼 창의 요청이 가게 창을 닫았다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Board_UsedFromFront_Opens()
        {
            yield return LoadWork(false, PlayModeTestHelpers.HomeRegionId, _homeDoor, ThirdDay, null, null, null, null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_homeDoor, PlayerCell, "전제: 고양이가 문 앞에 있다");

            Assert.IsTrue(UseCell(_board), "게시판 앞까지 가는 길을 찾지 못했다");
            Assert.IsTrue(WorkWindow.IsOpen, "탭한 프레임에 창이 뜨지 않았다 (M10c S2)");

            // 걷기의 시작이나 끝이 아니라 결과(창이 뜸)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => WorkWindow.IsOpen, "게시판 앞까지 걸어가 일꾼 창이 뜸");

            // 막힌 칸의 대상은 그 칸에서 가장 가까운 걸을 수 있는 칸에서 실행된다.
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_boardFront, PlayerCell, "게시판 바로 아래의 칸에 서야 한다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Window_FriendlyResidents_ShowsRowsWagesNamesAndNoAssignment()
        {
            yield return LoadBoard(null, null);

            yield return OpenWorkBoard();

            Assert.AreEqual(WorkData.JobCount, WorkWindow.RowCapacity, "창이 가진 줄의 수가 일의 수와 다르다");
            Assert.AreEqual(WorkData.JobCount, WorkWindow.RowCount, "켜진 줄의 수가 일의 수와 다르다");
            Assert.AreEqual(
                PlayModeTestHelpers.WaterWage.ToString(CultureInfo.InvariantCulture), WorkWindow.GetWageText(WaterJob), "물 주기의 일당");
            Assert.AreEqual(string.Empty, WorkWindow.GetStatusText(WaterJob), "맡은 주민이 없는 줄의 상태");
            Assert.AreEqual(MochiId, WorkWindow.GetCellText(WaterJob, MochiColumn));
            Assert.AreEqual(NabiId, WorkWindow.GetCellText(WaterJob, NabiColumn));
            Assert.AreEqual(KkamiId, WorkWindow.GetCellText(WaterJob, KkamiColumn));
            for (int column = MochiColumn; column <= KkamiColumn; column++)
            {
                string label = "열 " + column.ToString(CultureInfo.InvariantCulture);
                Assert.IsTrue(WorkWindow.IsCellEnabled(WaterJob, column), "호감도가 문턱인 주민의 버튼이 꺼져 있다: " + label);
                Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, column), "맡지 않은 버튼이 맡은 색이다: " + label);
            }

            Assert.AreEqual(HintText, WorkWindow.HintText);

            // 받는 상자는 그것을 쓰는 일이 목록에 있을 때만 보인다.
            bool hasCrateJob = WorkData.IndexOfJob(WorkJob.Ranch) >= 0 || WorkData.IndexOfJob(WorkJob.Gather) >= 0;
            Assert.AreEqual(hasCrateJob, WorkWindow.IsCrateShown, "받는 상자의 보임");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Window_ResidentBelowLevel_DisablesOnlyThatColumn()
        {
            yield return LoadBoard(
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, OnePointShort, 0, 0),
                    PlayModeTestHelpers.ResidentJson(NabiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                    PlayModeTestHelpers.ResidentJson(KkamiId, NoPoints, 0, 0)),
                null);

            yield return OpenWorkBoard();

            Assert.IsFalse(WorkWindow.IsCellEnabled(WaterJob, MochiColumn), "문턱에서 한 점 모자란 주민의 버튼이 켜져 있다");
            Assert.IsTrue(WorkWindow.IsCellEnabled(WaterJob, NabiColumn), "문턱에 닿은 주민의 버튼이 꺼져 있다");
            Assert.IsFalse(WorkWindow.IsCellEnabled(WaterJob, KkamiColumn), "호감도가 없는 주민의 버튼이 켜져 있다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Assign_EligibleResident_AssignsHighlightsAndNotifies()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();

            ClickCell(WaterJob, NabiColumn);

            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "버튼을 눌렀는데 맡지 않았다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "맡은 주민의 버튼이 맡은 색이 아니다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, MochiColumn), "맡지 않은 주민의 버튼이 맡은 색이다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, KkamiColumn), "맡지 않은 주민의 버튼이 맡은 색이다");
            Assert.IsTrue(Notice.IsVisible, "맡겼는데 안내가 뜨지 않았다");
            Assert.AreEqual(HiredText, Notice.Text);
            Assert.IsTrue(WorkWindow.IsOpen, "맡겼는데 일꾼 창이 닫혔다");

            // 맡긴 날은 일하지 않는다.
            Assert.AreEqual(DayOffText, WorkWindow.GetStatusText(WaterJob));
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Assign_SameCellThreeTimes_TogglesEachTime()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();

            ClickCell(WaterJob, NabiColumn);
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "첫 번째 누름: 맡는다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "첫 번째 누름: 맡은 색");

            ClickCell(WaterJob, NabiColumn);
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "두 번째 누름: 그만둔다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "두 번째 누름: 맡은 색이 남았다");

            ClickCell(WaterJob, NabiColumn);
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "세 번째 누름: 다시 맡는다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "세 번째 누름: 맡은 색");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Assign_OtherResidentOnSameJob_Replaces()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();
            ClickCell(WaterJob, NabiColumn);

            ClickCell(WaterJob, MochiColumn);

            // 한 일은 한 주민이다. 앞의 주민은 말없이 풀린다.
            Assert.AreEqual(MochiId, Work.GetWorkerId(WaterJob));
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, MochiColumn), "새로 맡은 주민의 버튼이 맡은 색이 아니다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "풀린 주민의 버튼이 맡은 색이다");
            Assert.IsTrue(WorkWindow.IsCellEnabled(WaterJob, NabiColumn), "풀린 주민의 버튼이 꺼졌다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, KkamiColumn), "맡지 않은 주민의 버튼이 맡은 색이다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Assign_ResidentBelowLevelThroughBus_DoesNothing()
        {
            yield return LoadBoard(KkamiWithoutPoints(), null);
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            // 꺼진 버튼의 요청이 와도 주인이 다시 본다.
            RequestAssign(WaterJob, KkamiColumn);

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "호감도가 모자란 주민이 일을 맡았다");
            Assert.IsFalse(Notice.IsVisible, "맡기지 못했는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Assign_WindowClosedThroughBus_StillAssigns()
        {
            yield return LoadBoard(null, null);
            Assert.IsFalse(WorkWindow.IsOpen, "전제: 일꾼 창이 닫혀 있다");

            RequestAssign(WaterJob, NabiColumn);

            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "창이 닫혀 있을 때의 요청이 맡기지 못했다");

            yield return OpenWorkBoard();
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "그 뒤에 연 창에 맡은 색이 없다");
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Assign_OutOfRangeIndexes_DoNothing()
        {
            yield return LoadBoard(null, null);

            RequestAssign(TooLargeIndex, MochiColumn);
            RequestAssign(WaterJob, TooLargeIndex);
            RequestAssign(NegativeIndex, NegativeIndex);

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "범위 밖의 번호가 배정을 바꿨다");
            Assert.IsFalse(Work.Toggle(TooLargeIndex, MochiColumn), "범위 밖의 일에 맡겼다");
        }

        [UnityTest]
        public IEnumerator Assign_ChangesNoCoinsBagOrFarm()
        {
            yield return LoadBoard(
                null,
                null,
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 0)));
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "전제: 밭이 말라 있다");
            string[] snapshot = SnapshotBag();
            yield return OpenWorkBoard();

            ClickCell(WaterJob, NabiColumn);

            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "전제: 맡겼다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "맡기는 것이 재화를 바꿨다");
            AssertBagUnchanged(snapshot, "맡기는 것이 가방을 바꿨다");

            // 그 자리에서 일하지 않는다. 일은 다음 날 아침부터다.
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "맡기자마자 밭이 젖었다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Window_ReopenedAfterAssign_ShowsAssignment()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();
            ClickCell(WaterJob, NabiColumn);
            yield return CloseWorkBoard();

            yield return OpenWorkBoard();

            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "다시 연 창에 맡은 색이 없다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, MochiColumn), "다시 연 창에서 다른 주민이 맡은 색이다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Window_WorkedTodayThenNextDay_ShowsWorkedThenDayOff()
        {
            yield return LoadBoard(null, WaterWork(NabiId, ThirdDay, 0));

            yield return OpenWorkBoard();
            Assert.AreEqual(WorkedText, WorkWindow.GetStatusText(WaterJob), "오늘 일한 줄의 상태");
            yield return CloseWorkBoard();

            // 날짜만 바꾼다 (새 날의 시작을 내지 않는다). 창은 열 때마다 다시 채운다.
            Cycle.SetTime(FourthDay, SeededMinute);
            yield return OpenWorkBoard();
            Assert.AreEqual(DayOffText, WorkWindow.GetStatusText(WaterJob), "다음 날에 본 줄의 상태");
            yield return CloseWorkBoard();

            // 일한 날은 지우지 않는다. 오늘과 같은가로 읽을 뿐이다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(ThirdDay, SavedWorkJob(PlayModeTestHelpers.WaterJobId).WorkedDay, "날이 바뀌자 일한 날이 지워졌다");
        }

        [UnityTest]
        public IEnumerator Window_UnpaidToday_ShowsNoCoins()
        {
            yield return LoadBoard(null, WaterWork(NabiId, 0, ThirdDay));

            yield return OpenWorkBoard();

            Assert.AreEqual(NoCoinsText, WorkWindow.GetStatusText(WaterJob));
            Assert.AreEqual(WorkStatus.Unpaid, Work.GetStatus(WaterJob));

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Cell_ClickedWhileWindowClosed_DoesNotAssign()
        {
            yield return LoadBoard(null, null);
            Assert.IsFalse(WorkWindow.IsOpen, "전제: 일꾼 창이 닫혀 있다");

            // 창은 닫혀 있을 때 요청을 내지 않는다.
            ClickCell(WaterJob, NabiColumn);

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "닫힌 창의 버튼이 일을 맡겼다");
        }

        [UnityTest]
        public IEnumerator Load_AssignedResidentBelowLevel_IsDismissedOnStart()
        {
            // 호감도 섹션만 깨져 0 점으로 돌아간 저장. 복원은 다른 주인을 읽지 않으므로 Start 가 푼다.
            yield return LoadBoard(KkamiWithoutPoints(), WaterWork(KkamiId, 0, 0));
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "호감도가 문턱보다 낮은 주민의 배정이 남았다");

            // 같은 모양의 저장에서 문턱에 닿은 주민의 배정은 그대로다 (앞의 단언이 "언제나 푼다"가 아니다).
            yield return LoadBoard(KkamiWithoutPoints(), WaterWork(NabiId, 0, 0));
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "문턱에 닿은 주민의 배정이 풀렸다");
        }

        [UnityTest]
        public IEnumerator Dismiss_ShowsNoNotice()
        {
            yield return LoadBoard(null, WaterWork(NabiId, 0, 0));
            yield return OpenWorkBoard();
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            ClickCell(WaterJob, NabiColumn);

            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "맡은 버튼을 눌렀는데 그만두지 않았다");
            Assert.IsFalse(Notice.IsVisible, "그만두게 했는데 안내가 떴다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Sleep_AfterAssign_KeepsAssignment()
        {
            yield return LoadBoard(null, null);
            yield return OpenWorkBoard();
            ClickCell(WaterJob, NabiColumn);
            yield return CloseWorkBoard();

            yield return Sleep();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "자고 나니 배정이 풀렸다");
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. 재화 100, 시작 가방. residentsJson 이 null 이면 주민 셋 다 문턱의 호감도다.
        private IEnumerator LoadBoard(string residentsJson, string workJson, params string[] extraSections)
        {
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, residentsJson, workJson, extraSections);
        }

        // 물 주기 하나의 기록만 든 "work" 섹션.
        private static string WaterWork(string residentId, int workedDay, int unpaidDay)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, residentId, workedDay, unpaidDay) });
        }

        // Mochi 와 Nabi 는 문턱의 호감도, Kkami 는 0 점.
        private static string KkamiWithoutPoints()
        {
            return PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(NabiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(KkamiId, NoPoints, 0, 0));
        }
    }
}
