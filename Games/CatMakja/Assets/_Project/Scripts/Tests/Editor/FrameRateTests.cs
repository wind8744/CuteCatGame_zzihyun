using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>화면이 120, 60, 30 프레임일 때 같은 손이면 같은 경기이고, 누름이 늦지 않고, 움직임이 이어 보이는지 본다 (M1 §4).</summary>
    public sealed class FrameRateTests
    {
        private const uint Seed = 77u;
        private const int SecondsLimit = 400;
        private const int Matches = 200;

        private FeelSettingsAsset _feel;
        private SimConfig _config;

        [SetUp]
        public void SetUp()
        {
            _feel = AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(MakjaPaths.FeelSettings);
            _config = MakjaDataBuilder.ReadStartValues();
        }

        /// <summary>쥔 채로 있는 손이면 프레임률이 무엇이든, 들쭉날쭉해도 한 틱도 다르지 않다: 물리와 AI 는 프레임을 모른다.</summary>
        [Test]
        public void Match_SteadyHandsAtAnyFrameRate_EndsTheSameToTheBit([Values(5u, 77u, 4242u)] uint seed)
        {
            string at60 = PlaySteady(seed, () => 1f / 60f);
            var random = new System.Random(1);
            Assert.AreEqual(at60, PlaySteady(seed, () => 1f / 120f), "120 프레임의 경기가 다르다");
            Assert.AreEqual(at60, PlaySteady(seed, () => 1f / 30f), "30 프레임의 경기가 다르다");
            Assert.AreEqual(at60, PlaySteady(seed, () => 0.005f + (float)random.NextDouble() * 0.04f), "들쭉날쭉한 프레임의 경기가 다르다");
        }

        /// <summary>
        /// 보고 움직이는 손은 프레임마다 읽히므로 누름이 먹는 틱이 하나쯤 다를 수 있다 (맞는 순간의 멈춤도 화면의 시간이다). 그래도 여러 판을 모으면 어느 쪽이 유리하지 않다.
        /// </summary>
        [Test]
        public void Match_WatchfulHandsAtAnyFrameRate_AreNoBetterOrWorse()
        {
            float at60 = MeanScore(60);
            float at120 = MeanScore(120);
            float at30 = MeanScore(30);
            TestContext.WriteLine($"깃발 고양이가 1초에 간 거리의 평균 (판 {Matches}): 120fps {at120:F3}, 60fps {at60:F3}, 30fps {at30:F3}");
            Assert.AreEqual(at60, at120, at60 * 0.05f);
            Assert.AreEqual(at60, at30, at60 * 0.05f);
        }

        [TestCase(120, 1)]
        [TestCase(60, 1)]
        [TestCase(30, 1)]
        public void Press_AtAnyFrameRate_WindsUpWithinOneTick(int framesPerSecond, int mostTicks)
        {
            MatchDirector director = NewDirector();
            while (director.Stage != MatchStage.Run) director.Tick(1f / framesPerSecond, default);
            CatBody me = director.World.GetCat(director.PlayerCat);
            float waited = 0f;
            director.QueuePress();
            while (me.State != CatState.Windup && waited < 1f)
            {
                director.Tick(1f / framesPerSecond, default);
                waited += 1f / framesPerSecond;
            }

            Assert.LessOrEqual(waited, Mathf.Max(mostTicks * SimTuning.Dt, 1f / framesPerSecond) + 0.001f, "누른 뒤 시동까지 (초)");
        }

        [TestCase(120)]
        [TestCase(60)]
        [TestCase(30)]
        public void Run_AtAnyFrameRate_MovesEveryFrameWithoutJumps(int framesPerSecond)
        {
            MatchDirector director = NewDirector();
            while (director.Stage != MatchStage.Run) director.Tick(1f / framesPerSecond, default);
            var forward = new SimInput { MoveY = 1f };
            for (int i = 0; i < framesPerSecond; i++) director.Tick(1f / framesPerSecond, forward);

            var steps = new List<float>();
            float last = director.DrawY(director.PlayerCat);
            for (int i = 0; i < framesPerSecond / 2; i++)
            {
                director.Tick(1f / framesPerSecond, forward);
                float now = director.DrawY(director.PlayerCat);
                steps.Add(now - last);
                last = now;
            }

            Assert.Greater(steps.Min(), 0f, "그림이 멈춘 프레임이 있다");
            Assert.Less(steps.Max(), steps.Min() * 1.3f, "그림이 고르게 나아가지 않는다");
        }

        private string PlaySteady(uint seed, System.Func<float> nextFrame)
        {
            MatchDirector director = NewDirector(seed);
            var input = new SimInput { MoveY = 1f, Shove = true, AimAssist = true };
            for (float time = 0f; time < SecondsLimit && director.Stage != MatchStage.Result;)
            {
                float frame = nextFrame();
                time += frame;
                director.Tick(frame, input);
            }

            Assert.AreEqual(MatchStage.Result, director.Stage, "경기가 끝나지 않았다");
            return $"{director.FirstRecord.Ticks} {director.FirstRecord.Progress:R} {director.SecondRecord.Ticks} {director.SecondRecord.Progress:R} {director.World.StateHash()}";
        }

        // 빈틈을 보고 달리며 상대가 가까우면 밀치는 손으로 전반을 달린다
        private float MeanScore(int framesPerSecond)
        {
            float sum = 0f;
            for (uint i = 0; i < Matches; i++)
            {
                MatchDirector director = NewDirector(Seed + i * 101u);
                while (director.Half == 0 && director.Stage != MatchStage.HalfEnd)
                {
                    World world = director.World;
                    CatBody me = world.GetCat(director.PlayerCat);
                    float aim = me.X;
                    for (int choke = 0; choke < world.ChokeCount; choke++)
                    {
                        if (world.ChokeY(choke) + 0.6f < me.Y) continue;
                        aim = world.GetGap(choke, 0).Center;
                        break;
                    }

                    if (me.State == CatState.Free && me.Cooldown <= 0f && IsRivalNear(world, me)) director.QueuePress();
                    director.Tick(1f / framesPerSecond, new SimInput { MoveX = Mathf.Clamp(aim - me.X, -1f, 1f), MoveY = 1f, AimAssist = true });
                }

                sum += director.FirstRecord.Progress * director.World.Course.Length / Mathf.Max(1f, director.FirstRecord.Seconds);
            }

            return sum / Matches;
        }

        private static bool IsRivalNear(World world, CatBody me)
        {
            for (int i = 1; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                if (Vector2.Distance(new Vector2(cat.X, cat.Y), new Vector2(me.X, me.Y)) < 1.7f) return true;
            }

            return false;
        }

        private MatchDirector NewDirector(uint seed = Seed)
        {
            var lineup = new MatchLineup(
                _config.Persona(BalanceReport.Hero), _config.Persona(BalanceReport.Kkami),
                _config.Persona(BalanceReport.Nabi), _config.Persona(BalanceReport.Mochi),
                _config.Level(BalanceReport.Normal), false);
            var director = new MatchDirector(_config, lineup, _feel);
            director.Begin(seed, true);
            return director;
        }
    }
}
