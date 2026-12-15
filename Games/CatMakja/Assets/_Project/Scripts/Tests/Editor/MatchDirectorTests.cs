using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>경기 진행: 구간의 순서, 승패, 히트스톱이 기록을 바꾸지 않는 것, 같은 씨앗의 재현 (허브 §4.2, §7.3).</summary>
    public sealed class MatchDirectorTests
    {
        private const float Frame = SimTuning.Dt;
        private const int MaxFrames = 60 * 150;
        private const uint Seed = 5u;

        private FeelSettingsAsset _feel;
        private SimConfig _config;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            _config = MakjaDataBuilder.ReadStartValues();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void Match_PlayedToTheEnd_StagesComeInOrderAndWinnerFollowsRules()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            var stages = new List<MatchStage> { director.Stage };
            var endedAt = new List<MatchStage>();
            director.MatchEnded += () => endedAt.Add(director.Stage);

            Play(director, stages);

            CollectionAssert.AreEqual(
                new[]
                {
                    MatchStage.Prep, MatchStage.Run, MatchStage.HalfEnd, MatchStage.Swap,
                    MatchStage.Prep, MatchStage.Run, MatchStage.Result,
                },
                stages);
            CollectionAssert.AreEqual(new[] { MatchStage.Result }, endedAt, "승패는 결과 구간에서 한 번만 알린다");
            Assert.AreEqual(1, director.Half);
            Assert.IsFalse(director.PlayerRuns, "후반에는 상대가 달린다");
            bool firstWins = MatchRules.FirstTeamWins(director.FirstRecord, director.SecondRecord, true);
            Assert.AreEqual(firstWins, director.PlayerWon, "전반을 달린 우리가 이겼는지는 승패 표를 따른다");
        }

        [Test]
        public void Match_PlayerRunsSecond_PlayerBlocksFirstWithPartner()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, false);

            Assert.IsFalse(director.PlayerRuns);
            Assert.AreEqual(1, director.PlayerCat);
            Assert.AreEqual(2, director.PartnerCat);
            Assert.AreEqual(MatchDirector.PlayerTeam, director.World.GetCat(director.PlayerCat).Team);
            Assert.AreEqual(MatchDirector.PlayerTeam, director.World.GetCat(director.PartnerCat).Team);
            Assert.AreNotEqual(MatchDirector.PlayerTeam, director.World.Runner.Team);

            Play(director, null);

            Assert.IsTrue(director.PlayerRuns, "후반에는 우리가 달린다");
            bool firstWins = MatchRules.FirstTeamWins(director.FirstRecord, director.SecondRecord, false);
            Assert.AreEqual(!firstWins, director.PlayerWon);
        }

        [Test]
        public void Match_SameSeedAgain_SameRecords()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            Play(director, null);
            TurnRecord first = director.FirstRecord;
            TurnRecord second = director.SecondRecord;

            director.Begin(Seed, true);
            Play(director, null);

            Assert.AreEqual(first.Ticks, director.FirstRecord.Ticks);
            Assert.AreEqual(first.Progress, director.FirstRecord.Progress);
            Assert.AreEqual(second.Ticks, director.SecondRecord.Ticks);
            Assert.AreEqual(second.Progress, director.SecondRecord.Progress);
        }

        [Test]
        public void HitStop_OnOrOff_RecordsAreTheSame()
        {
            MatchDirector withStop = NewDirector(_feel);
            withStop.Begin(Seed, false);
            int stoppedFrames = Play(withStop, null);

            FeelSettingsAsset still = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            var serialized = new SerializedObject(still);
            serialized.FindProperty("_hitStopShove").floatValue = 0f;
            serialized.FindProperty("_hitStopChargeMin").floatValue = 0f;
            serialized.FindProperty("_hitStopChargeMax").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            MatchDirector withoutStop = NewDirector(still);
            withoutStop.Begin(Seed, false);
            int plainFrames = Play(withoutStop, null);
            Object.DestroyImmediate(still);

            // 히트스톱은 시뮬레이션 시계만 멈춘다: 화면의 시간은 길어져도 틱으로 센 기록은 같다
            Assert.Greater(stoppedFrames, plainFrames, "전제: 히트스톱이 실제로 걸렸다");
            Assert.AreEqual(withoutStop.FirstRecord.Ticks, withStop.FirstRecord.Ticks);
            Assert.AreEqual(withoutStop.SecondRecord.Ticks, withStop.SecondRecord.Ticks);
            Assert.AreEqual(withoutStop.PlayerWon, withStop.PlayerWon);
        }

        [Test]
        public void SecondHalf_GhostMarker_FollowsFirstHalfProgressAtTheSameClock()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            var input = new SimInput { MoveY = 1f };
            float firstHalfProgressAtOneSecond = -1f;
            for (int i = 0; i < MaxFrames && director.Stage != MatchStage.Result; i++)
            {
                director.Tick(Frame, input);
                bool running = director.Stage == MatchStage.Run;
                if (running && director.Half == 0 && director.World.ClockTicks == SimTuning.TicksPerSecond)
                {
                    firstHalfProgressAtOneSecond = director.World.Progress;
                }

                if (running && director.Half == 1 && director.World.ClockTicks == SimTuning.TicksPerSecond)
                {
                    Assert.AreEqual(firstHalfProgressAtOneSecond, director.GhostProgress, 0.02f, "유령 표식은 전반의 같은 시각의 자리다");
                    return;
                }
            }

            Assert.Fail("후반의 1초에 닿지 못했다");
        }

        private MatchDirector NewDirector(FeelSettingsAsset feel)
        {
            var lineup = new MatchLineup(
                _config.Persona(BalanceReport.Hero), _config.Persona(BalanceReport.Kkami),
                _config.Persona(BalanceReport.Nabi), _config.Persona(BalanceReport.Mochi),
                _config.Level(BalanceReport.Normal));
            return new MatchDirector(_config, lineup, feel);
        }

        // 고정 프레임으로 결과까지 돌린다. 플레이어는 앞으로 걸으며 단추를 누르고 있는다 (입력이 프레임마다 같아야 히트스톱과 무관하다).
        private static int Play(MatchDirector director, List<MatchStage> stages)
        {
            var input = new SimInput { MoveY = 1f, Shove = true, AimAssist = true };
            int frames = 0;
            while (director.Stage != MatchStage.Result)
            {
                director.Tick(Frame, input);
                frames++;
                if (stages != null && stages[stages.Count - 1] != director.Stage) stages.Add(director.Stage);
                Assert.Less(frames, MaxFrames, "경기가 끝나지 않는다");
            }

            return frames;
        }
    }
}
