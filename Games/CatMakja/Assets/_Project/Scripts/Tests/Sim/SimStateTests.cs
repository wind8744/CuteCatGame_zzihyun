using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 상태 한 벌 (M2 §3.1, S2): 저장 → 걸음 → 되돌림 → 걸음이 바이트와 사건까지 같고 (SyncTest), 다른 TurnRunner 에 옮긴 상태가
    /// 그 뒤로 같은 판을 내며 (세계 둘), 복사와 해시가 할당 없이 빠르다. 판은 골든 트레이스의 것 (코스 여덟 × 두 자리, 소품 다섯, 장치, 변형 넷).
    /// </summary>
    public sealed class SimStateTests
    {
        private const int RollbackDepth = 8;
        private const int CopyAtFrame = 50;
        private const int DivergeFrames = 37;
        private const uint OtherSeed = 0x5bd1e995u;

        // 막는 고양이 셋, 거대 털실, 소품 셋이 함께 도는 가장 바쁜 판 (MarketB, 사람이 막는다)
        private const int BusiestTurn = 11;
        private const int WarmFrames = 600;
        private const int Repeats = 2000;
        private const double BudgetMicroseconds = 50.0;

        public static IEnumerable<int> GoldenTurns()
        {
            int count = GoldenTrace.TurnCount(SimBed.LoadConfig());
            for (int i = 0; i < count; i++)
            {
                yield return i;
            }
        }

        [TestCaseSource(nameof(GoldenTurns))]
        public void SyncTest_GoldenTurn_RollbackAndCopy_SameBytesAndEvents(int turn)
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = GoldenTrace.Arrange(config, turn, out uint seed);
            TurnRunner b = GoldenTrace.Arrange(config, turn, out _);
            a.Begin(seed, null);

            // 옮겨 받을 쪽은 다른 씨앗으로 조금 걸어 둔다: 옮기지 못한 필드가 있으면 그 뒤의 판이 갈린다
            b.Begin(seed ^ OtherSeed, null);
            for (int i = 0; i < DivergeFrames && b.Step(); i++)
            {
            }

            var before = new StateBuffer();
            var after = new StateBuffer();
            var again = new StateBuffer();
            var scratch = new StateBuffer();
            var ring = new StateBuffer[RollbackDepth + 1];
            var ringEvents = new uint[RollbackDepth + 1];
            for (int i = 0; i < ring.Length; i++)
            {
                ring[i] = new StateBuffer();
            }

            var first = new List<SimEvent>();
            var second = new List<SimEvent>();
            var other = new List<SimEvent>();
            bool copied = false;
            bool running = true;
            int frame = 0;
            int rollbacks = 0;
            while (running)
            {
                // 한 걸음 되감기: 저장 → 걸음 → 되돌림 → 걸음
                SimState.Save(a, before);
                ring[frame % ring.Length].CopyFrom(before.AsSpan());
                uint hashBefore = SimState.Hash(a);
                running = a.Step();
                Collect(a.World, first);
                SimState.Save(a, after);
                SimState.Load(a, before);
                Assert.AreEqual(hashBefore, SimState.Hash(a), Where(turn, frame, "되돌린 상태의 해시가 다르다"));
                Assert.AreEqual(running, a.Step(), Where(turn, frame, "되돌린 뒤의 걸음이 끝남을 다르게 본다"));
                Collect(a.World, second);
                SimState.Save(a, again);
                AssertSame(after, again, turn, frame, "되돌린 뒤의 걸음");
                AssertSameEvents(first, second, turn, frame, "되돌린 뒤의 걸음");
                ringEvents[frame % ring.Length] = Fingerprint(first);

                // 세계 둘: 옮겨 받은 쪽은 그 뒤로 같은 걸음을 걷는다
                if (copied)
                {
                    Assert.AreEqual(running, b.Step(), Where(turn, frame, "옮겨 받은 쪽이 끝남을 다르게 본다"));
                    Collect(b.World, other);
                    SimState.Save(b, again);
                    AssertSame(after, again, turn, frame, "옮겨 받은 쪽");
                    AssertSameEvents(first, other, turn, frame, "옮겨 받은 쪽");
                }

                frame++;
                if (frame == CopyAtFrame && running)
                {
                    SimState.Copy(a, b, scratch);
                    Assert.AreEqual(SimState.Hash(a), SimState.Hash(b), Where(turn, frame, "옮긴 상태의 해시가 다르다"));
                    copied = true;
                }

                // 여러 걸음 되감기 (온라인의 창 W = 8): 8 프레임 전으로 가서 다시 걷는다. 걸음마다 그때의 바이트와 사건이다.
                if (running && frame % RollbackDepth == 0)
                {
                    rollbacks++;
                    int from = frame - RollbackDepth;
                    SimState.Load(a, ring[from % ring.Length]);
                    for (int k = from; k < frame; k++)
                    {
                        a.Step();
                        Collect(a.World, second);
                        Assert.AreEqual(ringEvents[k % ring.Length], Fingerprint(second), Where(turn, k, "여러 걸음 되감기의 사건"));
                        SimState.Save(a, again);
                        AssertSame(k + 1 < frame ? ring[(k + 1) % ring.Length] : after, again, turn, k, "여러 걸음 되감기");
                    }
                }
            }

            Assert.IsTrue(copied, "턴이 옮기기 전에 끝났다");
            Assert.Greater(rollbacks, 0);
            TestContext.WriteLine($"turn {turn}: {frame} 프레임, 여러 걸음 되감기 {rollbacks} 번, 상태 {after.Length} 바이트");
        }

        [Test]
        public void Load_IntoADifferentLineup_Throws()
        {
            // 다른 코스 (벽 수가 다르다) 와 다른 자리 (고양이 수, 몸이 다르다) 의 상태는 읽어 들이지 않는다
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = GoldenTrace.Arrange(config, 0, out uint seed);
            a.Begin(seed, null);
            var bytes = new StateBuffer();
            SimState.Save(a, bytes);

            for (int turn = 1; turn < 4; turn++)
            {
                TurnRunner other = GoldenTrace.Arrange(config, turn, out uint otherSeed);
                other.Begin(otherSeed, null);
                Assert.Throws<InvalidOperationException>(() => SimState.Load(other, bytes), "turn " + turn);
            }
        }

        [Test]
        public void Load_TruncatedOrLongerBytes_Throws()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = GoldenTrace.Arrange(config, BusiestTurn, out uint seed);
            a.Begin(seed, null);
            var bytes = new StateBuffer();
            SimState.Save(a, bytes);
            byte[] all = bytes.AsSpan().ToArray();

            var cut = new StateBuffer();
            cut.CopyFrom(new ReadOnlySpan<byte>(all, 0, all.Length - 1));
            Assert.Throws<InvalidOperationException>(() => SimState.Load(a, cut));

            var longer = new StateBuffer();
            var padded = new byte[all.Length + 4];
            Array.Copy(all, padded, all.Length);
            longer.CopyFrom(padded);
            Assert.Throws<InvalidOperationException>(() => SimState.Load(a, longer));
        }

        [Test]
        public void Hash_SameStateInTwoRunners_SameNumber_AndOneTickLater_Differs()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = Busiest(config);
            TurnRunner b = GoldenTrace.Arrange(config, BusiestTurn, out uint seed);
            b.Begin(seed, null);
            SimState.Copy(a, b, new StateBuffer());

            uint hash = SimState.Hash(a);
            Assert.AreEqual(hash, SimState.Hash(b));
            a.Step();
            Assert.AreNotEqual(hash, SimState.Hash(a));
        }

        [Test]
        public void SaveLoadCopyAndHash_BusiestTurn_DoNotAllocate()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = Busiest(config);
            TurnRunner b = GoldenTrace.Arrange(config, BusiestTurn, out uint seed);
            b.Begin(seed, null);
            var bytes = new StateBuffer();
            uint sink = 0u;
            TestDelegate copy = () => SimState.Copy(a, b, bytes);
            TestDelegate save = () => SimState.Save(a, bytes);
            TestDelegate load = () => SimState.Load(b, bytes);
            TestDelegate hash = () => sink = sink * 31u + SimState.Hash(a);

            // 첫 호출에만 생기는 할당 (JIT, 버퍼가 처음 커지는 것) 을 먼저 치른다
            copy();
            save();
            load();
            hash();

            Assert.That(copy, Is.Not.AllocatingGCMemory());
            Assert.That(save, Is.Not.AllocatingGCMemory());
            Assert.That(load, Is.Not.AllocatingGCMemory());
            Assert.That(hash, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void CopyAndHash_BusiestTurn_UnderFiftyMicrosecondsInTheEditor()
        {
            // 예측이 틀린 프레임마다 확정 세계를 예측 세계로 옮기고, 60 프레임마다 해시를 보낸다 (M2 §3.1, §3.3)
            SimConfig config = SimBed.LoadConfig();
            TurnRunner a = Busiest(config);
            TurnRunner b = GoldenTrace.Arrange(config, BusiestTurn, out uint seed);
            b.Begin(seed, null);
            var bytes = new StateBuffer();
            uint sink = 0u;
            for (int i = 0; i < Repeats / 10; i++)
            {
                SimState.Copy(a, b, bytes);
                sink = sink * 31u + SimState.Hash(a);
            }

            var clock = Stopwatch.StartNew();
            for (int i = 0; i < Repeats; i++)
            {
                SimState.Copy(a, b, bytes);
            }

            double copy = clock.Elapsed.TotalMilliseconds * 1000.0 / Repeats;
            clock.Restart();
            for (int i = 0; i < Repeats; i++)
            {
                sink = sink * 31u + SimState.Hash(a);
            }

            double hash = clock.Elapsed.TotalMilliseconds * 1000.0 / Repeats;
            TestContext.WriteLine($"상태 {bytes.Length} 바이트, 복사 (쓰기+읽기) {copy:F1} µs, 해시 {hash:F1} µs ({sink:x8})");
            Assert.Less(copy, BudgetMicroseconds, "복사");
            Assert.Less(hash, BudgetMicroseconds, "해시");
        }

        private static TurnRunner Busiest(SimConfig config)
        {
            TurnRunner runner = GoldenTrace.Arrange(config, BusiestTurn, out uint seed);
            runner.Begin(seed, null);
            for (int i = 0; i < WarmFrames && runner.Step(); i++)
            {
            }

            Assert.AreEqual(World.MaxCats, runner.World.CatCount, "가장 바쁜 판은 막는 고양이 셋이다");
            Assert.IsTrue(runner.World.HasHazards && runner.World.HasItems);
            return runner;
        }

        private static void Collect(World world, List<SimEvent> into)
        {
            into.Clear();
            for (int i = 0; i < world.Events.Count; i++)
            {
                into.Add(world.Events[i]);
            }
        }

        private static uint Fingerprint(List<SimEvent> events)
        {
            uint h = 2166136261u;
            foreach (SimEvent e in events)
            {
                h = (h ^ (uint)e.Type) * 16777619u;
                h = (h ^ (uint)e.Actor) * 16777619u;
                h = (h ^ (uint)e.Target) * 16777619u;
                h = (h ^ (uint)BitConverter.SingleToInt32Bits(e.X)) * 16777619u;
                h = (h ^ (uint)BitConverter.SingleToInt32Bits(e.Y)) * 16777619u;
                h = (h ^ (uint)BitConverter.SingleToInt32Bits(e.Value)) * 16777619u;
                h = (h ^ (uint)e.Flags) * 16777619u;
            }

            return (h ^ (uint)events.Count) * 16777619u;
        }

        private static void AssertSame(StateBuffer expected, StateBuffer actual, int turn, int frame, string what)
        {
            if (expected.SameAs(actual)) return;
            Assert.Fail(Where(turn, frame, what + ": 상태가 " + expected.FirstDifference(actual) + " 바이트에서 갈렸다 (" + expected.Length + " / " + actual.Length + ")"));
        }

        private static void AssertSameEvents(List<SimEvent> expected, List<SimEvent> actual, int turn, int frame, string what)
        {
            Assert.AreEqual(expected.Count, actual.Count, Where(turn, frame, what + ": 사건 수"));
            for (int i = 0; i < expected.Count; i++)
            {
                SimEvent x = expected[i];
                SimEvent y = actual[i];
                bool same = x.Type == y.Type && x.Actor == y.Actor && x.Target == y.Target && x.Flags == y.Flags
                    && Bits(x.X) == Bits(y.X) && Bits(x.Y) == Bits(y.Y) && Bits(x.Value) == Bits(y.Value);
                Assert.IsTrue(same, Where(turn, frame, what + ": " + i + " 번째 사건 " + x.Type + " / " + y.Type));
            }
        }

        private static int Bits(float value)
        {
            return BitConverter.SingleToInt32Bits(value);
        }

        private static string Where(int turn, int frame, string what)
        {
            return "turn " + turn + " frame " + frame + ": " + what;
        }
    }
}
