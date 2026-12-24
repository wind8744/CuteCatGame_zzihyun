#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>첫 실행에서 엔딩을 지나 오늘의 홀까지 손가락만으로 간다. 그리고 화면이 바뀌는 사이의 서두른 손가락이 엉뚱한 일을 내지 않는다.</summary>
    public sealed class JourneyTests : HoleSceneTestBase
    {
        private const float PounceLength = 12f;
        private const float UntilNext = 1.4f;
        private const float Settled = 0.45f;
        private const int DailyStrokes = 30;

        // 봇이 여덟 번 안에 못 넣고 넘길 수 있는 홀의 수. 잰 값은 둘이다. 이보다 많으면 여정이 홀을 해 본 것이 아니다.
        private const int MostSkipped = 4;

        private static CourseProgress Course => Services.Get<CourseProgress>();
        private static GameFlow Flow => Services.Get<GameFlow>();
        private static TitleScreen Title => Object.FindAnyObjectByType<TitleScreen>();

        [UnityTest]
        [Timeout(1_800_000)]
        public IEnumerator FirstRun_ByTouch_GoesThroughTheEndingToTheHoleOfTheDay()
        {
            ColdStart(SystemLanguage.Korean);
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.Title);
            Assert.IsNull(GameObject.Find("DailyButton"), "거실을 마친 뒤에 나타난다");
            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            var story = Object.FindAnyObjectByType<StoryScreen>();
            Assert.IsTrue(story.IsShown);
            Assert.AreEqual(StoryPage.Start, Flow.Story);
            yield return FindHole();

            var skipped = new List<int>();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Assert.AreEqual(number, Game.HoleNumber);
                Assert.AreEqual(0, Play.Session.Strokes, "앞 화면의 손가락이 홀을 치지 않는다");
                yield return PlayHole(Array.IndexOf(HoleBot.LongHoles, number) < 0);
                if (Play.Session.IsHoled)
                {
                    yield return new WaitForSeconds(UntilNext);
                    yield return TapButton("NextButton");
                }
                else
                {
                    skipped.Add(number);
                    yield return TapButton("LaterButton");
                }

                yield return null;
                Assert.IsTrue(Course.MarkOf(number).IsPassed, "홀 " + number);
                if (!ProgressRules.IsCourseEnd(number) || number == HoleNumbers.Last) continue;
                Assert.IsTrue(story.IsShown, "코스 사이의 그림: 홀 " + number + " 뒤");
                Assert.AreEqual((StoryPage)(number / HoleNumbers.CourseLength), Flow.Story);
                yield return number == HoleNumbers.CourseLength ? WaitOutStory(story) : PassStory();
            }

            TestContext.WriteLine("나중에로 넘긴 홀 " + skipped.Count + ": " + string.Join(", ", skipped));
            Assert.LessOrEqual(skipped.Count, MostSkipped, "나중에로 넘긴 홀: " + string.Join(", ", skipped));
            yield return PlayEnding();
            Assert.IsTrue(Course.IsEndingSeen);
            Assert.IsTrue(Course.Owns(BallKind.Golf), "집사가 준 공");
            yield return WaitUntil(() => Object.FindAnyObjectByType<NewsTag>().Alpha > 0.5f, "골프공을 얻었다는 말");

            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("DailyPlayButton");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            Assert.IsTrue(Flow.IsDaily);
            int day = Flow.DailyDay;
            yield return PlayHole(false);
            Assert.IsTrue(Play.Session.IsHoled);
            yield return new WaitForSeconds(UntilNext);
            Assert.IsNotNull(GameObject.Find("DailyRow"), "오늘의 홀의 띠");
            yield return TapButton("NextButton");
            yield return WaitForScene(SceneNames.Title);
            Assert.IsTrue(Object.FindAnyObjectByType<DailyPanel>().Window.IsOpen, "달력에 발자국을 찍으러 온다");
            Assert.IsTrue(Services.Get<DailyDiary>().TryGet(day, out DailyMark mark) && mark.IsHoled);
            yield return new WaitForSeconds(1.5f);
            yield return TapButton("DailyCloseButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsFalse(Title.IsWindowOpen);
        }

        /// <summary>처음 하는 사람을 흉내 낸다: 안내 손의 한 바퀴를 보고, 사람이 겨누는 만큼 있다가 따라 한다. 첫 톡은 5초, 첫 덮치기는 40초 안이다 (M1 §4).</summary>
        [UnityTest]
        public IEnumerator FirstTapAndPounce_FollowingTheHand_ComeInTime()
        {
            const float WatchTime = 1.2f;
            const float AimTime = 2f;
            const float ReadTime = 2.6f;
            const float ReactTime = 0.4f;
            const float MostTime = 40f;
            yield return LoadHole(1);
            var view = Object.FindAnyObjectByType<CatGames.CatGolf.View.HoleView>();
            float began = Time.time;
            yield return WaitUntil(() => view.IsGuideShown, "안내 손");
            yield return new WaitForSeconds(WatchTime);
            float tapped = 0f;
            while (Services.Get<GameFlow>().HasLearnedPounce == false)
            {
                Assert.Less(Time.time - began, MostTime, "아직 덮치지 못했다");
                if (Play.Session.IsHoled)
                {
                    yield return new WaitForSeconds(ReadTime);
                    yield return TapButton("NextButton");
                    yield return null;
                }

                yield return new WaitForSeconds(AimTime);
                (double degrees, double range) = HoleBot.RouteOf(Game.HoleNumber);
                yield return Pull(PullFor(degrees, range));
                if (tapped <= 0f) tapped = Time.time - began;
                Assert.Greater(Play.Session.Strokes, 0);

                // 공이 구르는 동안 손이 다시 나타나면 그대로 따라 당겨 친다
                yield return WaitUntil(() => view.IsGuideShown || !Play.Session.IsRolling, "덮치라는 손");
                if (!Play.Session.IsRolling) continue;
                yield return new WaitForSeconds(ReactTime);
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                yield return Touch(First, TouchPhase.Moved, new Vector2(-PounceLength, 0f));
                yield return Touch(First, TouchPhase.Ended, new Vector2(-PounceLength, 0f));
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            float pounced = Time.time - began;
            TestContext.WriteLine("첫 톡 " + tapped.ToString("0.0") + "초, 첫 덮치기 " + pounced.ToString("0.0") + "초");
            Assert.LessOrEqual(tapped, 5f);
            Assert.LessOrEqual(pounced, MostTime);
        }

        [UnityTest]
        public IEnumerator Rulebook_PicksAHoleFromTheTitleAndFromThePause()
        {
            PassHoles(12);
            yield return OpenTitle();
            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            var book = Object.FindAnyObjectByType<RulebookPanel>();
            Assert.AreEqual(1, book.Page, "이어 할 홀의 코스가 펴진다");

            // 잠긴 홀은 고개만 젓는다
            yield return TapButton("HoleSlot9");
            yield return new WaitForSeconds(Settled);
            Assert.IsTrue(book.Window.IsOpen);
            Assert.AreEqual(SceneNames.Title, Services.Get<ISceneFlow>().CurrentScene);

            yield return TapButton("TabLiving");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("HoleSlot4");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            Assert.AreEqual(4, Game.HoleNumber);

            yield return TapButton("PauseButton");
            yield return null;
            yield return TapButton("PauseBookButton");
            yield return new WaitForSecondsRealtime(Settled);
            yield return TapButton("BookCloseButton");
            yield return new WaitForSecondsRealtime(Settled);
            Assert.IsTrue(Game.IsPaused, "닫으면 일시정지로 돌아온다");
            Assert.AreEqual(4, Game.HoleNumber);
            yield return TapButton("PauseBookButton");
            yield return new WaitForSecondsRealtime(Settled);
            yield return TapButton("HoleSlot7");
            yield return null;
            Assert.AreEqual(7, Game.HoleNumber);
            Assert.IsFalse(Game.IsPaused);
            Assert.IsFalse(Game.IsWindowOpen);
            Assert.AreEqual(1f, Time.timeScale);
            yield return Pull(new Vector2(0f, -9f));
            Assert.AreEqual(1, Play.Session.Strokes, "고른 홀을 바로 친다");
        }

        [UnityTest]
        public IEnumerator Rulebook_TurnsByThumb_AndForgetsNewRulesOnceRead()
        {
            PassHoles(3);
            Services.Get<Rulebook>().Add(1);
            yield return OpenTitle();
            Assert.IsNotNull(GameObject.Find("BookNew"));
            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            var book = Object.FindAnyObjectByType<RulebookPanel>();
            for (int page = 1; page < RulebookPanel.PageCount; page++)
            {
                yield return TapButton("BookNextButton");
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(page, book.Page);
            }

            yield return TapButton("BookNextButton");
            Assert.AreEqual(RulebookPanel.PageCount - 1, book.Page, "마지막 장");
            Vector2 middle = PixelOf(GameObject.Find("BookPage"));
            float width = UnityEngine.Screen.width;
            yield return TouchAt(First, TouchPhase.Began, middle);
            yield return TouchAt(First, TouchPhase.Moved, middle + new Vector2(width * 0.1f, 0f));
            yield return TouchAt(First, TouchPhase.Moved, middle + new Vector2(width * 0.25f, 0f));
            yield return TouchAt(First, TouchPhase.Ended, middle + new Vector2(width * 0.25f, 0f));
            yield return null;
            Assert.AreEqual(RulebookPanel.PageCount - 2, book.Page, "오른쪽으로 쓸면 앞 장이다");
            yield return TapButton("BookCloseButton");
            yield return new WaitForSeconds(Settled);
            Assert.IsNull(GameObject.Find("BookNew"), "읽은 뒤에는 표시가 꺼진다");
        }

        [UnityTest]
        public IEnumerator FurAndBall_Chosen_ShowOnTheTitleAndInTheHole()
        {
            PassHoles(9);
            yield return OpenTitle();
            yield return TapButton("CatButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("FurTuxedo");
            yield return null;
            StringAssert.Contains("Tuxedo", HeroSprite());
            yield return TapButton("FurCloseButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("TabBalls");
            yield return new WaitForSeconds(Settled);
            BallKind owned = BallKind.Yarn;
            Assert.IsTrue(Course.Owns(owned), "전제: 한 코스를 마쳤다");
            yield return TapButton("BallSlotMoon");
            Assert.AreEqual(BallKind.Bell, Services.Get<BallChoice>().Ball, "못 얻은 공은 고를 수 없다");
            yield return TapButton("BallSlot" + owned);
            Assert.AreEqual(owned, Services.Get<BallChoice>().Ball);
            StringAssert.Contains(owned.ToString(), GameObject.Find("Ball").GetComponent<SpriteRenderer>().sprite.name);
            yield return TapButton("BookCloseButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            StringAssert.Contains("Tuxedo", HeroSprite());
            StringAssert.Contains(owned.ToString(), GameObject.Find("Ball/Ball").GetComponent<SpriteRenderer>().sprite.name);
        }

        [UnityTest]
        public IEnumerator Settings_ByTouch_ChangeAtOnceAndStayAfterARelaunch()
        {
            yield return OpenTitle();
            yield return TapButton("SettingsButton");
            yield return new WaitForSeconds(Settled);
            (string Button, Func<bool> Read)[] switches =
            {
                ("VibrationSwitch", () => Services.Get<DeviceSettings>().IsVibrationOn),
                ("CalmSwitch", () => Services.Get<DeviceSettings>().IsReduceShakeOn),
                ("LeftHandSwitch", () => Services.Get<DeviceSettings>().IsLeftHanded),
                ("PullSwitch", () => Services.Get<GolfSettings>().IsPullForward),
                ("AutoSlowSwitch", () => Services.Get<GolfSettings>().IsAutoSlowOn),
                ("SlowerSwitch", () => Services.Get<GolfSettings>().IsSlowerOn),
                ("GhostSwitch", () => Services.Get<GolfSettings>().IsGhostOn),
            };
            bool[] first = Array.ConvertAll(switches, one => one.Read());
            foreach ((string button, Func<bool> read) in switches)
            {
                bool before = read();
                yield return TapButton(button);
                Assert.AreEqual(!before, read(), button);
                yield return TapButton(button);
                Assert.AreEqual(before, read(), button);
                yield return TapButton(button);
            }

            yield return TapButton("EnglishButton");
            yield return null;
            Assert.AreEqual("Settings", GameObject.Find("SettingsTitle").GetComponent<TMPro.TMP_Text>().text);
            yield return TapButton("KoreanButton");
            yield return null;
            Assert.AreEqual("설정", GameObject.Find("SettingsTitle").GetComponent<TMPro.TMP_Text>().text);

            var device = Services.Get<DeviceSettings>();
            float music = device.MusicVolume;
            Vector2 middle = PixelOf(GameObject.Find("MusicSlider"));
            yield return TouchAt(First, TouchPhase.Began, middle);
            yield return TouchAt(First, TouchPhase.Ended, middle);
            Assert.AreEqual(0.5f, device.MusicVolume, 0.11f);
            Assert.AreNotEqual(music, device.MusicVolume);
            music = device.MusicVolume;

            // 정말 껐다 켠다: 창을 닫지 않고 죽은 것과 같다. 기기의 언어는 영어인데 고른 것은 한국어다.
            ColdStart(SystemLanguage.English);
            yield return OpenTitle();
            for (int i = 0; i < switches.Length; i++) Assert.AreEqual(!first[i], switches[i].Read(), switches[i].Button);
            Assert.AreEqual(music, Services.Get<DeviceSettings>().MusicVolume);
            yield return TapButton("SettingsButton");
            yield return new WaitForSeconds(Settled);
            Assert.AreEqual("설정", GameObject.Find("SettingsTitle").GetComponent<TMPro.TMP_Text>().text);
        }

        [UnityTest]
        public IEnumerator Title_TwoFingersAtOnce_DoOnlyOneThing([Values("BookButton", "SettingsButton", "CatButton")] string other)
        {
            PassHoles(9);
            yield return OpenTitle();
            yield return TapTogether("StartButton", other);

            // 씬이 바뀌면 열렸던 창이 사라져 보이지 않는다. 떠나는 동안 프레임마다 본다.
            bool hasOpened = false;
            float until = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < until && Title != null)
            {
                hasOpened |= Title.IsWindowOpen;
                yield return null;
            }

            bool hasLeft = Flow.Step != FlowStep.Title;
            Assert.IsFalse(hasLeft && hasOpened, "떠나면서 창도 열렸다");
            Assert.IsTrue(hasLeft || hasOpened, "아무 일도 없었다");
            if (hasLeft) yield break;
            Assert.AreEqual(1f, GameObject.Find("Ball").transform.localScale.x, "놓은 공은 눌린 채가 아니다");
        }

        [UnityTest]
        public IEnumerator Windows_DoubleTapped_OpenOnceAndTouchNothingBelow()
        {
            PassHoles(9);
            yield return OpenTitle();
            foreach (string button in new[] { "SettingsButton", "BookButton", "DailyButton" })
            {
                string close = button == "SettingsButton" ? "SettingsCloseButton" : button == "BookButton" ? "BookCloseButton" : "DailyCloseButton";
                Vector2 pixel = PixelOf(GameObject.Find(button));
                for (int i = 0; i < 3; i++) yield return TapAt(pixel);
                yield return new WaitForSeconds(Settled);
                Assert.IsTrue(Title.IsWindowOpen, button);
                pixel = PixelOf(GameObject.Find(close));
                for (int i = 0; i < 3; i++) yield return TapAt(pixel);
                yield return new WaitForSeconds(Settled);
                Assert.IsFalse(Title.IsWindowOpen, close + ": 닫는 손가락이 밑의 단추에 닿지 않는다");
                Assert.AreEqual(SceneNames.Title, Services.Get<ISceneFlow>().CurrentScene);
            }
        }

        [UnityTest]
        public IEnumerator Next_ByTwoFingersAndTwice_GoesOneHole()
        {
            PassHoles(5);
            yield return LoadHole(1);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return WaitUntil(() => GameObject.Find("ResultBand") != null, "결과 띠");
            yield return new WaitForSeconds(UntilNext);
            Vector2 next = PixelOf(GameObject.Find("NextButton"));
            QueueTouch(First, TouchPhase.Began, next);
            QueueTouch(Second, TouchPhase.Began, next + Vector2.right);
            yield return null;
            QueueTouch(First, TouchPhase.Ended, next);
            QueueTouch(Second, TouchPhase.Ended, next + Vector2.right);
            yield return null;
            yield return null;
            Assert.AreEqual(2, Game.HoleNumber);
            yield return TapAt(next);
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes);
        }

        // 서두르는 손가락: 떠 있지 않은 때의 톡은 고양이만 폴짝 뛰고, 겹친 두 톡은 한 번이다
        private IEnumerator PlayEnding()
        {
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            Assert.IsNotNull(ending);
            Vector2 middle = PixelOf(ending.gameObject);
            for (int i = 0; i < 5; i++) yield return TapAt(middle);
            Assert.IsFalse(ending.IsWaiting, "이른 톡은 넘기지 않는다");
            yield return WaitUntil(() => ending.IsWaiting, "굴러온 공");
            yield return new WaitForSeconds(5f);
            Assert.IsTrue(ending.IsWaiting, "칠 때까지 기다린다");
            Assert.IsFalse(ending.IsOnPages);
            for (int page = 0; page < CreditsSheet.PageCount; page++)
            {
                yield return TapTwice(middle);
                if (page > 0) Assert.LessOrEqual(ending.CreditsPage, page);
                yield return WaitUntil(() => ending.IsOnPages && ending.IsWaiting, "크레딧 " + page);
                Assert.AreEqual(page, ending.CreditsPage);
            }

            yield return TapTwice(middle);
            yield return WaitForScene(SceneNames.Title);
        }

        // 6초 안에 저절로 넘어간다
        private IEnumerator WaitOutStory(StoryScreen story)
        {
            float start = Time.realtimeSinceStartup;
            yield return WaitUntil(() => !story.IsShown, "저절로 넘어가기");
            Assert.LessOrEqual(Time.realtimeSinceStartup - start, 6f);
            yield return WaitUntil(() => !story.isActiveAndEnabled, "그림이 걷히기");
        }

        // 되돌리지 않고 넣을 때까지 친다. 여덟 타가 되면 "이 홀은 나중에" 가 나오므로 거기서 멈춘다.
        private IEnumerator PlayHole(bool hasRoute)
        {
            var bot = new HoleBot();
            while (!Play.Session.IsHoled && !Game.CanSkip)
            {
                Assert.Less(Play.Session.Strokes, DailyStrokes);
                (double degrees, double range) = hasRoute && Play.Session.Strokes == 0 ? HoleBot.RouteOf(Game.HoleNumber) : HoleBot.PlanFrom(Play);
                yield return Pull(PullFor(degrees, range));
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play), "좋은 때");
                Vector2 pull = Play.Session.IsRolling ? -Toward(bot.Degrees) * PounceLength : Vector2.zero;
                yield return Touch(First, TouchPhase.Moved, pull);
                yield return Touch(First, TouchPhase.Ended, pull);
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
                yield return null;
            }
        }

        private void PassHoles(int last)
        {
            for (int number = HoleNumbers.First; number <= last; number++) Course.SetMark(number, new HoleMark(3, false, false, false));
            Course.SetLastHole(last);
        }

        private static string HeroSprite()
        {
            return GameObject.Find("Hero").GetComponentInChildren<SpriteRenderer>().sprite.name;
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

        private IEnumerator TapAt(Vector2 pixel)
        {
            yield return TouchAt(Second, TouchPhase.Began, pixel);
            yield return TouchAt(Second, TouchPhase.Ended, pixel);
        }

        private IEnumerator TapTwice(Vector2 pixel)
        {
            QueueTouch(First, TouchPhase.Began, pixel);
            QueueTouch(Second, TouchPhase.Began, pixel + Vector2.right * 3f);
            yield return null;
            QueueTouch(First, TouchPhase.Ended, pixel);
            QueueTouch(Second, TouchPhase.Ended, pixel + Vector2.right * 3f);
            yield return null;
        }

        private IEnumerator TapTogether(string one, string other)
        {
            Vector2 a = PixelOf(GameObject.Find(one));
            Vector2 b = PixelOf(GameObject.Find(other));
            QueueTouch(First, TouchPhase.Began, b);
            QueueTouch(Second, TouchPhase.Began, a);
            yield return null;
            QueueTouch(First, TouchPhase.Ended, b);
            QueueTouch(Second, TouchPhase.Ended, a);
            yield return null;
        }

        private void QueueTouch(int id, TouchPhase phase, Vector2 pixel)
        {
            InputSystem.QueueStateEvent(Screen, new TouchState { touchId = id, phase = phase, position = pixel });
        }
    }
}
#endif
