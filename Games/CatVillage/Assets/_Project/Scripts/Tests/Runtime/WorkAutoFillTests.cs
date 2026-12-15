using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 실제 Game 씬의 게시판에서 "빈 자리 채우기"를 누른다 (M11b S13): 순서대로 붙고, 손으로 둔 자리는 그대로고, 채울 것이 없으면 버튼이 꺼지고,
    /// 저장이 손으로 맡긴 것과 글자까지 같은가. 발치의 일당 합계와, 공방을 지은 뒤에 이어지는 안내도 본다. 규칙의 모든 조합은 EditMode 의 WorkAutoFillRulesTests 가 본다. 전부 [정지] 다.
    /// </summary>
    public sealed class WorkAutoFillTests : SceneTestBase
    {
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";

        // 일의 번호 (하루치의 순서)와 주민의 열.
        private const int WaterJob = 0;
        private const int RanchJob = 1;
        private const int GatherJob = 2;
        private const int AtelierJob = 3;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;
        private const int KkamiColumn = 2;

        private const int FirstDay = 1;
        private const int StartDay = 3;
        private const int SeededCoins = 1000;
        private const int AtelierWage = 50;
        private const int NoLevel = 0;
        private const int FirstLevel = 1;
        private const int NoPoints = 0;

        private const string FillButtonName = "FillButton";
        private const string HiredText = "Starts tomorrow";
        private const string BuiltText = "The workshop is ready!";
        private const string HireText = "Hire at the home board";
        private const string ExpandedText = "Workshop expanded!";

        // 안내 하나가 뜨는 시간 (1.5초) 을 넘기되 이어 뜬 안내는 남는 시간과, 전부 내리는 시간 (초).
        private const float OneNoticeSeconds = 1.6f;
        private const float AllNoticesSeconds = 10f;

        // 캡처: 16:9 와, 홈 막대가 있는 가장 낮은 캔버스 (19.5:9. 390 pt 중 21 pt).
        private const string FileNamePrefix = "m11b-s13-";
        private const int NormalWidth = 1334;
        private const int NormalHeight = 750;
        private const int WideWidth = 1688;
        private const int WideHeight = 780;
        private const float HomeBarRatio = 21f / 390f;

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        [UnityTest]
        public IEnumerator Fill_NobodyAssigned_FillsInOrderOnceAndTurnsOff()
        {
            yield return LoadBoard(FirstLevel, null, null);
            yield return OpenWorkBoard();
            Assert.AreEqual("0", WorkWindow.MaxPayText);
            Assert.IsTrue(WorkWindow.IsFillEnabled, "비어 있는데 버튼이 꺼져 있다");

            int hired = 0;
            Action<WorkerHired> onHired = message => hired++;
            Services.Get<EventBus>().Subscribe(onHired);
            ClickFill();
            Services.Get<EventBus>().Unsubscribe(onHired);

            AssertWorkers(MochiId, NabiId, KkamiId, string.Empty);
            Assert.IsTrue(WorkWindow.IsCellAssigned(FindWorkRow(AtelierJob), KkamiColumn), "창이 새 배정을 보이지 않는다");
            Assert.AreEqual(1, hired, "셋을 붙였지만 알림은 한 번이다");
            Assert.AreEqual(HiredText, Notice.Text);
            Assert.IsFalse(WorkWindow.IsFillEnabled, "채웠는데 버튼이 켜져 있다");
            Assert.AreEqual("140", WorkWindow.MaxPayText, "물 30 + 목장 60 + 공방 50");
            Assert.AreEqual(SeededCoins, Economy.Coins, "맡긴 날에 재화가 줄었다");
            yield return CloseWorkBoard();

            // 채운 자리는 손으로 맡긴 자리와 글자까지 같은 저장이다 ("자동"이라는 상태가 없다).
            Assert.IsTrue(Saver.SaveNow());
            string filled = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.WorkSectionId);
            yield return LoadBoard(FirstLevel, null, null);
            RequestAssign(WaterJob, MochiColumn);
            RequestAssign(RanchJob, NabiColumn);
            RequestAssign(AtelierJob, KkamiColumn);
            AssertWorkers(MochiId, NabiId, KkamiId, string.Empty);
            Assert.IsTrue(Saver.SaveNow());
            Assert.AreEqual(PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.WorkSectionId), filled);

            // 발치의 합이 다음 아침에 실제로 나가는 일당의 상한이다: 밭에 물 줄 것이 없어 물 30 은 나가지 않는다.
            yield return Sleep();
            Assert.AreEqual(SeededCoins - PlayModeTestHelpers.RanchWage - AtelierWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Fill_HandPlacedSeats_StayAndDismissedSeatIsFilledAgain()
        {
            // Kkami 는 손으로 물에, Mochi 는 손으로 채집에 두었다. 채집이 순서의 끝이어도 옮기지 않는다.
            yield return LoadBoard(FirstLevel, null, HandPlaced(WaterJobJson(KkamiId), GatherJobJson(MochiId)));
            yield return OpenWorkBoard();
            Assert.AreEqual("70", WorkWindow.MaxPayText);

            ClickFill();
            AssertWorkers(KkamiId, NabiId, string.Empty, MochiId);
            Assert.IsFalse(WorkWindow.IsFillEnabled, "쉬는 주민이 없는데 버튼이 켜져 있다");

            // 칸을 누르면 풀리고 버튼이 다시 켜진다. 목장이 비었으니 다시 목장이다.
            ClickCell(FindWorkRow(RanchJob), NabiColumn);
            AssertWorkers(KkamiId, string.Empty, string.Empty, MochiId);
            Assert.IsTrue(WorkWindow.IsFillEnabled, "주민이 쉬게 됐는데 버튼이 꺼져 있다");
            ClickFill();
            AssertWorkers(KkamiId, NabiId, string.Empty, MochiId);
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Fill_ClosedJobsAndLowFriendship_AreSkipped()
        {
            // 공방을 짓기 전: 셋째 주민이 채집으로 간다. 공방의 줄은 있지만 꺼져 있다.
            yield return LoadBoard(NoLevel, null, null);
            yield return OpenWorkBoard();
            Assert.AreEqual(WorkStatus.NoAtelier, Work.GetStatus(AtelierJob));
            for (int column = MochiColumn; column <= KkamiColumn; column++)
            {
                Assert.IsFalse(WorkWindow.IsCellEnabled(FindWorkRow(AtelierJob), column), "짓지 않은 공방의 버튼이 켜져 있다");
            }

            ClickFill();
            AssertWorkers(MochiId, NabiId, string.Empty, KkamiId);
            yield return CloseWorkBoard();

            // Mochi 가 아직 덜 친하다.
            yield return LoadBoard(FirstLevel, Friendship(NoPoints, PlayModeTestHelpers.WorkMinLevelPoints, PlayModeTestHelpers.WorkMinLevelPoints), null);
            yield return OpenWorkBoard();
            ClickFill();
            AssertWorkers(NabiId, KkamiId, string.Empty, string.Empty);
            Assert.IsFalse(WorkWindow.IsFillEnabled, "덜 친한 주민만 남았는데 버튼이 켜져 있다");
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Fill_NothingToFillOrWindowClosed_DoesNothing()
        {
            // 아무와도 친하지 않다: 버튼이 꺼져 있고, 코드로 눌러도 요청이 와도 그대로다 (안내도 없다).
            yield return LoadBoard(FirstLevel, Friendship(NoPoints, NoPoints, NoPoints), null);
            yield return OpenWorkBoard();
            Assert.IsFalse(WorkWindow.IsFillEnabled);
            ClickFill();
            AssertWorkers(string.Empty, string.Empty, string.Empty, string.Empty);
            Assert.IsFalse(Notice.IsVisible, "채운 것이 없는데 안내가 떴다");
            yield return CloseWorkBoard();

            // 닫힌 창의 버튼은 요청을 내지 않는다.
            yield return LoadBoard(FirstLevel, null, null);
            ClickFill();
            AssertWorkers(string.Empty, string.Empty, string.Empty, string.Empty);
        }

        [UnityTest]
        public IEnumerator AtelierBuilt_Notice_IsFollowedByWhereToHireOnce()
        {
            yield return LoadBoard(NoLevel, null, null);

            Assert.IsTrue(Atelier.Expand());
            Assert.AreEqual(BuiltText, Notice.Text);
            Notice.Advance(OneNoticeSeconds);
            Assert.IsTrue(Notice.IsVisible, "일꾼을 맡기는 곳의 안내가 이어지지 않았다");
            Assert.AreEqual(HireText, Notice.Text);
            Notice.Advance(OneNoticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "안내가 되풀이된다");

            // 넓힐 때는 이어지지 않는다.
            Assert.IsTrue(Atelier.Expand());
            Assert.AreEqual(ExpandedText, Notice.Text);
            Notice.Advance(OneNoticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "넓혔는데 일꾼 안내가 이어졌다");
        }

        [UnityTest]
        public IEnumerator Capture_Board_EveryState([Values(EnglishCode, KoreanCode)] string locale)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            yield return LoadBoard(NoLevel, null, HandPlaced(WaterJobJson(NabiId)));
            yield return ShootBoard(directory, "1-before-build-" + locale, locale, null);

            yield return LoadBoard(FirstLevel, null, HandPlaced(WaterJobJson(NabiId)));
            yield return ShootBoard(directory, "2-built-" + locale, locale, null);

            // 채운 뒤에는 채울 것이 없어 버튼이 꺼져 있다.
            yield return ShootBoard(directory, "3-filled-" + locale, locale, ClickFill);

            yield return LoadBoard(FirstLevel, null, HandPlaced(AtelierJobJson(KkamiId)));
            yield return ShootBoard(directory, "4-no-rancher-" + locale, locale, null);

            // 목장 일꾼이 일했지만 가져온 것이 없는 아침 (동물을 돌본 적이 없다).
            yield return LoadBoard(FirstLevel, null, HandPlaced(RanchJobJson(MochiId), AtelierJobJson(KkamiId)), 0);
            yield return Sleep();
            yield return ShootBoard(directory, "5-no-supplies-" + locale, locale, null);

            yield return LoadBoard(NoLevel, null, null);
            SelectLocale(locale);
            yield return null;
            Assert.IsTrue(Atelier.Expand());
            Notice.Advance(OneNoticeSeconds);
            SaveShots(directory, "6-hire-notice-" + locale);
            Notice.Advance(AllNoticesSeconds);
        }

        private IEnumerator ShootBoard(string directory, string name, string locale, Action act)
        {
            SelectLocale(locale);
            yield return null;
            yield return OpenWorkBoard();
            act?.Invoke();
            yield return null;
            SaveShots(directory, name);
            yield return CloseWorkBoard();
        }

        // 16:9 한 장과, 아래에 홈 막대가 있는 19.5:9 한 장.
        private static void SaveShots(string directory, string name)
        {
            SaveShot(Path.Combine(directory, FileNamePrefix + name + "-16x9.png"), NormalWidth, NormalHeight, null);

            // 여백은 찍는 그림의 픽셀로 잰다 (그때의 캔버스 배율이 그 그림의 것이다). 찍은 뒤에는 캔버스가 제 크기로 돌아오며 스스로 다시 맞춘다.
            SafeAreaFitter fitter = GameObject.Find(HudCanvasName).GetComponent<SafeAreaFitter>();
            float bottom = WideHeight * HomeBarRatio;
            SaveShot(
                Path.Combine(directory, FileNamePrefix + name + "-19x9.png"), WideWidth, WideHeight,
                () => fitter.Apply(new Rect(0f, bottom, Screen.width, Screen.height - bottom)));
        }

        private static void SaveShot(string path, int width, int height, Action beforeRender)
        {
            PlayModeTestHelpers.Capture(path, true, width, height, beforeRender);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        // 날 3, 집의 게시판 앞. 축사는 날 1 에 되살렸고 동물 셋을 tendedDay 에 돌봤다 (0 이면 돌본 적이 없다). residentsJson 이 null 이면 셋 다 문턱의 호감도다.
        // workJson 이 null 이면 빈 기록을 심는다 (섹션을 빼면 한 테스트에서 두 번째로 열 때 앞번의 기록이 파일에 남아 있다).
        private IEnumerator LoadBoard(int atelierLevel, string residentsJson, string workJson, int tendedDay = StartDay)
        {
            string animal = PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0);
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                StartDay,
                null,
                PlayModeTestHelpers.EconomyJson(SeededCoins),
                residentsJson,
                workJson ?? PlayModeTestHelpers.WorkJson(null),
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                PlayModeTestHelpers.RanchJson(animal, animal, animal),
                PlayModeTestHelpers.AtelierSectionId,
                PlayModeTestHelpers.AtelierJson(atelierLevel));
        }

        private void ClickFill()
        {
            PlayModeTestHelpers.Click(WorkWindow, FillButtonName);
        }

        // 창의 줄의 순서로 견준다.
        private void AssertWorkers(string water, string ranch, string atelier, string gather)
        {
            Assert.AreEqual(water, Work.GetWorkerId(WaterJob), "물 주기");
            Assert.AreEqual(ranch, Work.GetWorkerId(RanchJob), "동물 돌보기");
            Assert.AreEqual(atelier, Work.GetWorkerId(AtelierJob), "공방");
            Assert.AreEqual(gather, Work.GetWorkerId(GatherJob), "채집");
        }

        private static string Friendship(int mochi, int nabi, int kkami)
        {
            return PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, mochi, 0, 0),
                PlayModeTestHelpers.ResidentJson(NabiId, nabi, 0, 0),
                PlayModeTestHelpers.ResidentJson(KkamiId, kkami, 0, 0));
        }

        private static string HandPlaced(params string[] jobJsons)
        {
            return PlayModeTestHelpers.WorkJson(jobJsons);
        }

        private static string WaterJobJson(string residentId)
        {
            return PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, residentId, 0, 0);
        }

        private static string RanchJobJson(string residentId)
        {
            return PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, residentId, 0, 0);
        }

        private static string GatherJobJson(string residentId)
        {
            return PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, residentId, 0, 0);
        }

        private static string AtelierJobJson(string residentId)
        {
            return PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.AtelierJobId, residentId, 0, 0);
        }
    }
}
