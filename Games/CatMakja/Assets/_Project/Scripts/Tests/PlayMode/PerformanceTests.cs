using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.View;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 씬의 그리기와 틱의 시간 (M1 §4: 묶음 60 아래, 틱 0.3 ms 아래. 에디터에서 잰 값이다). 프레임의 할당은 ShowTests·CupFlowTests·AfterEndingTests 가 본다.
    /// 유니티 6 의 2D 는 스프라이트마다 한 번씩 그린다 (붙여 그리지 않는다, 실측 6000.6). 비싼 것은 머티리얼과 텍스처의 상태를 바꾸는 묶음(SetPass)이라 60 은 그 수로 보고, 그리는 횟수는 따로 묶어 둔다.
    /// </summary>
    public sealed class PerformanceTests : GameSceneTestBase
    {
        private const int Width = 750;
        private const int Height = 1334;
        private const int MostPasses = 60;
        private const int MostDraws = 120;
        private const float MostTickMilliseconds = 0.3f;
        private const int StepsPerLook = 10;

        private static readonly string[] Courses = { "AlleyB", "RooftopB", "MarketB", "LivingB" };

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Match_OnEveryMap_DrawsInFewPasses([ValueSource(nameof(Courses))] string course)
        {
            yield return BootToTitle();
            yield return TouchStart();
            MatchRunner match = Match;
            match.enabled = false;
            ChooseCourse(course);
            Camera camera = Object.FindAnyObjectByType<MatchCamera>().GetComponent<Camera>();
            var texture = new RenderTexture(Width, Height, 24);
            camera.targetTexture = texture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }

            using ProfilerRecorder standard = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Standard Draw Calls Count");
            using ProfilerRecorder batched = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SRP Batcher Draw Calls Count");
            using ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            long most = 0;
            long mostPasses = 0;
            long sum = 0;
            int looks = 0;
            string where = string.Empty;
            for (int i = 0; Director.Stage != MatchStage.Result; i++)
            {
                if (Director.Stage == MatchStage.Lineup && Director.CanSkip) match.Skip();
                var input = ScriptedPlayer.Think(Director);
                match.Advance(Frame, input);
                if (i % StepsPerLook != 0) continue;
                yield return null;
                if (looks++ < 3) continue;
                long draws = standard.LastValue + batched.LastValue;
                sum += draws;
                mostPasses = System.Math.Max(mostPasses, passes.LastValue);
                if (draws <= most) continue;
                most = draws;
                where = Director.Stage + " " + Director.World.ClockSeconds.ToString("F1");
            }

            camera.targetTexture = null;
            Object.Destroy(texture);
            TestContext.WriteLine($"{course}: 그리기 평균 {sum / (float)(looks - 3):F0}, 가장 많을 때 {most} ({where}), 묶음(SetPass) 가장 많을 때 {mostPasses}");
            Assert.Greater(most, 0, "전제: 그린 것을 셌다");
            Assert.Greater(mostPasses, 0, "전제: 묶음을 셌다");
            Assert.Less(mostPasses, MostPasses);
            Assert.Less(most, MostDraws);
        }

        /// <summary>경기 하나의 시뮬레이션과 AI 만 (그림 없이).</summary>
        [UnityTest]
        public IEnumerator Simulation_TicksWellUnderBudget([ValueSource(nameof(Courses))] string course)
        {
            yield return BootToTitle();
            yield return TouchStart();
            Match.enabled = false;
            ChooseCourse(course);
            MatchDirector director = Director;
            var clock = new Stopwatch();
            double worst = 0.0;
            int count = 0;
            while (director.Stage != MatchStage.Result)
            {
                if (director.CanSkip) director.Skip();
                var input = ScriptedPlayer.Think(director);
                bool isRunning = director.Stage == MatchStage.Run;
                double before = clock.Elapsed.TotalMilliseconds;
                if (isRunning) clock.Start();
                director.Tick(Frame, input);
                clock.Stop();
                if (!isRunning) continue;
                count++;
                worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds - before);
            }

            double mean = clock.Elapsed.TotalMilliseconds / count;
            TestContext.WriteLine($"{course}: 틱 평균 {mean:F4} ms, 가장 긴 {worst:F3} ms ({count}번)");
            Assert.Less(mean, MostTickMilliseconds);
        }
    }
}
