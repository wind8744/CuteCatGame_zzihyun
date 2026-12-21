using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 상태 한 벌의 목록 검사 (M2 S2). 상태를 가진 타입의 모든 필드는 아래 표에서 "상태" 나 "상태 아님" 가운데 하나다.
    /// 표에 없는 필드가 생기면 실패한다: 새 필드를 Visit 에 더하고 (상태), 아니면 까닭과 함께 "상태 아님" 에 적는다.
    /// 그리고 상태인 필드는 하나씩 흔들어 보아, 해시가 그것을 보고 저장·읽기가 그것을 되돌리는지 확인한다.
    /// </summary>
    public sealed class SimStateFieldTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const int WarmFrames = 400;

        // 막는 고양이 셋 (기록 칸이 다 쓰인다), 거대 털실 (모든 장치 자리가 쓰인다), 소품 셋, AI 달리기와 대본 손이 함께 도는 판
        private const int GoldenBusiestTurn = 11;

        private static readonly Type Segment = typeof(World).GetNestedType("Segment", BindingFlags.NonPublic);
        private static readonly Type BoxState = typeof(World).GetNestedType("BoxState", BindingFlags.NonPublic);

        // 타입마다 상태인 필드와 상태가 아닌 필드 (자동 프로퍼티는 프로퍼티 이름). 상태 아님의 까닭은 줄 끝에 적는다.
        private static readonly Dictionary<Type, (string[] State, string[] NotState)> Table = new Dictionary<Type, (string[], string[])>
        {
            [typeof(World)] = (
                new[]
                {
                    "_cats", "_history", "_segments", "_boxes", "_gaps", "_gapCounts", "_catCount", "_tick", "_historyCount", "_historyHead",
                    "_phase", "_prepTicks", "_clockTicks", "_finished", "_bestY", "_chokesPassed", "_grit", "_stopsThisChoke", "_armorTicks",
                    "_stuckTicks", "_stallAnchorY", "_stallTicks", "_maxStallTicks", "_watchdogCount", "_hasChallenge", "_challenge",
                    "_hasItems", "_itemSerial", "_items", "_launchScale", "_giants", "_movers", "_isPractice", "_hasPracticeGrit",
                },
                new[]
                {
                    "_events", // 한 걸음의 결과. 다음 Step 이 비운다
                    "_mutator", // Begin 뒤에 거는 차림 (Check 로 견준다)
                    // 아래는 생성자가 코스와 수치에서 정한 설정
                    "_t", "_course", "_it", "_h", "_baseGapCounts", "_firstGiant", "_hasVoid", "_hasHazards", "_aimAssistCos",
                    "_windupTicks", "_lungeTicks", "_recoverTicks", "_recoverHitTicks", "_cooldownTicks", "_chargeMinTicks", "_chargeMaxTicks",
                    "_chargeLungeTicks", "_chargeRecoverTicks", "_chargeRecoverHitTicks", "_chargeCooldownTicks", "_getUpTicks", "_immuneTicks",
                    "_armorTicksMax", "_stuckTicksMax", "_limitTicks", "_prepTicksMax", "_watchdogTicks", "_carryTicks", "_boxGapTicks",
                    "_windPeriodTicks", "_windWarnTicks", "_windBlowTicks", "_bootPeriodTicks", "_bootWarnTicks", "_patrolTurnTicks",
                    "_fallDropTicks", "_fallRunnerTicks", "_fallBlockerTicks",
                    "_reuseTicks", "_pressBufferTicks", "_throwTicks", "_placeTicks", "_mountTicks", "_stepOffTicks", "_yarnLifeTicks",
                    "_boxTicksMax", "_flyTicks", "_landTicks", "_springLifeTicks", "_rearmTicks", "_cucumberArmTicks", "_cucumberRollStep",
                    "_cucumberLifeTicks", "_startleTicks", "_startleJumpTicks", "_rideTicks", "_dizzyTicks", "_frontCos", "_turnCos", "_turnSin",
                    "_crashSin",
                }),
            [Segment] = (new[] { "Active" }, new[] { "X0", "X1", "Y0", "Y1", "Box" }), // 벽의 자리는 코스가 정한다
            [BoxState] = (new[] { "Hits", "LastHitTick" }, new[] { "Choke", "Span", "Segment" }), // 더미의 자리는 코스가 정한다
            [typeof(GapData)] = (new[] { "Center", "Width" }, new string[0]),
            [typeof(TurnRecord)] = (new[] { "Finished", "Ticks", "Progress" }, new string[0]),
            [typeof(CatSnapshot)] = (new[] { "X", "Y", "Vx", "Vy", "State", "HoldTime", "Cooldown", "Immune", "FaceX", "FaceY", "Boxed" }, new string[0]),
            [typeof(CatBody)] = (
                new[]
                {
                    "Team", "IsRunner", "X", "Y", "Vx", "Vy", "State", "FaceX", "FaceY", "LungeX", "LungeY", "LungePower", "LungeCharged",
                    "HitDone", "Chasing", "Item", "ItemUses", "BoxHits", "ItemUsesFull", "BoxTicks", "ItemCooldownTicks", "ItemConsumed",
                    "ItemAskTicks", "StateTicks", "CooldownTicks", "ImmuneTicks", "HoldTicks", "ShoveConsumed", "LaunchedBy", "PrevX", "PrevY",
                },
                new[] { "Index", "Spec" }), // 번호는 생성자, 몸의 값은 Begin 의 차림 (Check)
            [typeof(FieldItem)] = (
                new[] { "Serial", "Active", "Kind", "Owner", "X", "Y", "DirX", "DirY", "Bounces", "UsesLeft", "Armed", "Loose", "IsReturned", "AgeTicks", "LifeTicks", "ArmTicks" },
                new[] { "Slot" }),
            [typeof(Mover)] = (
                new[] { "Phase", "X", "Y", "DirX", "DirY", "Speed", "Radius", "WarnLeft", "Serial", "Power", "PauseTicks", "Goal", "Step" },
                new[] { "Index", "Kind" }),
            [typeof(SimRandom)] = (new[] { "_state" }, new string[0]),
            [typeof(SimInput)] = (new[] { "MoveX", "MoveY", "Shove", "Item", "ItemPress", "AimAssist" }, new string[0]),
            [typeof(TeamBoard)] = (
                new[] { "_human", "_rearGuard", "_lastShove", "_shoveChoke", "_prev", "_postChoke", "_tick", "_front", "_frontChoke" },
                new[] { "_aheadSlack", "_coverRange", "_humanBias" }),
            [typeof(MistakeBag)] = (new[] { "_last", "_repeats" }, new[] { "_weights" }), // 무게는 성격
            [typeof(BrainBase)] = (
                new[]
                {
                    "_rng", "_out", "_nextLapseRoll", "_bag", "_mistakeUntil", "Me", "LapseUntil", "Mistake",
                    "_knownMover", "_missesMover", "_shiesMover", "_gazed", "_hazardRng", "_gazeUntil", "_gazeStall", "Gazing",
                    "_knownSerial", "_ignored", "_returns", "_chases", "_fooledByBox", "_wasRiding", "_shies", "_vacuumTiming", "_wasBoxed",
                    "_itemRng", "_nextItemThink", "_lastUseTick", "_chaseUntil", "_chaseSlot", "_stuckTicks", "_stuckX", "_stuckY",
                },
                new[] { "Ai", "Profile", "_tryX", "_tryY" }), // 수치, 성격과 난이도, 비키는 길 후보 표
            [typeof(RunnerBrain)] = (
                new[]
                {
                    "_choke", "_gap", "_nextGapThink", "_dodgeUntil", "_dodgeX", "_dodgeY", "_feintUntil", "_feintCool", "_strikeTicks",
                    "_strikeDelay", "_avoidChoke", "_avoidGap", "_wasDown", "_zoneChoke", "_zoneTicks", "_dodgeRollTick",
                },
                new string[0]),
            [typeof(BlockerBrain)] = (
                new[]
                {
                    "_charging", "_staggerTicks", "_waitTicks", "_yieldTicks", "_wasTumbling", "_follow", "_retreatChoke", "_retreat",
                    "_chargeChoke", "_patienceChoke", "_patient", "_postX", "_postY",
                    "_planning", "_planUntil", "_planX", "_planY", "_dropX", "_wakeAt", "Dozing",
                },
                new[] { "_board" }), // 함께 쓰는 칠판은 담는 쪽 (TurnRunner) 이 한 번 지난다
            [typeof(IdleBrain)] = (new string[0], new string[0]),
            [typeof(ScriptBrain)] = (new[] { "_cat", "_tick" }, new string[0]),
            [typeof(AssistedBrain)] = (new[] { "_inner" }, new string[0]),
            [typeof(YardstickRunner)] = (new[] { "_choke", "_gap", "_nextGapThink" }, new[] { "_mashes" }),
            [typeof(YardstickBlocker)] = (new[] { "_range" }, new[] { "_mashes" }),
            [typeof(TurnRunner)] = (
                new[] { "_world", "_board", "_brains" },
                new[]
                {
                    "_config", "_blockerSpecs", "_human", "_kinds", "_uses", "_runnerSpec", "_blockerCount", // Setup 이 정하는 자리와 소품
                    "_inputs", // 틱 안의 임시: Step 이 쓰기 전에 채운다
                }),
        };

        [Test]
        public void EveryField_OfEveryStateType_IsListedAsStateOrNot()
        {
            var problems = new List<string>();
            var types = new List<Type>(Table.Keys);

            // 상태를 가진 것 (ISimState) 은 모두 표에 있다
            foreach (Type t in typeof(World).Assembly.GetTypes())
            {
                if (typeof(ISimState).IsAssignableFrom(t) && !t.IsInterface && !Table.ContainsKey(t)) problems.Add(t.Name + ": ISimState 인데 표에 없다");
            }

            foreach (Type type in types)
            {
                (string[] state, string[] notState) = Table[type];
                var names = new HashSet<string>();
                foreach (FieldInfo f in type.GetFields(Fields))
                {
                    string name = NameOf(f);
                    names.Add(name);
                    bool isState = Array.IndexOf(state, name) >= 0;
                    bool isNot = Array.IndexOf(notState, name) >= 0;
                    if (isState == isNot) problems.Add(type.Name + "." + name + (isState ? ": 두 목록에 다 있다" : ": 목록에 없다. Visit 에 더하거나 상태 아님에 까닭과 적는다"));
                    if (!isState) continue;

                    // 상태인 필드의 타입도 표에 있어야 한다 (값과 열거형, 인터페이스는 빼고)
                    Type inner = f.FieldType;
                    while (inner.IsArray) inner = inner.GetElementType();
                    if (!inner.IsPrimitive && !inner.IsEnum && !inner.IsInterface && !inner.IsAbstract && !Table.ContainsKey(inner))
                    {
                        problems.Add(type.Name + "." + name + ": 타입 " + inner.Name + " 이 표에 없다");
                    }
                }

                foreach (string listed in state)
                {
                    if (!names.Contains(listed)) problems.Add(type.Name + "." + listed + ": 표에만 있다 (지운 필드)");
                }

                foreach (string listed in notState)
                {
                    if (!names.Contains(listed)) problems.Add(type.Name + "." + listed + ": 표에만 있다 (지운 필드)");
                }
            }

            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void EveryStateField_GoldenBusiestTurn_IsHashedAndRestored()
        {
            SimConfig config = SimBed.LoadConfig();
            TurnRunner runner = GoldenTrace.Arrange(config, GoldenBusiestTurn, out uint seed);
            runner.Begin(seed, null);
            AssertEveryLeaf(Warm(runner), new[] { typeof(RunnerBrain), typeof(BlockerBrain), typeof(ScriptBrain) });
        }

        [Test]
        public void EveryStateField_YardstickAndIdleHands_IsHashedAndRestored()
        {
            // 잣대의 손 (AssistedBrain 에 싼 잣대 두뇌) 과 가만히 있는 손, 그리고 걸린 후반 기록
            SimConfig config = SimBed.LoadConfig().With("MarketB", "GiantYarn");
            AiPersona hero = config.Persona(BalanceReport.Hero);
            AiLevel level = config.Level(BalanceReport.Normal);
            var runner = new TurnRunner(config);
            var blockers = new[]
            {
                new Seat(hero, level, false, ItemKind.None, 0, Yardstick.Mash),
                new Seat(hero, level, false, ItemKind.None, 0, Yardstick.Walk),
                new Seat(hero, level, true),
            };
            runner.Setup(new Seat(hero, level, false, ItemKind.Yarn, 0, Yardstick.Mash), blockers, blockers.Length);
            runner.Begin(5u, new TurnRecord(true, SimTuning.Ticks(30f), 1f));
            AssertEveryLeaf(Warm(runner), new[] { typeof(AssistedBrain), typeof(YardstickRunner), typeof(YardstickBlocker), typeof(IdleBrain) });
        }

        private static TurnRunner Warm(TurnRunner runner)
        {
            for (int i = 0; i < WarmFrames && runner.Step(); i++)
            {
            }

            // 기록 칸과 고양이 자리가 다 쓰여야 모든 칸이 목록을 지난다
            Assert.AreEqual(World.MaxCats, runner.World.CatCount);
            Assert.Greater(runner.World.Tick, World.HistoryLength);
            Assert.IsTrue(runner.World.HasHazards);
            return runner;
        }

        // 상태인 필드의 끝 값을 하나씩 바꿔 본다: 해시가 달라지고, 저장해 둔 바이트를 읽으면 원래 값으로 돌아와야 한다
        private static void AssertEveryLeaf(TurnRunner root, Type[] mustMeet)
        {
            var leaves = new List<Leaf>();
            var met = new HashSet<Type>();
            var problems = new List<string>();
            WalkObject(root, "runner", leaves, met, problems, new HashSet<object>(ReferenceComparer.Instance));
            CollectionAssert.IsEmpty(problems, "표에 없는 필드");
            foreach (Type t in mustMeet)
            {
                Assert.IsTrue(met.Contains(t), t.Name + " 을 이 판에서 만나지 못했다");
            }

            var saved = new StateBuffer();
            SimState.Save(root, saved);
            uint hash = SimState.Hash(root);
            foreach (Leaf leaf in leaves)
            {
                object original = leaf.Get();
                try
                {
                    leaf.Set(Perturb(original));
                    if (SimState.Hash(root) == hash) problems.Add(leaf.Path + ": 해시가 보지 않는다");
                }
                catch (Exception e)
                {
                    problems.Add(leaf.Path + ": 바꾼 뒤 해시가 멈췄다 (" + e.GetType().Name + ")");
                }

                SimState.Load(root, saved);
                if (!Same(original, leaf.Get())) problems.Add(leaf.Path + ": 저장·읽기가 되돌리지 않는다");
            }

            var after = new StateBuffer();
            SimState.Save(root, after);
            CollectionAssert.IsEmpty(problems);
            Assert.IsTrue(saved.SameAs(after));
            Assert.AreEqual(hash, SimState.Hash(root));
            TestContext.WriteLine($"끝 값 {leaves.Count} 개, 상태 {saved.Length} 바이트");
        }

        private static void WalkObject(object obj, string path, List<Leaf> leaves, HashSet<Type> met, List<string> problems, HashSet<object> seen)
        {
            if (obj == null || !seen.Add(obj)) return;
            for (Type t = obj.GetType(); t != null && t != typeof(object); t = t.BaseType)
            {
                met.Add(t);
                if (!Table.TryGetValue(t, out (string[] State, string[] NotState) row))
                {
                    problems.Add(path + ": 타입 " + t.Name + " 이 표에 없다");
                    continue;
                }

                foreach (FieldInfo f in t.GetFields(Fields))
                {
                    string name = NameOf(f);
                    if (Array.IndexOf(row.State, name) < 0)
                    {
                        if (Array.IndexOf(row.NotState, name) < 0) problems.Add(path + "." + name + ": 목록에 없다");
                        continue;
                    }

                    FieldInfo field = f;
                    WalkValue(field.FieldType, () => field.GetValue(obj), v => field.SetValue(obj, v), path + "." + name, leaves, met, problems, seen);
                }
            }
        }

        private static void WalkValue(Type declared, Func<object> get, Action<object> set, string path, List<Leaf> leaves, HashSet<Type> met, List<string> problems, HashSet<object> seen)
        {
            object value = get();
            Type type = value?.GetType() ?? declared;
            if (type.IsPrimitive || type.IsEnum)
            {
                leaves.Add(new Leaf(path, get, set));
                return;
            }

            if (type.IsArray)
            {
                var array = (Array)value;
                for (int i = 0; i < array.Length; i++)
                {
                    int index = i;
                    WalkValue(type.GetElementType(), () => array.GetValue(index), v => array.SetValue(v, index), path + "[" + i + "]", leaves, met, problems, seen);
                }

                return;
            }

            if (!type.IsValueType)
            {
                WalkObject(value, path, leaves, met, problems, seen);
                return;
            }

            met.Add(type);
            if (!Table.TryGetValue(type, out (string[] State, string[] NotState) row))
            {
                problems.Add(path + ": 타입 " + type.Name + " 이 표에 없다");
                return;
            }

            foreach (FieldInfo f in type.GetFields(Fields))
            {
                string name = NameOf(f);
                if (Array.IndexOf(row.State, name) < 0)
                {
                    if (Array.IndexOf(row.NotState, name) < 0) problems.Add(path + "." + name + ": 목록에 없다");
                    continue;
                }

                // 값 타입은 상자에 담아 바꾸고 다시 제자리에 넣는다
                FieldInfo field = f;
                WalkValue(field.FieldType, () => field.GetValue(get()), v =>
                {
                    object box = get();
                    field.SetValue(box, v);
                    set(box);
                }, path + "." + name, leaves, met, problems, seen);
            }
        }

        // 정수는 하나 줄이고 0 은 1 로 (고양이 수와 기록 머리가 배열 밖으로 나가지 않게), 실수는 마지막 비트를, 참거짓은 뒤집는다
        private static object Perturb(object value)
        {
            switch (value)
            {
                case bool b:
                    return !b;
                case float f:
                    return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(f) ^ 1);
                case uint u:
                    return u ^ 1u;
                case int i:
                    return i == 0 ? 1 : i - 1;
                case Enum e:
                    return Enum.ToObject(e.GetType(), Convert.ToInt32(e) + 1);
                default:
                    throw new NotSupportedException(value.GetType().Name);
            }
        }

        private static bool Same(object a, object b)
        {
            if (a is float x && b is float y) return BitConverter.SingleToInt32Bits(x) == BitConverter.SingleToInt32Bits(y);
            return Equals(a, b);
        }

        private static string NameOf(FieldInfo f)
        {
            // 자동 프로퍼티의 숨은 필드는 프로퍼티 이름으로 부른다
            string name = f.Name;
            if (name.StartsWith("<", StringComparison.Ordinal))
            {
                int end = name.IndexOf('>');
                if (end > 1) return name.Substring(1, end - 1);
            }

            return name;
        }

        private sealed class Leaf
        {
            public Leaf(string path, Func<object> get, Action<object> set)
            {
                Path = path;
                Get = get;
                Set = set;
            }

            public string Path { get; }
            public Func<object> Get { get; }
            public Action<object> Set { get; }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object x, object y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
