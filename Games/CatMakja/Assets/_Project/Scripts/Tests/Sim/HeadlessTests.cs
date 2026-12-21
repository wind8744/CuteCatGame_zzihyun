using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 두뇌끼리 도는 턴: 결정성, 틱의 할당 0, 묶음 실행의 넉넉한 울타리 (허브 §14.3).
    /// 정확한 목표 범위(§14.4)는 밸런스 보고가 300턴으로 잰다. 여기는 수치를 만지다 판이 깨지는 것만 잡는다.
    /// </summary>
    public sealed class HeadlessTests
    {
        private const string Hero = BalanceReport.Hero;
        private const string Nabi = BalanceReport.Nabi;
        private const string Kkami = BalanceReport.Kkami;
        private const string Mochi = BalanceReport.Mochi;
        private const uint Seed = 1000u;
        private const int FenceTurns = 60;

        [Test]
        public void Turn_SameSeed_SameStatesEveryTick()
        {
            SimConfig config = SimBed.LoadConfig();

            uint a = RunHash(NewRunner(config), 7u);
            uint b = RunHash(NewRunner(config), 7u);
            uint other = RunHash(NewRunner(config), 8u);

            Assert.AreEqual(a, b, "같은 씨앗이면 틱마다 같은 상태다");
            Assert.AreNotEqual(a, other, "씨앗이 다르면 다른 판이다");
        }

        [Test]
        public void Turn_RunnerReusedAcrossTurns_NoStateLeaks()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner runner = NewRunner(config);

            uint first = RunHash(runner, 7u);
            RunHash(runner, 8u);
            uint again = RunHash(runner, 7u);

            Assert.AreEqual(first, again, "앞 턴의 두뇌·칠판 상태가 다음 턴으로 새지 않는다");
        }

        [Test]
        public void Turn_SecondHalfWithChallenge_SameSeedSameRecord()
        {
            SimConfig config = SimBed.LoadConfig();
            var challenge = new TurnRecord(true, SimTuning.Ticks(30f), 1f);

            TurnRecord a = NewRunner(config).Run(11u, challenge, null);
            TurnRecord b = NewRunner(config).Run(11u, challenge, null);

            Assert.AreEqual(a.Finished, b.Finished);
            Assert.AreEqual(a.Ticks, b.Ticks);
            Assert.AreEqual(a.Progress, b.Progress);
            Assert.LessOrEqual(a.Ticks, challenge.Ticks, "후반은 전반 기록의 시각을 넘기지 않는다");
        }

        [Test]
        public void Step_WholeTurnWithBrains_DoesNotAllocate()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner runner = NewRunner(config);
            TestDelegate turn = () =>
            {
                runner.Begin(3u, null);
                while (runner.Step())
                {
                }
            };

            // 첫 호출에만 생기는 할당(JIT, 정적 초기화)을 먼저 치른다
            turn();

            Assert.That(turn, Is.Not.AllocatingGCMemory());
        }

        [TestCase(ItemKind.Spring)]
        [TestCase(ItemKind.Vacuum)]
        public void Step_WholeTurnWithAScriptedHumanPressingItems_DoesNotAllocate(ItemKind kind)
        {
            // 사람의 소품 누름 기억 (시뮬 안, M2 S1) 과 골든 트레이스의 대본 손도 틱에 할당이 없다
            SimConfig config = SimBed.LoadConfig();
            TurnRunner runner = NewRunner(config, kind);
            runner.SetHuman(World.RunnerIndex, new ScriptBrain());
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

        [TestCase(ItemKind.Yarn)]
        [TestCase(ItemKind.Box)]
        [TestCase(ItemKind.Spring)]
        [TestCase(ItemKind.Cucumber)]
        [TestCase(ItemKind.Vacuum)]
        public void Turn_WithItems_SameSeedSameStates_AndItemsAreUsed(ItemKind kind)
        {
            SimConfig config = SimBed.LoadConfig();

            uint a = RunHash(NewRunner(config, kind), 7u);
            uint b = RunHash(NewRunner(config, kind), 7u);
            uint without = RunHash(NewRunner(config), 7u);

            Assert.AreEqual(a, b, "소품이 끼어도 같은 씨앗이면 같은 판이다");
            Assert.AreNotEqual(without, a, "소품을 가져온 판은 달라진다");
            Assert.Greater(CountUses(config, kind), 0, "두뇌가 " + kind + " 을 한 번도 쓰지 않았다");
        }

        [TestCase(ItemKind.Yarn)]
        [TestCase(ItemKind.Box)]
        [TestCase(ItemKind.Spring)]
        [TestCase(ItemKind.Cucumber)]
        [TestCase(ItemKind.Vacuum)]
        public void Step_WholeTurnWithItems_DoesNotAllocate(ItemKind kind)
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner runner = NewRunner(config, kind);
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

        [Test]
        public void Batch_WithItems_NoTurnStandsStill()
        {
            // 소품이 길을 막아 판이 굳지 않는다: 넷이 다 같은 소품을 들어도 대개 들어온다
            SimConfig config = SimBed.LoadConfig();
            var batch = new BatchRunner(config);
            foreach (ItemKind kind in new[] { ItemKind.Yarn, ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum })
            {
                BatchResult pair = batch.Turns(AiSeat(config, Nabi, kind), AiSeat(config, Hero, kind), AiSeat(config, Kkami, kind), FenceTurns, Seed);
                Assert.GreaterOrEqual(pair.FinishRate, 0.8f, kind + ": 완주율");
                Assert.That(pair.MedianAll, Is.InRange(22f, 40f), kind + ": 완주 시간의 가운데값");
            }
        }

        [Test]
        public void Batch_BusiestTick_FillsLessThanHalfTheEventBuffer()
        {
            // 버퍼가 넘치면 그 틱의 뒤쪽 사건(결승선, 승패)이 조용히 버려진다. 소품이 가장 많이 도는 판에서 잰다 (3만 턴의 실측 최대는 9).
            SimConfig config = SimBed.LoadConfig().With("RooftopB", "ItemFeast");
            var batch = new BatchRunner(config);
            int worst = 0;
            foreach (ItemKind kind in new[] { ItemKind.Yarn, ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum })
            {
                BatchResult pair = batch.Turns(AiSeat(config, Hero, kind), AiSeat(config, Mochi, ItemKind.Cucumber), AiSeat(config, Kkami, ItemKind.Yarn), FenceTurns, Seed);
                worst = Math.Max(worst, pair.MaxEventsInTick);
            }

            Assert.Greater(worst, 1, "전제: 사건을 셌다");
            Assert.LessOrEqual(worst, SimEventBuffer.Capacity / 2);
        }

        [Test]
        public void Batch_NormalPair_FinishesMostTurnsInAReasonableTime()
        {
            SimConfig config = SimBed.LoadConfig();
            var batch = new BatchRunner(config);

            BatchResult pair = batch.Turns(AiSeat(config, Nabi), AiSeat(config, Hero), AiSeat(config, Kkami), FenceTurns, Seed);

            Assert.GreaterOrEqual(pair.FinishRate, 0.85f, "보통 난이도에서 깃발 고양이는 대개 들어온다");
            Assert.That(pair.MedianAll, Is.InRange(22f, 38f), "완주 시간 가운데값 (목표 24–32 s 의 넉넉한 울타리)");
            Assert.That(pair.StopsPerChoke, Is.InRange(0.5f, 1.8f), "길목마다 막히는 횟수");
        }

        [Test]
        public void Batch_TwoBlockers_SlowerThanEitherAlone()
        {
            SimConfig config = SimBed.LoadConfig();
            var batch = new BatchRunner(config);

            float pair = batch.Turns(AiSeat(config, Hero), AiSeat(config, Mochi), AiSeat(config, Kkami), FenceTurns, Seed).MedianAll;
            float mochi = batch.Turns(AiSeat(config, Hero), AiSeat(config, Mochi), null, FenceTurns, Seed).MedianAll;
            float kkami = batch.Turns(AiSeat(config, Hero), AiSeat(config, Kkami), null, FenceTurns, Seed).MedianAll;

            Assert.Greater(pair, mochi, "둘이 하나보다 오래 막는다");
            Assert.Greater(pair, kkami, "둘이 하나보다 오래 막는다");
        }

        [Test]
        public void Batch_IdleRunner_NeverFinishes()
        {
            SimConfig config = SimBed.LoadConfig();
            var batch = new BatchRunner(config);

            BatchResult idle = batch.Turns(new Seat(config.Persona(Hero), config.Level(BalanceReport.Normal), true), AiSeat(config, Nabi), AiSeat(config, Mochi), 10, Seed);

            Assert.AreEqual(0f, idle.FinishRate, "가만히 있으면 들어오지 못한다");
        }

        [Test]
        public void Batch_NoBlockers_RunnerFindsEveryGapAndFinishesFast()
        {
            SimConfig config = SimBed.LoadConfig();
            var runner = new TurnRunner(config);
            runner.Setup(AiSeat(config, Hero), Array.Empty<Seat>(), 0);

            TurnRecord record = runner.Run(Seed, null, null);

            float straight = config.Course.Length / config.Tuning.WalkSpeed;
            Assert.IsTrue(record.Finished, "막는 고양이가 없는데 길목에 걸렸다");
            Assert.Less(record.Seconds, straight * 1.25f, "틈을 찾아 도는 길이 곧은 길보다 사분의 일 넘게 길지 않다");
        }

        [Test]
        public void ConfigText_FormatThenParse_RoundTrips()
        {
            SimConfig config = SimBed.LoadConfig();

            string text = SimConfigText.Format(config);
            string again = SimConfigText.Format(SimConfigText.Parse(text));

            Assert.AreEqual(text, again);
            Assert.That(text, Does.Contain("[Persona." + Hero + "]"));
        }

        private static int CountUses(SimConfig config, ItemKind kind)
        {
            const uint Seeds = 10u;
            TurnRunner runner = NewRunner(config, kind);
            int uses = 0;
            for (uint seed = 1u; seed <= Seeds; seed++)
            {
                runner.Begin(seed, null);
                while (runner.Step())
                {
                    SimEventBuffer events = runner.World.Events;
                    for (int i = 0; i < events.Count; i++)
                    {
                        if (events[i].Type == SimEventType.ItemUsed) uses++;
                    }
                }
            }

            return uses;
        }

        private static TurnRunner NewRunner(SimConfig config, ItemKind kind = ItemKind.None)
        {
            var runner = new TurnRunner(config);
            runner.Setup(AiSeat(config, Nabi, kind), new[] { AiSeat(config, Hero, kind), AiSeat(config, Kkami, kind) }, 2);
            return runner;
        }

        private static Seat AiSeat(SimConfig config, string persona, ItemKind kind = ItemKind.None)
        {
            return new Seat(config.Persona(persona), config.Level(BalanceReport.Normal), false, kind);
        }

        // 턴 하나를 끝까지 돌리며 틱마다의 상태를 한 수로 접는다
        internal static uint RunHash(TurnRunner runner, uint seed)
        {
            const uint prime = 16777619u;
            uint hash = 2166136261u;
            runner.Begin(seed, null);
            while (runner.Step())
            {
                hash = (hash ^ runner.World.StateHash()) * prime;
            }

            return (hash ^ runner.World.StateHash()) * prime;
        }
    }
}
