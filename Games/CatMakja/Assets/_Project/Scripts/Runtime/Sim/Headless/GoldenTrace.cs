using System;
using System.Globalization;
using System.Text;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 빌드와 기기 사이의 결정성을 재는 골든 트레이스 (M2 §3.2). 정한 씨앗과 대본 입력으로 코스 여덟을 두 번씩 돌며
    /// (사람이 달리는 턴, 사람이 막는 턴) 소품 다섯, 장치, 변형 규칙, AI 를 고루 지나고, 60 틱마다 상태 한 벌의 해시를 적는다.
    /// 에디터 (Mono), 맥 플레이어, iOS 시뮬레이터 (IL2CPP), 실기기에서 같은 데이터로 돌려 글을 견준다. 첫 줄이 다르면 그 앞의 틱에서 갈렸다.
    /// v2 (M2 S2): 해시가 World.StateHash (일부) 에서 SimState.Hash (세계, 칠판, 두뇌의 모든 상태) 로 바뀌었다.
    /// </summary>
    public static class GoldenTrace
    {
        /// <summary>글의 모양과 해시의 정의. 바뀌면 다른 판끼리 견주지 않는다.</summary>
        public const int Version = 2;

        /// <summary>다른 빌드에 넘기는 데이터 글의 파일 이름 (SimConfigText).</summary>
        public const string ConfigFileName = "golden-config.ini";

        /// <summary>트레이스 글의 파일 이름.</summary>
        public const string TraceFileName = "golden-trace.txt";

        /// <summary>해시를 적는 틱 간격 (1 초).</summary>
        public const int Every = 60;

        private const string HumanPersona = "Human";
        private const uint SeedBase = 1000u;
        private const uint SeedStep = 7919u;
        private const int TurnsPerCourse = 2;
        private const int ItemKinds = 5;
        private const int FullBlockersEvery = 3;
        private const int UsualBlockers = 2;
        private const uint HashStart = 2166136261u;
        private const uint HashPrime = 16777619u;

        // DetMath 의 표본: 표의 비트가 다르면 판을 보기 전에 함수가 갈린 것이다
        private const float SampleAngle = 1.2345678f;
        private const float SampleBigAngle = -40.5f;
        private const float SampleLog = 0.0731f;

        /// <summary>트레이스 글. 마지막 줄이 전체를 접은 해시다.</summary>
        public static string Run(SimConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var sb = new StringBuilder();
            sb.Append("# makja golden trace v").Append(Version).Append('\n');
            sb.Append("float fma ").Append(FloatProbe.FusesMultiplyAdd() ? 1 : 0).Append(" wide ").Append(FloatProbe.WidensIntermediates() ? 1 : 0).Append('\n');
            sb.Append("detmath");
            AppendBits(sb, DetMath.Sin(SampleAngle));
            AppendBits(sb, DetMath.Cos(SampleAngle));
            AppendBits(sb, DetMath.Sin(SampleBigAngle));
            AppendBits(sb, DetMath.Cos(SampleBigAngle));
            AppendBits(sb, DetMath.Log(SampleLog));
            sb.Append('\n');

            uint total = HashStart;
            for (int turn = 0; turn < TurnCount(config); turn++)
            {
                total = Fold(total, RunTurn(sb, config, turn));
            }

            sb.Append("total ").Append(total.ToString("x8", CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        /// <summary>트레이스가 도는 턴의 수 (코스마다 둘: 사람이 달리고, 사람이 막고).</summary>
        public static int TurnCount(SimConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return config.Courses.Length * TurnsPerCourse;
        }

        /// <summary>트레이스의 turn 번째 턴을 차린다 (Begin 전). 상태 한 벌의 SyncTest 도 같은 판들을 돈다.</summary>
        public static TurnRunner Arrange(SimConfig config, int turn, out uint seed)
        {
            return Lineup(config, turn, out seed, out _, out _);
        }

        /// <summary>트레이스 글의 마지막 줄 (전체 해시). 없으면 빈 글.</summary>
        public static string TotalOf(string trace)
        {
            const string Marker = "total ";
            int at = trace?.LastIndexOf(Marker, StringComparison.Ordinal) ?? -1;
            return at < 0 ? string.Empty : trace.Substring(at + Marker.Length).Trim();
        }

        private static uint RunTurn(StringBuilder sb, SimConfig config, int turn)
        {
            TurnRunner runner = Lineup(config, turn, out uint seed, out string label, out int humanCat);
            runner.Begin(seed, null);
            sb.Append("turn ").Append(turn).Append(' ').Append(label)
                .Append(" seed ").Append(seed).Append(" human ").Append(humanCat).Append(" blockers ").Append(runner.World.CatCount - 1).Append('\n');
            uint hash = HashStart;
            World world = runner.World;
            bool running = true;
            while (running)
            {
                running = runner.Step();
                uint state = SimState.Hash(runner);
                hash = Fold(hash, state);
                if (world.Tick % Every == 0) Line(sb, world.Tick, state);
            }

            sb.Append("end ").Append(world.Tick).Append(' ').Append(world.Record.Finished ? 1 : 0).Append(' ').Append(hash.ToString("x8", CultureInfo.InvariantCulture)).Append('\n');
            return hash;
        }

        // 코스 하나에 두 턴 (사람이 달리고, 사람이 막고). 코스 하나 건너 변형 규칙 하나 (넷이 다 나온다), 셋째 턴마다 막는 고양이 셋.
        private static TurnRunner Lineup(SimConfig config, int turn, out uint seed, out string label, out int humanCat)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (turn < 0 || turn >= TurnCount(config)) throw new ArgumentOutOfRangeException(nameof(turn));
            int ci = turn / TurnsPerCourse;
            bool humanRuns = turn % TurnsPerCourse == 0;
            CourseData course = config.Courses[ci];
            MutatorData mutator = ci % 2 == 1 && config.Mutators.Length > 0 ? config.Mutators[ci / 2 % config.Mutators.Length] : null;
            AiPersona human = HumanOf(config);
            AiPersona[] ai = Array.FindAll(config.Personas, p => !p.IsHuman);

            var runner = new TurnRunner(config.With(course.Name, mutator?.Name));
            int blockers = turn % FullBlockersEvery == FullBlockersEvery - 1 ? World.MaxBlockers : UsualBlockers;
            AiLevel level = config.Levels[turn % config.Levels.Length];
            ItemKind runnerItem = KindAt(turn);
            var seats = new Seat[blockers];
            for (int i = 0; i < blockers; i++)
            {
                bool isHuman = !humanRuns && i == 0;
                seats[i] = new Seat(isHuman ? human : ai[(turn + i + 1) % ai.Length], level, false, KindAt(turn + i + 1));
            }

            runner.Setup(new Seat(humanRuns ? human : ai[turn % ai.Length], level, false, runnerItem), seats, blockers);
            humanCat = humanRuns ? World.RunnerIndex : World.RunnerIndex + 1;
            runner.SetHuman(humanCat, new ScriptBrain());
            seed = SeedBase + (uint)turn * SeedStep;
            label = course.Name + " " + (mutator?.Name ?? "-");
            return runner;
        }

        // 온라인 경기의 데이터에는 사람 흉내 두뇌가 없다 (사람 자리에는 진짜 사람이 앉는다). 방이 기기의 부류를 그 데이터로 재므로 (RoomIdentity.Measure)
        // 그때는 첫 성격이 사람 자리에 앉는다. 사람 자리의 입력은 어느 쪽이든 대본이고, 사람 흉내가 있는 데이터의 판은 그대로다.
        private static AiPersona HumanOf(SimConfig config)
        {
            foreach (AiPersona persona in config.Personas)
            {
                if (persona.Name == HumanPersona) return persona;
            }

            if (config.Personas.Length == 0) throw new ArgumentException("성격이 하나도 없다", nameof(config));
            return config.Personas[0];
        }

        private static ItemKind KindAt(int index)
        {
            return (ItemKind)(1 + index % ItemKinds);
        }

        private static void Line(StringBuilder sb, int tick, uint state)
        {
            sb.Append(tick).Append(' ').Append(state.ToString("x8", CultureInfo.InvariantCulture)).Append('\n');
        }

        private static void AppendBits(StringBuilder sb, float value)
        {
            sb.Append(' ').Append(BitConverter.SingleToInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture));
        }

        private static uint Fold(uint hash, uint value)
        {
            return (hash ^ value) * HashPrime;
        }
    }
}
