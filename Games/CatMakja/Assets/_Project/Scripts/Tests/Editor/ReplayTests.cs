using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>다시 보기와 슬로모션 (허브 §7.3, §12.3): 경기를 바꾸지 않고, 본 그대로를 다시 보이고, 볼 것이 있을 때만 나온다.</summary>
    public sealed class ReplayTests
    {
        private const int Matches = 100;
        private const float Frame = StagedMatch.Frame;
        private const uint HashPrime = 16777619u;

        private FeelSettingsAsset _feel;
        private SimConfig _config;

        [SetUp]
        public void SetUp()
        {
            // 고쳐 쓰는 시험이 있어 사본이다
            _feel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            _config = MakjaDataBuilder.ReadStartValues();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void Replay_OnOrOff_LeavesEveryTickAndRecordTheSame()
        {
            int replays = 0;
            for (int m = 0; m < 24; m++)
            {
                uint with = HashOf(m, _feel, out string records, out int count);
                replays += count;
                FeelSettingsAsset off = Changed(("_replayMinScore", 1000f), ("_slowPerTurn", 0f));
                uint without = HashOf(m, off, out string plain, out int none);
                Object.DestroyImmediate(off);
                Assert.AreEqual(0, none);
                Assert.AreEqual(plain, records, m + " 번째 경기의 기록");
                Assert.AreEqual(without, with, m + " 번째 경기의 상태 해시");
            }

            Assert.Greater(replays, 10, "전제: 다시 보기가 나온 경기들이다");
        }

        [Test]
        public void Replay_RunToTheEndOfTheTurn_ReachesTheVeryStateTheTurnEndedIn()
        {
            int checkedTurns = 0;
            for (int m = 0; m < 24; m++)
            {
                var match = new StagedMatch(_config, _feel, m);
                MatchDirector director = match.Director;
                uint ended = 0u;
                MatchStage last = MatchStage.Lineup;
                int sounds = 0;
                director.StageChanged += () =>
                {
                    if (director.Stage == MatchStage.HalfEnd || director.Stage == MatchStage.MatchEnd) ended = director.World.StateHash();
                    if (last == MatchStage.Replay)
                    {
                        // 다시 보기가 멈춘 자리부터 턴의 끝까지 마저 돌린다
                        director.Replay.RunTo(director.Replay.TapeTicks);
                        Assert.AreEqual(ended, director.Replay.World.StateHash(), m + " 번째 경기: 다시 보기가 다른 경기를 보였다");
                        Assert.AreEqual(ended, director.World.StateHash(), "다시 보는 동안 진짜 세계가 움직였다");
                        checkedTurns++;
                    }

                    last = director.Stage;
                };
                director.SimEventRaised += e =>
                {
                    if (director.Stage == MatchStage.Replay) sounds++;
                };
                match.Begin();
                match.Play();
                Assert.AreEqual(0, sounds, "다시 보는 사건이 소리와 스티커의 길로 나갔다");
            }

            Assert.Greater(checkedTurns, 10);
        }

        [Test]
        public void Replay_OfTheScene_RaisesTheSameEventsThatWereSeen()
        {
            var match = new StagedMatch(_config, _feel, 3);
            MatchDirector director = match.Director;
            var live = new List<string>();
            var again = new List<string>();
            int firstTick = 0;
            director.SimEventRaised += e => live.Add(Describe(director.World.ClockTicks, e));
            director.Replay.EventRaised += e =>
            {
                if (again.Count == 0) firstTick = live.IndexOf(Describe(director.Replay.World.ClockTicks, e));
                again.Add(Describe(director.Replay.World.ClockTicks, e));
            };
            director.StageChanged += () =>
            {
                if (director.Stage != MatchStage.Replay && again.Count > 0)
                {
                    Assert.GreaterOrEqual(firstTick, 0, "없던 사건이다: " + again[0]);
                    CollectionAssert.AreEqual(live.Skip(firstTick).Take(again.Count), again);
                    again.Clear();
                }

                if (director.Stage == MatchStage.Prep) live.Clear();
            };
            int replays = 0;
            match.Begin();
            match.Play(() => replays += director.Stage == MatchStage.Replay ? 1 : 0);
            Assert.Greater(replays, 0, "전제: 다시 보기가 있는 경기다");
        }

        [Test]
        public void Replay_IsShort_AndOneTapAfterAMomentEndsIt()
        {
            var match = new StagedMatch(_config, _feel, 3);
            MatchDirector director = match.Director;
            float longest = 0f;
            match.Begin();
            match.Play(() =>
            {
                if (director.Stage == MatchStage.Replay) longest = Mathf.Max(longest, director.StageTime);
            });
            Assert.That(longest, Is.InRange(1f, _feel.ReplaySeconds + Frame * 2f));

            match = new StagedMatch(_config, _feel, 3);
            director = match.Director;
            match.Begin();
            for (int i = 0; director.Stage != MatchStage.Replay; i++)
            {
                Assert.Less(i, 60 * 120);
                if (director.CanSkip) director.Skip();
                match.Step(Frame);
            }

            director.Skip();
            Assert.AreEqual(MatchStage.Replay, director.Stage, "두드리던 손이 바로 넘기지 않는다");
            while (!director.CanSkip) match.Step(Frame);
            Assert.That(director.StageTime, Is.LessThan(0.4f));
            director.Skip();
            Assert.AreNotEqual(MatchStage.Replay, director.Stage);
        }

        [Test]
        public void Replay_PreparingAndPlaying_DoesNotAllocate()
        {
            var match = new StagedMatch(_config, _feel, 3);
            MatchDirector director = match.Director;
            match.Begin();
            while (director.Stage != MatchStage.HalfEnd && director.Stage != MatchStage.MatchEnd)
            {
                director.Skip();
                match.Step(Frame);
            }

            Assert.That(
                () =>
                {
                    while (director.Stage != MatchStage.Swap && director.Stage != MatchStage.Result) director.Tick(Frame, default);
                },
                Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void SlowMotion_ChangesOnlyTheScreenTime()
        {
            FeelSettingsAsset off = Changed(("_slowPerTurn", 0f));
            int slowed = 0;
            for (int m = 0; m < Matches; m++)
            {
                float with = ScreenSeconds(m, _feel, out string records, out int slowTurns);
                float without = ScreenSeconds(m, off, out string plain, out _);
                Assert.AreEqual(plain, records);
                if (slowTurns == 0) Assert.AreEqual(without, with, Frame * 2f);
                else Assert.Greater(with, without);
                slowed += slowTurns;
            }

            Object.DestroyImmediate(off);
            TestContext.WriteLine("늦춘 턴: " + slowed + " / " + Matches * 2);
            Assert.That(slowed, Is.InRange(10, 100), "결정 장면에만 나와야 한다");
        }

        [Test]
        public void HundredMatches_ReplaysAreForBigMoments_AndMostTurnsWithoutOneGoStraightOn()
        {
            var kinds = new Dictionary<string, int>();
            var scores = new List<float>();
            var cases = new StringBuilder();
            int shown = 0;
            for (int m = 0; m < Matches; m++)
            {
                var match = new StagedMatch(_config, _feel, m);
                MatchDirector director = match.Director;
                director.StageChanged += () =>
                {
                    if (director.Stage == MatchStage.HalfEnd || director.Stage == MatchStage.MatchEnd) scores.Add(director.BestMoment.Score);
                    if (director.Stage != MatchStage.Replay) return;
                    shown++;
                    Highlight best = director.BestMoment;
                    string kind = best.Kind.ToString();
                    kinds[kind] = kinds.TryGetValue(kind, out int count) ? count + 1 : 1;
                    cases.Append(m).Append('/').Append(director.Half).Append(' ').Append(kind).Append(' ').Append(best.Score.ToString("0.0")).Append(" | ");
                };
                match.Begin();
                match.Play();
            }

            scores.Sort();
            string report = "다시 본 턴 " + shown + " / " + Matches * 2 + ", 점수 25·50·75·90%: "
                + string.Join(" ", new[] { 50, 100, 150, 180 }.Select(i => scores[i].ToString("0.0"))) + "\n"
                + string.Join("\n", kinds.OrderByDescending(pair => pair.Value).Select(pair => pair.Key + "\t" + pair.Value)) + "\n" + cases;
            TestContext.WriteLine(report);
            Assert.That(shown, Is.InRange(50, 150), report);
            Assert.GreaterOrEqual(kinds.Count, 6, "장면이 다양하지 않다\n" + report);
        }

        private float ScreenSeconds(int index, FeelSettingsAsset feel, out string records, out int slowTurns)
        {
            var match = new StagedMatch(_config, feel, index);
            MatchDirector director = match.Director;
            float seconds = 0f;
            int slow = 0;
            int lastSlowHalf = -1;
            match.Begin();
            match.Play(() =>
            {
                if (director.Stage != MatchStage.Run) return;
                seconds += Frame;
                if (!director.IsSlow || lastSlowHalf == director.Half) return;
                lastSlowHalf = director.Half;
                slow++;
            });
            records = Records(director);
            slowTurns = slow;
            return seconds;
        }

        private uint HashOf(int index, FeelSettingsAsset feel, out string records, out int replays)
        {
            var match = new StagedMatch(_config, feel, index);
            MatchDirector director = match.Director;
            uint hash = 2166136261u;
            int count = 0;
            int lastTick = -1;
            director.StageChanged += () => count += director.Stage == MatchStage.Replay ? 1 : 0;
            match.Begin();
            match.Play(() =>
            {
                int tick = director.World.ClockTicks + director.Half * 100000;
                if (director.Stage != MatchStage.Run || tick == lastTick) return;
                lastTick = tick;
                hash = (hash ^ director.World.StateHash()) * HashPrime;
            });
            records = Records(director) + " " + director.Stickers.Count;
            replays = count;
            return hash;
        }

        private static string Records(MatchDirector director)
        {
            return director.FirstRecord.Ticks + "/" + director.FirstRecord.Progress + " " + director.SecondRecord.Ticks + "/" + director.SecondRecord.Progress + " " + director.PlayerWon;
        }

        private static string Describe(int tick, in SimEvent e)
        {
            return tick + " " + e.Type + " " + e.Actor + ">" + e.Target + " " + e.Value + " " + e.Flags;
        }

        private FeelSettingsAsset Changed(params (string Field, float Value)[] changes)
        {
            FeelSettingsAsset copy = Object.Instantiate(_feel);
            var serialized = new SerializedObject(copy);
            foreach ((string field, float value) in changes)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property.propertyType == SerializedPropertyType.Integer) property.intValue = (int)value;
                else property.floatValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }
    }
}
