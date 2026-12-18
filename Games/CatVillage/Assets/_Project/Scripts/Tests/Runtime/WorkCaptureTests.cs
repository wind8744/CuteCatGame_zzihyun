using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 맡은 버튼·켜진 버튼·꺼진 버튼과 받는 상자가 함께 보이는 네 줄의 일꾼 창, 집의 북쪽 벽의 일꾼 게시판, 일꾼의 줄이 든 그동안 화면을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class WorkCaptureTests : SceneTestBase
    {
        // 창의 줄 (채우는 순서다: 물, 목장, 공방, 채집)과 주민의 열.
        private const int WaterRow = 0;
        private const int RanchRow = 1;
        private const int AtelierRow = 2;
        private const int GatherRow = 3;
        private const int RowCount = 4;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;
        private const int KkamiColumn = 2;

        // 창의 글자.
        private const string WorkedText = "Worked";
        private const string NoCoinsText = "No coins";
        private const string NotBuiltText = "Not built";
        private const string NoOneFreeText = "No one free";
        private const string SixInBoxText = "Box 6/80";

        // 받는 상자에 심는 것.
        private const int CrateEggCount = 2;
        private const int CrateMinnowCount = 4;

        // 심는 날. 창은 날 4 (맡은 주민이 그날 일했다), 집은 날 3. 축사는 날 1 에 되살렸다.
        private const int FirstDay = 1;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        // 그동안 화면: 날 3 에 일꾼 셋을 두고 재화 400 으로 사흘을 비운다. 사흘치 일당은 (30 + 60 + 40) × 3 이고 받는 상자에 34 개가 쌓인다.
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string NoCrop = "";
        private const int AwayCoins = 400;
        private const long ThreeDaysAway = 3 * (long)PlayModeTestHelpers.AwayDaySeconds;
        private const string BroughtLine = "Workers brought: 34";
        private const string WagesLine = "Wages: 360";

        // 처음의 호감도 (버튼이 꺼진다).
        private const int NoPoints = 0;

        private const string WorkWindowFileName = "m8-work-window.png";
        private const string HomeBoardFileName = "m8-home-board.png";
        private const string AwaySummaryFileName = "m8-away-summary.png";

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        // Farm 의 흙 세 칸.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _thirdSoil = new Vector2Int(7, 10);

        [UnityTest]
        public IEnumerator Capture_WorkWindow_WithAssignmentsAndStatuses()
        {
            string directory = RequireCaptureDirectory();

            // Mochi 와 Nabi 는 문턱의 호감도, Kkami 는 0 점. 축사는 되살렸다.
            // 날 4 의 아침: Nabi 가 물을 줬고, 동물을 맡은 Mochi 는 재화가 모자라 쉬었고, 낚시와 채집은 맡은 주민이 없다. 받는 상자에 여섯 개가 있다.
            string residentsJson = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(NabiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(KkamiId, NoPoints, 0, 0));
            string workJson = PlayModeTestHelpers.WorkJson(
                new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, FourthDay, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, FourthDay),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, string.Empty, 0, 0),
                },
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, CrateEggCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, CrateMinnowCount));
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                FourthDay,
                null,
                null,
                residentsJson,
                workJson,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay));
            yield return OpenWorkBoard();

            // 줄 넷, 상태 글자 넷 (공방은 짓기 전이다), 맡은 색·켜진 버튼·꺼진 버튼, 든 상자와 Take 가 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(RowCount, WorkWindow.RowCount, "찍을 창의 줄이 넷이 아니다");
            Assert.AreEqual(WorkedText, WorkWindow.GetStatusText(WaterRow), "찍을 줄의 상태가 일한 날의 것이 아니다");
            Assert.AreEqual(NoCoinsText, WorkWindow.GetStatusText(RanchRow), "찍을 줄의 상태가 재화가 모자란 날의 것이 아니다");
            Assert.AreEqual(NotBuiltText, WorkWindow.GetStatusText(AtelierRow), "짓지 않은 공방의 줄의 상태");

            // 맡길 수 있는 둘 (Mochi, Nabi) 이 다 일이 있어 채우기로 붙을 주민이 없다: 빈 줄이 그 까닭을 말한다 (S18).
            Assert.AreEqual(NoOneFreeText, WorkWindow.GetStatusText(GatherRow), "맡은 주민이 없는 줄의 상태");
            for (int row = 0; row < RowCount; row++)
            {
                Assert.IsFalse(WorkWindow.IsCellEnabled(row, KkamiColumn), "찍을 창에서 Kkami 의 버튼이 켜져 있다: 줄 " + row);
            }

            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterRow, NabiColumn), "찍을 창에서 물을 맡은 버튼이 맡은 색이 아니다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(RanchRow, MochiColumn), "찍을 창에서 동물을 맡은 버튼이 맡은 색이 아니다");
            Assert.IsTrue(WorkWindow.IsCellEnabled(GatherRow, MochiColumn), "찍을 창에 켜진 버튼이 없다");
            Assert.AreEqual(SixInBoxText, WorkWindow.CrateText, "찍을 창의 받는 상자의 수");
            Assert.IsTrue(WorkWindow.IsTakeEnabled, "찍을 창에서 Take 가 꺼져 있다");

            SaveShot(directory, WorkWindowFileName, true);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Capture_HomeWithBoard_ShowsBoardBetweenBedAndStove()
        {
            string directory = RequireCaptureDirectory();

            // 게시판이 벽·침대·화덕과 구분되는지 보므로 창을 열지 않고 UI 없이 찍는다.
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, null);
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(_boardFront, PlayerCell, "전제: 고양이가 게시판 바로 아래에 있다");
            Assert.IsFalse(WorkWindow.IsOpen, "전제: 일꾼 창이 닫혀 있다");
            yield return null;
            SaveShot(directory, HomeBoardFileName, false);
        }

        [UnityTest]
        public IEnumerator Capture_AwaySummary_WithWorkerLines()
        {
            string directory = RequireCaptureDirectory();

            // 일꾼 셋을 다 둔 저장 (WorkAwayTests 의 것과 같다): 밭 세 칸, 되살린 축사와 날 3 에 돌본 동물 셋.
            // Nabi 가 물을, Mochi 가 동물을, Kkami 가 낚시와 채집을 맡았다.
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(AwayCoins),
                null,
                PlayModeTestHelpers.WorkJson(new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0),
                }),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(
                    0,
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 1),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _secondSoil.x, _secondSoil.y, CarrotCropId, 1, 0),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _thirdSoil.x, _thirdSoil.y, NoCrop, 0, 0)),
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                PlayModeTestHelpers.RanchJson(
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0)));

            // 사흘을 비운다. 그 호출 안에서 사흘이 넘어간다.
            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 패널의 글자는 그동안 화면으로 열린 것을 확인한 뒤에만 믿는다.
            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(BroughtLine, body, "찍을 그동안 화면에 일꾼이 가져온 수의 줄이 없다");
            StringAssert.Contains(WagesLine, body, "찍을 그동안 화면에 일당의 줄이 없다");
            yield return null;
            SaveShot(directory, AwaySummaryFileName, true);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return DismissSummary();
        }

        // 캡처 폴더. 환경 변수가 없으면 이 테스트를 건너뛴다.
        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        // 기본 크기로 찍는다. includeUi 면 UI 를 포함한다.
        private static void SaveShot(string directory, string fileName, bool includeUi)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, includeUi);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
