using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 맡은 버튼·켜진 버튼·꺼진 버튼이 함께 보이는 일꾼 창과 집의 북쪽 벽의 일꾼 게시판을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class WorkCaptureTests : SceneTestBase
    {
        // 일의 번호 (창의 줄)와 주민의 열.
        private const int WaterJob = 0;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;
        private const int KkamiColumn = 2;

        // 창의 글자.
        private const string WorkedText = "Worked";

        // 심는 날. 창은 날 4 (맡은 주민이 그날 일했다), 집은 날 3.
        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        // 처음의 호감도 (버튼이 꺼진다).
        private const int NoPoints = 0;

        private const string WorkWindowFileName = "m8-work-window.png";
        private const string HomeBoardFileName = "m8-home-board.png";

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        [UnityTest]
        public IEnumerator Capture_WorkWindow_WithAssignmentsAndStatuses()
        {
            string directory = RequireCaptureDirectory();

            // Mochi 와 Nabi 는 문턱의 호감도, Kkami 는 0 점. 물 주기는 Nabi 가 맡아 오늘(날 4) 일했다.
            string residentsJson = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(NabiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                PlayModeTestHelpers.ResidentJson(KkamiId, NoPoints, 0, 0));
            string workJson = PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, FourthDay, 0) });
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _boardFront, FourthDay, null, null, residentsJson, workJson);
            yield return OpenWorkBoard();

            // 맡은 색, 켜진 버튼, 꺼진 버튼이 한 장에 함께 보여야 눈으로 구분되는지 볼 수 있다.
            Assert.AreEqual(WorkedText, WorkWindow.GetStatusText(WaterJob), "찍을 줄의 상태가 일한 날의 것이 아니다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "찍을 창에 맡은 색의 버튼이 없다");
            Assert.IsTrue(WorkWindow.IsCellEnabled(WaterJob, MochiColumn), "찍을 창에 켜진 버튼이 없다");
            Assert.IsFalse(WorkWindow.IsCellEnabled(WaterJob, KkamiColumn), "찍을 창에 꺼진 버튼이 없다");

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
