using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 씬의 중계·다시 보기·결과 달리기·관중 (M1 S6): 두 번 울리지 않는가, 바로 넘어가는가, 할당이 없는가, 흔들림 줄이기를 지키는가.</summary>
    public sealed class ShowTests : GameSceneTestBase
    {
        private const string ReplayFrame = "UI_Replay/Frame";
        private const string RaceSkip = ResultCanvas + "/Content/SkipArea";
        private const string DifferenceText = ResultCanvas + "/Content/Card/Difference";
        private const string WinText = ResultCanvas + "/Content/Card/Win";
        private const int MaxMatches = 10;
        private const int MeasuredFrames = 60 * 20;
        private const int CalmMatches = 3;
        private const float MeasuredReplay = 2.8f;
        private const float FirstLineSeconds = 1.2f;

        private readonly List<string> _told = new List<string>(1024);
        private MatchRunner _match;

        [UnityTest]
        public IEnumerator Replay_TellsNothingTwice_AndATapEndsItAtOnce()
        {
            yield return OpenMatch();
            yield return PlayToReplay();

            int simEvents = 0;
            int replayed = 0;
            Match.SimEventRaised += e => simEvents++;
            Director.Replay.EventRaised += e => replayed++;
            _told.Clear();
            int stickers = Director.Stickers.Count;
            TurnRecord record = Director.Half == 0 ? Director.FirstRecord : Director.SecondRecord;
            int ticks = Director.World.ClockTicks;
            while (Director.Stage == MatchStage.Replay && Director.StageTime < 2f) Match.Advance(Frame, default);

            Assert.AreEqual(MatchStage.Replay, Director.Stage, "전제: 다시 보는 중이다");
            Assert.Greater(replayed, 0, "전제: 다시 본 장면에 사건이 있다");
            Assert.AreEqual(0, simEvents, "소리·중계·스티커가 듣는 사건은 다시 오지 않는다");
            Assert.LessOrEqual(_told.Count, 1, "다시 본 장면의 사건마다 새로 말하지 않는다. 그 장면의 한 줄만 한 번 더 띄운다");
            Assert.AreEqual(stickers, Director.Stickers.Count);
            Assert.AreEqual(ticks, Director.World.ClockTicks, "경기의 시계는 그대로다");
            Assert.AreEqual(record.Seconds, (Director.Half == 0 ? Director.FirstRecord : Director.SecondRecord).Seconds);
            Assert.AreEqual(1f, Find(ReplayFrame).GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(0f, Find(HudCanvas + "/Clock").GetComponent<CanvasGroup>().alpha, "경기의 숫자는 쉰다");

            yield return Tap(ReplayFrame + "/SkipArea");
            Match.Advance(Frame, default);
            Assert.AreNotEqual(MatchStage.Replay, Director.Stage, "누르면 곧바로 넘어간다");
            Assert.AreEqual(0f, Find(ReplayFrame).GetComponent<CanvasGroup>().alpha);
        }

        /// <summary>싸우는 동안에는 자막을 읽을 눈이 없다: 다시 보기가 도는 동안 그 장면의 줄을 한 번 더 띄운다. 턴의 끝을 알린 줄이 내려간 뒤다.</summary>
        [UnityTest]
        public IEnumerator Replay_SaysTheLineOfThatSceneOnceMore()
        {
            yield return OpenMatch();
            yield return PlayToReplay();
            _told.Clear();
            while (Director.Stage == MatchStage.Replay) Match.Advance(Frame, default);
            Assert.AreEqual(1, _told.Count, "다시 보기 위에 그 장면의 한 줄이 한 번 뜬다");
            Assert.IsFalse(string.IsNullOrWhiteSpace(_told[0]));
        }

        /// <summary>내가 달리는 턴의 준비에는 물러선 상대 둘이 자막의 자리에 선다: 첫 줄은 달리기가 시작되어야 뜨고, 그때는 뜬다. 막는 턴은 준비에 뜬다.</summary>
        [UnityTest]
        public IEnumerator FirstLine_WhenIRun_WaitsForTheStart([Values] bool playerRuns)
        {
            yield return OpenMatch();
            Director.Begin(1u, playerRuns);
            _told.Clear();
            while (Director.Stage != MatchStage.Prep) Step();
            while (Director.Stage == MatchStage.Prep) Match.Advance(Frame, default);
            Assert.AreEqual(playerRuns, _told.Count == 0, "준비 동안 뜬 줄: " + _told.Count);

            while (Director.World.ClockSeconds < FirstLineSeconds) Match.Advance(Frame, default);
            Assert.GreaterOrEqual(_told.Count, 1, "첫 줄이 끝내 뜨지 않았다");
        }

        /// <summary>AI 끼리 100판에는 나오지 않는 끝: 완주하지 못한 기록을 후반이 넘는다. 전반의 깃발 고양이를 첫 길목에 붙들어 만든다. 누가 넘었는지에 따라 하는 말이 다르다.</summary>
        [UnityTest]
        public IEnumerator Commentary_PassingAnUnfinishedRecord_IsToldByWhoPassed([Values] bool isOurs)
        {
            yield return OpenMatch();
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            var shown = new List<CommentaryKind>();
            var desk = new CommentaryDesk(set, new CommentaryBags(1), line =>
            {
                shown.Add(line.Kind);
                return 2f;
            });
            var commentator = new Commentator(Director, set, desk, Match.Feel.RushSeconds);
            Director.StageChanged += commentator.OnStageChanged;
            Director.Begin(1u, !isOurs);
            while (Director.Stage != MatchStage.Result)
            {
                Step();
                desk.Tick(Frame);
                CatBody runner = Director.World.Runner;
                if (Director.Half == 0) runner.Y = Mathf.Min(runner.Y, Director.World.ChokeY(0));
            }

            Assert.IsFalse(Director.FirstRecord.Finished, "전제: 전반은 완주가 아니다");
            Assert.AreEqual(isOurs, Director.PlayerWon);
            CollectionAssert.Contains(shown, CommentaryKind.Held);
            Assert.AreEqual(isOurs ? CommentaryKind.Overtake : CommentaryKind.Overtaken, shown[shown.Count - 1]);
        }

        [UnityTest]
        public IEnumerator ResultRace_ShowsTheWinnerAtOnce_KeepsTheGapForTheEnd_AndATapEndsIt()
        {
            yield return OpenMatch();
            while (Director.Stage != MatchStage.Result) Step();
            RecordRace race = Object.FindAnyObjectByType<RecordRace>();
            yield return WaitUntil(() => !race.IsRunning, "첫 달리기");

            Services.Get<EventBus>().Publish(new MatchEnded(true, false, new TeamScore(true, 21.37f, 1f), new TeamScore(true, 21.61f, 1f)));
            yield return null;
            Assert.IsTrue(race.IsRunning);
            Assert.IsTrue(IsShown(WinText), "끝 장면에서 본 승패를 감추지 않는다");
            Assert.IsFalse(IsShown(DifferenceText), "차이는 다 달린 뒤에 나온다");
            Assert.IsFalse(Find(ResultButtons).GetComponent<CanvasGroup>().interactable);
            yield return Tap(RaceSkip);
            Assert.IsFalse(race.IsRunning, "누르면 끝으로 간다");
            Assert.IsTrue(IsShown(DifferenceText));
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
        }

        /// <summary>경기 둘을 끝까지: 자막, 슬로모션, 다시 보기, 카드가 다 들어 있다. 첫 경기에서 한 번만 생기는 것을 먼저 만든다.</summary>
        [UnityTest]
        public IEnumerator Frames_WithCommentaryAndReplay_AllocateNothingWhileRunning([Values] CommentaryTone tone)
        {
            Services.Get<CommentarySettings>().Choose(tone);
            yield return OpenMatch();
            yield return PlayToReplay();
            while (Director.Stage != MatchStage.Result) Step();

            int lines = 0;
            Services.Get<EventBus>().Subscribe<CommentaryShown>(line => lines++);
            int[] counts = new int[2];
            int runs = 0;
            TestDelegate run = () =>
            {
                for (int i = 0; i < MeasuredFrames && _match.Director.Stage == MatchStage.Run; i++)
                {
                    _match.Advance(Frame, ScriptedPlayer.Think(_match.Director));
                    counts[0]++;
                }
            };
            TestDelegate replay = () =>
            {
                // 다음 카드가 켜지는 프레임은 달리는 중이 아니다
                while (_match.Director.Stage == MatchStage.Replay && _match.Director.StageTime < MeasuredReplay) _match.Advance(Frame, default);
            };

            Match.Restart();
            for (int match = 0; runs < 2 && match < MaxMatches; match++)
            {
                while (Director.Stage != MatchStage.Result)
                {
                    if (Director.Stage == MatchStage.Run && runs < 2)
                    {
                        int before = lines;
                        Assert.That(run, Is.Not.AllocatingGCMemory(), "달리는 턴에 할당이 있다");
                        counts[1] += lines - before;
                        runs++;
                    }
                    else if (Director.Stage == MatchStage.Replay)
                    {
                        Assert.That(replay, Is.Not.AllocatingGCMemory(), "다시 보기에 할당이 있다");
                        while (Director.Stage == MatchStage.Replay) Match.Advance(Frame, default);
                    }
                    else
                    {
                        Step();
                    }
                }

                Match.Restart();
            }

            Assert.Greater(counts[1], 0, "전제: 재는 동안 자막이 떴다");
            TestContext.WriteLine("잰 프레임 " + counts[0] + ", 그 사이에 뜬 자막 " + counts[1]);
        }

        [UnityTest]
        public IEnumerator ReduceShake_TakesAwayChaseLinesZoomAndBigHops()
        {
            yield return OpenMatch();
            (int Lines, float Zoom, int Slow) lively = Watch();
            Assert.Greater(lively.Lines, 0, "전제: 추격의 속도선이 있었다");
            Assert.Greater(lively.Slow, 0, "전제: 슬로모션이 있었다");
            Assert.Greater(lively.Zoom, 0.1f, "슬로모션에 카메라가 다가간다");

            Services.Get<DeviceSettings>().SetReduceShake(true);
            yield return null;
            yield return null;
            (int Lines, float Zoom, int Slow) calm = Watch();
            Assert.Greater(calm.Slow, 0, "슬로모션은 남는다");
            Assert.AreEqual(0f, calm.Zoom, 1e-3f, "카메라는 다가가지 않는다");
            Assert.Less(calm.Lines, lively.Lines, "추격의 속도선이 없다 (돌진의 한 줄만 남는다)");
            TestContext.WriteLine("속도선이 보인 프레임 " + lively.Lines + " → " + calm.Lines + ", 다가간 크기 " + lively.Zoom + " → " + calm.Zoom);
        }

        // 같은 씨앗의 경기 셋을 돌려, 속도선이 보인 프레임과 슬로모션에서 가장 많이 다가간 크기를 잰다
        private (int Lines, float Zoom, int Slow) Watch()
        {
            var view = Object.FindAnyObjectByType<PaintedMatchView>();
            Camera camera = Camera.main;
            int lines = 0;
            int slow = 0;
            float zoom = 0f;
            for (uint seed = 1; seed <= CalmMatches * 4; seed++)
            {
                Director.Begin(seed, true);
                float rest = 0f;
                while (Director.Stage != MatchStage.Result)
                {
                    Step();
                    if (Director.Stage != MatchStage.Run) continue;
                    if (view.LinesShown > 0) lines++;
                    if (!Director.IsSlow)
                    {
                        rest = camera.orthographicSize;
                        continue;
                    }

                    slow++;
                    zoom = Mathf.Max(zoom, rest - camera.orthographicSize);
                }
            }

            return (lines, zoom, slow);
        }

        [UnityTest]
        public IEnumerator Sparrows_HopAtABigMoment_AndSitOtherwise()
        {
            yield return OpenMatch();
            var view = Object.FindAnyObjectByType<PaintedMatchView>();
            while (Director.Stage != MatchStage.Run) Step();
            Match.Advance(Frame, default);
            Assert.AreEqual(0, view.SparrowsHopping, "평소에는 앉아 있다");
            int most = 0;
            while (Director.Stage != MatchStage.Result)
            {
                Step();
                most = Mathf.Max(most, view.SparrowsHopping);
            }

            Assert.GreaterOrEqual(most, 3, "큰 사건에 여럿이 뛴다");
        }

        private IEnumerator OpenMatch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            _match = Match;
            _match.enabled = false;
            Services.Get<EventBus>().Subscribe<CommentaryShown>(line => _told.Add(line.Text));
            _match.Restart();
        }

        private static IEnumerator PlayToReplay()
        {
            for (int match = 0; Director.Stage != MatchStage.Replay; match++)
            {
                Assert.Less(match, MaxMatches, "전제: 몇 판 안에 다시 볼 장면이 나온다");
                while (Director.Stage != MatchStage.Replay && Director.Stage != MatchStage.Result) Match.Advance(Frame, ScriptedPlayer.Think(Director));
                yield return null;
                if (Director.Stage == MatchStage.Result) Match.Restart();
            }
        }
    }
}
