#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
using CatGames.Core;
using CatGames.Core.Calendar;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>처음 까는 앱에서 손가락만으로 끝까지 간다 (M1 §4): 첫 실행 → 열 판 → 엔딩 → 진심 → 한 수 → 오늘의 한 수 → 둘이서.</summary>
    public sealed class JourneyTests : MatchTestBase
    {
        private int _frameRate;

        [TearDown]
        public void GiveTheFrameRateBack()
        {
            Application.targetFrameRate = _frameRate;
        }

        [UnityTest]
        [Timeout(1_800_000)]
        public IEnumerator FirstRun_ByTouch_GoesThroughTheEndingToTheDuo()
        {
            _frameRate = Application.targetFrameRate;
            yield return OpenScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Game);
            yield return TakePhone();

            // Boot 가 60 으로 묶었다. 풀어야 실제보다 빨리 흐른다. 한 프레임은 그대로 1/60 초다.
            Time.captureFramerate = 60;
            Application.targetFrameRate = -1;
            Assert.IsTrue(Table.HasScene, "들어오는 장면");
            yield return WaitUntil(() => Play != null, "첫 수업");
            yield return SolveByFinger();
            yield return WaitUntil(() => GameObject.Find("PlayButton") != null, "시계");

            var night = Services.Get<NightBook>();
            int lessons = 1;
            int lost = 0;
            var skipped = new List<int>();
            for (int i = 0; i < NightHours.Count; i++)
            {
                int hour = NightHours.At(i);
                Assert.AreEqual(hour, night.Now);
                yield return Press("PlayButton");
                yield return WaitUntil(() => Play != null, hour + "시");
                if (Play.Problem != null)
                {
                    lessons++;
                    yield return SolveByFinger();
                    yield return WaitUntil(() => Play != null && Play.Problem == null, hour + "시 판");
                }

                while (true)
                {
                    Assert.AreEqual(hour, Table.Hour);
                    yield return PlayByFinger();
                    if (Play.Match.Winner == MatchPlay.Me)
                    {
                        yield return Press("NextButton");
                        break;
                    }

                    lost++;
                    if (GameObject.Find("ResultSkipButton") != null)
                    {
                        skipped.Add(hour);
                        yield return Press("ResultSkipButton");
                        break;
                    }

                    MatchPlay last = Play;
                    yield return Press("AgainButton");
                    yield return WaitUntil(() => Play != null && Play != last, "다시");
                }

                if (hour != NightHours.Last) yield return WaitUntil(() => !Night.IsBusy, "바늘");
            }

            TestContext.WriteLine("수업 " + lessons + ", 진 판 " + lost + ", 넘긴 시각 " + string.Join(", ", skipped));
            Assert.AreEqual(6, lessons, "첫 실행의 것과 판 앞의 다섯");
            Assert.Less(skipped.Count, NightHours.Count / 2, "여정이 이기지 않고 넘기기만 했다");
            Assert.IsTrue(Table.IsEnding, "6시 뒤에는 엔딩이다");
            yield return WaitUntil(() => GameObject.Find("CreditsDoneButton") != null, "크레딧");
            yield return Press("CreditsDoneButton");
            Assert.IsTrue(night.IsEndingSeen);

            // 진심: 이기든 지든 밤의 진행은 그대로다
            string marks = MarksOf(night);
            int now = night.Now;
            yield return Press("Hour9");
            yield return Press("HardButton");
            yield return Press("PlayButton");
            yield return WaitUntil(() => Play != null, "진심");
            Assert.IsTrue(Table.IsHard);
            yield return PlayByFinger();
            Assert.AreEqual(Play.Match.Winner == MatchPlay.Me, night.MarkOf(9).IsHardWon);
            yield return Press("ClockButton");
            Assert.AreEqual(marks, MarksOf(night));
            Assert.AreEqual(now, night.Now);

            yield return Press("ShelfButton");
            int number = 1;
            while (Services.Get<OneShotBook>().MarkOf(number).IsSolved) number++;
            yield return Press("Problem" + number);
            yield return SolveByFinger();
            yield return WaitUntil(() => GameObject.Find("ListButton") != null, "푼 뒤");
            Assert.IsTrue(Services.Get<OneShotBook>().MarkOf(number).IsSolved);
            yield return Press("ListButton");
            int today = Services.Get<DayClock>().Today;
            yield return Press("TodayButton");
            yield return SolveByFinger();
            yield return WaitUntil(() => GameObject.Find("ShelfBox") != null, "목록");
            Assert.IsTrue(Services.Get<OneShotBook>().MarkOfDay(today).IsSolved);
            yield return Press("ShelfBackButton");

            string before = night.CaptureState();
            yield return Press("DuoButton");
            yield return Press("PlayButton");
            yield return WaitUntil(() => Play != null, "둘이서");
            Assert.IsTrue(Play.IsDuo);
            yield return PlayByFinger();
            int winner = Play.Match.Winner;
            yield return Press("ClockButton");
            Assert.AreEqual(before, night.CaptureState());

            // 껐다 켜도 온 길이 다 남아 있다
            ColdStart(SystemLanguage.English);
            Assert.AreEqual(before, Services.Get<NightBook>().CaptureState());
            Assert.IsTrue(Services.Get<OneShotBook>().MarkOf(number).IsSolved && Services.Get<OneShotBook>().MarkOfDay(today).IsSolved);
            Assert.AreEqual(1 - winner, Services.Get<DuoBook>().First);
            yield return OpenGame();
            Assert.IsNotNull(GameObject.Find("Dial"));
        }

        // 진심의 별을 뺀 밤의 기록
        private static string MarksOf(NightBook night)
        {
            return string.Join(" ", Enumerable.Range(0, NightHours.Count).Select(i => night.MarkOf(NightHours.At(i))).Select(mark => mark.IsWon + "/" + mark.IsSkipped + "/" + mark.Losses));
        }

        private IEnumerator SolveByFinger()
        {
            OneShot problem = Play.Problem;
            yield return WaitUntil(() => Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Aim, "문제");
            if (Play.Stage == PlayStage.Seat)
            {
                yield return Sit(problem.AnswerSeat);
                yield return WaitForStage(PlayStage.Aim);
            }

            yield return AimTo(problem.AnswerX, problem.AnswerY);
            yield return Pull(problem.AnswerPower);
            yield return LetGo(problem.AnswerPower);
            yield return WaitUntil(() => Play == null || Play.Problem == null || Play.IsSolved, problem.Number + "번이 풀린다");
        }

        private IEnumerator PlayByFinger()
        {
            MatchPlay play = Play;
            PoolBot mind = MindOf(play);
            while (play.Stage != PlayStage.Over)
            {
                yield return WaitForMe();
                if (play.Stage != PlayStage.Over) yield return Decide(mind);
            }

            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
        }
    }
}
#endif
