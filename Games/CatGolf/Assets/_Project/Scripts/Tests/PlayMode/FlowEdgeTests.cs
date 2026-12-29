#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>화면이 바뀌는 틈: 구르던 공, 자정, 뒤로 갔다 온 앱, 쓸 수 없는 저장, 읽지 못한 씬. 기록이 엉뚱한 곳에 가지 않고 플레이어가 갇히지 않는다.</summary>
    public sealed class FlowEdgeTests : HoleSceneTestBase
    {
        private const float Settled = 0.45f;
        private const long OneDay = 86_400L;

        private readonly List<string> _crashes = new List<string>();
        private long _now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        private static CourseProgress Course => Services.Get<CourseProgress>();
        private static GameFlow Flow => Services.Get<GameFlow>();
        private static TitleScreen Title => Object.FindAnyObjectByType<TitleScreen>();

        [TearDown]
        public void StopListening()
        {
            Application.logMessageReceived -= OnLog;
            _crashes.Clear();
        }

        [UnityTest]
        public IEnumerator Later_OnTheEighthTap_ComesOnlyAfterTheBallStops()
        {
            yield return LoadHole(1);
            RollWeakly(ProgressRules.SkipStrokes - 1);
            yield return null;
            Assert.IsNull(GameObject.Find("LaterButton"), "전제: 일곱 번 쳤다");
            yield return Pull(new Vector2(4f, 0f));
            yield return null;
            Assert.AreEqual(ProgressRules.SkipStrokes, Play.Session.Strokes);
            Assert.IsTrue(Play.Session.IsRolling, "전제: 아직 구른다");
            Assert.IsNull(GameObject.Find("LaterButton"), "덮치려는 손가락을 먹는다");
            Assert.IsFalse(Game.CanSkip);

            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            yield return null;
            GameObject later = GameObject.Find("LaterButton");
            Assert.IsNotNull(later);
            Assert.IsTrue(Game.CanSkip);

            // 다시 치면 물러난다. 구르는 동안 그 자리를 눌러도 이 홀에 있다.
            Vector2 place = PixelOf(later);
            yield return Pull(new Vector2(-4f, 0f));
            yield return null;
            Assert.IsTrue(Play.Session.IsRolling, "전제");
            yield return TouchAt(Second, TouchPhase.Began, place);
            yield return TouchAt(Second, TouchPhase.Ended, place);
            Assert.AreEqual(1, Game.HoleNumber);
            Assert.IsFalse(Course.MarkOf(1).IsPassed);
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            yield return null;
            yield return TapButton("LaterButton");
            yield return null;
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.IsTrue(Course.MarkOf(1).IsSkipped);
        }

        /// <summary>바로 다시 하는 사람도 막힌 사람이다: 되돌린 판의 타수도 센다. 이미 넘은 홀에서는 지금 판만 센다.</summary>
        [UnityTest]
        public IEnumerator Later_AfterEightTapsAcrossRestarts_ComesOnlyOnAHoleNotYetPassed([Values(false, true)] bool isPassed)
        {
            if (isPassed) PassHoles(1);
            yield return LoadHole(1);
            for (int tap = 1; tap < ProgressRules.SkipStrokes; tap++)
            {
                RollWeakly(1);
                Assert.AreEqual(1, Play.Session.Strokes, "전제");
                yield return TapButton("RestartButton");
                yield return null;
                Assert.IsNull(GameObject.Find("LaterButton"), tap + "번 쳤다");
            }

            RollWeakly(1);
            yield return null;
            yield return null;
            Assert.AreEqual(!isPassed, GameObject.Find("LaterButton") != null);
            if (isPassed) yield break;
            yield return TapButton("LaterButton");
            yield return null;
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.IsTrue(Course.MarkOf(1).IsSkipped);
            Assert.AreEqual(0, Play.TotalStrokes, "다음 홀은 처음부터 센다");
        }

        /// <summary>결과 띠가 떠 있는 동안 다음 홀의 방을 뒤에서 만들고, "다음" 이 그것을 연다.</summary>
        [UnityTest]
        public IEnumerator NextHole_IsMadeWhileTheResultIsShown_AndOpenedByNext()
        {
            yield return LoadHole(1);
            yield return HoleOut();
            yield return WaitUntil(() => Runner.Maker.IsReady, "뒤에서 만든 방");
            Assert.AreEqual(1, Game.HoleNumber, "하던 홀은 그대로다");
            WalkMap made = MadeRoom().Map;
            Press("NextButton");
            yield return null;
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.AreSame(made, Play.Map, "만들어 둔 것을 쓰지 않았다");
            Assert.IsFalse(Runner.Maker.HasRoom, "꺼낸 뒤에는 쥐고 있지 않는다");
        }

        /// <summary>만들어 둔 방은 다시 하거나, 다른 홀로 가거나, 씬을 떠나면 버린다.</summary>
        [UnityTest]
        public IEnumerator NextHole_MadeButNotTaken_IsForgotten()
        {
            PassHoles(5);
            yield return LoadHole(1);
            yield return HoleOut();
            yield return WaitUntil(() => Runner.Maker.IsReady, "뒤에서 만든 방");
            Press("ResultRestartButton");
            Assert.IsFalse(Runner.Maker.HasRoom, "다시 하기");
            yield return null;
            Assert.AreEqual(1, Game.HoleNumber);

            yield return HoleOut();
            yield return WaitUntil(() => Runner.Maker.IsReady, "다시 만든 방");
            Game.Open(4);
            Assert.IsFalse(Runner.Maker.HasRoom, "다른 홀");
            Assert.AreEqual(4, Game.HoleNumber);

            yield return HoleOut();
            yield return WaitUntil(() => Runner.Maker.HasRoom, "만드는 중");
            RoomMaker left = Runner.Maker;
            yield return OpenTitle();
            Assert.IsFalse(left.HasRoom, "떠난 씬");
        }

        [UnityTest]
        public IEnumerator Rulebook_PickedNewCourseWhileRolling_TellsTheStory_AndTheBallScoresNothing()
        {
            PassHoles(9);
            yield return LoadHole(9);
            yield return Pull(new Vector2(0f, -7f));
            yield return null;
            Assert.IsTrue(Play.Session.IsRolling, "전제");
            yield return TapButton("PauseButton");
            yield return null;
            yield return TapButton("PauseBookButton");
            yield return new WaitForSecondsRealtime(Settled);
            yield return TapButton("TabBackyard");
            yield return new WaitForSecondsRealtime(Settled);
            yield return TapButton("HoleSlot1");
            yield return null;
            var story = Object.FindAnyObjectByType<StoryScreen>();
            Assert.IsNotNull(story, "마당을 처음 여는 그림");
            Assert.AreEqual(StoryPage.AfterLiving, Flow.Story);
            Assert.IsFalse(Play.Session.IsRolling, "그림 밑에서 공이 계속 구른다");

            // 그림 밑의 판이 어떻게 되든 열릴 홀의 기록이 아니다
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            Game.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(Course.MarkOf(10).IsPassed);
            yield return PassStory();
            Assert.AreEqual(10, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes);
        }

        [UnityTest]
        public IEnumerator Daily_LeftWhileRolling_NeverScoresTheCourse()
        {
            FinishLivingRoom();
            yield return OpenDaily();
            List<StrokeRecord> round = HoleBot.Solve(Play);
            yield return Pull(new Vector2(0f, -7f));
            yield return TapButton("PauseButton");
            yield return null;
            string course = Course.CaptureState();
            string ghosts = Services.Get<GhostBook>().CaptureState();

            // 타이틀의 씬이 오기까지 몇 프레임이 있다. 그 사이에 공이 들어가고 앱이 뒤로 간다.
            Press("TitleButton");
            Assert.AreEqual(FlowStep.Title, Flow.Step);
            Assert.IsFalse(Play.Session.IsRolling);
            HoleReplay.Run(Play.Session, round);
            Game.SendMessage("OnApplicationPause", true);
            Press("RestartButton");

            Assert.AreEqual(course, Course.CaptureState());
            Assert.AreEqual(ghosts, Services.Get<GhostBook>().CaptureState());
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Daily_NextThenRestart_KeepsYesterdayOfThePlainHole()
        {
            FinishLivingRoom();
            yield return LoadHole(1);
            DailySetAsset set = UnityEditor.AssetDatabase.LoadAssetAtPath<DailySetAsset>("Assets/_Project/Data/SO_DailySet_Main.asset");
            int day = Services.Get<DayClock>().Today;
            while (!set.VariantOf(day).IsFlipped) day++;
            int number = set.VariantOf(day).Number;
            yield return LoadHole(number);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return null;
            yield return null;
            var ghosts = Services.Get<GhostBook>();
            string before = ghosts.CaptureState();
            StringAssert.Contains("\"_hole\":" + number, before, "전제: 어제의 나가 적혔다");

            _now += (day - Services.Get<DayClock>().Today) * OneDay;
            yield return OpenDaily();
            Assert.AreEqual(number, Game.HoleNumber);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return WaitUntil(() => GameObject.Find("ResultBand") != null, "결과 띠");
            yield return new WaitForSeconds(1.4f);
            Press("NextButton");
            Press("ResultRestartButton");
            Assert.AreEqual(before, ghosts.CaptureState());
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator DailyWindow_LeftOpenOverMidnight_ShowsAndStartsTheNewDay()
        {
            FinishLivingRoom();
            yield return OpenTitle();
            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            string first = DailyDate();
            AssertMapIsOfToday();

            // 뒤로 보냈다가 다음 날 돌아왔다
            _now += OneDay;
            GameObject.Find("DailyPanel").SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
            yield return null;
            string second = DailyDate();
            AssertMapIsOfToday();
            Assert.AreNotEqual(first, second);

            // 켜 둔 채 자정을 넘겼다: 창이 스스로 새 날로 바뀌고, 한 번 누르면 보이는 그 홀로 간다
            _now += OneDay;
            yield return WaitUntil(() => DailyDate() != second, "새 날의 창");
            int shown = Services.Get<DayClock>().Today;
            yield return TapButton("DailyPlayButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.IsTrue(Flow.IsDaily);
            Assert.AreEqual(shown, Flow.DailyDay);
        }

        /// <summary>시간대를 읽는 것은 폰에서 화면이 멎을 만큼 느리다. 창을 열 때 읽고, 떠 있는 동안의 되풀이 검사는 읽지 않는다.</summary>
        [UnityTest]
        public IEnumerator DailyWindow_LeftOpen_NeverReadsTheTimeZoneAgain()
        {
            int reads = 0;
            FinishLivingRoom();
            ColdStart(SystemLanguage.English, () => _now, () =>
            {
                reads++;
                return TimeZoneInfo.Utc;
            });
            yield return OpenTitle();
            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            Assert.Greater(reads, 0, "전제: 창을 열 때 읽었다");
            int opened = reads;
            for (int second = 0; second < 5; second++)
            {
                _now++;
                yield return new WaitForSeconds(1f);
            }

            Assert.AreEqual(opened, reads);
        }

        /// <summary>창이 바뀌기도 전에 눌렀다: 보이던 홀이 아닌 홀로 데려가지 않는다.</summary>
        [UnityTest]
        public IEnumerator DailyWindow_PressedAtMidnightItself_ShowsTheNewDayFirst()
        {
            FinishLivingRoom();
            yield return OpenTitle();
            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            string first = DailyDate();
            _now += OneDay;
            GameObject.Find("DailyPlayButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreNotEqual(first, DailyDate());
            yield return new WaitForSeconds(Settled);
            Assert.AreEqual(SceneNames.Title, Services.Get<ISceneFlow>().CurrentScene);
        }

        [UnityTest]
        public IEnumerator Title_WhileTheBallRolls_NeverAllocates()
        {
            PassHoles(9);
            Assert.IsTrue(Services.Get<BallChoice>().ChooseBall(BallKind.Yarn), "전제: 얻은 공이다");
            yield return OpenTitle();
            var room = Object.FindAnyObjectByType<TitleRoom>();
            var meter = new GameObject("Meter").AddComponent<FrameAllocations>();
            room.RollIn();
            yield return new WaitForSeconds(0.2f);
            meter.IsOn = true;
            yield return new WaitForSeconds(0.8f);
            meter.IsOn = false;
            Assert.AreEqual(0, meter.Count, "굴러 들어오기: " + meter.Report);
            yield return new WaitForSeconds(1f);

            room.RollOut();
            yield return null;
            meter.IsOn = true;
            yield return new WaitForSeconds(0.25f);
            meter.IsOn = false;
            Assert.AreEqual(0, meter.Count, "굴러 나가기: " + meter.Report);
            Assert.Greater(meter.Frames, 0);
            StringAssert.Contains(nameof(BallKind.Yarn), GameObject.Find("Ball").GetComponent<SpriteRenderer>().sprite.name);
        }

        // 주 파일만 깨짐, 둘 다 깨짐, 더 새 버전. 켠 뒤 한 번만 말한다.
        [UnityTest]
        public IEnumerator SaveProblem_IsToldOnceOnTheTitle([Values(SaveLoadProblem.UsedBackup, SaveLoadProblem.Damaged, SaveLoadProblem.NewerVersion)] SaveLoadProblem problem)
        {
            FinishLivingRoom();
            Course.SetLastHole(3);
            Services.Get<SaveSystem>().Save();
            string file = Services.Get<SaveSystem>().FilePath;
            Assert.IsTrue(File.Exists(file + ".bak"), "전제: 백업이 있다");
            LogAssert.ignoreFailingMessages = true;
            File.WriteAllText(file, problem == SaveLoadProblem.NewerVersion ? "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}" : "{");
            if (problem == SaveLoadProblem.Damaged) File.WriteAllText(file + ".bak", "xx");
            ColdStart(SystemLanguage.Korean, () => _now);
            Assert.AreEqual(problem, Services.Get<SaveSystem>().LoadProblem, "전제");

            yield return OpenTitle();
            GameObject notice = GameObject.Find("SaveNotice");
            Assert.IsNotNull(notice);
            Assert.IsNotEmpty(notice.GetComponentInChildren<TMP_Text>().text);
            yield return OpenTitle();
            Assert.IsNull(GameObject.Find("SaveNotice"), "켠 뒤 한 번이면 된다");
        }

        [UnityTest]
        public IEnumerator SaveFailure_IsToldOnTheTitle_UntilASaveGoesThrough()
        {
            PassHoles(3);
            var saves = Services.Get<SaveSystem>();
            string blocked = saves.FilePath + ".tmp";
            yield return OpenTitle();
            Assert.IsNull(GameObject.Find("SaveNotice"), "문제가 없으면 아무 말도 없다");

            // 임시 파일의 자리에 폴더가 있으면 쓸 수 없다: 디스크가 찬 것과 같은 길이다
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory(blocked);
            Assert.IsFalse(saves.Save());
            Assert.IsTrue(saves.IsFailing, "전제");
            yield return OpenTitle();
            Assert.IsNotNull(GameObject.Find("SaveNotice"));
            yield return TapButton("SettingsButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsTrue(Title.IsWindowOpen, "알림이 단추를 막지 않는다");
            yield return TapButton("SettingsCloseButton");
            yield return new WaitForSeconds(Settled);

            // 자리를 비우고 돌아왔다
            Directory.Delete(blocked);
            Title.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.IsFalse(saves.IsFailing);
            Assert.IsNull(GameObject.Find("SaveNotice"));
        }

        [UnityTest]
        public IEnumerator EndingNews_WhileASaveFails_LeavesThePlaceToTheNotice([Values(false, true)] bool isFailing)
        {
            PassHoles(HoleNumbers.Last);
            yield return OpenTitle();
            var saves = Services.Get<SaveSystem>();
            string blocked = saves.FilePath + ".tmp";
            if (isFailing)
            {
                LogAssert.ignoreFailingMessages = true;
                Directory.CreateDirectory(blocked);
            }

            Flow.GoTo(HoleNumbers.Last);
            Flow.Next();
            Assert.AreEqual(FlowStep.Ending, Flow.Step, "전제");
            Flow.EndEnding();
            yield return OpenTitle();
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(isFailing, GameObject.Find("SaveNotice") != null);
            Assert.AreEqual(isFailing ? 0f : 1f, GameObject.Find("NewsRow1").GetComponent<CanvasGroup>().alpha);
            if (isFailing) Directory.Delete(blocked);
        }

        /// <summary>9번 홀을 넣고, 그림을 보고, 10번으로 간다. 그림이 옅어지는 동안 밑에 비치는 것은 처음부터 10번이어야 한다.</summary>
        [UnityTest]
        public IEnumerator Story_AfterTheNinthHole_FadesOverTheTenth()
        {
            PassHoles(8);
            yield return LoadHole(9);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            Assert.IsTrue(Play.Session.IsHoled, "전제");
            var band = Object.FindAnyObjectByType<ResultBand>();
            yield return WaitUntil(() => band.IsSettled, "결과 띠");
            yield return TapButton("NextButton");
            yield return null;
            var story = Object.FindAnyObjectByType<StoryScreen>();
            Assert.IsNotNull(story);
            var veil = story.GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, veil.alpha, "그림이 올 때는 옅어지며 오지 않는다: 밑의 홀이 비치지 않는다");
            yield return new WaitForSeconds(Settled);
            yield return TouchAt(Second, TouchPhase.Began, PixelOf(story.gameObject));
            yield return TouchAt(Second, TouchPhase.Ended, PixelOf(story.gameObject));
            string name = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, GameText.HoleName(10));
            HoleData tenth = Services.Get<HoleShelf>().Take(10).ToHole();
            int seen = 0;
            while (story.isActiveAndEnabled)
            {
                if (veil.alpha < 1f)
                {
                    seen++;
                    Assert.AreEqual(10, Game.HoleNumber);
                    Assert.AreEqual((tenth.CupX, tenth.CupY, tenth.TeeX, tenth.TeeY), (Play.Field.Hole.CupX, Play.Field.Hole.CupY, Play.Field.Hole.TeeX, Play.Field.Hole.TeeY));
                    Assert.AreEqual("10", GameObject.Find("HoleBadge").GetComponentInChildren<TMPro.TMP_Text>().text);
                    Assert.IsTrue(Array.Exists(GameObject.Find("NamePlate").GetComponentsInChildren<TMPro.TMP_Text>(), text => text.text == name), "이름표");
                    Assert.IsFalse(band.IsShown, "앞 홀의 결과 띠");
                }

                yield return null;
            }

            Assert.Greater(seen, 0, "전제: 옅어지는 프레임이 있었다");
        }

        [UnityTest]
        public IEnumerator Story_AfterOneVeryLongFrame_IsStillThere()
        {
            yield return LoadHole(1);
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            story.Show(StoryPage.AfterLiving);
            yield return new WaitForSeconds(0.5f);
            Thread.Sleep(6500);
            yield return null;
            yield return null;
            Assert.IsTrue(story.IsShown, "앱이 뒤에 있던 시간을 본 시간으로 친다");
        }

        /// <summary>그림 뒤에 여는 홀이 오래 걸려도 그림은 여러 프레임에 걸쳐 옅어진다.</summary>
        [UnityTest]
        public IEnumerator Story_WhenTheNextHoleTakesLong_StillFades()
        {
            yield return LoadHole(1);
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            var veil = story.GetComponent<CanvasGroup>();
            story.Finished += () => Thread.Sleep(400);
            story.Show(StoryPage.AfterLiving);
            yield return new WaitForSeconds(Settled);
            yield return TouchAt(Second, TouchPhase.Began, PixelOf(story.gameObject));
            yield return TouchAt(Second, TouchPhase.Ended, PixelOf(story.gameObject));
            Assert.IsFalse(story.IsShown, "전제: 넘겼다");
            yield return null;
            Assert.IsTrue(story.isActiveAndEnabled, "툭 사라졌다");
            Assert.Greater(veil.alpha, 0.5f);
            yield return WaitUntil(() => !story.isActiveAndEnabled, "다 걷히기");
        }

        /// <summary>소식이 뜬 바로 뒤에 앱이 뒤로 갔다 오거나 화면이 멎어도 소식은 읽을 만큼 떠 있다.</summary>
        [UnityTest]
        public IEnumerator News_AfterOneVeryLongFrame_IsStillThere()
        {
            yield return LoadHole(1);
            var tag = Object.FindAnyObjectByType<NewsTag>();
            tag.Show(new HoleNews { Balls = new[] { BallKind.Yarn }, Extras = new[] { RuleExtra.FirstSplash } }, 1, 0f);
            NewsRow[] rows = tag.GetComponentsInChildren<NewsRow>(true);
            yield return WaitUntil(() => rows[0].Alpha >= 1f, "첫 소식");
            Assert.AreEqual(0f, rows[1].Alpha, "전제: 둘째는 아직이다");
            Thread.Sleep(3000);
            yield return null;
            yield return null;
            Assert.AreEqual(1f, rows[0].Alpha, "본 적 없는 시간을 본 시간으로 친다");
            Assert.AreEqual(0f, rows[1].Alpha, "둘째가 첫째와 함께 튀어나왔다");
        }

        [UnityTest]
        public IEnumerator Ending_ClosedDuringTheCredits_IsSeen_AndTheGolfBallIsKept()
        {
            PassHoles(HoleNumbers.Last);
            Flow.Continue();
            Assert.AreEqual(FlowStep.Ending, Flow.Step, "전제");
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return null;
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            yield return WaitUntil(() => ending.IsWaiting, "굴러온 공");
            Assert.IsFalse(Course.IsEndingSeen, "마지막 장면은 아직이다");
            yield return TouchAt(Second, TouchPhase.Began, PixelOf(ending.gameObject));
            yield return TouchAt(Second, TouchPhase.Ended, PixelOf(ending.gameObject));
            yield return WaitUntil(() => ending.IsOnPages, "크레딧");

            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Course.IsEndingSeen);
            Assert.IsTrue(Course.Owns(BallKind.Golf));
        }

        [UnityTest]
        public IEnumerator NewBallAndDaily_OpenedBySkipping_KeepTheirMarksUntilSeen()
        {
            PassHoles(8);
            Flow.GoTo(9);
            CollectionAssert.IsNotEmpty(Flow.Skip(ProgressRules.SkipStrokes).Balls, "전제: 거실의 끝에서 공이 나온다");
            ColdStart(SystemLanguage.English);
            yield return OpenTitle();
            Assert.IsNotNull(GameObject.Find("BookNew"));
            Assert.IsNotNull(GameObject.Find("DailyNew"));

            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsNotNull(GameObject.Find("TabBallsNew"));
            yield return TapButton("TabBalls");
            yield return new WaitForSeconds(Settled);
            Assert.IsNotNull(GameObject.Find("BallSlotYarn").transform.Find("BallNew"));
            Assert.IsTrue(GameObject.Find("BallSlotYarn").transform.Find("BallNew").gameObject.activeSelf);
            Assert.IsFalse(GameObject.Find("BallSlotBell").transform.Find("BallNew").gameObject.activeSelf, "처음부터 있던 공");
            Assert.IsFalse(GameObject.Find("BallSlotWalnut").transform.Find("BallNew").gameObject.activeSelf, "못 얻은 공");
            yield return TapButton("BallSlotYarn");
            yield return TapButton("BookCloseButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsNull(GameObject.Find("BookNew"), "본 뒤에는 꺼진다");
            Assert.IsNotNull(GameObject.Find("DailyNew"), "저마다 따로다");
            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("DailyCloseButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsNull(GameObject.Find("DailyNew"));

            ColdStart(SystemLanguage.English);
            yield return OpenTitle();
            Assert.IsNull(GameObject.Find("BookNew"));
            Assert.IsNull(GameObject.Find("DailyNew"));
        }

        [UnityTest]
        public IEnumerator Title_WhenTheHoleCannotBeOpened_ListensAgain()
        {
            PassHoles(9);
            Services.Unregister<ISceneFlow>();
            Services.Register<ISceneFlow>(new BrokenSceneFlow());
            yield return OpenTitle();
            float home = GameObject.Find("Ball").transform.position.x;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("열 수 없는 씬"));
            yield return TapButton("StartButton");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(FlowStep.Title, Flow.Step);
            Assert.AreEqual(home, GameObject.Find("Ball").transform.position.x, 0.001f, "공이 나간 채로 남았다");
            yield return TapButton("SettingsButton");
            yield return null;
            Assert.IsTrue(Title.IsWindowOpen, "아무것도 눌리지 않는 타이틀에 갇혔다");
        }

        [UnityTest]
        public IEnumerator Fur_ThatCannotBeRead_LeavesTheOneBefore()
        {
            UseWardrobe(fur => fur == "Tuxedo" ? "Look_Missing" : HeroWardrobe.AddressOf(fur));
            yield return OpenTitle();
            yield return TapButton("CatButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("FurTuxedo");
            yield return null;
            Assert.AreEqual("Tuxedo", Services.Get<BallChoice>().Fur, "고른 것은 남는다");
            StringAssert.Contains(HeroFurs.Default, GameObject.Find("Hero").GetComponentInChildren<SpriteRenderer>().sprite.name);

            // 앞의 털이 없으면 기본 털이다
            UseWardrobe(fur => fur == "Tuxedo" ? "Look_Missing" : HeroWardrobe.AddressOf(fur));
            yield return LoadHole(2);
            StringAssert.Contains(HeroFurs.Default, GameObject.Find("Hero").GetComponentInChildren<SpriteRenderer>().sprite.name);
            AssertNoCrash();
        }

        [UnityTest]
        public IEnumerator Fur_NoneReadable_ShowsTheScreensWithoutTheCat_AndTheHoleGoesBackToTheTitle()
        {
            PassHoles(HoleNumbers.Last);
            UseWardrobe(fur => "Look_Missing");
            yield return OpenTitle();
            Assert.IsNull(GameObject.Find("Hero"));
            Assert.IsNotNull(GameObject.Find("StartButton"));

            Flow.Continue();
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return new WaitForSeconds(0.5f);
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            Assert.IsNotNull(ending);
            ending.gameObject.SetActive(false);
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            foreach (StoryPage page in Enum.GetValues(typeof(StoryPage)))
            {
                story.Show(page);
                yield return new WaitForSeconds(0.1f);
            }

            Object.FindAnyObjectByType<GameScreen>().Open(5);
            Assert.AreEqual(FlowStep.Title, Flow.Step);
            yield return WaitForScene(SceneNames.Title);
            AssertNoCrash();
        }

        private void UseWardrobe(Func<string, string> addressOf)
        {
            Services.Unregister<HeroWardrobe>();
            Services.Register(new HeroWardrobe(addressOf));

            // 못 읽었다는 로그는 나야 한다. 그 뒤에 던지는 것만 본다.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        private void OnLog(string text, string trace, LogType type)
        {
            if (type == LogType.Exception && text.Contains(nameof(NullReferenceException))) _crashes.Add(text + "\n" + trace);
        }

        private void AssertNoCrash()
        {
            Assert.IsEmpty(_crashes, string.Join("\n", _crashes));
        }

        // 티와 컵을 옮긴 홀이라 바탕 홀의 그림이면 틀린 자리를 보인다. 그림 안의 자리는 golf_check.py 가 본다.
        private static void AssertMapIsOfToday()
        {
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<DailySetAsset>("Assets/_Project/Data/SO_DailySet_Main.asset");
            int index = DailyCalendar.IndexOf(Services.Get<DayClock>().Today, set.Count);
            Assert.AreEqual("SPR_DailyMini_" + (index + 1).ToString("00"), GameObject.Find("DailyMap").GetComponent<Image>().sprite.name);
        }

        private static string DailyDate()
        {
            return GameObject.Find("DailyDate").GetComponent<TMP_Text>().text;
        }

        private IEnumerator HoleOut()
        {
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            Assert.IsTrue(Play.Session.IsHoled, "전제");
            var band = Object.FindAnyObjectByType<ResultBand>();
            yield return WaitUntil(() => band.IsSettled, "결과 띠");
        }

        private HoleRoom MadeRoom()
        {
            FieldInfo task = typeof(RoomMaker).GetField("_task", BindingFlags.NonPublic | BindingFlags.Instance);
            return ((Task<HoleRoom>)task.GetValue(Runner.Maker)).Result;
        }

        // 두 손가락이 한 프레임에 누른 것과 같다
        private static void Press(string button)
        {
            GameObject.Find(button).GetComponent<Button>().onClick.Invoke();
        }

        private static void PassHoles(int last)
        {
            for (int number = HoleNumbers.First; number <= last; number++) Course.SetMark(number, new HoleMark(3, false, false, false));
            Course.SetLastHole(last);
        }

        private static IEnumerator OpenTitle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitForScene(string scene)
        {
            var flow = Services.Get<ISceneFlow>();
            yield return WaitUntil(() => flow.CurrentScene == scene && !flow.IsLoading, scene + " 씬");
            yield return null;
            yield return null;
        }

        private void RollWeakly(int count)
        {
            var weak = new List<StrokeRecord>();
            for (int i = 0; i < count; i++) weak.Add(new StrokeRecord(ShotInput.FromAngle(i % 2 * Math.PI, 1.2, Play.Field.Tuning), 0, default));
            HoleReplay.Run(Play.Session, weak);
        }

        private IEnumerator OpenDaily()
        {
            Flow.GoToTitle();
            Assert.IsTrue(Flow.TryStartDaily());
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return FindHole();
        }

        // 거실을 다 넘어간 저장에서 시작한다. 시계는 가짜다.
        private void FinishLivingRoom()
        {
            ColdStart(SystemLanguage.English, () => _now);
            for (int number = HoleNumbers.First; number <= HoleNumbers.CourseLength; number++) Course.SetMark(number, default(HoleMark).WithSkip());
            Services.Get<SaveSystem>().Save();
        }

        private sealed class BrokenSceneFlow : ISceneFlow
        {
            public event Action<string> SceneLoaded
            {
                add { }
                remove { }
            }

            public string CurrentScene => SceneManager.GetActiveScene().name;
            public bool IsLoading => false;

            public Awaitable LoadAsync(string sceneName)
            {
                throw new InvalidOperationException("열 수 없는 씬: " + sceneName);
            }
        }
    }
}
#endif
