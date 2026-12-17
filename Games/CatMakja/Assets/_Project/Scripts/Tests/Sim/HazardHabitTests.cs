using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>장치 앞의 두뇌와 장치에 딸린 성격 버릇 (허브 §10.2). 버릇은 그 성격값 하나만 끈 같은 고양이와 견준다.</summary>
    public sealed class HazardHabitTests
    {
        private const int Turns = 40;
        private const int FenceTurns = 40;
        private const uint Seed = 500u;
        private static readonly string[] Courses = { "AlleyA", "AlleyB", "RooftopA", "RooftopB", "MarketA", "MarketB", "LivingA", "LivingB" };
        private static readonly string[] MutatorNames = { "Balloon", "Cucumbers", "ItemFeast", "GiantYarn" };

        [Test]
        public void Mochi_NearAFishStall_StaresAtIt_OthersDoNot()
        {
            SimConfig config = SimBed.LoadConfig().With("MarketA");

            Assert.Greater(GazeTicks(config, BalanceReport.Mochi), SimTuning.TicksPerSecond * 2, "모찌는 생선 앞에서 한눈을 판다");
            Assert.AreEqual(0, GazeTicks(config, BalanceReport.Hero));
            Assert.AreEqual(0, GazeTicks(SimBed.LoadConfig().With("LivingA"), BalanceReport.Mochi), "좌판이 없으면 보지 않는다");
        }

        [Test]
        public void Kkami_NearABoot_KeepsFartherThanWithoutTheHabit()
        {
            SimConfig config = SimBed.LoadConfig().With("MarketB");
            float shy = Clearance(config, BalanceReport.Kkami, MoverKind.Boot);
            config.Persona(BalanceReport.Kkami).BootShy = 0f;
            float bold = Clearance(config, BalanceReport.Kkami, MoverKind.Boot);

            Assert.Greater(shy, bold + 0.1f, "까미는 장화를 멀찍이 피한다");
        }

        [Test]
        public void Mochi_NearThePatrol_KeepsFartherThanWithoutTheHabit()
        {
            SimConfig config = SimBed.LoadConfig().With("LivingA");
            float shy = Clearance(config, BalanceReport.Mochi, MoverKind.Patrol);
            config.Persona(BalanceReport.Mochi).VacuumShy = 0f;
            float bold = Clearance(config, BalanceReport.Mochi, MoverKind.Patrol);

            Assert.Greater(shy, bold + 0.1f, "모찌는 청소기를 멀찍이 피한다");
        }

        [Test]
        public void Nabi_AtAWetGap_TakesTheDryOneMoreOftenThanWithoutTheHabit()
        {
            SimConfig config = SimBed.LoadConfig().With("MarketA");
            int shy = WetPasses(config, BalanceReport.Nabi);
            config.Persona(BalanceReport.Nabi).WetShy = 0f;
            int bold = WetPasses(config, BalanceReport.Nabi);

            Assert.Less(shy, bold, "나비는 젖은 틈을 꺼린다");
        }

        [Test]
        public void Brains_SeeingWhatComes_AreHitFarLessThanWithoutLooking()
        {
            // 장치는 피할 수 있다: 두뇌도 보고 피한다
            // 맵마다 피할 수 있는 만큼이 다르다 (2026-12-18 실측: MarketA 75 %, 나머지는 23–31 %)
            foreach ((string course, float share) in new[] { ("MarketA", 0.8f), ("MarketB", 0.5f), ("LivingA", 0.4f), ("LivingB", 0.4f) })
            {
                SimConfig config = SimBed.LoadConfig().With(course);
                int seeing = Count(NewRunner(config, BalanceReport.Hero, ItemKind.None), SimEventType.HazardBump);
                config.Ai.MoverLook = 0f;
                config.Ai.MoverMargin = -10f;
                int blind = Count(NewRunner(config, BalanceReport.Hero, ItemKind.None), SimEventType.HazardBump);
                TestContext.WriteLine($"{course}: 보고 {seeing}, 안 보고 {blind} ({(float)seeing / blind:P0})");
                Assert.Less(seeing, blind * share, course);
            }
        }

        [TestCaseSource(nameof(Courses))]
        public void Turn_EveryCourse_SameSeedSameStates(string course)
        {
            SimConfig config = SimBed.LoadConfig().With(course);

            Assert.AreEqual(
                HeadlessTests.RunHash(NewRunner(config, BalanceReport.Nabi, ItemKind.Yarn), 7u),
                HeadlessTests.RunHash(NewRunner(config, BalanceReport.Nabi, ItemKind.Yarn), 7u));
        }

        [TestCaseSource(nameof(Courses))]
        public void Batch_EveryCourse_FinishesMostTurnsInAReasonableTime(string course)
        {
            AssertFence(SimBed.LoadConfig().With(course), course);
        }

        [TestCaseSource(nameof(MutatorNames))]
        public void Batch_EveryMutator_FinishesMostTurnsInAReasonableTime(string mutator)
        {
            foreach (string course in new[] { "AlleyA", "RooftopA", "MarketA", "LivingA" })
            {
                AssertFence(SimBed.LoadConfig().With(course, mutator), course + " " + mutator);
            }
        }

        [TestCaseSource(nameof(Courses))]
        public void Step_WholeTurnWithHazards_DoesNotAllocate(string course)
        {
            TurnRunner runner = NewRunner(SimBed.LoadConfig().With(course, "GiantYarn"), BalanceReport.Mochi, ItemKind.Cucumber);
            TestDelegate turn = () =>
            {
                runner.Begin(3u, null);
                while (runner.Step())
                {
                }
            };
            turn();

            Assert.That(turn, Is.Not.AllocatingGCMemory());
        }

        private static void AssertFence(SimConfig config, string what)
        {
            BatchResult pair = new BatchRunner(config).Turns(
                Seat(config, BalanceReport.Nabi, ItemKind.None), Seat(config, BalanceReport.Hero, ItemKind.None), Seat(config, BalanceReport.Kkami, ItemKind.None), FenceTurns, Seed);
            Assert.GreaterOrEqual(pair.FinishRate, 0.8f, what + ": 완주율");
            Assert.That(pair.MedianAll, Is.InRange(22f, 38f), what + ": 완주 시간의 가운데값");
        }

        private static int GazeTicks(SimConfig config, string persona)
        {
            var world = new World(config.Tuning, config.Course, config.Items, config.Hazards);
            AiLevel level = config.Level(BalanceReport.Normal);
            var runner = new RunnerBrain(config.Ai, new AiProfile(config.Persona(persona), level));
            var board = new TeamBoard(config.Ai);
            var blocker = new BlockerBrain(config.Ai, new AiProfile(config.Persona(persona), level), board);
            var inputs = new SimInput[World.MaxCats];
            int ticks = 0;
            for (uint turn = 0; turn < 10u; turn++)
            {
                world.Begin(config.Persona(persona).Spec, new[] { config.Persona(persona).Spec }, 1, 0);
                board.Reset();
                runner.Reset(world, World.RunnerIndex, Seed + turn);
                blocker.Reset(world, 1, Seed + turn);
                while (world.Phase != TurnPhase.Done)
                {
                    inputs[World.RunnerIndex] = runner.Think(world);
                    inputs[1] = blocker.Think(world);
                    if (runner.Gazing || blocker.Gazing) ticks++;
                    world.Step(inputs);
                }
            }

            return ticks;
        }

        // 깃발 고양이가 그 장치와 가장 가까웠던 거리를 지나갈 때마다 재어 고르게 나눈다
        private static float Clearance(SimConfig config, string persona, MoverKind kind)
        {
            const float Near = 4f;
            TurnRunner runner = NewRunner(config, persona, ItemKind.None);
            float sum = 0f;
            int meets = 0;
            for (uint turn = 0; turn < Turns; turn++)
            {
                runner.Begin(Seed + turn, null);
                float best = Near;
                while (runner.Step())
                {
                    CatBody cat = runner.World.Runner;
                    bool isNear = false;
                    for (int i = 0; i < runner.World.MoverCount; i++)
                    {
                        Mover mover = runner.World.GetMover(i);
                        if (mover.Kind != kind || mover.Phase != HazardPhase.Active) continue;
                        float distance = (float)Math.Sqrt((cat.X - mover.X) * (cat.X - mover.X) + (cat.Y - mover.Y) * (cat.Y - mover.Y));
                        if (distance >= Near) continue;
                        isNear = true;
                        best = Math.Min(best, distance);
                    }

                    if (isNear || best >= Near) continue;
                    sum += best;
                    meets++;
                    best = Near;
                }
            }

            Assert.Greater(meets, 5, "전제: 장치와 마주쳤다");
            return sum / meets;
        }

        private static int WetPasses(SimConfig config, string persona)
        {
            TurnRunner runner = NewRunner(config, persona, ItemKind.None);
            int wet = 0;
            for (uint turn = 0; turn < Turns; turn++)
            {
                runner.Begin(Seed + turn, null);
                while (runner.Step())
                {
                    SimEventBuffer events = runner.World.Events;
                    for (int i = 0; i < events.Count; i++)
                    {
                        if (events[i].Type == SimEventType.ChokePassed && runner.World.IsWet(events[i].X, events[i].Y)) wet++;
                    }
                }
            }

            return wet;
        }

        private static int Count(TurnRunner runner, SimEventType type)
        {
            int n = 0;
            for (uint turn = 0; turn < Turns; turn++)
            {
                runner.Begin(Seed + turn, null);
                while (runner.Step())
                {
                    for (int i = 0; i < runner.World.Events.Count; i++)
                    {
                        if (runner.World.Events[i].Type == type) n++;
                    }
                }
            }

            return n;
        }

        private static TurnRunner NewRunner(SimConfig config, string persona, ItemKind kind)
        {
            var runner = new TurnRunner(config);
            runner.Setup(Seat(config, persona, kind), new[] { Seat(config, BalanceReport.Hero, kind), Seat(config, BalanceReport.Kkami, kind) }, 2);
            return runner;
        }

        private static Seat Seat(SimConfig config, string persona, ItemKind kind)
        {
            return new Seat(config.Persona(persona), config.Level(BalanceReport.Normal), false, kind);
        }
    }
}
