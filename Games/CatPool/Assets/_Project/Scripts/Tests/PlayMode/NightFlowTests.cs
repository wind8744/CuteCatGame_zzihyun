#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>하룻밤의 길 (M1 S5b): 첫 실행, 수업, 벽시계, 결과, 엔딩이 손가락으로 이어진다.</summary>
    public sealed class NightFlowTests : MatchTestBase
    {
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FirstRun_FromBoot_ComesInByTheWindow_ThenALesson_ThenTheClock([Values(true, false)] bool isSkipped)
        {
            yield return OpenScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Game);
            yield return TakePhone();
            Assert.IsTrue(Table.HasScene, "들어오는 장면");
            Assert.IsNull(GameObject.Find("PlayButton"), "시계가 가린다");
            float start = Time.time - Table.SceneTime;
            if (isSkipped) yield return Tap(new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f));
            yield return WaitUntil(() => Play != null && Play.Stage == PlayStage.Aim, "첫 수업");
            if (!isSkipped) Assert.That(Time.time - start, Is.InRange(3.5f, 4.5f), "첫 실행의 초");
            Assert.AreEqual(1, Play.Problem.Number);
            Assert.AreEqual(TextOf("lesson.9"), GameObject.Find("BoardLine").GetComponent<TMP_Text>().text);

            // 들어오는 장면은 한 번뿐이다
            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Services.Get<FirstTips>().IsTold(FirstTip.CameIn));
            Assert.IsFalse(FirstRun.IsPending);
            FreshStart(SystemLanguage.English);
            yield return OpenGame();
            var watch = new GameObject(nameof(BoardWatch)).AddComponent<BoardWatch>();
            Table.SkipScene();
            yield return WaitUntil(() => Play != null && Play.Stage == PlayStage.Aim, "첫 수업");
            yield return AnswerWithAFinger();
            yield return WaitUntil(() => GameObject.Find("PlayButton") != null, "시계");
            Assert.IsNull(Play);
            Assert.IsTrue(Services.Get<OneShotBook>().MarkOf(1).IsSolved);
            yield return Press("PlayButton");
            yield return WaitUntil(() => Play != null && Play.Stage == PlayStage.Aim, "9시");
            Assert.IsNull(Play.Problem, "방금 푼 수업이 또 나온다");
            Assert.AreEqual(9, Table.Hour);
            Assert.IsTrue(IsShown("TipFillSlots"), "무엇을 채우면 이기는지");
            Assert.Greater(watch.Boards, 0);
            Assert.AreEqual(0, watch.Misplaced, "놓이지 않은 당구대가 한 프레임 보인다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Lesson_AfterThreeMisses_CanBePassed_AndComesBackAnotherDay()
        {
            PassTheFirstRun();
            WinUntil(10);
            yield return OpenGame();
            yield return Press("PlayButton");
            yield return WaitUntil(() => Play != null && Play.Stage == PlayStage.Seat, "10시의 수업");
            Assert.AreEqual(7, Play.Problem.Number);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsNull(GameObject.Find("LessonSkipButton"), i + "번 못 풀었다");
                yield return MissOnce();
            }

            yield return Press("LessonSkipButton");
            yield return WaitUntil(() => Play != null && Play.Problem == null, "10시 판");
            Assert.AreEqual(10, Table.Hour);
            yield return StartTenAgain();
            Assert.IsNull(Play.Problem, "이번에 켠 동안은 다시 묻지 않는다");
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            yield return StartTenAgain();
            Assert.AreEqual(7, Play.Problem.Number, "못 푼 수업은 다음에 다시 나온다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Won_ByTheFinger_GoesOnToTheNextHour()
        {
            PassTheFirstRun();
            bool isWon = false;
            for (ulong seed = 1; seed < 12 && !isWon; seed++)
            {
                yield return OpenMatch(9, seed);
                yield return PlayOn(new List<ulong>(), () => false);
                isWon = Play.Match.Winner == MatchPlay.Me;
            }

            Assert.IsTrue(isWon, "이긴 판이 없다");
            yield return WaitUntil(() => GameObject.Find("NextButton") != null, "결과");
            Assert.AreEqual(TextOf(GameText.GameWon), GameObject.Find("Verdict").GetComponent<TMP_Text>().text);
            Assert.IsNotEmpty(GameObject.Find("BoardLine").GetComponent<TMP_Text>().text);
            Assert.IsNull(GameObject.Find("AgainButton"));
            yield return Press("NextButton");
            Assert.IsTrue(Night.IsBusy, "바늘이 돈다");
            yield return WaitUntil(() => !Night.IsBusy, "바늘");
            Assert.IsNull(Play);
            Assert.IsFalse(Services.Get<MatchBook>().HasMatch);
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text);
            Assert.AreEqual(-300f, GameObject.Find("Hand").transform.localEulerAngles.z - 360f, 0.5f, "바늘은 10시");
            Assert.IsTrue(GameObject.Find("Hour9").transform.Find("Won").GetComponent<UnityEngine.UI.Image>().enabled, "이긴 자리의 발자국");
            yield return Press("Hour11");
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "아직인 시각은 고를 수 없다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Lost_ThreeTimes_OffersTheNextHour()
        {
            PassTheFirstRun();
            for (int i = 1; i <= NightBook.LossesToSkip; i++)
            {
                yield return LeaveFinished(9, false);
                yield return OpenGame();
                yield return WaitUntil(() => GameObject.Find("AgainButton") != null, "결과");
                Assert.AreEqual(i == NightBook.LossesToSkip, GameObject.Find("ResultSkipButton") != null, i + "번 졌다");
                Assert.IsNull(GameObject.Find("NextButton"));
            }

            yield return Press("ResultSkipButton");
            Assert.AreEqual(10, Services.Get<NightBook>().Now);
            Assert.IsTrue(GameObject.Find("Hour9").transform.Find("Skipped").GetComponent<UnityEngine.UI.Image>().enabled);
        }

        /// <summary>사장님의 손: 불을 켤 때와 쓸 때 있고, 쓰는 동안 창턱의 초크가 비고 손의 초크가 글의 끝에 있고, 다 쓰면 초크가 돌아오고 손이 없다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Ending_TheOwnersHand_TakesTheChalkWritesAndPutsItBack()
        {
            PassTheFirstRun();
            WinUntil(NightHours.None);
            yield return OpenGame();
            yield return Press("Hour7");
            Assert.IsNull(GameObject.Find("OwnerHand"), "고양이가 있을 때는 없다");
            yield return WaitUntil(() => Table.SceneTime >= EndingBeats.Grip, "줄");
            yield return null;
            StringAssert.EndsWith("Pull", GameObject.Find("OwnerHand").GetComponent<UnityEngine.UI.Image>().sprite.name);
            Assert.IsNotNull(GameObject.Find("LampCord"));
            Assert.IsNotNull(GameObject.Find("SillChalk"));
            yield return WaitUntil(() => Table.SceneTime >= EndingBeats.First + 0.6f, "첫 줄");
            yield return null;
            Assert.IsNull(GameObject.Find("SillChalk"), "초크가 둘이다");
            TMP_Text line = GameObject.Find("OwnerFirst").GetComponent<TMP_Text>();
            TMP_CharacterInfo last = line.textInfo.characterInfo[line.maxVisibleCharacters - 1];
            Vector3 chalk = line.transform.InverseTransformPoint(GameObject.Find("Chalk").transform.position);
            Assert.That(chalk.x, Is.InRange(last.origin - 3f, last.xAdvance + 3f), "초크가 글의 끝에 없다");
            Assert.AreEqual(GameObject.Find("Chalk").transform.position, GameObject.Find("OwnerHand").transform.position);
            yield return WaitUntil(() => Table.SceneTime >= EndingBeats.Gone + 0.1f, "나감");
            yield return null;
            Assert.IsNull(GameObject.Find("OwnerHand"));
            Assert.IsNotNull(GameObject.Find("SillChalk"));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AfterSix_WonOrPassed_TheEndingPlaysWithTheRealPrints([Values(true, false)] bool isWon)
        {
            PassTheFirstRun();
            WinUntil(6);
            for (int i = 1; i < NightBook.LossesToSkip && !isWon; i++) Services.Get<NightBook>().Finish(6, false, Array.Empty<Footprint>());
            yield return LeaveFinished(6, isWon);
            Footprint[] kept = Services.Get<NightBook>().Prints.ToArray();
            Assert.Greater(kept.Length, 0, "전제");
            yield return OpenGame();
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            yield return Press(isWon ? "NextButton" : "ResultSkipButton");
            Assert.IsTrue(Table.HasScene);
            Assert.IsFalse(Services.Get<NightBook>().IsEndingSeen, "아직 다 안 봤다");
            Vector2[] drawn = Object.FindObjectsByType<SpriteRenderer>().Where(print => print.name.StartsWith("KeptPrint", StringComparison.Ordinal)).Select(print => (Vector2)print.transform.localPosition).ToArray();
            Assert.AreEqual(kept.Length, drawn.Length);
            foreach (Footprint print in kept) Assert.IsTrue(drawn.Any(place => (place - print.Place).magnitude < 0.001f), "남긴 자리에 없다");
            yield return WaitUntil(() => GameObject.Find("CreditsDoneButton") != null, "크레딧");
            foreach (string name in new[] { "OwnerFirst", "OwnerSecond" })
            {
                TMP_Text line = GameObject.Find(name).GetComponent<TMP_Text>();
                Assert.GreaterOrEqual(line.maxVisibleCharacters, line.textInfo.characterCount, line.text);
            }

            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Services.Get<NightBook>().IsEndingSeen);
            yield return OpenGame();
            Assert.IsNotNull(GameObject.Find("HardButton"), "진심이 열린다");

            // 7시를 누르면 언제든 다시 본다. 누를 때마다 다음 마디로 간다.
            yield return Press("Hour7");
            Assert.IsTrue(Table.HasScene);
            for (int i = 0; i < 12 && GameObject.Find("CreditsDoneButton") == null; i++) yield return Tap(new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f));
            yield return Press("CreditsDoneButton");
            Assert.IsNotNull(GameObject.Find("PlayButton"));
            Assert.IsFalse(Table.HasScene);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Clock_WithAnUnfinishedMatch_AsksBeforeFoldingIt()
        {
            PassTheFirstRun();
            WinUntil(11);
            Services.Get<OneShotBook>().Solve(7);
            yield return OpenMatch(10, 5);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            ulong going = Play.Match.Fingerprint();
            yield return Press("MenuButton");
            Assert.IsNotNull(GameObject.Find("ResumeButton"), "같은 시각은 이어 한다");
            Assert.IsNull(GameObject.Find("PlayButton"));
            yield return Press("Hour9");
            Assert.IsNull(GameObject.Find("ResumeButton"));
            yield return Press("PlayButton");
            Assert.AreEqual(string.Format(TextOf(GameText.FoldAsk), 10), GameObject.Find("FoldLine").GetComponent<TMP_Text>().text);
            Assert.IsNotNull(GameObject.Find("FoldCost"));
            yield return Press("FoldNoButton");
            Assert.AreEqual(0, Services.Get<NightBook>().MarkOf(10).Losses);
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Play.Match.Fingerprint());
            yield return Press("MenuButton");
            yield return Press("Hour9");
            yield return Press("PlayButton");
            yield return Press("FoldYesButton");
            yield return WaitUntil(() => Play != null, "9시");
            Assert.AreEqual(9, Table.Hour);
            Assert.AreEqual(1, Services.Get<NightBook>().MarkOf(10).Losses);
        }

        /// <summary>같은 자리를 두 번 두드려도 접겠다고 답한 것이 아니다. 접으면 연패 하나가 세어진다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Clock_TappedTwice_OnlyAsks([Values(0f, 0.2f)] float gap)
        {
            PassTheFirstRun();
            WinUntil(11);
            Services.Get<OneShotBook>().Solve(7);
            yield return OpenMatch(10, 5);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            ulong going = Play.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("Hour9");
            yield return TapTwice("PlayButton", gap);
            Assert.AreEqual(0, Services.Get<NightBook>().MarkOf(10).Losses, "두 번째 톡이 하던 판을 접었다");
            Assert.IsNotNull(GameObject.Find("FoldYesButton"), "아직 묻고 있다");
            yield return Press("Hour10");
            yield return Press("Hour9");
            yield return Press("PlayButton");
            yield return TapTwice("FoldNoButton", gap);
            Assert.IsNotNull(GameObject.Find("Hour10"), "두 번째 톡이 이어 하기를 눌렀다");
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Play.Match.Fingerprint());
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Hard_AfterTheEnding_OpensARivalWithoutHabits()
        {
            PassTheFirstRun();
            WinUntil(NightHours.None);
            yield return OpenGame();
            Assert.IsNull(GameObject.Find("HardButton"), "엔딩을 보기 전이다");
            Services.Get<NightBook>().SeeEnding();
            yield return OpenGame();
            yield return Press("Hour11");
            yield return Press("HardButton");
            Assert.AreEqual(TextOf(GameText.ClockHardLine), GameObject.Find("HabitLine").GetComponent<TMP_Text>().text);
            yield return Press("PlayButton");
            Assert.IsNull(Play.Problem, "수업은 없다");
            Assert.IsTrue(Table.IsHard && Services.Get<MatchBook>().IsHard);
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.IsTrue(Table.IsHard, "껐다 켜도 진심이다");
            yield return Press("MenuButton");
            yield return Press("Hour11");
            Assert.IsNotNull(GameObject.Find("ResumeButton"));

            // 진심까지 이기면 별이 선다
            yield return LeaveFinished(3, true, true);
            yield return OpenGame();
            yield return WaitUntil(() => GameObject.Find("ClockButton") != null, "결과");
            Assert.AreEqual(TextOf(GameText.TaleOf("Kkami", true, 1)).Split(' ')[0], GameObject.Find("BoardLine").GetComponent<TMP_Text>().text.Split(' ')[0]);
            yield return Press("ClockButton");
            Assert.IsTrue(GameObject.Find("Hour3").transform.Find("HardWon").GetComponent<UnityEngine.UI.Image>().enabled);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Background_SavesWhatIsGoingOn()
        {
            yield return OpenMatch(9, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat);

            // 판의 때가 아닌 데서 바뀐 것은 이 저장이 아니면 적힐 길이 없다
            Services.Get<OneShotBook>().Try(5);
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver);
            ulong going = Play.Match.Fingerprint();
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.AreEqual(1, Services.Get<OneShotBook>().MarkOf(5).Tries, "뒤로 물러날 때 저장하지 않았다");
            Assert.AreEqual(going, Play.Match.Fingerprint());
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator SavedMatch_ThatNoLongerFits_OpensTheClockAndSaysSo()
        {
            PassTheFirstRun();
            yield return OpenMatch(9, 5);

            // 9시의 공이 10시의 판에 적혀 있다: 데이터가 바뀐 셈이다
            PoolMatch other = Play.Match;
            Services.Get<MatchBook>().Begin(10, other);
            Services.Get<SaveSystem>().Save();
            LogAssert.ignoreFailingMessages = true;
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.IsNull(Play);
            Assert.AreEqual(TextOf(GameText.SaveMatchLost), NoticeText());
            Assert.IsFalse(Services.Get<MatchBook>().HasMatch);
            yield return Press("Hour9");
            yield return Press("PlayButton");
            Assert.IsNotNull(Play, "그래도 칠 수 있다");
            yield return Press("MenuButton");
            Assert.IsNull(NoticeText(), "한 번만 말한다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Saving_WhenItCannot_IsToldOnTheBoardAndOnTheClock()
        {
            PassTheFirstRun();
            yield return OpenMatch(9, 5);
            yield return WaitForStage(PlayStage.Aim);
            string folder = Path.GetDirectoryName(SaveFile);
            Directory.Delete(folder, true);
            File.WriteAllText(folder, "막힌 자리");
            LogAssert.ignoreFailingMessages = true;
            Play.Shoot(0.3);
            yield return null;
            Assert.IsTrue(IsShown("BoardSaveFailed"));
            yield return WaitUntil(() => !IsShown("BoardSaveFailed"), "잠깐만 적힌다");
            yield return Press("MenuButton");
            Assert.AreEqual(TextOf(GameText.SaveFailed), NoticeText());

            // 자리가 나면 스스로 다시 쓰고 말을 거둔다
            File.Delete(folder);
            GameObject.Find(nameof(ClockPanel)).SendMessage("OnApplicationPause", false);
            Assert.IsNull(NoticeText());
            Assert.IsTrue(File.Exists(SaveFile));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Damaged_Save_IsToldOnceOnTheTitle()
        {
            PassTheFirstRun();
            Services.Get<SaveSystem>().Save();
            File.WriteAllText(SaveFile, "고양이가 키보드를 밟았다");
            LogAssert.ignoreFailingMessages = true;
            ColdStart(SystemLanguage.English);
            yield return OpenScene(SceneNames.Title);
            Assert.IsNotNull(NoticeText());
            yield return OpenScene(SceneNames.Title);
            Assert.IsNull(NoticeText());
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator RivalFirst_AfterARestart_StillSaysWhy()
        {
            WinUntil(10);
            yield return OpenMatch(10, 5);
            Assert.AreEqual(0, Play.Match.ShotCount);
            ColdStart(SystemLanguage.Korean);
            yield return OpenGame();
            TMP_Text line = GameObject.Find("BoardLine").GetComponent<TMP_Text>();
            Assert.AreEqual(TextOf(GameText.BoardRivalFirst), line.text);
            yield return WaitUntil(() => Play.Match.ShotCount > 0, "상대의 첫 샷");
            yield return null;
            Assert.AreEqual(TextOf(GameText.BoardTen), line.text);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Open_WhileChoosingASeat_ClearsWhatWasSaid()
        {
            yield return OpenMatch(9, 7);
            yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat);
            yield return WaitUntil(() => IsShown("TipWhySit"), "첫 말");
            Assert.IsTrue(IsShown("SeatPrompt"));
            Assert.IsTrue(Night.Open(11, 3));
            yield return null;
            Assert.IsFalse(IsShown("TipWhySit") || IsShown("SeatPrompt"));
            Assert.IsTrue(IsShown("BoardLine"));
            Assert.IsFalse(Services.Get<FirstTips>().IsTold(FirstTip.WhySit), "앉지 않았으니 못 읽은 말이다");
        }

        // 하던 시각은 이어 할 뿐이라, 다른 시각을 거쳐 새로 연다
        private IEnumerator StartTenAgain()
        {
            foreach (string hour in new[] { "Hour9", "Hour10" })
            {
                yield return Press("MenuButton");
                yield return Press(hour);
                yield return Press("PlayButton");
                yield return Press("FoldYesButton");
            }
        }

        private static string NoticeText()
        {
            GameObject line = GameObject.Find("NoticeLine");
            return line == null ? null : line.GetComponent<TMP_Text>().text;
        }

        private IEnumerator Tap(Vector2 pixel)
        {
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Began, pixel);
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Ended, pixel);
        }

        private IEnumerator AnswerWithAFinger()
        {
            OneShot problem = Play.Problem;
            yield return AimTo(problem.AnswerX, problem.AnswerY);
            yield return Pull(problem.AnswerPower);
            yield return LetGo(problem.AnswerPower);
            yield return WaitUntil(() => Play == null || Play.IsSolved, "풀린다");
        }

        private IEnumerator MissOnce()
        {
            int tries = Services.Get<OneShotBook>().MarkOf(Play.Problem.Number).Tries;
            if (Play.Stage == PlayStage.Seat) Play.Sit(Play.Problem.Seat);
            Play.Aim(0.0, -1.0);
            Play.Shoot(0.1);
            yield return WaitUntil(() => Services.Get<OneShotBook>().MarkOf(Play.Problem.Number).Tries > tries, "못 풀었다");
            yield return WaitUntil(() => Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Aim, "다시 놓인다");
        }

        /// <summary>이미 이긴 11시를 다시 이기면 밤은 그대로다. 껐다 켠 결과도 "다음 시각" 을 권하지 않는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WonAgain_AfterARestart_OffersAgainNotNext([Values] bool isFirstWin)
        {
            PassTheFirstRun();
            WinUntil(isFirstWin ? 11 : 12);
            yield return LeaveFinished(11, true);
            Assert.AreEqual(12, Services.Get<NightBook>().Now, "전제");
            ColdStart(SystemLanguage.Korean);
            yield return OpenGame();
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            Assert.AreEqual(isFirstWin, GameObject.Find("NextButton") != null);
            Assert.AreEqual(!isFirstWin, GameObject.Find("AgainButton") != null);
        }

        /// <summary>진심의 9시는 앞의 판을 이겼어도 내가 먼저 친다. 칠판도 저쪽이 먼저라고 하지 않는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Hard_AtNine_IsMineToBreak()
        {
            PassTheFirstRun();
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            yield return OpenGame();
            foreach ((int hour, bool isHard, int first) in new[] { (9, true, MatchPlay.Me), (9, false, MatchPlay.Rival), (10, true, MatchPlay.Rival) })
            {
                Assert.IsTrue(Night.Open(hour, 5, isHard));
                Assert.AreEqual(first, Play.Match.Shooter, hour + "시 " + isHard);
                Assert.AreEqual(first == MatchPlay.Rival, GameObject.Find("BoardLine").GetComponent<TMP_Text>().text == TextOf(GameText.BoardRivalFirst));
            }
        }

        /// <summary>꺼졌다 켜진 화면이 단추를 두 번 듣지 않는다. 두 번 들으면 켜고 끄는 단추가 제자리로 돌아온다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Panels_TurnedOffAndOn_HearAPressOnce()
        {
            PassTheFirstRun();
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            yield return OpenGame();
            var clock = Object.FindAnyObjectByType<UI.ClockPanel>();
            for (int i = 0; i < 3; i++)
            {
                clock.enabled = false;
                yield return null;
                clock.enabled = true;
                yield return null;
            }

            yield return Press("DuoButton");
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "두 번 눌리면 밤으로 돌아온다");
            yield return Press("DuoButton");
            int picked = 0;
            Object.FindObjectsByType<UI.ClockHour>().First(hour => hour.Hour == 11).Pressed += hour => picked++;
            yield return Press("Hour11");
            Assert.AreEqual(1, picked);
            clock.enabled = false;
            yield return Press("Hour12");
            Assert.AreEqual("11:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "꺼진 화면이 아직 듣는다");
            clock.enabled = true;

            yield return OpenScene(SceneNames.Title);
            yield return TakePhone();
            yield return Press("SettingsButton");
            var settings = Object.FindAnyObjectByType<UI.SettingsPanel>();
            for (int i = 0; i < 3; i++)
            {
                settings.gameObject.SetActive(false);
                yield return null;
                settings.gameObject.SetActive(true);
                yield return null;
            }

            bool isFast = Services.Get<PoolSettings>().IsAlwaysFast;
            yield return Press("AlwaysFastRow");
            Assert.AreEqual(!isFast, Services.Get<PoolSettings>().IsAlwaysFast, "두 번 눌렸다");
        }
    }
}
#endif
