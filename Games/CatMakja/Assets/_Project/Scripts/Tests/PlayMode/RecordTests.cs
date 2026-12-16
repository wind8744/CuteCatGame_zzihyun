using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// Game 씬에서 "왜 끝났는지, 어디로 갔는지" 가 보이는가: 화면 밖의 깃발 고양이를 가리키는 화살, 기록의 선과 넘는 순간, 결과의 숫자와 말.
    /// 시뮬레이터에서 한 경기를 해 보며 찾은 문제의 재현이다 (2026-12-15).
    /// </summary>
    public sealed class RecordTests : GameSceneTestBase
    {
        private const int MatchFrames = 60 * 120;
        private const float ShortRunSeconds = 8f;
        private const int MaxMatches = 10;
        private const string PointerAbove = HudCanvas + "/PointerAbove";
        private const string PointerBelow = HudCanvas + "/PointerBelow";
        private const string Chase = PointerAbove + "/Body/Chase";
        private const string RecordLine = HudCanvas + "/Progress/Bar/Record";
        private const string Verdict = HudCanvas + "/Verdict/";
        private const string Card = ResultCanvas + "/Content/Card/";

        [UnityTest]
        public IEnumerator Pointer_RunnerPassesMeOutOfSight_PointsUpAndSaysChase()
        {
            yield return OpenBlockTurn(float.MaxValue);
            bool wasChasing = false;
            int pointed = 0;
            for (int i = 0; i < MatchFrames && Director.Stage == MatchStage.Run; i++)
            {
                // 깃발 고양이를 놓치고 아래에 남은 사람
                Match.Advance(Frame, new SimInput { MoveY = -1f });
                if (Director.Stage != MatchStage.Run) break;
                Vector2 seen = Match.ViewOf(World.RunnerIndex);
                if (seen.y > 1f)
                {
                    pointed++;
                    Assert.AreEqual(1f, Alpha(PointerAbove), "깃발 고양이가 위로 사라졌는데 화살이 없다");
                    Vector2 away = new Vector2(Director.World.Runner.X, Director.World.Runner.Y) - Mine();
                    Assert.AreEqual(Mathf.RoundToInt(away.magnitude).ToString(), Text(PointerAbove + "/Body/Plate/Distance"));
                    wasChasing |= Alpha(Chase) == 1f;
                }
                else if (seen.y < 0.85f)
                {
                    Assert.AreEqual(0f, Alpha(PointerAbove), "보이는 고양이를 화살이 가리킨다: " + seen);
                }

                Assert.AreEqual(0f, Alpha(PointerBelow), "위에 있는 고양이를 아래에서 가리킨다");
            }

            Assert.Greater(pointed, 30, "전제: 깃발 고양이가 화면 밖으로 나갔다");
            Assert.IsTrue(wasChasing, "놓친 순간에 쫓아가라는 말이 없다");
            Assert.AreEqual(0f, Alpha(PointerAbove), "턴이 끝나면 화살도 걷힌다");
        }

        [UnityTest]
        public IEnumerator RecordLine_RunnerCrossesIt_ShowsTheMomentBeforeTheResult()
        {
            yield return OpenBlockTurn(ShortRunSeconds);
            TurnRecord first = Director.FirstRecord;
            Assert.IsFalse(first.Finished, "전제: 전반은 완주하지 못했다");
            Assert.AreEqual(1f, Alpha(RecordLine), "후반의 막대에 기록의 선이 있다");
            var line = (RectTransform)Find(RecordLine).transform;
            var bar = (RectTransform)line.parent;
            Assert.AreEqual(first.Progress * bar.rect.height, line.anchoredPosition.y, 1f, "선은 전반에 간 거리에 있다");

            while (Director.Stage == MatchStage.Run) Match.Advance(Frame, new SimInput { MoveY = -1f });
            Assert.AreEqual(MatchStage.MatchEnd, Director.Stage, "넘는 순간과 결과 사이에 한 박자가 있다");
            Assert.IsTrue(Director.SecondRecord.Progress > first.Progress, "전제: 상대가 기록을 넘었다");
            Assert.AreEqual(1f, Alpha(Verdict + "Broken"), "기록을 넘었다는 말이 없다");
            Assert.AreEqual(0f, Alpha(Verdict + "Held"));
            Assert.AreEqual(1f, Alpha(RecordLine));
            float shown = 0f;
            while (Director.Stage == MatchStage.MatchEnd)
            {
                Match.Advance(Frame, default);
                shown += Frame;
                if (shown < 0.9f || Director.Stage != MatchStage.MatchEnd) continue;
                Assert.That(Match.ViewOf(World.RunnerIndex).y, Is.InRange(0.2f, 0.6f), "기록을 넘은 고양이가 화면에 보인다: 깃발 " + Director.World.Runner.Y + " " + Director.World.Runner.State + ", 나 " + Director.World.GetCat(Director.PlayerCat).Y);
            }

            Assert.Greater(shown, 1.2f, "결과가 너무 빨리 뜬다");
            Assert.AreEqual(0f, Alpha(Verdict + "Broken"), "결과 카드 뒤에 말이 남았다");
        }

        [UnityTest]
        public IEnumerator Verdict_EveryMatch_SaysWhatHappened()
        {
            yield return OpenMatch();
            bool isBroken = false;
            bool isHeld = false;
            for (int match = 0; match < MaxMatches && !(isBroken && isHeld); match++)
            {
                Match.Restart();
                Match.Advance(Frame, default);
                Assert.AreEqual(0f, Alpha(RecordLine), "전반에는 기록이 없다");

                // 짝수째 경기에는 조금만 달려 상대가 넘는다. 홀수째에는 끝까지 달리고, 후반의 상대는 길목 하나에 붙들어 둔다
                // (흉내 손은 잘 막지 못해, 두면 씨앗에 따라 지킨 경기가 안 나온다).
                for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.MatchEnd; i++)
                {
                    bool isLazy = match % 2 == 0 && Director.Half == 0 && Director.World.ClockSeconds > ShortRunSeconds;
                    Match.Advance(Frame, isLazy ? default : ScriptedPlayer.Think(Director));
                    CatBody runner = Director.World.Runner;
                    if (match % 2 == 1 && Director.Half == 1) runner.Y = Mathf.Min(runner.Y, Director.World.ChokeY(0));
                }

                bool runnerWon = Director.PlayerWon == Director.PlayerRuns;
                if (!MatchRules.IsTie(Director.FirstRecord, Director.SecondRecord))
                {
                    Assert.AreEqual(runnerWon ? 1f : 0f, Alpha(Verdict + "Broken"));
                    Assert.AreEqual(runnerWon ? 0f : 1f, Alpha(Verdict + "Held"));
                    isBroken |= runnerWon;
                    isHeld |= !runnerWon;
                }

                yield return null;
            }

            Assert.IsTrue(isBroken && isHeld, "전제: 넘은 경기와 지킨 경기가 다 나왔다 (" + isBroken + ", " + isHeld + ")");
        }

        [UnityTest]
        public IEnumerator Result_UntiedScores_NeverLookTheSame()
        {
            yield return OpenMatch();
            yield return ShowResult(0.5318f, 0.5312f);
            Assert.AreEqual("53.2%", Text(Card + "Ours/Score/Value"));
            Assert.AreEqual("53.1%", Text(Card + "Theirs/Score/Value"), "0.1% 까지 같으면 앞선 쪽을 올려 적는다");
            yield return ShowResult(0.5331f, 0.5398f);
            Assert.AreEqual("53.3%", Text(Card + "Ours/Score/Value"));
            Assert.AreEqual("53.9%", Text(Card + "Theirs/Score/Value"));
            yield return ShowResult(0.9996f, 0.9993f);
            Assert.AreEqual("99.9%", Text(Card + "Ours/Score/Value"), "다 가지 못했으면 100% 가 아니다");
            Assert.AreEqual("99.8%", Text(Card + "Theirs/Score/Value"));
            yield return ShowResult(0.42f, 0.5398f);
            Assert.AreEqual("42%", Text(Card + "Ours/Score/Value"), "떨어져 있으면 정수로 충분하다");
            Assert.AreEqual("53%", Text(Card + "Theirs/Score/Value"));
        }

        [UnityTest]
        public IEnumerator Result_LosingText_FollowsTheGap()
        {
            yield return OpenMatch();
            yield return ShowResult(0.53f, 0.54f);
            AssertOnly("LoseClose");
            yield return ShowResult(0.40f, 0.54f);
            AssertOnly("Lose");
            yield return ShowResult(0.20f, 0.54f);
            AssertOnly("LoseFar");
            yield return ShowTimes(25f, 24f);
            AssertOnly("LoseClose");
            yield return ShowTimes(29f, 24f);
            AssertOnly("Lose");
            yield return ShowTimes(41f, 24f);
            AssertOnly("LoseFar");
            yield return ShowTimes(24f, 41f);
            AssertOnly("Win");
        }

        /// <summary>전반이 미완주면 후반은 그 기록을 넘는 순간 끝난다: 두 거리는 언제나 거의 같다. 아까운지는 남긴 시간이 정한다.</summary>
        [UnityTest]
        public IEnumerator Result_UnfinishedRecordPassed_TellsTheTimeLeft()
        {
            const float Limit = 45f;
            yield return OpenMatch();
            yield return ShowScores(false, new TeamScore(false, Limit, 0.395f), new TeamScore(false, 7.5f, 0.396f));
            AssertOnly("LoseFar");
            Assert.AreEqual("45.00", Text(Card + "Ours/Score/Value"));
            Assert.AreEqual("7.50", Text(Card + "Theirs/Score/Value"));
            Assert.AreEqual("39%", Text(Card + "Ours/Aside"), "어디까지 갔는지도 남는다");
            Assert.AreEqual("39%", Text(Card + "Theirs/Aside"));
            StringAssert.Contains("37.50", Text(Card + "Difference"));
            string theyPassed = Text(Card + "Difference");

            yield return ShowScores(false, new TeamScore(false, Limit, 0.395f), new TeamScore(false, 40f, 0.396f));
            AssertOnly("Lose");
            yield return ShowScores(false, new TeamScore(false, Limit, 0.395f), new TeamScore(false, 44.2f, 0.396f));
            AssertOnly("LoseClose");
            StringAssert.Contains("0.80", Text(Card + "Difference"));

            yield return ShowScores(true, new TeamScore(false, 7.5f, 0.396f), new TeamScore(false, Limit, 0.395f));
            AssertOnly("Win");
            StringAssert.Contains("37.50", Text(Card + "Difference"));
            Assert.AreNotEqual(theyPassed, Text(Card + "Difference"), "누가 넘었는지를 말한다");
        }

        [UnityTest]
        public IEnumerator Result_FinishedRecordNotPassed_TellsHowFarWasLeft()
        {
            yield return OpenMatch();
            yield return ShowScores(false, new TeamScore(false, 24f, 0.82f), new TeamScore(true, 24f, 1f));
            AssertOnly("Lose");
            Assert.AreEqual("82%", Text(Card + "Ours/Score/Value"));
            Assert.AreEqual("24.00", Text(Card + "Ours/Aside"), "그 거리를 간 시간");
            Assert.AreEqual("24.00", Text(Card + "Theirs/Score/Value"));
            Assert.IsFalse(Find(Card + "Theirs/Aside").GetComponent<TMP_Text>().enabled, "완주는 숫자 하나로 충분하다");
            StringAssert.Contains("18%", Text(Card + "Difference"));
        }

        /// <summary>실제 경기로: 전반에 조금만 달리면 상대가 금방 넘는다. 그 판을 아깝다고 하지 않는다.</summary>
        [UnityTest]
        public IEnumerator Result_RealMatchPassedEarly_IsNotCalledClose()
        {
            yield return OpenBlockTurn(ShortRunSeconds);
            while (Director.Stage != MatchStage.Result) Match.Advance(Frame, default);
            Assert.IsFalse(Director.PlayerWon, "전제: 상대가 넘었다");
            TurnRecord first = Director.FirstRecord;
            TurnRecord second = Director.SecondRecord;
            Assert.IsFalse(first.Finished || second.Finished, "전제: 완주는 없다");
            Assert.Greater(first.Seconds - second.Seconds, 10f, "전제: 시간이 많이 남았다");
            yield return RaceToTheEnd();
            AssertOnly("LoseFar");
        }

        private static IEnumerator ShowScores(bool won, TeamScore ours, TeamScore theirs)
        {
            Publish(won, ours, theirs);
            yield return RaceToTheEnd();
        }

        private static void AssertOnly(string shown)
        {
            foreach (string name in new[] { "Win", "LoseClose", "Lose", "LoseFar" })
            {
                Assert.AreEqual(name == shown, Find(Card.TrimEnd('/')).transform.Find(name).gameObject.activeSelf, name);
            }
        }

        private static IEnumerator ShowResult(float ours, float theirs)
        {
            Publish(ours > theirs, new TeamScore(false, 0f, ours), new TeamScore(false, 0f, theirs));
            yield return RaceToTheEnd();
        }

        private static IEnumerator ShowTimes(float ours, float theirs)
        {
            Publish(ours < theirs, new TeamScore(true, ours, 1f), new TeamScore(true, theirs, 1f));
            yield return RaceToTheEnd();
        }

        // 두 기록이 다 달린 뒤에야 결과가 나온다
        private static IEnumerator RaceToTheEnd()
        {
            RecordRace race = Object.FindAnyObjectByType<RecordRace>();
            Assert.IsTrue(race.IsRunning);
            yield return WaitUntil(() => !race.IsRunning, "두 기록의 달리기");
            yield return null;
        }

        private static void Publish(bool won, TeamScore ours, TeamScore theirs)
        {
            Services.Get<EventBus>().Publish(new MatchEnded(won, false, ours, theirs));
        }

        private static Vector2 Mine()
        {
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            return new Vector2(me.X, me.Y);
        }

        private static float Alpha(string path)
        {
            return Find(path).GetComponent<CanvasGroup>().alpha;
        }

        private static string Text(string path)
        {
            return Find(path).GetComponent<TMP_Text>().text;
        }

        private IEnumerator OpenMatch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Match.enabled = false;
            Match.Restart();
        }

        // 전반에 그만큼만 달려 기록을 남기고, 막는 턴의 출발까지 간다
        private IEnumerator OpenBlockTurn(float runSeconds)
        {
            yield return OpenMatch();
            for (int i = 0; i < MatchFrames && !(Director.Half == 1 && Director.Stage == MatchStage.Run); i++)
            {
                bool isRunning = Director.Half == 0 && Director.World.ClockSeconds < runSeconds;
                Match.Advance(Frame, isRunning ? ScriptedPlayer.Think(Director) : default);
            }

            Assert.AreEqual(MatchStage.Run, Director.Stage);
            Assert.IsFalse(Director.PlayerRuns);
        }
    }
}
