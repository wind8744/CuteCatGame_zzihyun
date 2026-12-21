using System.Collections.Generic;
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
    /// <summary>경기 진행: 구간의 순서, 승패, 히트스톱이 기록을 바꾸지 않는 것, 같은 씨앗의 재현 (허브 §4.2, §7.3).</summary>
    public sealed class MatchDirectorTests
    {
        private const float Frame = SimTuning.Dt;
        private const int MaxFrames = 60 * 150;
        private const uint Seed = 5u;
        private const uint HashStart = 2166136261u;
        private const uint HashPrime = 16777619u;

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

        // S3 에서 그림을 바꾸기 전의 코드로 잰 값이다. 보이는 것을 고치는 일은 판의 결과를 바꾸지 않는다.
        // 규칙이나 시작값(MakjaStartValues.ini)을 일부러 바꿨을 때만, 실패 메시지의 값으로 고친다.
        // S4: AI 의 실수 주머니(허브 §10.3)가 소품 없는 판에도 듣고 난이도와 모찌의 시작값이 바뀌어 새로 쟀다.
        // 맵이 넷이 되며 체급의 빠르기(통통 0.94, 날쌘 1.03)를 다시 맞춰 새로 쟀다. 장치가 없는 맵의 규칙은 그대로다.
        // 병합 전 리뷰 묶음 가: 헛친 회복 0.45 s, 헛친 상대 받아치기, 단계마다의 모아 치기를 넣어 새로 쟀다.
        // M2 S1 결정성 울타리: 초월함수를 DetMath 로, 청소기 돌기와 AI 의 조준 흔들림을 벡터 회전으로, 소품 누름 기억을 시뮬 안으로 옮겨 새로 쟀다
        // (판의 느낌은 같고 궤적의 마지막 비트가 바뀐다. 밸런스 보고는 M2.md 진행 기록).
        [TestCase(5u, true, 3131662803u)]
        [TestCase(77u, false, 3528973299u)]
        [TestCase(4242u, true, 3654989065u)]
        public void Match_KnownSeed_PlaysOutExactlyAsBefore(uint seed, bool playerRunsFirst, uint expected)
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(seed, playerRunsFirst);
            var input = new SimInput { MoveY = 1f, Shove = true, AimAssist = true };
            uint hash = HashStart;
            for (int frame = 0; frame < MaxFrames && director.Stage != MatchStage.Result; frame++)
            {
                director.Tick(Frame, input);
                hash = (hash ^ director.World.StateHash()) * HashPrime;
            }

            Assert.AreEqual(MatchStage.Result, director.Stage, "경기가 끝나지 않는다");
            Assert.AreEqual(expected, hash, "같은 씨앗의 경기가 달라졌다");
        }

        [Test]
        public void Draw_FrameShorterThanTick_MovesBetweenTicksWithoutStopping()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            var input = new SimInput { MoveY = 1f };
            while (director.Stage == MatchStage.Prep) director.Tick(Frame, input);
            for (int i = 0; i < 30; i++) director.Tick(Frame, input);

            // 120 Hz 화면: 틱은 두 프레임에 한 번 돌지만 그리는 자리는 프레임마다 고르게 나아간다
            float expected = director.World.Tuning.WalkSpeed * _config.Personas[0].Spec.SpeedScale * Frame * 0.5f;
            for (int i = 0; i < 20; i++)
            {
                float before = director.DrawY(0);
                director.Tick(Frame * 0.5f, input);
                Assert.That(director.DrawY(0) - before, Is.EqualTo(expected).Within(expected * 0.05f), "프레임 " + i);
                Assert.LessOrEqual(director.DrawY(0), director.World.Runner.Y + 0.0001f, "아직 일어나지 않은 자리를 그리지 않는다");
                Assert.That(director.DrawLag, Is.InRange(0f, Frame + 0.0001f));
            }
        }

        [Test]
        public void Draw_TurnBegins_StartsAtTheCatsRealPlaces()
        {
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            Play(director, new List<MatchStage> { director.Stage });

            director.Begin(Seed, false);

            for (int i = 0; i < director.World.CatCount; i++)
            {
                Assert.AreEqual(director.World.GetCat(i).X, director.DrawX(i), 0.0001f);
                Assert.AreEqual(director.World.GetCat(i).Y, director.DrawY(i), 0.0001f);
            }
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

        [Test]
        public void Staged_PlayedToTheEnd_AddsCardsAndSweepsButKeepsTheRecords()
        {
            MatchDirector plain = NewDirector(_feel);
            plain.Begin(Seed, true);
            Play(plain, null);
            MatchDirector staged = NewDirector(_feel, true);
            staged.Begin(Seed, true);
            var stages = new List<MatchStage> { staged.Stage };

            Play(staged, stages);

            CollectionAssert.AreEqual(
                new[]
                {
                    MatchStage.Lineup, MatchStage.Sweep, MatchStage.Prep, MatchStage.Run, MatchStage.HalfEnd, MatchStage.Swap,
                    MatchStage.Sweep, MatchStage.Prep, MatchStage.Run, MatchStage.MatchEnd, MatchStage.Result,
                },
                stages);
            Assert.AreEqual(plain.FirstRecord.Ticks, staged.FirstRecord.Ticks);
            Assert.AreEqual(plain.SecondRecord.Ticks, staged.SecondRecord.Ticks);
            Assert.AreEqual(plain.PlayerWon, staged.PlayerWon);
        }

        [Test]
        public void Skip_OnCard_WaitsALittleThenGoesOn()
        {
            MatchDirector director = NewDirector(_feel, true);
            director.Begin(Seed, true);
            director.Skip();
            Assert.AreEqual(MatchStage.Lineup, director.Stage, "카드가 뜨자마자는 넘어가지 않는다");

            while (director.StageTime < _feel.CardSkipAfter) director.Tick(Frame, default);
            director.Skip();
            Assert.AreEqual(MatchStage.Sweep, director.Stage);
            director.Skip();
            Assert.AreEqual(MatchStage.Prep, director.Stage);
            director.Skip();
            Assert.AreEqual(MatchStage.Prep, director.Stage, "준비와 경기는 넘길 수 없다");

            director.Begin(Seed, true, false);
            Assert.AreEqual(MatchStage.Sweep, director.Stage, "다시 하기는 대진 카드를 건너뛴다");
        }

        [Test]
        public void QueuePress_BetweenTicks_StartsAtOnceWithoutSpeedingTheClock()
        {
            const float ShortFrame = Frame * 0.1f;
            MatchDirector director = NewDirector(_feel);
            director.Begin(Seed, true);
            while (director.Stage == MatchStage.Prep) director.Tick(Frame, default);
            director.Tick(ShortFrame, default);
            int ticks = director.World.ClockTicks;

            director.QueuePress();
            director.Tick(ShortFrame, default);

            Assert.AreEqual(CatState.Windup, director.World.GetCat(director.PlayerCat).State, "틱이 안 된 프레임이라도 바로 시동을 건다");
            Assert.AreEqual(ticks + 1, director.World.ClockTicks);
            float elapsed = ShortFrame * 2f;
            while (elapsed < Frame * 20f)
            {
                director.Tick(ShortFrame, default);
                elapsed += ShortFrame;
            }

            Assert.That(director.World.ClockTicks - ticks, Is.InRange(19, 20), "당겨 쓴 시간은 갚는다");
        }

        [Test]
        public void Lineup_WithItems_WaitsLongerAndEachPickStartsTheWaitAgain()
        {
            MatchDirector director = NewDirector(_feel, true, true);
            director.Begin(Seed, true);
            while (director.StageTime < _feel.LineupSeconds + 1f) director.Tick(Frame, default);
            Assert.AreEqual(MatchStage.Lineup, director.Stage, "고르는 카드는 보는 카드보다 오래 기다린다");

            director.ChooseItem(ItemKind.Spring);
            Assert.AreEqual(ItemKind.Spring, director.PlayerItem);
            Assert.IsTrue(director.CanSkip, "고른 뒤에는 바로 시작할 수 있다");
            float left = _feel.ItemLineupSeconds - _feel.CardSkipAfter;
            for (float t = Frame; t < left - 0.1f; t += Frame) director.Tick(Frame, default);
            Assert.AreEqual(MatchStage.Lineup, director.Stage);
            for (int i = 0; i < 12; i++) director.Tick(Frame, default);
            Assert.AreEqual(MatchStage.Sweep, director.Stage, "끝내 누르지 않아도 판은 스스로 시작한다");

            director.ChooseItem(ItemKind.Box);
            Assert.AreEqual(ItemKind.Spring, director.PlayerItem, "카드가 넘어간 뒤에는 바꿀 수 없다");
        }

        [Test]
        public void Result_ItemPickedOnTheCard_IsCarriedIntoTheRematch_WithoutTouchingThisMatch()
        {
            MatchDirector director = NewDirector(_feel, true, true);
            director.Begin(Seed, true);
            director.ChooseItem(ItemKind.Spring);
            Play(director, null);
            Assert.AreEqual(MatchStage.Result, director.Stage);
            Assert.IsTrue(director.CanChooseItem, "진 뒤에 대진 카드까지 돌아가지 않고 결과 카드에서 바꾼다");
            float stageTime = director.StageTime;
            ItemKind carried = director.World.GetCat(director.PlayerCat).Item;

            director.ChooseItem(ItemKind.Box);
            Assert.AreEqual(ItemKind.Box, director.PlayerItem);
            Assert.AreEqual(stageTime, director.StageTime, "결과 카드의 시간은 다시 세지 않는다");
            Assert.AreEqual(carried, director.World.GetCat(director.PlayerCat).Item, "끝난 판의 고양이에게 쥐여 주지 않는다");

            director.Begin(Seed, true);
            Assert.AreEqual(ItemKind.Box, director.PlayerItem, "다시 하는 판이 그 소품으로 시작한다");
        }

        [Test]
        public void Items_BothHalves_PlayerGetsThePickAndOthersTheirOwn_TwiceEach()
        {
            MatchDirector director = NewDirector(_feel, true, true);
            director.Begin(Seed, true);
            director.ChooseItem(ItemKind.Cucumber);
            var given = new List<string>();
            director.TurnStarted += () => given.Add(Describe(director));
            given.Add(Describe(director));

            Play(director, null);

            CollectionAssert.AreEqual(new[] { "Cucumber2 Box2 Cucumber2", "Box2 Cucumber2 Spring2" }, given, "나비는 상자, 모찌는 오이, 까미는 발판이다. 후반에는 다시 찬다");
            director.Begin(Seed, true, false);
            Assert.AreEqual(ItemKind.Cucumber, director.World.GetCat(director.PlayerCat).Item, "다시 하기는 고른 것을 그대로 쓴다");
        }

        [Test]
        public void QueueItem_PressedOnce_UsesOne_AndOnlyWhileRunning()
        {
            MatchDirector director = NewDirector(_feel, true, true);
            director.Begin(Seed, true);
            director.ChooseItem(ItemKind.Box);
            while (director.Stage != MatchStage.Prep)
            {
                director.Tick(Frame, default);
                if (director.CanSkip) director.Skip();
            }

            Assert.AreEqual(MatchStage.Prep, director.Stage);
            director.QueueItem();
            while (director.Stage == MatchStage.Prep) director.Tick(Frame, default);
            for (int i = 0; i < 30; i++) director.Tick(Frame, default);
            Assert.AreEqual(2, director.World.Runner.ItemUses, "준비 동안의 누름은 새지 않는다");

            director.QueueItem();
            for (int i = 0; i < 90; i++) director.Tick(Frame, default);
            Assert.AreEqual(1, director.World.Runner.ItemUses, "한 번 누르면 하나다");
        }

        [Test]
        public void Items_LineupWithoutThem_NobodyCarriesAny()
        {
            MatchDirector director = NewDirector(_feel, true);
            director.Begin(Seed, true);
            director.ChooseItem(ItemKind.Box);

            Assert.AreEqual(ItemKind.None, director.PlayerItem);
            Assert.AreEqual("None0 None0 None0", Describe(director));
            Assert.IsFalse(director.World.HasItems);
        }

        private static string Describe(MatchDirector director)
        {
            World world = director.World;
            return world.GetCat(0).Item + "" + world.GetCat(0).ItemUses + " " + world.GetCat(1).Item + world.GetCat(1).ItemUses
                + " " + world.GetCat(2).Item + world.GetCat(2).ItemUses;
        }

        private MatchDirector NewDirector(FeelSettingsAsset feel, bool isStaged = false, bool bringsItems = false)
        {
            var lineup = new MatchLineup(
                _config.Persona(BalanceReport.Hero), _config.Persona(BalanceReport.Kkami),
                _config.Persona(BalanceReport.Nabi), _config.Persona(BalanceReport.Mochi),
                _config.Level(BalanceReport.Normal), bringsItems);
            return new MatchDirector(_config, lineup, feel, isStaged);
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
