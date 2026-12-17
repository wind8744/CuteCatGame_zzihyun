using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 Game 씬에서 경기를 잇달아 한다: 코스 여덟, 변형 규칙 넷과 없음, 중계의 두 말투, 다시 보기 (M1 §4).
    /// 평소에는 열 판, CATMAKJA_SOAK=1 이면 백 판이다. 경기는 60 프레임의 걸음으로 가고, 화면 한 프레임에 네 걸음씩 돌려 빨리 간다.
    /// </summary>
    public sealed class SoakTests : GameSceneTestBase
    {
        private const int StepsPerFrame = 4;
        private const int ResultFrames = 120;
        private const int MaxSteps = 60 * 400;

        // 메모리가 늘어도 되는 폭 (MB). C# 은 재는 흔들림에 판마다의 몫을 더한다.
        private const float EngineGrowth = 5f;
        private const float GrowthSlack = 1f;
        private const float GrowthPerMatch = 0.05f;

        // 재기 전에 늘 같은 판을 열어 둔다. 맵마다 그림과 곡의 크기가 달라, 열려 있는 맵이 다르면 새지 않아도 10 MB 쯤 차이가 난다 (실측).
        private static IEnumerator Settle()
        {
            Match.Play(MatchPlan.ForFree(Menu, new FreeChoice()));
            yield return null;
            yield return Resources.UnloadUnusedAssets();
        }

        [UnityTest]
        [Timeout(7200000)]
        public IEnumerator Matches_OneAfterAnother_NoErrorsAndNoGrowth()
        {
            // 예열은 코스 여덟과 변형 규칙 넷을 한 바퀴 다 돈다: 처음 여는 맵의 그림과 곡이 "늘어난 메모리"로 잡히지 않게
            int matches = SoakSettings.IsOn ? 100 : 16;
            int warmUp = SoakSettings.IsOn ? 16 : 8;
            SeedEverythingOpen();
            var errors = new List<string>();
            void OnLog(string message, string stack, LogType type)
            {
                if (type != LogType.Log && type != LogType.Warning) errors.Add(message + "\n" + stack);
            }

            int previousFrameRate = Application.targetFrameRate;
            Application.logMessageReceived += OnLog;
            try
            {
                yield return BootToTitle();
                Application.targetFrameRate = -1;
                yield return Tap(FreeButton);
                yield return TouchStart();
                Match.enabled = false;
                var stages = new Dictionary<MatchStage, int>();
                var played = new HashSet<string>();
                int lines = 0;
                Services.Get<CatGames.Core.Events.EventBus>().Subscribe<CommentaryShown>(OnLine);
                void OnLine(CommentaryShown line) => lines++;
                SoakMemory start = default;
                double began = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < matches; i++)
                {
                    if (i == warmUp)
                    {
                        yield return Settle();
                        start = SoakMemory.Read();
                    }

                    Services.Get<CommentarySettings>().Choose((CommentaryTone)((i / Menu.CourseCount + i) % 2));
                    var choice = new FreeChoice
                    {
                        Course = i % Menu.CourseCount,
                        Mutator = (i + i / Menu.CourseCount) % (Menu.MutatorCount + 1),
                        Level = i % Menu.LevelCount,
                        Partner = i % Menu.CatCount,
                        BlocksFirst = i % 3 == 0,
                    };
                    Match.Play(MatchPlan.ForFree(Menu, choice));
                    played.Add(Match.Course.CourseName + (Match.Plan.Mutator != null ? "+" + Match.Plan.Mutator.name : string.Empty));
                    MatchStage last = default;
                    int steps = 0;
                    while (Director.Stage != MatchStage.Result)
                    {
                        Assert.Less(++steps, MaxSteps, "경기가 끝나지 않는다: " + i);
                        Match.Advance(Frame, ScriptedPlayer.Think(Director));
                        if (Director.Stage != last) stages[Director.Stage] = stages.TryGetValue(Director.Stage, out int count) ? count + 1 : 1;
                        last = Director.Stage;
                        if (steps % StepsPerFrame == 0) yield return null;
                    }

                    for (int frame = 0; frame < ResultFrames; frame++) yield return null;
                    Assert.IsEmpty(errors, i + " 번째 경기 " + Match.Course.CourseName + ": " + string.Join("\n", errors));
                }

                Services.Get<CatGames.Core.Events.EventBus>().Unsubscribe<CommentaryShown>(OnLine);
                yield return Settle();
                SoakMemory end = SoakMemory.Read();
                stages.TryGetValue(MatchStage.Replay, out int replays);
                TestContext.WriteLine($"경기 {matches}판 (서로 다른 코스·규칙 {played.Count}가지), 다시 보기 {replays}번, 중계 {lines}줄, 실제 {Time.realtimeSinceStartupAsDouble - began:F0}초");
                TestContext.WriteLine($"{warmUp}판 뒤부터: {end.Since(start)}");
                Assert.Greater(lines, matches, "전제: 중계가 나왔다");
                Assert.Greater(replays, 0, "전제: 다시 보기가 나왔다");

                // C# 의 문턱은 잰 판 수를 따라간다: 짧게 도는 평소에도 판마다 새는 것을 잡는다 (실측: 8판에 0.7 MB, 84판에 1.3 MB 까지 흔들린다).
                // 엔진의 값은 에디터에서 앞서 돈 테스트에 따라 −14 … +8 MB 흔들려 (실측) 판 수에 맞추지 못한다: 100판의 기준 그대로 둔다 (M1 §4).
                end.AssertGrew(start, EngineGrowth, GrowthSlack + GrowthPerMatch * (matches - warmUp));
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                Application.targetFrameRate = previousFrameRate;
            }
        }
    }
}
