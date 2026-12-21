using System;
using System.Collections.Generic;
using System.IO;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 규칙 테스트의 작은 판: 세계 하나, 고양이마다의 입력, 지금까지의 사건 기록.
    /// 수치는 게임의 시작값 글을 그대로 읽는다 (SO 가 같은 값인지는 에디터 테스트가 본다).
    /// </summary>
    internal sealed class SimBed
    {
        public const string StartValuesPath = "Assets/_Project/Scripts/Editor/Data/MakjaStartValues.ini";
        public const float ChokeY = 30f;
        public const float BoxX = -2.5f;

        private const string NormalPersona = "Hero";
        private const float AlleyWidth = 7f;
        private const float AlleyLength = 72f;
        private const float Thickness = 0.8f;
        private const float GapWidth = 2.6f;
        private const float BoxWidth = 1.6f;

        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];
        private readonly CatSpec[] _blockers = new CatSpec[World.MaxBlockers];
        private readonly CatSpec _spec;

        public SimBed(CourseData course, Action<SimTuning> tweak = null)
        {
            Config = LoadConfig();
            tweak?.Invoke(Config.Tuning);
            _spec = Config.Persona(NormalPersona).Spec;
            World = new World(Config.Tuning, course, Config.Items, Config.Hazards);
            for (int i = 0; i < _blockers.Length; i++)
            {
                _blockers[i] = _spec;
            }
        }

        public SimConfig Config { get; }
        public World World { get; }
        public SimTuning Tuning => Config.Tuning;
        public ItemTuning Items => Config.Items;
        public HazardTuning Hazards => Config.Hazards;
        public List<SimEvent> Log { get; } = new List<SimEvent>();
        public CatBody Runner => World.Runner;

        /// <summary>틱마다 부른다 (스티커의 판정).</summary>
        public Action<World> Ticked { get; set; }

        public static SimConfig LoadConfig()
        {
            return SimConfigText.Parse(File.ReadAllText(StartValuesPath));
        }

        /// <summary>길목이 없는 빈 골목. 몸싸움만 볼 때 쓴다.</summary>
        public static CourseData OpenCourse()
        {
            return new CourseData { Width = AlleyWidth, Length = AlleyLength, ChokeThickness = Thickness, Chokes = Array.Empty<ChokeData>() };
        }

        /// <summary>y = 30 에 길목 하나: 가운데 틈 하나와 왼쪽 상자 더미 하나.</summary>
        public static CourseData OneChokeCourse()
        {
            var choke = new ChokeData
            {
                Y = ChokeY,
                Gaps = new[] { new GapData(0f, GapWidth) },
                Boxes = new[] { new GapData(BoxX, BoxWidth) },
            };
            return new CourseData { Width = AlleyWidth, Length = AlleyLength, ChokeThickness = Thickness, Chokes = new[] { choke } };
        }

        public CatBody Cat(int index)
        {
            return World.GetCat(index);
        }

        /// <summary>턴을 차린다 (준비 구간부터).</summary>
        public void Begin(int blockers)
        {
            World.Begin(_spec, _blockers, blockers, 0);
            Array.Clear(_inputs, 0, _inputs.Length);
            Log.Clear();
        }

        /// <summary>턴을 차리고 준비 구간을 넘긴다.</summary>
        public void BeginRun(int blockers, MutatorData mutator = null)
        {
            Begin(blockers);
            if (mutator != null) World.SetMutator(mutator);
            while (World.Phase == TurnPhase.Prep)
            {
                Step(1);
            }

            Log.Clear();
        }

        /// <summary>고양이를 그 자리에 가만히 선 상태로 놓는다.</summary>
        public void Place(int cat, float x, float y)
        {
            CatBody c = Cat(cat);
            c.X = x;
            c.Y = y;
            c.Vx = 0f;
            c.Vy = 0f;
            c.State = CatState.Free;
            c.StateTicks = 0;
            c.CooldownTicks = 0;
            c.ImmuneTicks = 0;
            c.HoldTicks = 0;
        }

        /// <summary>고양이를 그 속도로 날아가는 상태로 놓는다.</summary>
        public void Throw(int cat, float x, float y, float vx, float vy)
        {
            Place(cat, x, y);
            CatBody c = Cat(cat);
            c.Vx = vx;
            c.Vy = vy;
            c.State = CatState.Air;
            c.StateTicks = SimTuning.TicksPerSecond;
            c.LaunchedBy = -1;
        }

        public void SetInput(int cat, float moveX, float moveY, bool shove)
        {
            _inputs[cat] = new SimInput { MoveX = moveX, MoveY = moveY, Shove = shove };
        }

        public void ClearInput(int cat)
        {
            _inputs[cat] = default;
        }

        /// <summary>단추를 한 틱 눌렀다 뗀다: 그 방향으로 보통 밀치기가 나간다.</summary>
        public void Tap(int cat, float dirX, float dirY)
        {
            SetInput(cat, dirX, dirY, true);
            Step(1);
            ClearInput(cat);
        }

        /// <summary>그 고양이에게 소품을 주고 그쪽을 보며 한 번 쓴다. 동작이 끝날 때까지는 돌리지 않는다.</summary>
        public void UseItem(int cat, ItemKind kind, float dirX, float dirY)
        {
            World.GiveItem(cat, kind, Config.Items.UsesOf(kind));
            _inputs[cat] = new SimInput { MoveX = dirX, MoveY = dirY, Item = true };
            Step(1);
            ClearInput(cat);
        }

        /// <summary>소품 단추를 누른 채로 한 틱.</summary>
        public void StepHoldingItem(int cat)
        {
            _inputs[cat] = new SimInput { Item = true };
            Step(1);
        }

        /// <summary>사람이 소품 단추를 막 누른 한 틱 (ItemPress). 세계가 잠깐 기억했다가 쓸 수 있을 때 쓴다.</summary>
        public void PressItem(int cat)
        {
            _inputs[cat] = new SimInput { ItemPress = true };
            Step(1);
            ClearInput(cat);
        }

        /// <summary>골목에 놓인 그 종류의 첫 소품. 없으면 null.</summary>
        public FieldItem Field(ItemKind kind)
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = World.GetFieldItem(i);
                if (item.Active && item.Kind == kind) return item;
            }

            return null;
        }

        public void Step(int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                World.Step(_inputs);
                SimEventBuffer events = World.Events;
                for (int i = 0; i < events.Count; i++)
                {
                    Log.Add(events[i]);
                }

                Ticked?.Invoke(World);
            }
        }

        public void StepSeconds(float seconds)
        {
            Step(SimTuning.Ticks(seconds));
        }

        public int Count(SimEventType type)
        {
            int n = 0;
            foreach (SimEvent e in Log)
            {
                if (e.Type == type) n++;
            }

            return n;
        }

        /// <summary>그 종류의 첫 사건. 없으면 테스트가 실패한다.</summary>
        public SimEvent First(SimEventType type)
        {
            foreach (SimEvent e in Log)
            {
                if (e.Type == type) return e;
            }

            throw new InvalidOperationException("사건이 없다: " + type);
        }

        public SimEvent Last(SimEventType type)
        {
            for (int i = Log.Count - 1; i >= 0; i--)
            {
                if (Log[i].Type == type) return Log[i];
            }

            throw new InvalidOperationException("사건이 없다: " + type);
        }

        public static bool Has(SimEvent e, int flag)
        {
            return (e.Flags & flag) != 0;
        }
    }
}
