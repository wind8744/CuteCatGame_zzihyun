#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>저장과 흐름을 진짜 씬에서 본다 (허브 §9, §16.4): 껐다 켜도 이어지고, 어제의 나가 함께 구르고, 오늘의 홀이 열리고, 설정이 먹는다.</summary>
    public sealed class ProgressPlayTests : HoleSceneTestBase
    {
        private const int Tries = 10;
        private const float PounceLength = 12f;
        private const float WideEnough = 15f;

        // 넣은 뒤 누름이 다음 홀로 넘기기까지
        private const float UntilNext = 1.4f;

        private long _now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        private PhoneScreen _screen;

        private static CourseProgress Course => Services.Get<CourseProgress>();
        private static GameFlow Flow => Services.Get<GameFlow>();

        [TearDown]
        public void ReleaseScreen()
        {
            _screen?.Release();
            _screen = null;
        }

        [UnityTest]
        public IEnumerator HolesOneToThree_ByTouch_ThenRelaunched_GoOnAtFour()
        {
            yield return OpenTitle();
            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            for (int number = 1; number <= 3; number++)
            {
                Assert.AreEqual(number, Game.HoleNumber);
                yield return PlayUntilHoled();
                yield return null;
                Assert.IsTrue(Course.MarkOf(number).IsHoled);
                Assert.IsTrue(Services.Get<Rulebook>().IsNew(number));
                yield return new WaitForSeconds(UntilNext);
                yield return Pull(Vector2.zero);
                yield return null;
            }

            Assert.AreEqual(4, Game.HoleNumber);
            string before = CaptureAll();

            // 저장하지 않고 죽은 것과 같다: 마지막 저장은 세 번째 홀을 넣은 순간이다
            ColdStart(SystemLanguage.English);
            yield return OpenTitle();
            Assert.AreEqual(4, Flow.ResumeHole);
            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            Assert.AreEqual(4, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.AreEqual(before, CaptureAll());
        }

        [UnityTest]
        public IEnumerator EveryHole_Relaunched_KeepsTheProgressAndBringsTheGhost()
        {
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Assert.AreEqual(number, Flow.ResumeHole);
                yield return OpenGame();
                Assert.AreEqual(number, Game.HoleNumber);
                Assert.IsNull(Runner.Ghost, "첫 판에는 어제의 나가 없다: 홀 " + number);
                List<StrokeRecord> round = HoleBot.Solve(Play);
                Assert.IsTrue(HoleReplay.Run(Play.Session, round) && Play.Session.IsHoled, "전제: 넣는 길을 찾는다. 홀 " + number);
                yield return null;
                yield return null;
                Assert.AreEqual(round.Count, Course.MarkOf(number).BestStrokes, "홀 " + number);
                string before = CaptureAll();

                // 기록을 프레임 사이에 밀어 넣어 "배웠다" 가 저장보다 늦게 온다. 손으로 칠 때는 구른 프레임에 먼저 온다 (위의 터치 테스트).
                Game.SendMessage("OnApplicationPause", true);
                ColdStart(SystemLanguage.English);
                Assert.AreEqual(before, CaptureAll(), "껐다 켰더니 다르다: 홀 " + number);

                // 같은 홀을 다시 열면 그 판이 따라온다
                yield return LoadHole(number);
                Assert.IsNotNull(Runner.Ghost, "저장한 판이 다시 굴러가지 않는다: 홀 " + number);
                ColdStart(SystemLanguage.English);
            }

            Assert.IsTrue(ProgressRules.IsEveryHolePassed(Course.Marks));
            Flow.Continue();
            Assert.AreEqual(FlowStep.Ending, Flow.Step);
        }

        [UnityTest]
        public IEnumerator Holed_IsOnTheDiskBeforeTheResultBand()
        {
            yield return LoadHole(1);
            string file = Services.Get<SaveSystem>().FilePath;
            Assert.IsFalse(File.Exists(file));
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return null;
            yield return null;
            Assert.IsNull(GameObject.Find("ResultBand"), "전제: 띠는 아직이다");
            var reader = new CourseProgress(new SaveSystem(Path.GetDirectoryName(file)));
            Assert.IsTrue(reader.MarkOf(1).IsHoled);
        }

        [UnityTest]
        public IEnumerator Holed_ThenRestartedAtOnce_IsStillRecorded()
        {
            yield return LoadHole(1);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return TapButton("RestartButton");
            yield return null;
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.IsTrue(Course.MarkOf(1).IsHoled);
            Assert.IsNotNull(Runner.Ghost, "방금 넣은 판이 다음 판부터 따라온다");
        }

        [UnityTest]
        public IEnumerator Paused_ByTheSystem_SavesWhatWasLearnedAndTheLastHole()
        {
            yield return LoadHole(2);
            yield return Pull(new Vector2(0f, -10f));
            yield return null;
            Game.SendMessage("OnApplicationPause", true);

            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Flow.HasLearnedTap);
            Assert.AreEqual(2, Course.LastHole);
            Assert.AreEqual(0, Course.MarkOf(2).BestStrokes, "홀 중간은 남지 않는다");
        }

        [UnityTest]
        public IEnumerator Ghost_StartsWithEachTap_StaysFaint_AndNeverAllocates()
        {
            yield return LoadHole(2);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return Pull(new Vector2(0f, -7f));
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Assert.IsFalse(view.Yesterday.IsShown, "첫 판");
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return new WaitForSeconds(0.6f);
            yield return TapButton("ResultRestartButton");
            yield return null;
            Assert.IsNotNull(Runner.Ghost);
            Assert.IsFalse(view.Yesterday.IsShown, "치기 전에는 사람의 공과 겹쳐 있어 보이지 않는다");

            var meter = new GameObject("Meter").AddComponent<FrameAllocations>();
            Runner.Happened += moment => meter.LastMoment = moment.Kind;
            yield return Pull(new Vector2(0f, -7f));
            yield return null;
            Assert.IsTrue(view.Yesterday.IsShown);
            Assert.That(GameObject.Find("YesterdayBall").GetComponent<SpriteRenderer>().color.a, Is.InRange(0.2f, 0.5f), "사람의 공과 헷갈리지 않게 옅다");
            Assert.AreEqual(1f, GameObject.Find("Ball/Ball").GetComponent<SpriteRenderer>().color.a, "전제: 사람의 공은 짙다");
            Assert.AreEqual(1, Runner.Ghost.Session.Strokes);
            Runner.Restart();
            yield return Pull(new Vector2(0f, -7f));
            yield return null;
            meter.IsOn = true;
            yield return WaitUntil(() => !Play.Session.IsRolling && !Runner.Ghost.Session.IsRolling, "둘 다 서기");
            meter.IsOn = false;
            Assert.AreEqual(0, meter.Count, meter.Report);
            Assert.Greater(meter.Frames, 0);

            Runner.Restart();
            yield return Pull(new Vector2(0f, -7f));
            yield return null;
            Assert.IsTrue(view.Yesterday.IsShown);
            Services.Get<GolfSettings>().SetGhost(false);
            yield return null;
            Assert.IsFalse(view.Yesterday.IsShown, "설정으로 끈다");
        }

        [UnityTest]
        public IEnumerator Settings_ChangeHowItPlays()
        {
            var golf = Services.Get<GolfSettings>();
            golf.SetPullForward(true);
            golf.SetAutoSlow(false);
            yield return LoadHole(2);
            Assert.IsFalse(Play.IsAutoSlowOn);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, 10f));
            Play.Shot.GetDirection(out double x, out double y);
            Assert.AreEqual(1.0, y, 0.001, "위로 당기면 위로 나간다");
            Assert.AreEqual(0.0, x, 0.001);
            yield return Touch(First, TouchPhase.Moved, Vector2.zero);
            yield return Touch(First, TouchPhase.Ended, Vector2.zero);

            golf.SetPullForward(false);
            golf.SetAutoSlow(true);
            Assert.IsTrue(Play.IsAutoSlowOn, "열린 홀에도 바로 먹는다");
            Assert.IsFalse(Play.IsPullForward);
        }

        [UnityTest]
        public IEnumerator LeftHand_MovesTheButtonsAcross_AndBack()
        {
            yield return LoadHole(1);
            float middle = UnityEngine.Screen.width * 0.5f;
            float right = PixelOf(GameObject.Find("RestartButton")).x;
            Assert.Greater(right, middle);
            Services.Get<DeviceSettings>().SetLeftHanded(true);
            yield return null;
            yield return null;
            Assert.AreEqual(2f * middle - right, PixelOf(GameObject.Find("RestartButton")).x, 1f);
            yield return Pull(new Vector2(0f, -7f));
            yield return TapButton("RestartButton");
            Assert.AreEqual(0, Play.Session.Strokes, "옮긴 자리에서 눌린다");

            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return WaitUntil(() => GameObject.Find("ResultBand") != null, "결과 띠");
            yield return new WaitForSeconds(0.4f);
            float next = PixelOf(GameObject.Find("NextButton")).x;
            float first = PixelOf(GameObject.Find("StampIn")).x;
            float last = PixelOf(GameObject.Find("StampBest")).x;
            Assert.Less(next, middle);
            Assert.Greater(first, middle);
            Assert.Less(first, last, "도장의 차례는 그대로다");
            Services.Get<DeviceSettings>().SetLeftHanded(false);
            yield return null;
            yield return null;
            Assert.Greater(PixelOf(GameObject.Find("NextButton")).x, middle);
        }

        [UnityTest]
        public IEnumerator Skip_AfterEightStrokes_GoesOn()
        {
            yield return LoadHole(1);
            for (int i = 1; i <= ProgressRules.SkipStrokes; i++)
            {
                Assert.IsFalse(Game.CanSkip);
                yield return Pull(new Vector2(i % 2 == 0 ? 4f : -4f, 0f));
                Assert.AreEqual(i, Play.Session.Strokes, "전제: 들어가지 않는 약한 톡");
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Game.CanSkip);
            Game.Skip();
            Assert.AreEqual(2, Game.HoleNumber);
            CollectionAssert.Contains(Game.News.Extras, RuleExtra.EighthStroke);
            ColdStart(SystemLanguage.English);
            Assert.AreEqual(2, Flow.ResumeHole);
        }

        [UnityTest]
        public IEnumerator Daily_OnEveryFlippedDay_DrawsTheRoomTheOtherWayRound()
        {
            FinishLivingRoom();
            yield return LoadHole(1);
            DailySetAsset set = LoadDailySet();
            int today = Services.Get<DayClock>().Today;
            var seen = new HashSet<int>();
            for (int day = today; day < today + set.Count; day++)
            {
                HoleVariant variant = set.VariantOf(day);
                if (!variant.IsFlipped || !seen.Add(variant.Number)) continue;
                _now += (day - Services.Get<DayClock>().Today) * 86_400L;
                yield return OpenDaily();
                Assert.AreEqual(day, Flow.DailyDay);
                Assert.AreEqual(variant.Number, Game.HoleNumber);
                Assert.IsNull(Runner.Ghost);
                HoleData hole = Play.Field.Hole;
                Assert.AreEqual(-variant.TeeX, hole.TeeX, 1e-9);
                Assert.IsTrue(GameObject.Find("Floor").GetComponent<SpriteRenderer>().flipX);
                AssertAt("Tee", hole.TeeX, hole.TeeY);
                AssertAt("Cup", hole.CupX, hole.CupY);
            }

            Assert.Greater(seen.Count, 10, "전제: 뒤집은 날이 여럿이다");
        }

        [UnityTest]
        public IEnumerator Daily_PastMidnight_IsRecordedOnTheDayItStarted_AndGoesBackToTheTitle()
        {
            FinishLivingRoom();
            string course = Course.CaptureState();
            yield return OpenDaily();
            int day = Flow.DailyDay;
            _now += 86_400L;
            yield return Pull(new Vector2(0f, -7f));
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Runner.Restart();
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            int strokes = Play.Session.Strokes;
            yield return null;
            yield return null;
            CollectionAssert.Contains(Game.News.Extras, RuleExtra.FirstDaily);
            yield return new WaitForSeconds(UntilNext);
            yield return Pull(Vector2.zero);
            yield return WaitForScene(SceneNames.Title);

            ColdStart(SystemLanguage.English, () => _now);
            Assert.IsTrue(Services.Get<DailyDiary>().TryGet(day, out DailyMark mark));
            Assert.AreEqual(strokes, mark.BestStrokes);
            Assert.IsFalse(Services.Get<DailyDiary>().TryGet(day + 1, out _));
            Assert.AreEqual(course, Course.CaptureState(), "본 홀의 기록은 그대로다");
        }

        /// <summary>CATGOLF_CAPTURE_DIR 를 주면 뒤집은 날의 방 전부와 어제의 나를 남긴다. 거꾸로 된 글자와 어긋난 방을 눈으로 찾는다.</summary>
        [UnityTest]
        public IEnumerator Capture_FlippedDaysAndTheGhost()
        {
            string folder = Environment.GetEnvironmentVariable("CATGOLF_CAPTURE_DIR");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("CATGOLF_CAPTURE_DIR 이 없다");
            Directory.CreateDirectory(folder);
            FinishLivingRoom();
            DailySetAsset set = LoadDailySet();
            int today = Services.Get<DayClock>().Today;
            var seen = new HashSet<int>();
            for (int day = today; day < today + set.Count; day++)
            {
                HoleVariant variant = set.VariantOf(day);
                if (!variant.IsFlipped || !seen.Add(variant.Number)) continue;
                _now += (day - Services.Get<DayClock>().Today) * 86_400L;
                yield return OpenDaily();
                yield return OnPhone();
                yield return new WaitForSeconds(2.2f);
                yield return Save(folder, "daily_" + variant.Number.ToString("00"));
            }

            foreach (int number in new[] { 4, 13, 22, 30 })
            {
                yield return LoadHole(number);
                yield return OnPhone();
                List<StrokeRecord> round = HoleBot.Solve(Play);
                Assert.IsTrue(Runner.TryFollow(round));
                yield return new WaitForSeconds(2.2f);
                yield return Pull(new Vector2(-3f, -9f));
                foreach (string part in new[] { "a", "b", "c" })
                {
                    yield return new WaitForSeconds(0.3f);
                    yield return Save(folder, "ghost_" + number.ToString("00") + part);
                }
            }
        }

        private static DailySetAsset LoadDailySet()
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<DailySetAsset>("Assets/_Project/Data/SO_DailySet_Main.asset");
        }

        private static void AssertAt(string name, double x, double y)
        {
            Vector3 place = GameObject.Find(name).transform.position;
            Assert.AreEqual(x, place.x, 0.001, name);
            Assert.AreEqual(y, place.y, 0.001, name);
        }

        private static string CaptureAll()
        {
            return string.Join("\n", Course.CaptureState(), Services.Get<Rulebook>().CaptureState(), Services.Get<BallChoice>().CaptureState(),
                Services.Get<GhostBook>().CaptureState(), Services.Get<DailyDiary>().CaptureState(), Services.Get<SeenNews>().CaptureState());
        }

        private static IEnumerator WaitForScene(string scene)
        {
            var flow = Services.Get<ISceneFlow>();
            yield return WaitUntil(() => flow.CurrentScene == scene && !flow.IsLoading, scene + " 씬");
            yield return null;
            yield return null;
        }

        private static IEnumerator OpenTitle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        // 타이틀을 건너뛰고 이어 하기로 연다
        private IEnumerator OpenGame()
        {
            Flow.Continue();
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return FindHole();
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

        // 넣을 때까지 손가락으로 되풀이한다. 톡은 지금 배치에서 덮칠 때가 가장 많은 것을 고른다.
        private IEnumerator PlayUntilHoled()
        {
            (double degrees, double range) = HoleBot.PlanFrom(Play);
            var bot = new HoleBot();
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                if (i > 0) yield return TapButton("RestartButton");
                yield return Pull(PullFor(degrees, range));
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                float width = i < Tries / 2 ? WideEnough : 1f;
                yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play) && bot.Width >= width, "좋은 때");
                Vector2 pull = -Toward(bot.Degrees) * PounceLength;
                yield return Touch(First, TouchPhase.Moved, pull);
                yield return Touch(First, TouchPhase.Ended, pull);
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Play.Session.IsHoled);
        }

        private IEnumerator OnPhone()
        {
            _screen?.Release();
            _screen = PhoneScreen.Of(1170, 2532);
            _screen.Attach();
            yield return null;
            _screen.Fit();
            Runner.PixelsPerMillimeter = _screen.Height / PhoneHeight;
            Middle = new Vector2(_screen.Width * 0.5f, _screen.Height * 0.3f);
        }

        private IEnumerator Save(string folder, string name)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            _screen.Fit();
            _screen.SavePng(Path.Combine(folder, name + ".png"));
            Time.timeScale = speed;
        }
    }
}
#endif
